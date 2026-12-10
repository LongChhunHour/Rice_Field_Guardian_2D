using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Demo autopilot for recording trailers. Start the game with <c>-farmDemo</c> and every Farm level
/// plays itself: a hand cursor glides to its target and "clicks" through the real UI (EventSystem
/// raycast + pointer click), so cards, tiles, crops, quizzes and menus behave exactly as for a player.
/// It writes "[DEMO] unixMs event" lines to the player log so the recording can be cut automatically.
/// </summary>
public class FarmDemo : MonoBehaviour
{
    private static bool? enabledFlag;
    public static bool Enabled => enabledFlag ??= Environment.GetCommandLineArgs().Contains("-farmDemo");
    /// <summary>Test switch: never place allies (still harvests), to check the losing path.</summary>
    public static readonly bool Idle = Environment.GetCommandLineArgs().Contains("-demoIdle");

    public FarmLevel level;

    private RectTransform cursor;
    private Vector2 pos = new Vector2(1500, 640);
    private int quizzes, lastWave = -1;
    private bool guideShown, spedUp;

    /// <summary>Logs a timeline marker: video seconds when recording with FarmCapture, else wall-clock ms.</summary>
    public static void Mark(string evt) =>
        Debug.Log("[DEMO] " + (FarmCapture.Active ? FarmCapture.VideoTime.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)
                                                  : DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString()) + " " + evt);

    private IEnumerator Start()
    {
        var img = FarmUI.Img(level.TopLayer, "icon_hand", 0, 0, 64, 68);
        cursor = img.rectTransform;
        cursor.pivot = new Vector2(4.5f / 16f, 1f);
        SetPos(pos);
        Mark("level_start " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        yield return Loop();
    }

    // ------------------------------------------------------------------ cursor
    private void SetPos(Vector2 b)
    {
        pos = b;
        cursor.anchoredPosition = new Vector2(b.x, -b.y);
        cursor.SetAsLastSibling();
        level.virtualPointer = level.BoardToScreen(b);
    }

    private IEnumerator MoveTo(Vector2 target, float speedScale = 1f)
    {
        Vector2 from = pos;
        float dur = Mathf.Clamp(Vector2.Distance(from, target) / 1900f, 0.22f, 0.65f) * speedScale;
        for (float k = 0; k < 1; k += FarmCapture.Dt / dur)
        {
            float e = k < 0.5f ? 2 * k * k : 1 - Mathf.Pow(-2 * k + 2, 2) / 2;
            SetPos(Vector2.Lerp(from, target, e));
            yield return null;
        }
        SetPos(target);
    }

    private IEnumerator Wait(float seconds)
    {
        for (float t = 0; t < seconds; t += FarmCapture.Dt) yield return null;
    }

    private IEnumerator Click(Vector2 target)
    {
        yield return MoveTo(target);
        yield return Wait(0.08f);
        StartCoroutine(Ripple(target));
        cursor.localScale = new Vector3(0.85f, 0.85f, 1);
        SendClick(target);
        yield return Wait(0.12f);
        if (cursor != null) cursor.localScale = Vector3.one;
    }

    private void SendClick(Vector2 boardPos)
    {
        var es = EventSystem.current;
        if (es == null) return;
        var data = new PointerEventData(es) { position = level.BoardToScreen(boardPos), button = PointerEventData.InputButton.Left, clickCount = 1 };
        var hits = new List<RaycastResult>();
        es.RaycastAll(data, hits);
        if (hits.Count == 0) return;
        var target = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
        if (target == null) return;
        data.pointerCurrentRaycast = hits[0];
        data.pointerPress = target;
        ExecuteEvents.Execute(target, data, ExecuteEvents.pointerClickHandler);
    }

    private IEnumerator Ripple(Vector2 b)
    {
        var r = FarmUI.Img(level.TopLayer, "fx_ring", b.x, b.y, 40, 40);
        cursor.SetAsLastSibling();
        for (float k = 0; k < 1; k += FarmCapture.Dt / 0.35f)
        {
            if (r == null) yield break;
            float s = Mathf.Lerp(40, 110, k);
            r.rectTransform.sizeDelta = new Vector2(s, s);
            r.color = new Color(1, 1, 1, 1 - k);
            yield return null;
        }
        if (r != null) Destroy(r.gameObject);
    }

    // ------------------------------------------------------------------ modal helpers
    private List<(Button button, string label)> ModalButtons() =>
        level.ModalLayer.GetComponentsInChildren<Button>()
            .Where(b => b.isActiveAndEnabled && b.interactable)
            .Select(b => (b, b.GetComponentInChildren<TextMeshProUGUI>()?.text ?? ""))
            .ToList();

    private Vector2 BoardPosOf(Component c)
    {
        var rt = (RectTransform)c.transform;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center));
        return level.PointerToBoard(screen);
    }

    private IEnumerator Press(string label, float readTime)
    {
        yield return Wait(readTime * 0.5f);
        // drift towards the button while the viewer reads
        var b = ModalButtons().FirstOrDefault(x => x.label == label).button;
        if (b == null) yield break;
        yield return MoveTo(BoardPosOf(b) + new Vector2(140, 60), 1.6f);
        yield return Wait(readTime * 0.5f);
        b = ModalButtons().FirstOrDefault(x => x.label == label).button;
        if (b != null) yield return Click(BoardPosOf(b));
    }

    private IEnumerator HandleModal()
    {
        var buttons = ModalButtons();
        var labels = buttons.Select(b => b.label).ToList();
        if (labels.Contains("Start farming!"))
        {
            Mark("intro_card");
            yield return Press("Start farming!", 6f);
            Mark("intro_closed");
        }
        else if (labels.Contains("Got it!"))
        {
            Mark("pest_card");
            yield return Press("Got it!", 5f);
            Mark("pest_card_closed");
        }
        else if (labels.Contains("Close") && labels.Contains(">"))
        {
            yield return Press("Close", 1f);
        }
        else if (labels.Contains("Resume"))
        {
            yield return Press("Resume", 0.5f);
        }
        else
        {
            var answers = new HashSet<string>(FarmData.Quiz.Select(q => q.answers[0]));
            var correct = buttons.FirstOrDefault(b => answers.Contains(b.label)).button;
            if (correct != null)
            {
                Mark("quiz");
                quizzes++;
                yield return Wait(2.5f);
                // hover over a wrong answer first, then pick the right one
                var wrong = buttons.FirstOrDefault(b => b.button != correct && b.label != "Continue").button;
                if (wrong != null) { yield return MoveTo(BoardPosOf(wrong) + new Vector2(-150, 0), 1.6f); yield return Wait(1f); }
                yield return Click(BoardPosOf(correct));
                Mark("quiz_answered");
                yield return Press("Continue", 6f);
                Mark("quiz_closed");
            }
            else yield return Wait(0.3f);
        }
    }

    // ------------------------------------------------------------------ main loop
    private IEnumerator Loop()
    {
        while (level != null && !level.Ended)
        {
            if (level.ModalOpen) { yield return HandleModal(); continue; }

            if (level.WaveIndex != lastWave && level.Pests.Count > 0)
            {
                lastWave = level.WaveIndex;
                Mark("wave " + (lastWave + 1));
            }

            // after the first quiz, show off the Field Guide once
            if (quizzes == 1 && !guideShown && !level.Paused)
            {
                guideShown = true;
                yield return ShowGuide();
                continue;
            }

            // from wave 2 on, run the field at double speed
            if (!spedUp && level.WaveIndex >= 1 && level.Pests.Count > 0)
            {
                spedUp = true;
                yield return Click(new Vector2(1745, 74));
                Mark("speed_x2");
                continue;
            }

            if (TryHarvest(out var crop)) { yield return Click(new Vector2(FarmLayout.CropX, FarmLayout.CenterY(crop.lane) - 15)); yield return Wait(0.15f); continue; }
            if (!Idle && TryPlan(out var card, out int lane, out int col))
            {
                yield return Click(new Vector2(card.X, 100));
                yield return Wait(0.2f);
                // glide over the field so the tile highlight and ghost are visible
                yield return MoveTo(new Vector2(FarmLayout.ColX(col) + 40, FarmLayout.CenterY(lane) - 30), 1.3f);
                yield return Click(new Vector2(FarmLayout.ColX(col), FarmLayout.CenterY(lane)));
                yield return Wait(0.35f);
                continue;
            }
            // idle: drift a little near the crops
            yield return MoveTo(new Vector2(UnityEngine.Random.Range(360, 760), UnityEngine.Random.Range(330, 900)), 2.5f);
            yield return Wait(0.3f);
        }
        Mark("level_end" + (level != null ? " hearts=" + level.Hearts + " grain=" + level.grain : ""));
    }

    private IEnumerator ShowGuide()
    {
        Mark("guide_open");
        yield return Click(new Vector2(1640, 74));
        yield return Wait(2.5f);
        for (int i = 0; i < 4; i++)
        {
            var next = ModalButtons().FirstOrDefault(b => b.label == ">").button;
            if (next == null) break;
            yield return Click(BoardPosOf(next));
            yield return Wait(2.6f);
        }
        yield return Press("Close", 0.6f);
        Mark("guide_closed");
    }

    // ------------------------------------------------------------------ decisions
    private bool TryHarvest(out FarmCrop crop)
    {
        crop = level.Crops.FirstOrDefault(c => c != null && c.Ripe);
        if (crop != null) return true;
        // replant a lost crop when we can spare the grain
        crop = level.Crops.FirstOrDefault(c => c != null && c.dead && level.grain >= FarmCrop.ReplantCost + 25);
        return crop != null;
    }

    private int AlliesIn(int lane) => Enumerable.Range(0, FarmLayout.Cols).Count(c => level.AllyAt(lane, c) != null);

    private bool Has(int lane, AllyKind k) =>
        Enumerable.Range(0, FarmLayout.Cols).Any(c => level.AllyAt(lane, c) != null && level.AllyAt(lane, c).def.kind == k);

    private float Threat(int lane) =>
        level.Pests.Where(p => p != null && !p.dead && p.lane == lane).Sum(p => p.hp * (p.def.kind == PestKind.Rat ? 1.5f : 1f));

    private bool TryPlan(out FarmCard card, out int lane, out int col)
    {
        card = null; lane = -1; col = -1;
        int[] order = Enumerable.Range(0, FarmLayout.Lanes)
            .OrderByDescending(l => (Threat(l) + 30f) / (1f + AlliesIn(l) * 60f))
            .ToArray();
        foreach (int l in order)
        {
            int count = AlliesIn(l);
            bool threatened = Threat(l) > 0;
            int cap = level.grain > 400 ? 5 : 4;
            if (count >= cap || (!threatened && count >= 2 && level.grain < 260)) continue;

            var kinds = level.Pests.Where(p => p != null && p.lane == l).Select(p => p.def.kind).ToList();
            var wish = new List<AllyKind>();
            if ((kinds.Contains(PestKind.Rat) || kinds.Contains(PestKind.Armyworm)) && !Has(l, AllyKind.Scarecrow)) wish.Add(AllyKind.Scarecrow);
            if (kinds.Contains(PestKind.Snail) && !Has(l, AllyKind.Duck)) wish.Add(AllyKind.Duck);
            if (kinds.Contains(PestKind.Aphid) && !Has(l, AllyKind.Ladybug)) wish.Add(AllyKind.Ladybug);
            if (!Has(l, AllyKind.Frog)) wish.Add(AllyKind.Frog);
            if (!Has(l, AllyKind.Crow)) wish.Add(AllyKind.Crow);
            if (!Has(l, AllyKind.Spider)) wish.Add(AllyKind.Spider);
            wish.Add(AllyKind.Ladybug);

            foreach (var k in wish)
            {
                var c = level.Cards.FirstOrDefault(x => x.def.kind == k);
                if (c == null || !c.Ready || level.grain < c.def.cost) continue;
                int target = FreeCol(l, k);
                if (target < 0) continue;
                card = c; lane = l; col = target;
                return true;
            }
        }
        return false;
    }

    private int FreeCol(int lane, AllyKind k)
    {
        int[] prefs = k switch
        {
            AllyKind.Scarecrow => new[] { 4, 5, 3, 6 },
            AllyKind.Crow => new[] { 0, 1, 2 },
            AllyKind.Spider => new[] { 0, 1, 2 },
            _ => new[] { 1, 2, 0, 3, 4 },
        };
        foreach (int c in prefs) if (level.AllyAt(lane, c) == null) return c;
        return -1;
    }
}
