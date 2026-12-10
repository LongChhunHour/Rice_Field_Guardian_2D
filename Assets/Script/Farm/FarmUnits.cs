using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Board geometry in design units (1920 x 1080, top-left origin). Matches Tools/ArtGen/farm_map.py at 4x.</summary>
public static class FarmLayout
{
    public const int Lanes = 5, Cols = 9;
    public const float LaneTop = 200, LaneH = 168, TileX0 = 300, TileW = 160;
    public const float CropX = 200, CropFrontX = 290, HouseX = 110, SpawnX = 1830, RightEdge = 1920;

    public static float FeetY(int lane) => LaneTop + LaneH * lane + 152;
    public static float CenterY(int lane) => LaneTop + LaneH * lane + 80;
    public static float ColX(int col) => TileX0 + TileW * col + TileW * 0.5f;

    public static bool TileAt(Vector2 p, out int lane, out int col)
    {
        col = Mathf.FloorToInt((p.x - TileX0) / TileW);
        lane = Mathf.FloorToInt((p.y - LaneTop) / LaneH);
        return col >= 0 && col < Cols && lane >= 0 && lane < Lanes;
    }
}

/// <summary>Shared bits for anything standing in a lane: position, sprite, health bar, hit flash.</summary>
public abstract class FarmUnit : MonoBehaviour
{
    public FarmLevel level;
    public int lane;
    public float x, yOffset, hp, maxHp;
    public RectTransform rt;
    public Image img;
    public SpriteAnim anim;
    protected RectTransform body;
    protected float flash;
    protected bool flipped;
    private Image hpBack, hpFill;
    private float hpShowTimer;

    public bool Alive => hp > 0 && this != null;

    protected void Build(string name, Transform layer, Vector2 size, Sprite[] frames, float fps, bool flip)
    {
        rt = FarmUI.Rect(name, layer);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = size;
        var shadow = FarmUI.Img(rt, "ui_shadow", 0, 0, size.x * 0.8f, 18);
        shadow.rectTransform.anchorMin = shadow.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        shadow.rectTransform.anchoredPosition = new Vector2(0, 4);
        body = FarmUI.Rect("Body", rt);
        body.anchorMin = Vector2.zero; body.anchorMax = Vector2.one;
        body.pivot = new Vector2(0.5f, 0f);
        body.offsetMin = body.offsetMax = Vector2.zero;
        img = body.gameObject.AddComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
        anim = body.gameObject.AddComponent<SpriteAnim>();
        anim.image = img;
        anim.Play(frames, fps, true);
        flipped = flip;
        body.localScale = new Vector3(flip ? -1 : 1, 1, 1);
        Place();
    }

    protected void Place()
    {
        if (rt != null) rt.anchoredPosition = new Vector2(x, -(FarmLayout.FeetY(lane) - yOffset));
    }

    protected void HitFlash() { flash = 0.15f; hpShowTimer = 3f; }

    protected virtual void LateUpdate()
    {
        if (img != null)
        {
            if (flash > 0) flash -= Time.deltaTime;
            img.color = flash > 0 ? new Color(1f, 0.45f, 0.45f) : TintColor();
        }
        UpdateHpBar();
    }

    protected virtual Color TintColor() => Color.white;

    private void UpdateHpBar()
    {
        if (hpShowTimer > 0) hpShowTimer -= Time.deltaTime;
        bool show = hpShowTimer > 0 && hp > 0 && hp < maxHp;
        if (show && hpBack == null)
        {
            hpBack = FarmUI.Img(rt, "ui_white", 0, 0, 70, 10);
            hpBack.rectTransform.anchorMin = hpBack.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            hpBack.rectTransform.anchoredPosition = new Vector2(0, 12);
            hpBack.color = new Color(0.12f, 0.08f, 0.05f, 0.85f);
            hpFill = FarmUI.Img(hpBack.rectTransform, "ui_white", 0, 0, 66, 6);
            hpFill.rectTransform.anchorMin = hpFill.rectTransform.anchorMax = new Vector2(0, 0.5f);
            hpFill.rectTransform.pivot = new Vector2(0, 0.5f);
            hpFill.rectTransform.anchoredPosition = new Vector2(2, 0);
        }
        if (hpBack == null) return;
        hpBack.gameObject.SetActive(show);
        if (!show) return;
        float f = Mathf.Clamp01(hp / maxHp);
        hpFill.rectTransform.sizeDelta = new Vector2(66 * f, 6);
        hpFill.color = Color.Lerp(new Color(0.9f, 0.25f, 0.2f), new Color(0.45f, 0.85f, 0.3f), f);
    }
}

// =================================================================================================== crops
public class FarmCrop : FarmUnit, IPointerClickHandler
{
    public CropDef def;
    public int stage;
    public float growT;
    public bool dead;
    private Image sparkle;
    private TMPro.TextMeshProUGUI label;
    public const int ReplantCost = 25;

    public void Init(FarmLevel lvl, CropDef d, int laneIndex, Transform layer)
    {
        level = lvl; def = d; lane = laneIndex; x = FarmLayout.CropX;
        maxHp = hp = d.hp;
        Build("Crop_" + d.id, layer, new Vector2(128, 160), new[] { FarmUI.Art.S(Id()) }, 1, false);
        img.raycastTarget = true;
        // Every crop starts a little grown, at a different point, so harvests are staggered.
        stage = 1;
        growT = Random.Range(0f, d.stageSeconds * 0.8f);
        sparkle = FarmUI.Img(rt, "fx_chomp", 0, 0, 44, 44);
        sparkle.rectTransform.anchorMin = sparkle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        sparkle.rectTransform.anchoredPosition = new Vector2(30, -40);
        label = FarmUI.Text(rt, "", 0, 0, 170, 60, 26, FarmUI.Cream, TMPro.TextAlignmentOptions.Center, true);
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        label.rectTransform.anchoredPosition = new Vector2(0, 10);
        Refresh();
    }

    private string Id() => "crop_" + def.id + "_" + (dead ? "dead" : stage.ToString());
    public bool Ripe => !dead && stage == 3;

    private void Refresh()
    {
        anim.Play(new[] { FarmUI.Art.S(Id()) }, 1, true);
        sparkle.gameObject.SetActive(Ripe);
        label.text = dead ? "Replant\n" + ReplantCost : "";
        label.fontSize = 24;
    }

    private void Update()
    {
        if (dead) return;
        if (stage < 3)
        {
            growT += Time.deltaTime;
            if (growT >= def.stageSeconds)
            {
                growT = 0;
                stage++;
                Refresh();
                body.localScale = new Vector3(1.15f, 0.9f, 1);
            }
        }
        // squash back to normal, and a gentle bounce while ripe
        float bob = Ripe ? Mathf.Sin(Time.time * 6f) * 0.04f : 0f;
        body.localScale = Vector3.Lerp(body.localScale, new Vector3(1 - bob, 1 + bob, 1), Time.deltaTime * 10f);
        if (Ripe) sparkle.rectTransform.localRotation = Quaternion.Euler(0, 0, Time.time * 120f);
    }

    public void OnPointerClick(PointerEventData e) => level.OnCropClicked(this);

    public int Harvest()
    {
        if (!Ripe) return 0;
        stage = 1;
        growT = 0;
        Refresh();
        body.localScale = new Vector3(0.8f, 1.2f, 1);
        return def.value;
    }

    public void Replant()
    {
        dead = false;
        hp = maxHp;
        stage = 0;
        growT = 0;
        Refresh();
    }

    public void TakeBite(float amount)
    {
        if (dead) return;
        hp -= amount;
        HitFlash();
        if (hp <= 0)
        {
            hp = 0;
            dead = true;
            Refresh();
            level.OnCropDestroyed(this);
        }
    }
}

// =================================================================================================== pests
public class FarmPest : FarmUnit
{
    public PestDef def;
    public bool dead;
    public float slowTimer;
    private int jumpsLeft;
    private bool jumping;
    private float jumpT, jumpFrom, jumpTo;
    private float munchSfx;
    public bool Eating { get; private set; }

    public void Init(FarmLevel lvl, PestDef d, int laneIndex, Transform layer, float hpScale)
    {
        level = lvl; def = d; lane = laneIndex;
        x = FarmLayout.SpawnX + Random.Range(0f, 40f);
        maxHp = hp = d.hp * hpScale;
        jumpsLeft = d.jumps;
        Build("Pest_" + d.name, layer, d.size, FarmUI.Art.Frames(d.anim), d.animFps, d.flip);
        anim.time = Random.Range(0f, 3f);
    }

    public bool Airborne => jumping;

    private void Update()
    {
        if (dead) return;
        float dt = Time.deltaTime;
        if (slowTimer > 0) slowTimer -= dt;
        Eating = false;

        if (jumping)
        {
            jumpT += dt / 0.7f;
            x = Mathf.Lerp(jumpFrom, jumpTo, jumpT);
            yOffset = Mathf.Sin(Mathf.Clamp01(jumpT) * Mathf.PI) * 110f;
            if (jumpT >= 1) { jumping = false; yOffset = 0; }
            Place();
            return;
        }

        var blocker = level.BlockingAlly(lane, x);
        if (blocker != null)
        {
            if (jumpsLeft > 0)
            {
                jumpsLeft--;
                jumping = true;
                jumpT = 0;
                jumpFrom = x;
                jumpTo = blocker.x - 120f;
                return;
            }
            Munch(dt);
            blocker.TakeBite(def.bite * dt);
            return;
        }

        var crop = level.CropIn(lane);
        if (crop != null && !crop.dead && x <= FarmLayout.CropFrontX + 30)
        {
            Munch(dt);
            crop.TakeBite(def.bite * dt);
            return;
        }

        float speed = def.speed * (slowTimer > 0 ? 0.45f : 1f);
        x -= speed * dt;
        body.localRotation = Quaternion.identity;
        Place();
        if (x <= FarmLayout.HouseX) level.OnPestReachedHouse(this);
    }

    private void Munch(float dt)
    {
        Eating = true;
        body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 18f) * 6f);
        munchSfx -= dt;
        if (munchSfx <= 0) { munchSfx = 0.9f; FarmLevel.PlaySfx("sfx_munch", 0.35f); }
    }

    protected override Color TintColor() => slowTimer > 0 ? new Color(0.75f, 0.85f, 1f) : Color.white;

    public void TakeDamage(float amount)
    {
        if (dead) return;
        hp -= amount * def.armor;
        HitFlash();
        if (hp <= 0) Die(false);
    }

    /// <summary>Eaten whole (frog, duck): no reward puff, just gone.</summary>
    public void Swallow() { if (!dead) Die(true); }

    private void Die(bool swallowed)
    {
        dead = true;
        hp = 0;
        level.OnPestKilled(this, swallowed);
        if (rt != null) Destroy(rt.gameObject);
    }
}

// =================================================================================================== allies
public class FarmAlly : FarmUnit
{
    public AllyDef def;
    public int col;
    private float timer;
    private float busy;           // frog digesting / attack animation lock
    private float homeX, dir = 1; // duck patrol
    private Sprite[] frames;

    public void Init(FarmLevel lvl, AllyDef d, int laneIndex, int colIndex, Transform layer)
    {
        level = lvl; def = d; lane = laneIndex; col = colIndex;
        x = homeX = FarmLayout.ColX(colIndex);
        maxHp = hp = d.hp;
        frames = FarmUI.Art.Frames(d.anim);
        bool flip = d.kind == AllyKind.Crow; // crow art faces left
        Build("Ally_" + d.name, layer, d.size, frames, d.animFps, flip);
        Idle();
        timer = 0.3f;
        body.localScale = new Vector3((flip ? -1 : 1) * 0.6f, 1.4f, 1);   // plop-in squash
    }

    private Sprite[] Slice(int from, int to)
    {
        if (frames == null) return null;
        to = Mathf.Min(to, frames.Length - 1);
        from = Mathf.Clamp(from, 0, to);
        var s = new Sprite[to - from + 1];
        for (int i = 0; i < s.Length; i++) s[i] = frames[from + i];
        return s;
    }

    private void Idle()
    {
        switch (def.kind)
        {
            case AllyKind.Frog: anim.Play(Slice(0, 0), 1, true); break;
            case AllyKind.Spider: anim.Play(Slice(0, 11), 10, true); break;
            case AllyKind.Ladybug: anim.Play(Slice(0, 1), 5, true); break;
            case AllyKind.Duck: anim.Play(Slice(0, 1), 5, true); break;
            default: anim.Play(frames, def.animFps, true); break;
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        float sx = flipped ? -1 : 1;
        body.localScale = Vector3.Lerp(body.localScale, new Vector3(sx * Mathf.Sign(dir), 1, 1), dt * 10f);
        if (busy > 0) { busy -= dt; if (busy <= 0) Idle(); }
        timer -= dt;

        switch (def.kind)
        {
            case AllyKind.Ladybug: UpdateLadybug(); break;
            case AllyKind.Frog: UpdateFrog(); break;
            case AllyKind.Spider: UpdateShooter("fx_web", 700f, 0.45f, null); break;
            case AllyKind.Crow: UpdateShooter("fx_feather", 950f, 0f, new[] { PestKind.Grasshopper, PestKind.Armyworm }); break;
            case AllyKind.Duck: UpdateDuck(dt); break;
        }
    }

    private void UpdateLadybug()
    {
        if (timer > 0) return;
        var t = level.NearestPest(lane, x - 40, x + def.range);
        if (t == null) return;
        timer = def.interval;
        t.TakeDamage(def.damage * (t.def.kind == PestKind.Aphid ? 3f : 1f));
        level.SpawnFx("fx_chomp", t.x, FarmLayout.CenterY(lane) + 20, 50);
        anim.Play(Slice(2, 2), 1, true);
        busy = 0.15f;
    }

    private void UpdateFrog()
    {
        if (timer > 0 || busy > 0) return;
        var t = level.NearestPest(lane, x - 40, x + def.range);
        if (t == null) return;
        timer = def.interval;
        busy = 0.45f;
        anim.Play(Slice(6, 29), 52, false);
        FarmLevel.PlaySfx("sfx_shoot", 0.5f);
        // tongue reaches out, then the bug is either swallowed or smacked
        level.Delay(0.22f, () =>
        {
            if (this == null || t == null || t.dead) return;
            // only small pests fit in a frog's mouth: ants, aphids and grasshoppers
            bool small = t.def.kind == PestKind.Ant || t.def.kind == PestKind.Aphid || t.def.kind == PestKind.Grasshopper;
            if (small && t.hp <= 60f)
            {
                level.FloatText("Gulp!", t.x, FarmLayout.CenterY(lane), FarmUI.Cream);
                t.Swallow();
                busy = 6f;     // digesting
                timer = 6f;
            }
            else t.TakeDamage(def.damage);
        });
    }

    protected override Color TintColor() =>
        def.kind == AllyKind.Frog && busy > 1f ? new Color(0.8f, 0.95f, 0.7f) : Color.white;

    private void UpdateShooter(string projectile, float speed, float slow, PestKind[] favourites)
    {
        if (timer > 0) return;
        var t = level.NearestPest(lane, x - 20, x + def.range);
        if (t == null) return;
        timer = def.interval;
        if (def.kind == AllyKind.Spider) { anim.Play(Slice(12, 35), 40, false); busy = 0.6f; }
        else body.localScale = new Vector3((flipped ? -1 : 1) * 1.2f, 0.85f, 1);
        level.Delay(def.kind == AllyKind.Spider ? 0.25f : 0.05f, () =>
        {
            if (this == null) return;
            level.SpawnProjectile(projectile, lane, x + 50, speed, def.damage, slow, favourites);
            FarmLevel.PlaySfx("sfx_shoot", 0.4f);
        });
    }

    private void UpdateDuck(float dt)
    {
        var t = level.NearestPest(lane, x - 70, x + 70);
        if (t != null)
        {
            dir = t.x >= x ? 1 : -1;
            if (timer <= 0)
            {
                timer = def.interval;
                anim.Play(Slice(2, 2), 1, true);
                busy = 0.3f;
                if (t.def.kind == PestKind.Snail || t.def.kind == PestKind.Aphid)
                {
                    level.FloatText("Quack!", t.x, FarmLayout.CenterY(lane), FarmUI.Cream);
                    t.Swallow();
                }
                else t.TakeDamage(def.damage);
            }
            return;
        }
        // waddle back and forth around home
        x += dir * 45f * dt;
        if (x > homeX + 60) dir = -1;
        if (x < homeX - 60) dir = 1;
        Place();
    }

    public void TakeBite(float amount)
    {
        if (hp <= 0) return;
        hp -= amount;
        HitFlash();
        if (hp <= 0) level.OnAllyDestroyed(this);
    }
}

// =============================================================================================== projectiles
public class FarmProjectile : MonoBehaviour
{
    public FarmLevel level;
    public int lane;
    public float x, speed, damage, slow;
    public PestKind[] favourites;
    private RectTransform rt;
    private bool spin;

    public void Init(FarmLevel lvl, string sprite, Transform layer, int laneIndex, float startX, float spd, float dmg, float slowAmount, PestKind[] fav)
    {
        level = lvl; lane = laneIndex; x = startX; speed = spd; damage = dmg; slow = slowAmount; favourites = fav;
        spin = sprite == "fx_web";
        var img = FarmUI.Img(layer, sprite, x, FarmLayout.CenterY(lane) + 10, spin ? 48 : 56, spin ? 48 : 28);
        rt = img.rectTransform;
        transform.SetParent(rt, false);
    }

    private void Update()
    {
        x += speed * Time.deltaTime;
        rt.anchoredPosition = new Vector2(x, rt.anchoredPosition.y);
        if (spin) rt.localRotation = Quaternion.Euler(0, 0, -x * 1.2f);
        var hit = level.NearestPest(lane, x - 40, x + 30, true);
        if (hit != null)
        {
            float dmg = damage;
            if (favourites != null && System.Array.IndexOf(favourites, hit.def.kind) >= 0) dmg *= 1.5f;
            if (slow > 0) hit.slowTimer = 2.5f;
            hit.TakeDamage(dmg);
            Destroy(rt.gameObject);
            return;
        }
        if (x > FarmLayout.RightEdge + 40) Destroy(rt.gameObject);
    }
}
