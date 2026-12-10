using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using Unity.Collections;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Records a trailer straight from the engine: start the player with
/// <c>-recordTo &lt;folder&gt; -ffmpeg &lt;path to ffmpeg.exe&gt;</c>.
/// Time is stepped at exactly 30 frames per second (Time.captureFramerate), every rendered frame is
/// piped to ffmpeg (video.mp4) and the matching slice of the audio mix is rendered with AudioRenderer
/// (audio.wav), so picture and sound stay in sync however fast or slow the machine runs, and the
/// recording does not depend on the desktop (a locked screen or an overlapping window cannot spoil it).
/// </summary>
public class FarmCapture : MonoBehaviour
{
    public const int Fps = 30;
    public static FarmCapture Instance { get; private set; }
    public static bool Active => Instance != null;
    public static int Frame { get; private set; }
    public static float VideoTime => Frame / (float)Fps;
    /// <summary>Per-frame step for demo pacing: one video frame while recording, else real time.</summary>
    public static float Dt => Active ? 1f / Fps : Time.unscaledDeltaTime;

    private string dir, ffmpegPath;
    private Process ff;
    private Stream pipe;
    private byte[] frameBuf;
    private FileStream wav;
    private int rate, channels;
    private long audioFrames;
    private byte[] audioBuf = new byte[0];
    private bool stopping;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return; // no command line, no ffmpeg in a browser
#endif
        var args = Environment.GetCommandLineArgs();
        string Arg(string name) { int i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        string folder = Arg("-recordTo");
        if (folder == null) return;
        Directory.CreateDirectory(folder);
        var go = new GameObject("FarmCapture");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<FarmCapture>();
        Instance.dir = folder;
        Instance.ffmpegPath = Arg("-ffmpeg") ?? "ffmpeg";
    }

    private void Start()
    {
        Application.runInBackground = true;
        Time.captureFramerate = Fps;
        // Unscaled (real) time drives UI animations and the autopilot's pacing; capping the real frame
        // rate at the capture rate keeps it in step with video time (the machine easily sustains 30).
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = Fps;
        rate = AudioSettings.outputSampleRate;
        channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
        wav = new FileStream(Path.Combine(dir, "audio.wav"), FileMode.Create);
        wav.Write(new byte[44], 0, 44);
        AudioRenderer.Start();
        Debug.Log("[CAPTURE] recording to " + dir + " at " + Fps + " fps, audio " + rate + " Hz x" + channels);
        StartCoroutine(Loop());
    }

    private IEnumerator Loop()
    {
        var eof = new WaitForEndOfFrame();
        while (!stopping)
        {
            yield return eof;
            if (stopping) break;
            CaptureVideo();
            CaptureAudio();
            Frame++;
        }
    }

    private void CaptureVideo()
    {
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            if (ff == null) StartFfmpeg(tex.width, tex.height, tex.format);
            var data = tex.GetRawTextureData<byte>();
            if (frameBuf == null || frameBuf.Length != data.Length) frameBuf = new byte[data.Length];
            data.CopyTo(frameBuf);
            pipe.Write(frameBuf, 0, frameBuf.Length);
        }
        catch (Exception e)
        {
            Debug.LogError("[CAPTURE] video frame failed: " + e.Message);
            stopping = true;
        }
        finally { Destroy(tex); }
    }

    private void StartFfmpeg(int w, int h, TextureFormat format)
    {
        string pix = format switch
        {
            TextureFormat.RGB24 => "rgb24",
            TextureFormat.ARGB32 => "argb",
            TextureFormat.BGRA32 => "bgra",
            _ => "rgba",
        };
        var psi = new ProcessStartInfo
        {
            FileName = ffmpegPath,
            Arguments = $"-hide_banner -loglevel error -y -f rawvideo -pix_fmt {pix} -s {w}x{h} -r {Fps} -i - " +
                        $"-vf vflip -c:v libx264 -preset veryfast -crf 16 -pix_fmt yuv420p -movflags +frag_keyframe+empty_moov \"{Path.Combine(dir, "video.mp4")}\"",
            UseShellExecute = false,
            RedirectStandardInput = true,
            CreateNoWindow = true,
        };
        ff = Process.Start(psi);
        pipe = ff.StandardInput.BaseStream;
        Debug.Log($"[CAPTURE] ffmpeg started for {w}x{h} {format}");
    }

    private void CaptureAudio()
    {
        int n = AudioRenderer.GetSampleCountForCaptureFrame();
        if (n <= 0) return;
        var samples = new NativeArray<float>(n * channels, Allocator.Temp);
        AudioRenderer.Render(samples);
        if (audioBuf.Length < samples.Length * 2) audioBuf = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            short s = (short)Mathf.Clamp(samples[i] * 32767f, -32768f, 32767f);
            audioBuf[i * 2] = (byte)(s & 0xff);
            audioBuf[i * 2 + 1] = (byte)((s >> 8) & 0xff);
        }
        wav.Write(audioBuf, 0, samples.Length * 2);
        audioFrames += n;
        samples.Dispose();
    }

    /// <summary>Finishes the files and quits the player.</summary>
    public static void StopAndQuit()
    {
        if (Instance == null) { Application.Quit(); return; }
        Instance.Finish();
        Application.Quit();
    }

    private void Finish()
    {
        if (wav == null) return;
        stopping = true;
        try
        {
            AudioRenderer.Stop();
            int dataBytes = (int)(audioFrames * channels * 2);
            wav.Seek(0, SeekOrigin.Begin);
            var w = new BinaryWriter(wav);
            w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + dataBytes);
            w.Write(new[] { 'W', 'A', 'V', 'E' }); w.Write(new[] { 'f', 'm', 't', ' ' });
            w.Write(16); w.Write((short)1); w.Write((short)channels); w.Write(rate);
            w.Write(rate * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(dataBytes);
            w.Flush();
            wav.Dispose();
            wav = null;
            pipe?.Close();
            ff?.WaitForExit(120000);
            Debug.Log("[CAPTURE] finished: " + Frame + " frames (" + VideoTime.ToString("F1") + " s)");
        }
        catch (Exception e) { Debug.LogError("[CAPTURE] finish failed: " + e); }
    }

    private void OnApplicationQuit() => Finish();
}
