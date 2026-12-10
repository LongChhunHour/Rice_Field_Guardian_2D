using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Runs a Farm level (GameScene_medium / GameScene_hard): builds the board and HUD at runtime,
/// spawns waves, and handles the grain economy, ally placement, quizzes, fact cards and win/lose.
/// The scene only needs a camera, an EventSystem and this component.
/// </summary>
public class FarmLevel : MonoBehaviour
{
    public FarmArt art;
    [Tooltip("2 = Monsoon Paddies (medium), 3 = Harvest Dusk (hard)")]
    public int levelNumber = 2;

    public static FarmLevel Instance { get; private set; }

    // ---- state
    private LevelDef L;
    public int grain;
    private int hearts;
    private FarmCrop[] crops;
    private FarmAlly[,] grid;
    private readonly List<FarmPest> pests = new List<FarmPest>();
    private readonly List<FarmCard> cards = new List<FarmCard>();
    private FarmCard selected;
    private bool dragging;
    private int pauseCount;
    private float speed = 1f;
    private bool ended;
    private int waveIndex, waveUnspawned, totalSpawns, spawnedSoFar;
    private bool modalOpen;
    private readonly HashSet<int> askedQuestions = new HashSet<int>();

    // ---- UI
    private RectTransform board, field, fxLayer, hudLayer, toastLayer, bannerLayer, modalLayer, topLayer;
    private RectTransform[] laneLayers;
    private CanvasScaler scaler;
    private TextMeshProUGUI grainText, waveText, statusText, speedLabel;
    private Image[] heartImgs;
    private Image waveFill, tileHighlight, ghost, flashFill;
    private RectTransform tooltip;
    private TextMeshProUGUI tooltipText;
    private AudioSource sfx;
    private readonly Queue<(string, string, float)> toasts = new Queue<(string, string, float)>();
    private bool toastRunning;
    private GameObject pauseMenu;
    private Action guideClose;

    // ---- read-only hooks for the demo autopilot (FarmDemo)
    /// <summary>When set, the placement preview follows this screen point instead of the mouse.</summary>
    public Vector2? virtualPointer;
    public FarmCrop[] Crops => crops;
    public FarmAlly AllyAt(int lane, int col) => grid[lane, col];
    public IReadOnlyList<FarmPest> Pests => pests;
    public IReadOnlyList<FarmCard> Cards => cards;
    public RectTransform ModalLayer => modalLayer;
    public RectTransform TopLayer => topLayer;
    public bool ModalOpen => modalOpen;
    public bool Ended => ended;
    public int Hearts => hearts;
    public bool Paused => pauseCount > 0;
    public float Speed => speed;
    public int WaveIndex => waveIndex;
    public bool HasSelection => selected != null;

    /// <summary>Board coordinates (1920x1080, top-left origin) to a screen point.</summary>
    public Vector2 BoardToScreen(Vector2 b) =>
        RectTransformUtility.WorldToScreenPoint(null, board.TransformPoint(new Vector3(b.x - 960f, 540f - b.y, 0)));

    // ====================================================================================== setup
    private void Awake()
    {
        Instance = this;
        FarmUI.Art = art;
        Time.timeScale = 1f;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
    }

    private void Start()
    {
        L = FarmData.GetLevel(levelNumber);
        grain = L.startGrain;
        hearts = L.hearts;
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.ignoreListenerPause = true;

        // fingers and high-DPI mice wobble: don't turn a slightly moving click into a drag
        var es = EventSystem.current;
        if (es != null) es.pixelDragThreshold = Mathf.Max(es.pixelDragThreshold, Screen.dpi > 0 ? Mathf.RoundToInt(Screen.dpi * 0.1f) : 12);

        BuildCanvas();
        BuildBoard();
        BuildHud();
        if (FarmDemo.Enabled) gameObject.AddComponent<FarmDemo>().level = this;
        StartCoroutine(Run());
    }

    private void BuildCanvas()
    {
        var go = new GameObject("FarmCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.layer = 5;
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        UpdateScalerMatch();

        FarmUI.Fill(go.transform, new Color32(24, 34, 22, 255), false);
        board = FarmUI.Rect("Board", go.transform);
        board.anchorMin = board.anchorMax = new Vector2(0.5f, 0.5f);
        board.sizeDelta = new Vector2(1920, 1080);
        board.anchoredPosition = Vector2.zero;
        var mask = board.gameObject.AddComponent<RectMask2D>();
        mask.enabled = true;
    }

    private void UpdateScalerMatch()
    {
        // Fit the whole 16:9 board on screen whatever the window shape (letterbox, never crop).
        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        scaler.matchWidthOrHeight = aspect >= 1920f / 1080f ? 1f : 0f;
    }

    private RectTransform Layer(string name)
    {
        var rt = FarmUI.Rect(name, board);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    private void BuildBoard()
    {
        FarmUI.Img(board, L.map, 960, 540, 1920, 1080);

        // invisible click-catcher over the paddy tiles
        var input = FarmUI.Img(board, "ui_white", FarmLayout.TileX0 + FarmLayout.TileW * FarmLayout.Cols / 2f,
            FarmLayout.LaneTop + FarmLayout.LaneH * FarmLayout.Lanes / 2f, FarmLayout.TileW * FarmLayout.Cols, FarmLayout.LaneH * FarmLayout.Lanes, true);
        input.color = new Color(1, 1, 1, 0);
        input.gameObject.AddComponent<FarmFieldInput>().level = this;
        field = input.rectTransform;

        tileHighlight = FarmUI.Img(board, "ui_tile_hl", 0, 0, FarmLayout.TileW - 8, FarmLayout.LaneH - 16);
        tileHighlight.gameObject.SetActive(false);

        laneLayers = new RectTransform[FarmLayout.Lanes];
        for (int i = 0; i < FarmLayout.Lanes; i++) laneLayers[i] = Layer("Lane" + i);
        fxLayer = Layer("Fx");
        hudLayer = Layer("Hud");
        toastLayer = Layer("Toasts");
        bannerLayer = Layer("Banners");
        modalLayer = Layer("Modals");
        topLayer = Layer("Top");

        grid = new FarmAlly[FarmLayout.Lanes, FarmLayout.Cols];
        crops = new FarmCrop[FarmLayout.Lanes];
        for (int i = 0; i < FarmLayout.Lanes; i++)
        {
            var go = new GameObject("CropLogic");
            var c = go.AddComponent<FarmCrop>();
            c.Init(this, FarmData.Crops[L.lanes[i]], i, laneLayers[i]);
            go.transform.SetParent(c.rt, false);
            MoveComponentHost(c);
            crops[i] = c;
        }

        flashFill = FarmUI.Fill(topLayer, new Color(1, 0, 0, 0), false);
        ghost = FarmUI.Img(topLayer, null, 0, 0, 120, 120);
        ghost.preserveAspect = true;
        ghost.color = new Color(1, 1, 1, 0.75f);
        ghost.gameObject.SetActive(false);
    }

    /// <summary>
    /// Units are created as a logic component first and then their visuals; to keep pointer clicks
    /// (IPointerClickHandler) working, the component has to live on the GameObject holding the Image.
    /// </summary>
    private static void MoveComponentHost(FarmUnit u)
    {
        // FarmCrop needs to receive clicks on its body Image: forward them.
        var fwd = u.img.gameObject.AddComponent<FarmClickForward>();
        fwd.target = u as IPointerClickHandler;
    }

    private void BuildHud()
    {
        // grain + hearts
        FarmUI.Panel(hudLayer, "ui_wood", 110, 100, 190, 180);
        FarmUI.Img(hudLayer, "icon_grain", 58, 62, 64, 64);
        grainText = FarmUI.Text(hudLayer, grain.ToString(), 145, 62, 116, 60, 50, FarmUI.Gold, TextAlignmentOptions.Center, true);
        // four-digit totals must shrink, not wrap onto a second line
        grainText.enableWordWrapping = false;
        grainText.enableAutoSizing = true;
        grainText.fontSizeMin = 28;
        grainText.fontSizeMax = 50;
        heartImgs = new Image[L.hearts];
        for (int i = 0; i < L.hearts; i++)
            heartImgs[i] = FarmUI.Img(hudLayer, "icon_heart", 55 + i * 55, 140, 52, 46);

        // ally cards
        // the plank fits the number of cards (6 cards = 900 wide, left edge at x 205)
        int cardCount = Mathf.Min(L.allies.Length, 6);
        float plankW = 900 - (6 - cardCount) * 144;
        FarmUI.Panel(hudLayer, "ui_wood", 205 + plankW / 2, 100, plankW, 190);
        for (int i = 0; i < L.allies.Length && i < 6; i++)
        {
            var card = FarmCard.Create(this, FarmData.Allies[L.allies[i]], hudLayer, 287 + i * 144, 100);
            cards.Add(card);
        }

        // wave progress
        FarmUI.Panel(hudLayer, "ui_wood", 1380, 74, 380, 116);
        FarmUI.Img(hudLayer, "icon_flag", 1232, 74, 48, 64);
        waveText = FarmUI.Text(hudLayer, "Get ready!", 1400, 52, 300, 44, 34, FarmUI.Cream, TextAlignmentOptions.Center, true);
        FarmUI.Panel(hudLayer, "ui_bar_bg", 1400, 96, 290, 28, 2f);
        waveFill = FarmUI.Img(hudLayer, "ui_bar_fill", 1257, 96, 0, 20);
        waveFill.type = Image.Type.Simple;
        waveFill.rectTransform.pivot = new Vector2(0, 0.5f);
        statusText = FarmUI.Text(hudLayer, "", 1380, 158, 420, 40, 30, FarmUI.Cream, TextAlignmentOptions.Center, true);

        // buttons
        var guide = FarmUI.Button(hudLayer, null, "ui_btn_blue", 1640, 74, 96, 96, () => OpenFieldGuide());
        FarmUI.Img(guide.transform, "icon_book", 0, 0, 64, 56).rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        CenterChild(guide.transform);
        var sp = FarmUI.Button(hudLayer, "x1", "ui_btn_gold", 1745, 74, 96, 96, ToggleSpeed, 40);
        speedLabel = sp.GetComponentInChildren<TextMeshProUGUI>();
        FarmUI.Button(hudLayer, "II", "ui_btn_red", 1850, 74, 96, 96, () => TogglePause(), 44);

        // tooltip for cards
        var tip = FarmUI.Panel(toastLayer, "ui_paper", 0, 0, 430, 150);
        tip.raycastTarget = false;
        tooltip = tip.rectTransform;
        tooltipText = FarmUI.Text(tooltip, "", 0, 0, 400, 130, 26, FarmUI.Ink, TextAlignmentOptions.TopLeft);
        tooltipText.rectTransform.Stretch(16);
        tooltip.gameObject.SetActive(false);
        RefreshHud();
    }

    private static void CenterChild(Transform parent)
    {
        foreach (RectTransform c in parent)
        {
            c.anchorMin = c.anchorMax = new Vector2(0.5f, 0.5f);
            c.anchoredPosition = Vector2.zero;
        }
    }

    // ================================================================================= main loop
    private void Update()
    {
        UpdateScalerMatch();
        if (ended) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (selected != null) Deselect();
            else if (guideClose != null) guideClose();
            else if (!modalOpen || pauseMenu != null) TogglePause();
        }
        if (Input.GetMouseButtonDown(1)) Deselect();

        // placement preview
        bool showHl = false;
        if (selected != null && pauseCount == 0)
        {
            Vector2 p = PointerToBoard(virtualPointer ?? (Vector2)Input.mousePosition);
            ghost.gameObject.SetActive(true);
            ghost.rectTransform.Place(p.x, p.y - 20, selected.def.size.x * 0.9f, selected.def.size.y * 0.9f);
            if (FarmLayout.TileAt(p, out int lane, out int col))
            {
                showHl = true;
                tileHighlight.rectTransform.Place(FarmLayout.ColX(col), FarmLayout.CenterY(lane), FarmLayout.TileW - 8, FarmLayout.LaneH - 16);
                tileHighlight.color = grid[lane, col] == null ? new Color(0.7f, 1f, 0.6f, 1f) : new Color(1f, 0.4f, 0.35f, 1f);
            }
        }
        else ghost.gameObject.SetActive(false);
        tileHighlight.gameObject.SetActive(showHl);

        // red damage flash fades
        if (flashFill.color.a > 0) flashFill.color = new Color(1, 0, 0, Mathf.Max(0, flashFill.color.a - Time.unscaledDeltaTime * 1.5f));
        RefreshHud();
    }

    private IEnumerator Run()
    {
        foreach (var c in L.lanes) MarkSeen("crop_" + FarmData.Crops[c].id);
        totalSpawns = L.waves.Sum(w => w.groups.Sum(g => g.count));

        yield return IntroCard();
        foreach (var line in L.tutorial) QueueToast("Farmer's tip", line, 7f);

        for (float t = 18f; t > 0; t -= Time.deltaTime)
        {
            statusText.text = "First pests in " + Mathf.CeilToInt(t);
            yield return null;
        }

        for (int w = 0; w < L.waves.Length; w++)
        {
            waveIndex = w;
            var wave = L.waves[w];
            bool last = w == L.waves.Length - 1;
            ShowBanner(wave.banner, last ? new Color32(255, 120, 100, 255) : FarmUI.Gold);
            PlaySfx("sfx_wave");
            waveUnspawned = wave.groups.Sum(g => g.count);
            foreach (var g in wave.groups) StartCoroutine(SpawnGroup(g));

            while (waveUnspawned > 0 || pests.Count > 0)
            {
                statusText.text = "Pests left: " + (waveUnspawned + pests.Count);
                yield return null;
            }
            if (last) break;

            if (Array.IndexOf(L.quizAfterWave, w) >= 0)
            {
                statusText.text = "";
                yield return QuizCard();
            }
            for (float t = 9f; t > 0; t -= Time.deltaTime)
            {
                statusText.text = "Next wave in " + Mathf.CeilToInt(t);
                yield return null;
            }
        }
        StartCoroutine(EndLevel(true));
    }

    private IEnumerator SpawnGroup(SpawnGroup g)
    {
        if (g.delay > 0) yield return new WaitForSeconds(g.delay);
        var def = FarmData.Pests[g.kind];
        if (!IsSeen("pest_" + g.kind))
        {
            MarkSeen("pest_" + g.kind);
            yield return PestCard(def);
        }
        int lastLane = -1;
        for (int i = 0; i < g.count; i++)
        {
            if (ended) yield break;
            int lane;
            do lane = UnityEngine.Random.Range(0, FarmLayout.Lanes);
            while (lane == lastLane && g.count > 1 && UnityEngine.Random.value < 0.7f);
            lastLane = lane;
            SpawnPest(def, lane);
            waveUnspawned--;
            spawnedSoFar++;
            if (i < g.count - 1) yield return new WaitForSeconds(g.interval);
        }
    }

    private void SpawnPest(PestDef def, int lane)
    {
        var go = new GameObject("PestLogic");
        var p = go.AddComponent<FarmPest>();
        p.Init(this, def, lane, laneLayers[lane], L.hpScale);
        go.transform.SetParent(p.rt, false);
        pests.Add(p);
    }

    // ================================================================================ queries
    public FarmCrop CropIn(int lane) => crops[lane];

    public FarmAlly BlockingAlly(int lane, float pestX)
    {
        FarmAlly best = null;
        for (int c = 0; c < FarmLayout.Cols; c++)
        {
            var a = grid[lane, c];
            if (a == null || a.hp <= 0) continue;
            float d = pestX - a.x;
            if (d >= -10f && d <= 85f && (best == null || a.x > best.x)) best = a;
        }
        return best;
    }

    public FarmPest NearestPest(int lane, float minX, float maxX, bool groundOnly = false)
    {
        FarmPest best = null;
        foreach (var p in pests)
        {
            if (p == null || p.dead || p.lane != lane) continue;
            if (p.x < minX || p.x > maxX) continue;
            if (groundOnly && p.Airborne) continue;
            if (best == null || p.x < best.x) best = p;
        }
        return best;
    }

    // ================================================================================ events
    public void OnPestKilled(FarmPest p, bool swallowed)
    {
        pests.Remove(p);
        grain += p.def.reward;
        if (!swallowed) SpawnPuff(p.x, FarmLayout.CenterY(p.lane) + 20);
        FloatText("+" + p.def.reward, p.x, FarmLayout.CenterY(p.lane) - 30, FarmUI.Gold, 30);
        PlaySfx("sfx_pop", 0.6f);
    }

    public void OnPestReachedHouse(FarmPest p)
    {
        if (p.dead) return;
        p.dead = true;
        pests.Remove(p);
        Destroy(p.rt.gameObject);
        hearts = Mathf.Max(0, hearts - 1);
        PlaySfx("sfx_hurt");
        flashFill.color = new Color(1, 0, 0, 0.35f);
        StartCoroutine(Shake());
        if (hearts <= 0) StartCoroutine(EndLevel(false));
        else QueueToast("A pest got into the barn!", hearts + (hearts == 1 ? " heart" : " hearts") + " left. Guard every lane.", 4f);
    }

    public void OnCropDestroyed(FarmCrop c)
    {
        PlaySfx("sfx_hurt", 0.5f);
        QueueToast("Your " + c.def.name.ToLower() + " was eaten!", "Tap the bare bed to replant it for " + FarmCrop.ReplantCost + " grain.", 5f);
    }

    public void OnCropClicked(FarmCrop c)
    {
        if (ended || pauseCount > 0) return;
        if (c.Ripe)
        {
            int got = c.Harvest();
            grain += got;
            FloatText("+" + got, c.x, FarmLayout.CenterY(c.lane) - 50, FarmUI.Gold, 44);
            PlaySfx("sfx_harvest");
            if (!IsSeen("harvest_" + c.def.id))
            {
                MarkSeen("harvest_" + c.def.id);
                QueueToast("Did you know? (" + c.def.name + ")", c.def.fact, 8f);
            }
        }
        else if (c.dead)
        {
            if (grain >= FarmCrop.ReplantCost)
            {
                grain -= FarmCrop.ReplantCost;
                c.Replant();
                PlaySfx("sfx_plant");
            }
            else NotEnough(c.x, FarmLayout.CenterY(c.lane));
        }
        else
        {
            FloatText(c.def.name + ": growing " + c.stage + "/3", c.x + 40, FarmLayout.CenterY(c.lane) - 60, FarmUI.Cream, 26);
        }
    }

    public void OnAllyDestroyed(FarmAlly a)
    {
        if (grid[a.lane, a.col] == a) grid[a.lane, a.col] = null;
        SpawnPuff(a.x, FarmLayout.CenterY(a.lane) + 20);
        PlaySfx("sfx_munch", 0.6f);
        Destroy(a.rt.gameObject);
    }

    // ============================================================================= placement
    public void SelectCard(FarmCard card)
    {
        if (ended || pauseCount > 0) return;
        if (selected == card) { Deselect(); return; }
        if (!card.Ready)
        {
            FloatText("Recharging...", card.X, 230, FarmUI.Cream, 28);
            return;
        }
        if (grain < card.def.cost)
        {
            NotEnough(card.X, 230);
            return;
        }
        selected = card;
        ghost.sprite = card.Icon;
    }

    public void Deselect()
    {
        selected = null;
        dragging = false;
    }

    public bool IsSelected(FarmCard c) => selected == c;

    public void OnCardDragBegin(FarmCard c)
    {
        if (selected != c) SelectCard(c);
        dragging = selected == c;
    }

    public void OnCardDragEnd(FarmCard c, Vector2 screenPos)
    {
        if (!dragging || selected != c) return;
        dragging = false;
        if (FarmLayout.TileAt(PointerToBoard(screenPos), out int lane, out int col)) TryPlace(lane, col);
        // a shaky click or tap that ends back on the card is a click: keep the card selected
        else if (!c.Contains(screenPos)) Deselect();
    }

    public void OnFieldClicked(Vector2 screenPos)
    {
        if (ended || pauseCount > 0) return;
        if (!FarmLayout.TileAt(PointerToBoard(screenPos), out int lane, out int col)) return;
        if (selected != null) TryPlace(lane, col);
        else if (grid[lane, col] != null)
        {
            var a = grid[lane, col];
            FloatText(a.def.name + "  " + Mathf.CeilToInt(a.hp) + "/" + a.maxHp, a.x, FarmLayout.CenterY(lane) - 70, FarmUI.Cream, 26);
        }
    }

    private void TryPlace(int lane, int col)
    {
        var card = selected;
        if (card == null) return;
        if (grid[lane, col] != null)
        {
            FloatText("Tile taken!", FarmLayout.ColX(col), FarmLayout.CenterY(lane), new Color32(255, 140, 120, 255), 30);
            return;
        }
        if (grain < card.def.cost) { NotEnough(FarmLayout.ColX(col), FarmLayout.CenterY(lane)); Deselect(); return; }

        grain -= card.def.cost;
        var go = new GameObject("AllyLogic");
        var a = go.AddComponent<FarmAlly>();
        a.Init(this, card.def, lane, col, laneLayers[lane]);
        go.transform.SetParent(a.rt, false);
        // keep allies behind pests inside a lane
        a.rt.SetSiblingIndex(1);
        grid[lane, col] = a;
        card.StartCooldown();
        PlaySfx("sfx_plant");
        SpawnPuff(a.x, FarmLayout.CenterY(lane) + 40);
        Deselect();

        if (!IsSeen("ally_" + card.def.kind))
        {
            MarkSeen("ally_" + card.def.kind);
            QueueToast("Did you know? (" + card.def.name + ")", card.def.fact, 8f);
        }
    }

    private void NotEnough(float x, float y)
    {
        FloatText("Not enough grain!", x, y, new Color32(255, 140, 120, 255), 28);
        PlaySfx("sfx_wrong", 0.4f);
    }

    public Vector2 PointerToBoard(Vector2 screen)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(board, screen, null, out var local);
        return new Vector2(local.x + 960f, 540f - local.y);
    }

    // ================================================================================ effects
    public void SpawnProjectile(string sprite, int lane, float x, float speed, float damage, float slow, PestKind[] fav)
    {
        var go = new GameObject("Projectile");
        go.AddComponent<FarmProjectile>().Init(this, sprite, fxLayer, lane, x, speed, damage, slow, fav);
    }

    public void SpawnFx(string sprite, float x, float y, float size)
    {
        var img = FarmUI.Img(fxLayer, sprite, x, y, size, size);
        StartCoroutine(FadeAndDie(img, 0.25f));
    }

    private void SpawnPuff(float x, float y)
    {
        var img = FarmUI.Img(fxLayer, "fx_puff_0", x, y, 96, 96);
        var a = img.gameObject.AddComponent<SpriteAnim>();
        a.image = img;
        a.Play(art.Frames("fx_puff"), 12, false, () => { if (img != null) Destroy(img.gameObject); });
    }

    public void FloatText(string text, float x, float y, Color color, float size = 34)
    {
        var t = FarmUI.Text(fxLayer, text, x, y, 420, 60, size, color, TextAlignmentOptions.Center, true);
        StartCoroutine(FloatUp(t));
    }

    private IEnumerator FloatUp(TextMeshProUGUI t)
    {
        var start = t.rectTransform.anchoredPosition;
        for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 1.1f)
        {
            if (t == null) yield break;
            t.rectTransform.anchoredPosition = start + new Vector2(0, 70 * FarmUI.Ease(k));
            t.alpha = 1f - Mathf.Clamp01((k - 0.6f) / 0.4f);
            yield return null;
        }
        if (t != null) Destroy(t.gameObject);
    }

    private IEnumerator FadeAndDie(Image img, float time)
    {
        for (float k = 0; k < 1f; k += Time.deltaTime / time)
        {
            if (img == null) yield break;
            img.color = new Color(1, 1, 1, 1 - k);
            yield return null;
        }
        if (img != null) Destroy(img.gameObject);
    }

    private IEnumerator Shake()
    {
        for (float t = 0; t < 0.35f; t += Time.unscaledDeltaTime)
        {
            board.anchoredPosition = UnityEngine.Random.insideUnitCircle * 14f * (1 - t / 0.35f);
            yield return null;
        }
        board.anchoredPosition = Vector2.zero;
    }

    public void Delay(float seconds, Action action) => StartCoroutine(DelayCo(seconds, action));

    private IEnumerator DelayCo(float seconds, Action action)
    {
        yield return new WaitForSeconds(seconds);
        action?.Invoke();
    }

    public static void PlaySfx(string name, float volume = 0.7f)
    {
        var lvl = Instance;
        if (lvl == null || lvl.sfx == null || lvl.art == null) return;
        if (AudioManager.Instance != null && !AudioManager.Instance.IsSFXOn()) return;
        var clip = lvl.art.Sound(name);
        if (clip != null) lvl.sfx.PlayOneShot(clip, volume);
    }

    // ===================================================================================== HUD
    private void RefreshHud()
    {
        if (grainText == null) return;
        grainText.text = grain.ToString();
        for (int i = 0; i < heartImgs.Length; i++)
            heartImgs[i].sprite = art.S(i < hearts ? "icon_heart" : "icon_heart_empty");
        waveText.text = waveIndex == 0 && spawnedSoFar == 0 ? "Get ready!" : "Wave " + (waveIndex + 1) + " / " + L.waves.Length;
        float f = totalSpawns == 0 ? 0 : (float)spawnedSoFar / totalSpawns;
        waveFill.rectTransform.sizeDelta = new Vector2(286 * f, 20);
        if (tooltip.gameObject.activeSelf && selected != null) tooltip.gameObject.SetActive(false);
    }

    public void ShowTooltip(FarmCard c, bool show)
    {
        if (!show || selected != null) { tooltip.gameObject.SetActive(false); return; }
        tooltip.gameObject.SetActive(true);
        tooltip.Place(Mathf.Clamp(c.X, 230, 1700), 280, 430, 150);
        tooltipText.text = "<b>" + c.def.name + "</b>   <color=#8a5a1a>" + c.def.cost + " grain</color>\n" + c.def.role;
    }

    public void ToggleSpeed()
    {
        speed = speed > 1f ? 1f : 2f;
        speedLabel.text = speed > 1f ? "x2" : "x1";
        ApplyTimeScale();
    }

    private void PushPause() { pauseCount++; ApplyTimeScale(); }
    private void PopPause() { pauseCount = Mathf.Max(0, pauseCount - 1); ApplyTimeScale(); }
    private void ApplyTimeScale() { Time.timeScale = pauseCount > 0 || ended ? (ended ? 1f : 0f) : speed; }

    // ===================================================================================== toasts
    public void QueueToast(string title, string body, float seconds)
    {
        toasts.Enqueue((title, body, seconds));
        if (!toastRunning) StartCoroutine(ToastLoop());
    }

    private const float ToastY = 1053f;   // on the bottom border, below the last lane's feet (y 1024)

    private IEnumerator ToastLoop()
    {
        toastRunning = true;
        while (toasts.Count > 0)
        {
            var (title, body, secs) = toasts.Dequeue();
            // One slim line on the bottom border so it never hides units in the last lane.
            var panel = FarmUI.Panel(toastLayer, "ui_paper", 960, 1180, 1600, 54);
            panel.raycastTarget = false;
            var tt = FarmUI.Text(panel.rectTransform, "<color=#a0521a><b>" + title + ":</b></color> " + body, 0, 0, 1570, 46, 24, FarmUI.Ink, TextAlignmentOptions.Left);
            tt.rectTransform.Stretch(12);
            tt.enableWordWrapping = false;
            tt.enableAutoSizing = true;
            tt.fontSizeMin = 14;
            tt.fontSizeMax = 24;
            var rt = panel.rectTransform;
            for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.3f)
            {
                rt.anchoredPosition = new Vector2(960, -Mathf.Lerp(1150, ToastY, FarmUI.Ease(k)));
                yield return null;
            }
            rt.anchoredPosition = new Vector2(960, -ToastY);
            // counts game time, so a toast waits while the game is paused
            for (float t = 0; t < secs; t += Time.deltaTime)
            {
                if (ended) break;
                yield return null;
            }
            for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.25f)
            {
                rt.anchoredPosition = new Vector2(960, -Mathf.Lerp(ToastY, 1150, k));
                yield return null;
            }
            Destroy(panel.gameObject);
        }
        toastRunning = false;
    }

    private void ShowBanner(string text, Color color) => StartCoroutine(BannerCo(text, color));

    private IEnumerator BannerCo(string text, Color color)
    {
        var strip = FarmUI.Img(bannerLayer, "ui_white", 960, 560, 1920, 130);
        strip.color = new Color(0.1f, 0.06f, 0.03f, 0.55f);
        var t = FarmUI.Text(strip.rectTransform, text, 0, 0, 1800, 120, 76, color, TextAlignmentOptions.Center, true);
        t.rectTransform.Stretch();
        for (float k = 0; k < 2.6f; k += Time.unscaledDeltaTime)
        {
            float s = k < 0.3f ? FarmUI.Ease(k / 0.3f) : (k > 2.2f ? 1 - (k - 2.2f) / 0.4f : 1);
            strip.rectTransform.localScale = new Vector3(1, Mathf.Max(0.01f, s), 1);
            yield return null;
        }
        Destroy(strip.gameObject);
    }

    // ===================================================================================== modals
    private RectTransform OpenModal(float w, float h, out Action close)
    {
        PushPause();
        modalOpen = true;
        tooltip.gameObject.SetActive(false);
        var root = FarmUI.Rect("Modal", modalLayer);
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        FarmUI.Fill(root, new Color(0.05f, 0.03f, 0.02f, 0.6f));
        var panel = FarmUI.Panel(root, "ui_paper", 960, 560, w, h);
        bool closed = false;
        close = () =>
        {
            if (closed) return;
            closed = true;
            Destroy(root.gameObject);
            modalOpen = modalLayer.childCount > 1;
            PopPause();
        };
        StartCoroutine(PopIn(panel.rectTransform));
        return panel.rectTransform;
    }

    private static IEnumerator PopIn(RectTransform rt)
    {
        for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.25f)
        {
            if (rt == null) yield break;
            float s = 0.8f + 0.2f * FarmUI.Ease(k);
            rt.localScale = new Vector3(s, s, 1);
            yield return null;
        }
        if (rt != null) rt.localScale = Vector3.one;
    }

    /// <summary>Lays out a child of a modal panel using coordinates relative to the panel's top-left.</summary>
    private static RectTransform InPanel(RectTransform child, RectTransform panel, float x, float y)
    {
        child.anchorMin = child.anchorMax = new Vector2(0, 1);
        child.anchoredPosition = new Vector2(x, -y);
        return child;
    }

    private Image Creature(RectTransform panel, Sprite[] frames, float fps, float x, float y, float w, float h, bool flip, bool silhouette = false)
    {
        var img = FarmUI.Img(panel, null, 0, 0, w, h);
        InPanel(img.rectTransform, panel, x, y);
        img.preserveAspect = true;
        var a = img.gameObject.AddComponent<SpriteAnim>();
        a.image = img;
        a.unscaled = true;
        a.Play(frames, fps, true);
        if (flip) img.rectTransform.localScale = new Vector3(-1, 1, 1);
        if (silhouette) img.color = new Color(0.1f, 0.08f, 0.06f, 0.85f);
        return img;
    }

    private TextMeshProUGUI PText(RectTransform panel, string text, float x, float y, float w, float h, float size, Color color,
        TextAlignmentOptions align = TextAlignmentOptions.TopLeft, bool outline = false)
    {
        var t = FarmUI.Text(panel, text, 0, 0, w, h, size, color, align, outline);
        InPanel(t.rectTransform, panel, x, y);
        return t;
    }

    private Button PButton(RectTransform panel, string label, string sprite, float x, float y, float w, float h, Action onClick, float size = 38)
    {
        var b = FarmUI.Button(panel, label, sprite, 0, 0, w, h, () => onClick(), size);
        InPanel((RectTransform)b.transform, panel, x, y);
        return b;
    }

    private IEnumerator IntroCard()
    {
        var p = OpenModal(1300, 800, out var close);
        bool done = false;
        PText(p, L.title, 650, 70, 1200, 90, 72, FarmUI.Gold, TextAlignmentOptions.Center, true);
        PText(p, L.subtitle, 650, 135, 1200, 50, 32, new Color32(110, 70, 40, 255), TextAlignmentOptions.Center);
        PText(p, "This season's crops", 650, 200, 1200, 40, 32, FarmUI.Ink, TextAlignmentOptions.Center);
        var kinds = L.lanes.Distinct().ToArray();
        for (int i = 0; i < kinds.Length; i++)
        {
            var d = FarmData.Crops[kinds[i]];
            float cx = 650 + (i - (kinds.Length - 1) / 2f) * 250;
            Creature(p, new[] { art.S("crop_" + d.id + "_3") }, 1, cx, 300, 110, 140, false);
            PText(p, d.name + "\n<size=24>+" + d.value + " grain</size>", cx, 405, 240, 70, 30, FarmUI.Ink, TextAlignmentOptions.Center);
        }
        PText(p,
            "1.  Tap ripe, sparkling crops to <b>harvest grain</b>.\n" +
            "2.  Spend grain on <b>natural allies</b>: pick a card, then tap a paddy tile.\n" +
            "3.  Pests eat crops, then sneak into the barn. Lose " + L.hearts + " hearts and the harvest is lost!\n" +
            "4.  Survive every wave to save the harvest. Answer the farmer's quiz for bonus grain.",
            650, 560, 1120, 200, 29, FarmUI.Ink, TextAlignmentOptions.TopLeft);
        PButton(p, "Start farming!", "ui_btn_green", 650, 730, 420, 96, () => { done = true; close(); }, 44);
        yield return new WaitUntil(() => done);
    }

    private IEnumerator PestCard(PestDef d)
    {
        while (modalOpen) yield return null;
        PlaySfx("sfx_wave", 0.5f);
        var p = OpenModal(1200, 640, out var close);
        bool done = false;
        PText(p, "New pest spotted!", 600, 60, 1100, 70, 56, new Color32(220, 80, 60, 255), TextAlignmentOptions.Center, true);
        Creature(p, art.Frames(d.anim), d.animFps, 230, 300, 300, 240, d.flip);
        PText(p, d.name, 820, 160, 700, 60, 46, FarmUI.Ink, TextAlignmentOptions.Center);
        PText(p, d.fact, 820, 300, 700, 200, 29, FarmUI.Ink, TextAlignmentOptions.Top);
        PText(p, "<color=#2f7a3a><b>Tip:</b></color> " + d.tip, 600, 480, 1080, 90, 28, FarmUI.Ink, TextAlignmentOptions.Center);
        PButton(p, "Got it!", "ui_btn_green", 600, 570, 320, 90, () => { done = true; close(); }, 42);
        yield return new WaitUntil(() => done);
    }

    private IEnumerator QuizCard()
    {
        while (modalOpen) yield return null;
        var pool = Enumerable.Range(0, FarmData.Quiz.Length).Where(i => !askedQuestions.Contains(i)).ToList();
        if (pool.Count == 0) { askedQuestions.Clear(); pool = Enumerable.Range(0, FarmData.Quiz.Length).ToList(); }
        int qi = pool[UnityEngine.Random.Range(0, pool.Count)];
        askedQuestions.Add(qi);
        var q = FarmData.Quiz[qi];

        var p = OpenModal(1200, 780, out var close);
        bool done = false, answered = false;
        PText(p, "Farmer's Quiz!", 600, 60, 1100, 70, 58, FarmUI.Gold, TextAlignmentOptions.Center, true);
        PText(p, "Answer correctly for +50 grain", 600, 118, 1100, 40, 28, new Color32(110, 70, 40, 255), TextAlignmentOptions.Center);
        PText(p, q.question, 600, 200, 1080, 100, 36, FarmUI.Ink, TextAlignmentOptions.Center);

        var order = Enumerable.Range(0, q.answers.Length).OrderBy(_ => UnityEngine.Random.value).ToArray();
        var buttons = new List<Button>();
        TextMeshProUGUI explain = null;
        Button cont = null;
        for (int i = 0; i < order.Length; i++)
        {
            int ai = order[i];
            Button b = null;
            b = PButton(p, q.answers[ai], "ui_btn_blue", 600, 320 + i * 100, 860, 84, () =>
            {
                if (answered) return;
                answered = true;
                bool right = ai == 0;
                foreach (var other in buttons) other.interactable = false;
                for (int k = 0; k < order.Length; k++)
                {
                    var img = (Image)buttons[k].targetGraphic;
                    if (order[k] == 0) img.sprite = art.S("ui_btn_green");
                    else if (buttons[k] == b) img.sprite = art.S("ui_btn_red");
                    var cb = buttons[k].colors; cb.disabledColor = Color.white; buttons[k].colors = cb;
                }
                if (right) { grain += 50; PlaySfx("sfx_correct"); }
                else PlaySfx("sfx_wrong");
                explain.text = (right ? "<color=#2f7a3a><b>Correct! +50 grain.</b></color> " : "<color=#b03a2a><b>Not quite!</b></color> ") + q.explanation;
                cont.gameObject.SetActive(true);
            }, 32);
            buttons.Add(b);
        }
        explain = PText(p, "", 600, 625, 1100, 80, 27, FarmUI.Ink, TextAlignmentOptions.Center);
        cont = PButton(p, "Continue", "ui_btn_green", 600, 715, 320, 80, () => { done = true; close(); }, 38);
        cont.gameObject.SetActive(false);
        yield return new WaitUntil(() => done);
    }

    // ================================================================================ field guide
    private struct GuideEntry { public string key, name, tag, text, extra; public Sprite[] frames; public float fps; public bool flip; }

    private List<GuideEntry> GuideEntries()
    {
        var list = new List<GuideEntry>();
        foreach (var c in FarmData.Crops.Values)
            list.Add(new GuideEntry { key = "crop_" + c.id, name = c.name, tag = "Crop", text = c.fact,
                extra = "Ripens in " + (c.stageSeconds * 2) + "s after harvest, worth " + c.value + " grain.", frames = new[] { art.S("crop_" + c.id + "_3") }, fps = 1 });
        foreach (var d in FarmData.Allies.Values)
            list.Add(new GuideEntry { key = "ally_" + d.kind, name = d.name, tag = "Ally  -  " + d.cost + " grain", text = d.fact, extra = d.role,
                frames = art.Frames(d.anim), fps = d.kind == AllyKind.Frog ? 1 : d.animFps, flip = d.kind == AllyKind.Crow });
        foreach (var d in FarmData.Pests.Values)
            list.Add(new GuideEntry { key = "pest_" + d.kind, name = d.name, tag = "Pest", text = d.fact, extra = d.tip, frames = art.Frames(d.anim), fps = d.animFps, flip = d.flip });
        return list;
    }

    private void OpenFieldGuide()
    {
        if (ended) return;
        var entries = GuideEntries();
        int page = 0;
        var p = OpenModal(1400, 820, out var closeModal);
        Action close = () => { guideClose = null; closeModal(); };
        guideClose = close;
        RectTransform content = null;
        Action render = null;
        render = () =>
        {
            if (content != null) Destroy(content.gameObject);
            content = FarmUI.Rect("Page", p);
            content.anchorMin = Vector2.zero; content.anchorMax = Vector2.one;
            content.offsetMin = content.offsetMax = Vector2.zero;
            var e = entries[page];
            bool known = IsSeen(e.key);
            PText(content, "Field Guide", 700, 55, 1300, 70, 54, FarmUI.Gold, TextAlignmentOptions.Center, true);
            PText(content, (page + 1) + " / " + entries.Count + "    (" + entries.Count(en => IsSeen(en.key)) + " discovered)", 700, 110, 1300, 40, 26,
                new Color32(110, 70, 40, 255), TextAlignmentOptions.Center);
            Creature(content, e.frames, e.fps, 330, 400, 380, 330, e.flip, !known);
            PText(content, known ? e.name : "???", 950, 220, 760, 60, 48, FarmUI.Ink, TextAlignmentOptions.Center);
            PText(content, e.tag, 950, 275, 760, 40, 28, new Color32(160, 82, 26, 255), TextAlignmentOptions.Center);
            PText(content, known ? e.text : "Not discovered yet. Keep farming to find it!", 950, 420, 760, 220, 30, FarmUI.Ink, TextAlignmentOptions.Top);
            if (known) PText(content, "<color=#2f7a3a><b>Farmer's note:</b></color> " + e.extra, 950, 580, 760, 110, 26, FarmUI.Ink, TextAlignmentOptions.Top);
        };
        PButton(p, "<", "ui_btn_gold", 120, 730, 140, 84, () => { page = (page + entries.Count - 1) % entries.Count; render(); }, 48);
        PButton(p, ">", "ui_btn_gold", 1280, 730, 140, 84, () => { page = (page + 1) % entries.Count; render(); }, 48);
        PButton(p, "Close", "ui_btn_red", 700, 730, 300, 84, () => close(), 40);
        render();
    }

    // ===================================================================================== pause
    private void TogglePause()
    {
        if (ended) return;
        if (pauseMenu != null)
        {
            var c = pauseMenu.GetComponent<FarmModalCloser>();
            c?.close();
            return;
        }
        if (modalOpen) return;
        var p = OpenModal(700, 640, out var close);
        pauseMenu = p.parent.gameObject;
        Action closeMenu = () => { pauseMenu = null; close(); };
        pauseMenu.AddComponent<FarmModalCloser>().close = closeMenu;
        PText(p, "Paused", 350, 70, 600, 80, 64, FarmUI.Gold, TextAlignmentOptions.Center, true);
        PButton(p, "Resume", "ui_btn_green", 350, 190, 440, 90, closeMenu, 40);
        PButton(p, "Field Guide", "ui_btn_blue", 350, 300, 440, 90, () => OpenFieldGuide(), 40);
        PButton(p, "Restart", "ui_btn_gold", 350, 410, 440, 90, () => GameFlow.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name), 40);
        PButton(p, "Main Menu", "ui_btn_red", 350, 520, 440, 90, () => GameFlow.LoadScene("HomeScene"), 40);
    }

    // ===================================================================================== end
    private IEnumerator EndLevel(bool won)
    {
        if (ended) yield break;
        ended = true;
        Deselect();
        ApplyTimeScale();
        ShowBanner(won ? "Harvest saved!" : "The pests ate the harvest...", won ? (Color)FarmUI.Gold : new Color32(255, 120, 100, 255));
        PlaySfx(won ? "sfx_win" : "sfx_hurt");
        if (won)
            foreach (var c in crops) if (c != null && !c.dead) FloatText("Saved!", c.x + 30, FarmLayout.CenterY(c.lane) - 40, FarmUI.Gold, 34);
        yield return new WaitForSecondsRealtime(2.8f);
        if (won) GameFlow.LoadWinScene();
        else GameFlow.LoadLoseScene();
    }

    // =================================================================================== seen flags
    // Demo recordings start from a clean slate without touching the player's saved discoveries.
    private static readonly HashSet<string> demoSeen = new HashSet<string>();
    private static bool IsSeen(string key) =>
        FarmDemo.Enabled ? demoSeen.Contains(key) : PlayerPrefs.GetInt("farm_seen_" + key, 0) == 1;
    private static void MarkSeen(string key)
    {
        if (FarmDemo.Enabled) demoSeen.Add(key);
        else PlayerPrefs.SetInt("farm_seen_" + key, 1);
    }
}

/// <summary>Remembers how to close a modal so Esc can close the pause menu.</summary>
public class FarmModalCloser : MonoBehaviour { public Action close; }

/// <summary>Invisible layer over the paddy tiles that turns clicks into tile coordinates.</summary>
public class FarmFieldInput : MonoBehaviour, IPointerClickHandler
{
    public FarmLevel level;
    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left) level.OnFieldClicked(e.position);
        else level.Deselect();
    }
}

/// <summary>Forwards clicks on a unit's sprite to its logic component.</summary>
public class FarmClickForward : MonoBehaviour, IPointerClickHandler
{
    public IPointerClickHandler target;
    public void OnPointerClick(PointerEventData e) => target?.OnPointerClick(e);
}

/// <summary>An ally card in the top tray: click or drag it onto the field.</summary>
public class FarmCard : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
{
    public AllyDef def;
    private FarmLevel level;
    private RectTransform rt;
    private Image icon, cooldownImg, frame;
    private TextMeshProUGUI costText;
    private float cooldownLeft;
    private float baseY;

    public bool Ready => cooldownLeft <= 0;
    public float X => rt.anchoredPosition.x;
    public Sprite Icon => icon.sprite;

    public static FarmCard Create(FarmLevel lvl, AllyDef d, Transform parent, float x, float y)
    {
        var bg = FarmUI.Panel(parent, "ui_card", x, y, 132, 168);
        var c = bg.gameObject.AddComponent<FarmCard>();
        c.level = lvl; c.def = d; c.rt = bg.rectTransform; c.baseY = y;
        var frames = FarmUI.Art.Frames(d.anim);
        c.icon = FarmUI.Img(bg.rectTransform, null, 0, 0, 104, 96);
        c.icon.sprite = frames != null ? frames[0] : null;
        c.icon.preserveAspect = true;
        c.icon.rectTransform.anchorMin = c.icon.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        c.icon.rectTransform.anchoredPosition = new Vector2(0, -64);
        if (d.kind == AllyKind.Crow) c.icon.rectTransform.localScale = new Vector3(-1, 1, 1);
        var g = FarmUI.Img(bg.rectTransform, "icon_grain", 0, 0, 34, 34);
        g.rectTransform.anchorMin = g.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        g.rectTransform.anchoredPosition = new Vector2(-30, 30);
        c.costText = FarmUI.Text(bg.rectTransform, d.cost.ToString(), 0, 0, 80, 40, 34, FarmUI.Ink, TextAlignmentOptions.Left);
        c.costText.rectTransform.anchorMin = c.costText.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        c.costText.rectTransform.anchoredPosition = new Vector2(30, 30);
        c.cooldownImg = FarmUI.Img(bg.rectTransform, "ui_white", 0, 0, 120, 156);
        c.cooldownImg.rectTransform.anchorMin = c.cooldownImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        c.cooldownImg.rectTransform.anchoredPosition = Vector2.zero;
        c.cooldownImg.type = Image.Type.Filled;
        c.cooldownImg.fillMethod = Image.FillMethod.Vertical;
        c.cooldownImg.fillOrigin = (int)Image.OriginVertical.Top;
        c.cooldownImg.color = new Color(0.1f, 0.06f, 0.02f, 0.6f);
        c.cooldownImg.fillAmount = 0;
        c.frame = FarmUI.Img(bg.rectTransform, "ui_tile_hl", 0, 0, 146, 182);
        c.frame.rectTransform.anchorMin = c.frame.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        c.frame.rectTransform.anchoredPosition = Vector2.zero;
        c.frame.color = FarmUI.Gold;
        c.frame.gameObject.SetActive(false);
        return c;
    }

    public void StartCooldown() => cooldownLeft = def.cooldown;

    private void Update()
    {
        if (cooldownLeft > 0) cooldownLeft -= Time.deltaTime;
        cooldownImg.fillAmount = Mathf.Clamp01(cooldownLeft / def.cooldown);
        bool afford = level.grain >= def.cost;
        icon.color = afford && Ready ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f);
        costText.color = afford ? (Color)FarmUI.Ink : new Color32(190, 50, 40, 255);
        bool sel = level.IsSelected(this);
        frame.gameObject.SetActive(sel);
        float targetY = baseY - (sel ? 14 : 0);
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, Mathf.Lerp(rt.anchoredPosition.y, -targetY, Time.unscaledDeltaTime * 12f));
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (e.dragging) return;
        if (e.button == PointerEventData.InputButton.Left) level.SelectCard(this);
        else level.Deselect();
    }

    public bool Contains(Vector2 screenPos) => RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, null);

    public void OnBeginDrag(PointerEventData e) => level.OnCardDragBegin(this);
    public void OnDrag(PointerEventData e) { }
    public void OnEndDrag(PointerEventData e) => level.OnCardDragEnd(this, e.position);
    public void OnPointerEnter(PointerEventData e) => level.ShowTooltip(this, true);
    public void OnPointerExit(PointerEventData e) => level.ShowTooltip(this, false);
}
