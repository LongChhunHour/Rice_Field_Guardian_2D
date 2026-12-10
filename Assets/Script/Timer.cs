using TMPro;
using UnityEngine;

/// <summary>
/// Counts down the level time. Survive until it reaches zero to win.
/// </summary>
public class Timer : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI timerText;

    [Header("Remaining Time")]
    [SerializeField] private float seconds = 60f;

    [Header("Warning")]
    [Tooltip("Below this many seconds the timer text turns to the warning colour.")]
    [SerializeField] private float warningSeconds = 10f;
    [SerializeField] private Color warningColor = new Color(1f, 0.35f, 0.25f);

    private bool finished;
    private int lastShownSecond = -1;
    private Color normalColor = Color.white;

    public float RemainingSeconds => seconds;

    private void Start()
    {
        if (timerText != null) normalColor = timerText.color;
        UpdateText();
    }

    private void Update()
    {
        if (finished) return;

        // Don't run the clock while a tutorial/dialogue is on screen.
        if (Dialogue.isTutorialActive) return;

        seconds -= Time.deltaTime;

        if (seconds <= 0f)
        {
            seconds = 0f;
            finished = true;
            UpdateText();
            GameFlow.LoadWinScene();
            return;
        }

        UpdateText();
    }

    private void UpdateText()
    {
        if (timerText == null) return;

        // Only rebuild the string when the displayed second changes (avoids garbage every frame).
        int whole = Mathf.CeilToInt(seconds);
        if (whole == lastShownSecond) return;
        lastShownSecond = whole;

        timerText.text = string.Format("{0:00}:{1:00}", whole / 60, whole % 60);
        timerText.color = seconds <= warningSeconds ? warningColor : normalColor;
    }
}
