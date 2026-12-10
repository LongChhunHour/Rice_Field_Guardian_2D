using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Small usability layer for the original menu screens (Settings, Difficulty), in the farm levels' style:
/// <list type="bullet">
/// <item>a Back button that is always on screen (the old one sat past the left edge of a 1920-wide screen),</item>
/// <item>Esc goes back too,</item>
/// <item>optional notes beside buttons (what each difficulty is),</item>
/// <item>on Settings, the on/off buttons show which choice is active.</item>
/// </list>
/// FarmBuilder adds and configures this component on the scenes it applies to.
/// </summary>
public class MenuPolish : MonoBehaviour
{
    [System.Serializable]
    public class Note
    {
        public string text;
        public Vector2 at;        // left-middle of the note, in 1920x1080 top-left design space
    }

    public FarmArt art;
    public string backScene = "HomeScene";
    [Tooltip("Name of the scene's old back button, which this replaces.")]
    public string oldBackButton;
    public List<Note> notes = new List<Note>();
    [Tooltip("Settings screen: highlight the active choice of each on/off pair.")]
    public bool settingsToggles;

    private readonly List<(Button on, Button off, bool music)> toggles = new List<(Button, Button, bool)>();
    private bool leaving;

    private void Awake()
    {
        if (art == null) { enabled = false; return; }
        FarmUI.Art = art;

        if (!string.IsNullOrEmpty(oldBackButton))
        {
            var old = GameObject.Find(oldBackButton);
            if (old != null) old.SetActive(false);
        }

        var root = new GameObject("MenuPolish", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.layer = 5;
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1f; // fit height, like the backgrounds and the scaled menu canvases

        var board = FarmUI.Rect("Board", root.transform);
        board.anchorMin = board.anchorMax = new Vector2(0.5f, 0.5f);
        board.sizeDelta = new Vector2(1920, 1080);
        board.anchoredPosition = Vector2.zero;

        var back = FarmUI.Button(board, "Back", "ui_wood", 150, 80, 230, 96, GoBack, 44);
        back.gameObject.name = "MenuBack";

        foreach (var n in notes)
        {
            // a wooden plate keeps the note readable over the busy paddy background
            var plate = FarmUI.Panel(board, "ui_wood", n.at.x + 250, n.at.y, 500, 124);
            plate.raycastTarget = false;
            var t = FarmUI.Text(plate.transform, n.text, 250, 62, 450, 110, 40, FarmUI.Gold, TextAlignmentOptions.Left, true);
            t.lineSpacing = -4;
        }

        if (settingsToggles)
        {
            Pair("check_button_music (1)", "X_button_music", true);
            Pair("check_button_sound", "X_button_sound", false);
        }
    }

    private void Pair(string onName, string offName, bool music)
    {
        var on = GameObject.Find(onName);
        var off = GameObject.Find(offName);
        if (on != null && off != null) toggles.Add((on.GetComponent<Button>(), off.GetComponent<Button>(), music));
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) GoBack();

        var am = AudioManager.Instance;
        if (am == null) return;
        foreach (var (on, off, music) in toggles)
        {
            bool isOn = music ? am.IsMusicOn() : am.IsSFXOn();
            Show(on, isOn);
            Show(off, !isOn);
        }
    }

    private static void Show(Button b, bool active)
    {
        if (b == null) return;
        var img = b.targetGraphic as Image;
        if (img != null) img.color = active ? Color.white : new Color(0.55f, 0.5f, 0.45f, 0.75f);
        float s = active ? 1.12f + 0.02f * Mathf.Sin(Time.unscaledTime * 5f) : 0.88f;
        b.transform.localScale = new Vector3(s, s, 1f);
    }

    private void GoBack()
    {
        if (leaving) return;
        leaving = true;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClickSound();
        GameFlow.LoadScene(backScene);
    }
}
