using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Small factory for runtime-built UI. Positions use the board's design space:
/// 1920 x 1080 units, origin at the TOP-LEFT, y growing downward.
/// </summary>
public static class FarmUI
{
    public static FarmArt Art;
    public static readonly Color Ink = new Color32(42, 26, 18, 255);
    public static readonly Color Cream = new Color32(255, 246, 220, 255);
    public static readonly Color Gold = new Color32(255, 214, 90, 255);
    private static Material outlineMat;
    private static TMP_FontAsset outlineFont;

    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0.5f, 0.5f);
        return rt;
    }

    /// <summary>Centre (x, y) in top-left design space.</summary>
    public static RectTransform Place(this RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    public static RectTransform Stretch(this RectTransform rt, float inset = 0)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
        return rt;
    }

    public static Image Img(Transform parent, string sprite, float x, float y, float w, float h, bool raycast = false)
    {
        var rt = Rect(sprite ?? "Image", parent).Place(x, y, w, h);
        var img = rt.gameObject.AddComponent<Image>();
        if (sprite != null) img.sprite = Art.S(sprite);
        img.raycastTarget = raycast;
        img.preserveAspect = false;
        if (sprite != null && sprite.StartsWith("ui_") && sprite != "ui_white" && sprite != "ui_shadow")
        {
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
        }
        return img;
    }

    public static Image Panel(Transform parent, string sprite, float x, float y, float w, float h, float ppuMultiplier = 1f)
    {
        var img = Img(parent, sprite, x, y, w, h, true);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = ppuMultiplier;
        return img;
    }

    public static Image Fill(Transform parent, Color c, bool raycast = true)
    {
        var rt = Rect("Fill", parent).Stretch();
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = Art.S("ui_white");
        img.color = c;
        img.raycastTarget = raycast;
        return img;
    }

    public static TextMeshProUGUI Text(Transform parent, string text, float x, float y, float w, float h, float size,
        Color color, TextAlignmentOptions align = TextAlignmentOptions.Center, bool outline = false)
    {
        var rt = Rect("Text", parent).Place(x, y, w, h);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (Art.font != null) t.font = Art.font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.enableWordWrapping = true;
        t.raycastTarget = false;
        t.overflowMode = TextOverflowModes.Overflow;
        if (outline && Art.font != null)
        {
            if (outlineMat == null || outlineFont != Art.font)
            {
                outlineFont = Art.font;
                outlineMat = new Material(Art.font.material) { name = "FarmOutline" };
                outlineMat.EnableKeyword(ShaderUtilities.Keyword_Outline);
                outlineMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.25f);
                outlineMat.SetColor(ShaderUtilities.ID_OutlineColor, Ink);
                outlineMat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.15f);
            }
            t.fontSharedMaterial = outlineMat;
        }
        return t;
    }

    public static Button Button(Transform parent, string label, string sprite, float x, float y, float w, float h, UnityAction onClick, float fontSize = 40)
    {
        var img = Panel(parent, sprite, x, y, w, h, 1f);
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var cols = b.colors;
        cols.highlightedColor = new Color(1.08f, 1.08f, 1.08f);
        cols.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        cols.fadeDuration = 0.05f;
        b.colors = cols;
        b.onClick.AddListener(() => { FarmLevel.PlaySfx("sfx_click"); onClick?.Invoke(); });
        if (!string.IsNullOrEmpty(label))
        {
            var t = Text(img.transform, label, 0, 0, w, h, fontSize, Cream, TextAlignmentOptions.Center, true);
            t.rectTransform.Stretch();
            t.rectTransform.offsetMin = new Vector2(8, 6);
            t.rectTransform.offsetMax = new Vector2(-8, -2);
        }
        return b;
    }

    public static float Ease(float t) => 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
}

/// <summary>Plays a looping or one-shot sequence of sprites on a UI Image.</summary>
public class SpriteAnim : MonoBehaviour
{
    public Image image;
    public Sprite[] frames;
    public float fps = 10f;
    public bool loop = true;
    public bool unscaled;
    public float time;
    public Action onFinished;
    public int FrameCount => frames == null ? 0 : frames.Length;

    public void Play(Sprite[] f, float speed, bool looping, Action done = null)
    {
        frames = f;
        fps = speed;
        loop = looping;
        time = 0;
        onFinished = done;
        Apply();
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0) return;
        time += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
        Apply();
    }

    private void Apply()
    {
        if (image == null || frames == null || frames.Length == 0) return;
        int i = Mathf.FloorToInt(time * fps);
        if (loop) i %= frames.Length;
        else if (i >= frames.Length)
        {
            i = frames.Length - 1;
            var cb = onFinished;
            onFinished = null;
            cb?.Invoke();
        }
        image.sprite = frames[i];
    }
}
