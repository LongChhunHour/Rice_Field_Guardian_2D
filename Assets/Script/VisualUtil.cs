using UnityEngine;
using UnityEngine.UI;

public static class VisualUtil
{
    /// <summary>
    /// The screen-space canvas an object lives in, or null for world-space objects.
    /// Cache the result: it is a hierarchy search.
    /// </summary>
    public static Canvas FindScreenCanvas(Component c)
    {
        Canvas canvas = c.GetComponentInParent<Canvas>();
        if (canvas == null) return null;
        canvas = canvas.rootCanvas;
        return canvas.renderMode == RenderMode.WorldSpace ? null : canvas;
    }

    /// <summary>
    /// How many screen pixels one canvas unit currently is (1 for world-space objects).
    /// Speeds and ranges of UI gameplay objects are tuned in canvas units, so multiplying by
    /// this keeps the game playing the same at any window size or resolution.
    /// </summary>
    public static float UnitScale(Canvas screenCanvas)
    {
        return screenCanvas != null ? screenCanvas.scaleFactor : 1f;
    }

    /// <summary>
    /// Sets an animator trigger only if the controller actually has it,
    /// so prefabs without e.g. a "Die" or "Burp" animation don't spam warnings.
    /// </summary>
    public static void TrySetTrigger(Animator animator, string trigger)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Trigger && p.name == trigger)
            {
                animator.SetTrigger(trigger);
                return;
            }
        }
    }
}

/// <summary>
/// Tints either a SpriteRenderer (world-space prefabs) or a UI Graphic/Image
/// (Canvas prefabs used in the easy level), whichever the object has.
/// </summary>
public class Tintable
{
    private readonly SpriteRenderer spriteRenderer;
    private readonly Graphic graphic;

    public Color OriginalColor { get; }

    public Tintable(GameObject go)
    {
        spriteRenderer = go.GetComponent<SpriteRenderer>();
        graphic = go.GetComponent<Graphic>();
        OriginalColor = spriteRenderer != null ? spriteRenderer.color
                      : graphic != null ? graphic.color
                      : Color.white;
    }

    public void Set(Color color)
    {
        if (spriteRenderer != null) spriteRenderer.color = color;
        if (graphic != null) graphic.color = color;
    }

    public void Reset() => Set(OriginalColor);
}
