using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Demo mode (<c>-farmDemo</c>): walks the menus for a trailer. Title dialogue, Play, Medium, Victory,
/// Next level (Hard), then quits after the Hard result screen. The farm levels themselves are played by
/// FarmDemo. Menu buttons are found by name and clicked through the EventSystem, with a hand cursor.
/// </summary>
public class FarmDirector : MonoBehaviour
{
    private RectTransform cursor;
    private GameObject cursorRoot;
    private float started;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (!FarmDemo.Enabled) return;
        var go = new GameObject("FarmDirector");
        DontDestroyOnLoad(go);
        go.AddComponent<FarmDirector>();
    }

    private void Awake()
    {
        var canvasGo = new GameObject("DemoCursorCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        cursorRoot = canvasGo;
        var img = new GameObject("Hand", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(canvasGo.transform, false);
        img.raycastTarget = false;
        img.sprite = HandSprite();
        cursor = img.rectTransform;
        cursor.anchorMin = cursor.anchorMax = Vector2.zero;
        cursor.pivot = new Vector2(4.5f / 16f, 1f);
        cursor.sizeDelta = new Vector2(64, 68);
        cursor.anchoredPosition = new Vector2(Screen.width * 0.7f, Screen.height * 0.35f);

        started = Time.unscaledTime;
        SceneManager.sceneLoaded += (s, m) => { StopAllCoroutines(); StartCoroutine(Drive(s.name)); };
        StartCoroutine(Drive(SceneManager.GetActiveScene().name));
    }

    // Same pixel map as Tools/ArtGen (icon_hand); built here because the farm art is not loaded in menus.
    private static readonly string[] Hand =
    {
        "....##..........", "...#WW#.........", "...#WW#.........", "...#WW#.........",
        "...#WW###.......", "...#WW#WW##.....", "...#WW#WW#W##...", ".###WW#WW#W#W#..",
        "#WW#WWWWWWWWWS#.", "#WWWWWWWWWWWWS#.", ".#WWWWWWWWWWWS#.", "..#WWWWWWWWWWS#.",
        "..#WWWWWWWWWS#..", "...#WWWWWWWWS#..", "....#WWWWWWS#...", "....#WWWWWWS#...",
        "....#########...",
    };

    private static Sprite HandSprite()
    {
        var tex = new Texture2D(16, 17, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < 17; y++)
            for (int x = 0; x < 16; x++)
            {
                char c = Hand[16 - y][x];   // texture rows go bottom-up
                tex.SetPixel(x, y, c == '#' ? new Color32(42, 26, 18, 255) : c == 'W' ? new Color32(255, 244, 220, 255)
                                 : c == 'S' ? new Color32(224, 196, 154, 255) : new Color32(0, 0, 0, 0));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 16, 17), new Vector2(0.5f, 0.5f), 25);
    }

    private void Update()
    {
        // safety net for unattended recordings
        if (Time.unscaledTime - started > 30 * 60) FarmCapture.StopAndQuit();
    }

    private static IEnumerator Wait(float s)
    {
        for (float t = 0; t < s; t += FarmCapture.Dt) yield return null;
    }

    private IEnumerator MoveTo(Vector2 screen, float dur = 0.5f)
    {
        Vector2 from = cursor.anchoredPosition;
        for (float k = 0; k < 1; k += FarmCapture.Dt / dur)
        {
            float e = k < 0.5f ? 2 * k * k : 1 - Mathf.Pow(-2 * k + 2, 2) / 2;
            cursor.anchoredPosition = Vector2.Lerp(from, screen, e);
            yield return null;
        }
        cursor.anchoredPosition = screen;
    }

    private IEnumerator Tap()
    {
        cursor.localScale = new Vector3(0.85f, 0.85f, 1);
        yield return Wait(0.12f);
        cursor.localScale = Vector3.one;
    }

    private IEnumerator ClickButton(string name)
    {
        Button b = null;
        foreach (var x in FindObjectsOfType<Button>())
            if (x.name == name && x.isActiveAndEnabled) { b = x; break; }
        if (b == null) { FarmDemo.Mark("missing_button " + name); yield break; }
        var rt = (RectTransform)b.transform;
        var canvas = b.GetComponentInParent<Canvas>().rootCanvas;
        var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
        yield return MoveTo(screen + new Vector2(10, -12), 0.7f);
        yield return Wait(0.35f);
        StartCoroutine(Tap());
        var es = EventSystem.current;
        bool clicked = false;
        if (es != null)
        {
            var data = new PointerEventData(es) { position = screen, button = PointerEventData.InputButton.Left, clickCount = 1 };
            var hits = new List<RaycastResult>();
            es.RaycastAll(data, hits);
            if (hits.Count > 0)
            {
                var target = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
                if (target == b.gameObject) { ExecuteEvents.Execute(target, data, ExecuteEvents.pointerClickHandler); clicked = true; }
            }
        }
        if (!clicked)
        {
            // a real player could not have clicked it: say so loudly instead of hiding a UI bug
            FarmDemo.Mark("CLICK_MISSED " + name + " (invoked directly)");
            b.onClick.Invoke();
        }
        FarmDemo.Mark("click " + name);
    }

    // -demoNoMusic: record sound effects only, so a trailer editor can lay one continuous music track
    // underneath (Tools/Demo/edit.py does). Mutes the AudioManager's music source for this run only;
    // the player's saved music setting is left alone.
    private static readonly bool NoMusic = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-demoNoMusic") >= 0;
    private bool musicMarked;

    // Test switch: "-demoLevel easy" plays Easy, follows its win or lose screen once, then quits
    // as soon as the next level (or the retry) has loaded. Default: the Medium -> Hard showcase.
    private static readonly string DemoLevel = ArgAfter("-demoLevel") ?? "medium";
    private static bool easyFinished;

    private static string ArgAfter(string flag)
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, flag);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    private void MuteMusic()
    {
        if (!NoMusic || AudioManager.Instance == null) return;
        var field = typeof(AudioManager).GetField("musicSource",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field != null && field.GetValue(AudioManager.Instance) is AudioSource src) src.mute = true;
        if (!musicMarked) { musicMarked = true; FarmDemo.Mark("music_muted"); }
    }

    private IEnumerator Drive(string scene)
    {
        MuteMusic();
        cursorRoot.SetActive(!scene.StartsWith("GameScene_"));
        FarmDemo.Mark("scene " + scene);
        if (DemoLevel == "easy" && easyFinished && scene.StartsWith("GameScene_"))
        {
            yield return Wait(3f);
            FarmDemo.Mark("easy_test_done next=" + scene);
            FarmCapture.StopAndQuit();
            yield break;
        }
        switch (scene)
        {
            case "WinScene_1":
            case "LooseScene_1":
                easyFinished = true;
                yield return Wait(3f);
                yield return ClickButton("next_level");
                break;
            case "HomeScene":
                yield return Wait(2.5f);
                var dialogue = FindObjectOfType<Dialogue>();
                for (int i = 0; i < 12 && dialogue != null && Dialogue.isTutorialActive; i++)
                {
                    // let the line finish typing, give the viewer time to read it, then press the Next tab
                    for (float t = 0; t < 8f && dialogue.continueIndicator != null && !dialogue.continueIndicator.enabled; t += FarmCapture.Dt)
                        yield return null;
                    int chars = dialogue.textComponent != null ? dialogue.textComponent.text.Length : 40;
                    var next = GameObject.Find("DialogueNext");
                    Vector2 target = next != null
                        ? RectTransformUtility.WorldToScreenPoint(null, next.transform.position) + new Vector2(-6, -4)
                        : new Vector2(Screen.width * 0.8f, Screen.height * 0.1f);
                    yield return MoveTo(target, 0.5f);
                    yield return Wait(Mathf.Clamp(0.5f + chars * 0.03f, 1.0f, 3.5f));
                    StartCoroutine(Tap());
                    dialogue.SendMessage("HandleUserInput", SendMessageOptions.DontRequireReceiver);
                    yield return Wait(0.15f);
                }
                yield return Wait(1.5f);
                yield return ClickButton("Play_button (1)");
                break;
            case "Difficulty":
                yield return Wait(1.8f);
                yield return ClickButton(DemoLevel);
                break;
            case "WinScene_2":
                yield return Wait(4f);
                yield return ClickButton("next_level");
                break;
            case "WinScene_3":
            case "LooseScene_2":
            case "LooseScene_3":
                yield return Wait(5f);
                FarmDemo.Mark("demo_end");
                FarmCapture.StopAndQuit();
                break;
        }
    }
}
