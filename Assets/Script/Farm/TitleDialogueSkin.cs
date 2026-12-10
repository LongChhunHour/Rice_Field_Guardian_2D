using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gives the title-screen <see cref="Dialogue"/> the same pixel-art look as the farm levels:
/// a parchment panel with a framed portrait, a name plate and a "Next" tab, over a dimmed title screen.
/// It builds its own canvas and repoints the Dialogue's fields at it, so Dialogue.cs keeps all the logic
/// (typing, skipping, portraits per line, blocking the menu until the talk is over).
/// FarmBuilder adds this component to HomeScene.
/// </summary>
[DefaultExecutionOrder(-50)]
public class TitleDialogueSkin : MonoBehaviour
{
    public FarmArt art;
    public string speaker = "CrazyReach";
    [Tooltip("Seconds per character when the scene leaves Dialogue.textSpeed at 0.")]
    public float typeSpeed = 0.025f;

    private Dialogue dialogue;
    private Image readyFlag;
    private RectTransform panel, nextTab;
    private TextMeshProUGUI nextLabel;
    private CanvasGroup group;
    private readonly System.Collections.Generic.List<GameObject> menuButtons = new System.Collections.Generic.List<GameObject>();
    private bool menuShown;
    private GameObject skinRoot;

    // The farmer introduces himself once per visit. Coming back from Settings or a level goes straight to the menu.
    private static bool introSeen;

    private void Awake()
    {
        dialogue = GetComponent<Dialogue>();
        if (dialogue == null || art == null) { enabled = false; return; }
        FarmUI.Art = art;

        if (introSeen && !FarmDemo.Enabled)
        {
            // Dialogue.Start has not run yet (this Awake runs first), so disabling it skips the talk entirely.
            dialogue.enabled = false;
            if (dialogue.dialogueParent != null) dialogue.dialogueParent.SetActive(false);
            if (dialogue.darkOverlay != null) dialogue.darkOverlay.enabled = false;
            Dialogue.isTutorialActive = false;
            menuShown = true;
            HideExitOnWeb();
            enabled = false;
            return;
        }

        // Retire the old grey box. Its overlay is switched off here because Dialogue will now toggle ours.
        if (dialogue.dialogueParent != null) dialogue.dialogueParent.SetActive(false);
        if (dialogue.darkOverlay != null) dialogue.darkOverlay.enabled = false;

        var root = new GameObject("TitleDialogue", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster), typeof(CanvasGroup));
        root.layer = 5;
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        group = root.GetComponent<CanvasGroup>();
        skinRoot = root;

        // Dims the title art and swallows clicks, so the menu buttons can't be pressed mid-conversation.
        var dim = FarmUI.Fill(root.transform, new Color(0.05f, 0.03f, 0.02f, 0.55f), true);

        var board = FarmUI.Rect("Board", root.transform);
        board.anchorMin = board.anchorMax = new Vector2(0.5f, 0.5f);
        board.sizeDelta = new Vector2(1920, 1080);
        board.anchoredPosition = Vector2.zero;

        // Speech panel along the bottom (x 250..1770, y 752..1002 in top-left design space).
        var paper = FarmUI.Panel(board, "ui_paper", 1010, 877, 1520, 250);
        paper.raycastTarget = false;
        panel = paper.rectTransform;

        var text = FarmUI.Text(panel, "", 815, 136, 1270, 180, 46, FarmUI.Ink, TextAlignmentOptions.TopLeft);
        text.lineSpacing = 8;
        text.overflowMode = TextOverflowModes.Ellipsis;

        // Framed portrait, overlapping the panel's left edge and rising above it.
        var frame = FarmUI.Panel(panel, "ui_wood", 10, 95, 250, 250);
        frame.raycastTarget = false;
        var sky = FarmUI.Img(frame.transform, "ui_white", 125, 125, 202, 202);
        sky.color = new Color32(250, 210, 140, 255);
        var portrait = FarmUI.Img(frame.transform, null, 125, 125, 202, 202);
        portrait.preserveAspect = true;

        // Name plate on the top edge.
        var plate = FarmUI.Panel(panel, "ui_wood", 310, 0, 320, 72);
        plate.raycastTarget = false;
        var name = FarmUI.Text(plate.transform, speaker, 160, 34, 300, 62, 42, FarmUI.Gold, TextAlignmentOptions.Center, true);
        name.enableWordWrapping = false;

        // "Next" tab on the bottom-right corner. Purely visual: Dialogue advances on any click.
        var tab = FarmUI.Panel(panel, "ui_btn_gold", 1390, 250, 220, 74);
        tab.raycastTarget = false;
        tab.gameObject.name = "DialogueNext";
        nextTab = tab.rectTransform;
        nextLabel = FarmUI.Text(nextTab, "Next", 110, 34, 200, 64, 40, FarmUI.Cream, TextAlignmentOptions.Center, true);
        nextTab.gameObject.SetActive(false);

        // Skip the whole talk. Sits on the dimmed area above the panel, so it never covers the text.
        var skip = FarmUI.Button(board, "Skip", "ui_wood", 1700, 700, 200, 80, Skip, 38);
        skip.gameObject.name = "DialogueSkip";

        // Dialogue switches this on when a line has finished typing; we mirror it onto the Next tab.
        readyFlag = FarmUI.Img(root.transform, "ui_white", 0, 0, 1, 1);
        readyFlag.color = Color.clear;
        readyFlag.rectTransform.localScale = Vector3.zero; // Dialogue pulses its alpha; keep it unseen

        dialogue.textComponent = text;
        dialogue.characterImage = portrait;
        dialogue.continueIndicator = readyFlag;
        dialogue.darkOverlay = dim;
        dialogue.dialogueParent = root;
        if (dialogue.textSpeed <= 0f) dialogue.textSpeed = typeSpeed;

        // Keep the menu out of sight until the farmer has finished talking, then pop it in.
        foreach (var b in FindObjectsOfType<Button>())
        {
            if (b.transform.IsChildOf(root.transform)) continue; // our own Skip button stays
            menuButtons.Add(b.gameObject);
            b.gameObject.SetActive(false);
        }
    }

    private IEnumerator Start()
    {
        if (!enabled) yield break;
        var home = panel.anchoredPosition;
        for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 0.35f)
        {
            float e = FarmUI.Ease(k);
            group.alpha = e;
            panel.anchoredPosition = home + new Vector2(0, -70f * (1f - e));
            yield return null;
        }
        group.alpha = 1f;
        panel.anchoredPosition = home;
    }

    private void Skip()
    {
        if (menuShown || dialogue == null) return;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClickSound();
        dialogue.StopAllCoroutines();
        dialogue.enabled = false;              // stops it reacting to this same click
        dialogue.SendMessage("EndDialogue");   // private in Dialogue.cs; ends the talk the normal way
        if (skinRoot != null) skinRoot.SetActive(false);
    }

    private static void HideExitOnWeb()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        var exit = GameObject.Find("Play_button"); // the Exit button: a browser tab can't quit
        if (exit != null) exit.SetActive(false);
#endif
    }

    private IEnumerator ShowMenu()
    {
        for (int i = 0; i < menuButtons.Count; i++)
        {
            var go = menuButtons[i];
            if (go == null) continue;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (go.name == "Play_button") continue; // the Exit button: a browser tab can't quit
#endif
            go.SetActive(true);
            StartCoroutine(Pop(go.transform));
            yield return new WaitForSecondsRealtime(0.08f);
        }
    }

    private static IEnumerator Pop(Transform t)
    {
        var full = t.localScale;
        for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 0.25f)
        {
            if (t == null) yield break;
            float e = FarmUI.Ease(k);
            t.localScale = full * (0.6f + 0.4f * e + 0.12f * Mathf.Sin(e * Mathf.PI));
            yield return null;
        }
        if (t != null) t.localScale = full;
    }

    private void LateUpdate()
    {
        if (!menuShown && Input.GetKeyDown(KeyCode.Escape)) Skip();
        if (!menuShown && !Dialogue.isTutorialActive && Time.frameCount > 2)
        {
            menuShown = true;
            introSeen = true;
            StartCoroutine(ShowMenu());
        }
        if (nextTab == null || dialogue == null) return;
        bool ready = readyFlag != null && readyFlag.enabled;
        if (nextTab.gameObject.activeSelf != ready) nextTab.gameObject.SetActive(ready);
        if (!ready) return;
        bool last = dialogue.lines != null && dialogue.lines.Length > 0 &&
                    dialogue.textComponent.text == dialogue.lines[dialogue.lines.Length - 1];
        nextLabel.text = last ? "OK!" : "Next";
        nextTab.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(Time.unscaledTime * 6f));
    }
}
