using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Imports everything under Assets/Art/Farm as crisp pixel-art sprites (1 art pixel = 4 UI units).</summary>
public class FarmArtImporter : AssetPostprocessor
{
    private static readonly Dictionary<string, int> Borders = new Dictionary<string, int>
    {
        { "ui_wood", 6 }, { "ui_paper", 6 }, { "ui_card", 6 }, { "ui_btn_green", 5 }, { "ui_btn_red", 5 },
        { "ui_btn_gold", 5 }, { "ui_btn_blue", 5 }, { "ui_bar_bg", 3 }, { "ui_tile_hl", 3 },
    };

    private void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').StartsWith(FarmBuilder.ArtFolder + "/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.spritePixelsPerUnit = 25;
        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        s.spriteAlignment = (int)SpriteAlignment.Center;
        int b = Borders.TryGetValue(Path.GetFileNameWithoutExtension(assetPath), out var v) ? v : 0;
        s.spriteBorder = new Vector4(b, b, b, b);
        ti.SetTextureSettings(s);
    }
}

/// <summary>
/// Menu: Rice Field Guardian / Build Farm Levels.
/// Fills Assets/Art/Farm/FarmArt.asset and (re)creates GameScene_medium and GameScene_hard.
/// Batch use: Unity -batchmode -projectPath . -executeMethod FarmBuilder.BatchBuild -farmOut Builds/Game.exe
/// </summary>
public static class FarmBuilder
{
    public const string ArtFolder = "Assets/Art/Farm";
    private const string ArtAsset = ArtFolder + "/FarmArt.asset";

    // existing hand-made sprite sheets reused by the Farm levels
    private static readonly (string id, string path, int from, int to)[] Sheets =
    {
        ("pest_ant", "Assets/animation/enemy/ant_sprites.png", 0, 35),
        ("pest_snail", "Assets/animation/enemy/snail_moving.png", 0, 35),
        ("pest_grasshopper", "Assets/animation/enemy/grasshoper_jump.png", 0, 11),
        ("ally_frog", "Assets/animation/guardian/frog_eating.png", 0, 35),
        ("ally_spider", "Assets/animation/guardian/spider_shooting.png", 0, 35),
        ("ally_crow", "Assets/animation/guardian/crow_idling.png", 0, 35),
        ("ally_scarecrow", "Assets/animation/guardian/scarecrow_idling.png", 0, 35),
    };

    private static readonly (string scene, int level)[] Scenes =
    {
        // Easy used to be the original conveyor-belt mode; that scene is kept at Assets/Scenes/Classic.
        ("Assets/Scenes/GameScene_easy.unity", 1),
        ("Assets/Scenes/GameScene_medium.unity", 2),
        ("Assets/Scenes/GameScene_hard.unity", 3),
    };

    [MenuItem("Rice Field Guardian/Build Farm Levels")]
    public static void BuildAll()
    {
        AssetDatabase.ImportAsset(ArtFolder, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        var art = BuildArt();
        foreach (var (scene, level) in Scenes) BuildScene(scene, level, art);
        SkinTitleDialogue(art);
        ScaleMenuCanvases();
        PolishMenus(art);
        AssetDatabase.SaveAssets();
        Debug.Log("[FarmBuilder] Farm levels built.");
    }

    public static void BatchBuild()
    {
        BuildAll();
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-farmOut");
        if (i < 0 || i + 1 >= args.Length) return;
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        bool web = System.Array.IndexOf(args, "-farmWebGL") >= 0;
        if (web)
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            // static hosts such as GitHub Pages don't send Content-Encoding, so let the loader unzip
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.template = "PROJECT:RiceField";
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.memorySize = 512;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            // pause the game and its music when the player switches tabs or hides the window
            PlayerSettings.runInBackground = false;
        }
        else
        {
            // desktop: keep running unfocused, which the demo recorder relies on
            PlayerSettings.runInBackground = true;
        }
        var report = BuildPipeline.BuildPlayer(scenes, args[i + 1], web ? BuildTarget.WebGL : BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log("[FarmBuilder] Player build: " + report.summary.result + ", errors: " + report.summary.totalErrors);
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    private static FarmArt BuildArt()
    {
        var art = AssetDatabase.LoadAssetAtPath<FarmArt>(ArtAsset);
        if (art == null)
        {
            art = ScriptableObject.CreateInstance<FarmArt>();
            AssetDatabase.CreateAsset(art, ArtAsset);
        }
        art.anims.Clear();
        art.sounds.Clear();
        art.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/PixelifySans-VariableFont_wght SDF.asset");

        var groups = new SortedDictionary<string, SortedDictionary<int, Sprite>>();
        foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { ArtFolder }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) continue;
            var name = Path.GetFileNameWithoutExtension(path);
            art.anims.Add(new FarmArt.Anim { id = name, frames = new[] { sprite } });
            var m = Regex.Match(name, @"^((?:pest|ally|fx)_[a-z]+)_(\d+)$");
            if (m.Success)
            {
                if (!groups.TryGetValue(m.Groups[1].Value, out var g)) groups[m.Groups[1].Value] = g = new SortedDictionary<int, Sprite>();
                g[int.Parse(m.Groups[2].Value)] = sprite;
            }
        }
        foreach (var kv in groups) art.anims.Add(new FarmArt.Anim { id = kv.Key, frames = kv.Value.Values.ToArray() });

        foreach (var (id, path, from, to) in Sheets)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .OrderBy(s => int.TryParse(Regex.Match(s.name, @"(\d+)$").Value, out var n) ? n : 0).ToArray();
            if (sprites.Length == 0) { Debug.LogWarning("[FarmBuilder] no sprites in " + path); continue; }
            int end = Mathf.Min(to, sprites.Length - 1);
            art.anims.Add(new FarmArt.Anim { id = id, frames = sprites.Skip(from).Take(end - from + 1).ToArray() });
        }

        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { ArtFolder }))
            art.sounds.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid)));

        EditorUtility.SetDirty(art);
        AssetDatabase.SaveAssets();
        Debug.Log("[FarmBuilder] FarmArt: " + art.anims.Count + " sprites/anims, " + art.sounds.Count + " sounds, font " + (art.font != null));
        return art;
    }

    /// <summary>
    /// The original menu scenes used constant-pixel canvases laid out for 1920x1080, so on smaller screens
    /// (laptops, browser windows) the buttons slid off-screen and out of line with the background.
    /// Scale them with the screen instead, fitting height like the orthographic background does.
    /// </summary>
    private static void ScaleMenuCanvases()
    {
        foreach (var path in EditorBuildSettings.scenes.Where(sc => sc.enabled).Select(sc => sc.path))
        {
            if (Scenes.Any(f => f.scene == path)) continue; // farm scenes build their own canvas
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int changed = 0;
            foreach (var scaler in UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.CanvasScaler>(true))
            {
                if (scaler.uiScaleMode != UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize) continue;
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 1f;
                EditorUtility.SetDirty(scaler);
                changed++;
            }
            if (changed == 0) continue;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("[FarmBuilder] scaled " + changed + " canvas(es) in " + path);
        }
    }

    /// <summary>Adds the pixel-art skin to the title-screen dialogue (see TitleDialogueSkin).</summary>
    private static void SkinTitleDialogue(FarmArt art)
    {
        const string path = "Assets/Scenes/HomeScene.unity";
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var dialogue = UnityEngine.Object.FindObjectOfType<Dialogue>();
        if (dialogue == null) { Debug.LogWarning("[FarmBuilder] no Dialogue in " + path); return; }
        var skin = dialogue.GetComponent<TitleDialogueSkin>();
        if (skin == null) skin = dialogue.gameObject.AddComponent<TitleDialogueSkin>();
        skin.art = art;
        EditorUtility.SetDirty(skin);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, path);
        Debug.Log("[FarmBuilder] skinned the title dialogue");
    }

    /// <summary>Adds <see cref="MenuPolish"/> (on-screen Back button, Esc, notes, toggle states) to the menu scenes.</summary>
    private static void PolishMenus(FarmArt art)
    {
        Polish("Assets/Scenes/Setting.unity", art, "Back_button", true);
        Polish("Assets/Scenes/Difficulty.unity", art, "easy (1)", false,
            ("Spring Planting\n<size=28><color=#FFF6DC>4 gentle waves for beginners</color></size>", new Vector2(1240, 620)),
            ("Monsoon Paddies\n<size=28><color=#FFF6DC>6 waves, 6 allies, quizzes</color></size>", new Vector2(1240, 795)),
            ("Harvest Dusk\n<size=28><color=#FFF6DC>7 waves. Watch out for rats!</color></size>", new Vector2(1240, 970)));
    }

    private static void Polish(string path, FarmArt art, string oldBack, bool toggles, params (string text, Vector2 at)[] notes)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var mp = UnityEngine.Object.FindObjectOfType<MenuPolish>();
        if (mp == null) mp = new GameObject("MenuPolish").AddComponent<MenuPolish>();
        mp.art = art;
        mp.oldBackButton = oldBack;
        mp.settingsToggles = toggles;
        mp.notes = notes.Select(n => new MenuPolish.Note { text = n.text, at = n.at }).ToList();
        EditorUtility.SetDirty(mp);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, path);
        Debug.Log("[FarmBuilder] polished " + path);
    }

    private static void BuildScene(string path, int level, FarmArt art)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cam = new GameObject("Main Camera") { tag = "MainCamera" };
        var c = cam.AddComponent<Camera>();
        c.orthographic = true;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color32(24, 34, 22, 255);
        cam.AddComponent<AudioListener>();
        cam.transform.position = new Vector3(0, 0, -10);

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var go = new GameObject("FarmLevel");
        var fl = go.AddComponent<FarmLevel>();
        fl.art = art;
        fl.levelNumber = level;

        EditorSceneManager.SaveScene(scene, path);
        Debug.Log("[FarmBuilder] wrote " + path);
    }
}
