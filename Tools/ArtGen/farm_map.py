"""Renders the lane-defense field backgrounds (480x270 art pixels, shown at 4x = 1920x1080).

Layout in art pixels (must match FarmLayout in Assets/Script/Farm/FarmLayout.cs, which uses x4):
  HUD band          y 0..49
  5 lanes           y 50 + 42*i .. +41   (bund on the last 3 rows)
  bottom border     y 260..269
  farmhouse side    x 0..29
  crop beds         x 30..69
  bund              x 70..74
  9 tiles           x 75 + 40*c .. +39
  wild grass        x 435..479
"""
import math
from pix import Canvas, hexc, mix, shade, grad, dither, rng

W, H = 480, 270
LANE_TOP, LANE_H, LANES = 50, 42, 5
CROP_X0, CROP_X1 = 30, 69
TILE_X0, TILE_W, COLS = 75, 40, 9
WILD_X0 = TILE_X0 + TILE_W * COLS  # 435

PALETTES = {
    'monsoon': dict(
        sky_top='#4fa8e0', sky_bot='#cdeefa', sun='#fff6c8', sun_glow='#fff1b0', cloud='#ffffff', cloud_sh='#d6e8f4',
        mtn_far='#86aecb', mtn_near='#5f9476', trees='#3c7a3e', trees_hi='#57994a',
        canal='#3f86c6', canal_hi='#9fd4f2', stone='#9a8f7f', stone_dk='#6e665a',
        water_a='#72baa8', water_b='#5fa592', water_hi='#b4e6dc', water_dk='#4d917f',
        tuft='#3f9142', tuft_hi='#86cf5e', tuft_dk='#2a6a32', head=None,
        bund='#8b5a2b', bund_dk='#5f3b1b', bund_top='#62a845', bund_top_hi='#8fd166',
        soil='#6b4226', soil_dk='#4a2b17', soil_hi='#8c5a36',
        path='#c8a26a', path_dk='#a9824f', path_hi='#e0c48e',
        barn='#9a4a32', barn_dk='#6b2f1f', barn_hi='#bd6a4a', roof='#d9b25a',
        wild='#2f6b34', wild_dk='#1f4d27', wild_hi='#4f9a46', flower1='#ffffff', flower2='#ffd84a', flower3='#f08ab0',
        grass='#4f9a46', grass_dk='#3a7a3a', grass_hi='#7cc25a', lantern=False, fireflies=False,
    ),
    'spring': dict(
        sky_top='#86c9ee', sky_bot='#ffe6c8', sun='#fff8d8', sun_glow='#ffe9b8', cloud='#ffffff', cloud_sh='#f2d6e2',
        mtn_far='#a7bfdc', mtn_near='#7fb08e', trees='#4f9a4a', trees_hi='#7cc25e',
        canal='#5aa6d8', canal_hi='#c4ecfa', stone='#a99c8a', stone_dk='#7a6f60',
        water_a='#92d4c4', water_b='#80c6b4', water_hi='#d2f4ea', water_dk='#66ae9c',
        tuft='#5cb04a', tuft_hi='#a8e070', tuft_dk='#3a8a3e', head=None,
        bund='#946036', bund_dk='#674022', bund_top='#78c058', bund_top_hi='#a4e07a',
        soil='#74482a', soil_dk='#52301a', soil_hi='#97623c',
        path='#d2ae78', path_dk='#b38e5a', path_hi='#ead09c',
        barn='#a8523a', barn_dk='#763624', barn_hi='#c87656', roof='#e2bc66',
        wild='#3f8a40', wild_dk='#2a6630', wild_hi='#68b456', flower1='#ffffff', flower2='#fff07a', flower3='#ff9ec4',
        grass='#5aa84c', grass_dk='#438a3e', grass_hi='#8cd266', lantern=False, fireflies=False,
    ),
    'harvest': dict(
        sky_top='#3b2a63', sky_bot='#f4a259', sun='#ffe08a', sun_glow='#ffb766', cloud='#f7b38a', cloud_sh='#b9708a',
        mtn_far='#7a5a8c', mtn_near='#56406e', trees='#3a3552', trees_hi='#5a4a6a',
        canal='#6a5aa0', canal_hi='#ffc58a', stone='#8a7468', stone_dk='#5e4c48',
        water_a='#b39253', water_b='#9c7d44', water_hi='#ffd99a', water_dk='#8a7040',
        tuft='#7f8f34', tuft_hi='#c9c05a', tuft_dk='#55602a', head='#f2c14e',
        bund='#7a4a2a', bund_dk='#4f2e1a', bund_top='#8a8a3a', bund_top_hi='#b8b458',
        soil='#5e3a24', soil_dk='#3e2414', soil_hi='#80523a',
        path='#b68e62', path_dk='#91694a', path_hi='#d6b080',
        barn='#7e3e30', barn_dk='#51251c', barn_hi='#a85a44', roof='#c99a4a',
        wild='#4a4a2e', wild_dk='#2f2f1e', wild_hi='#7a7440', flower1='#ffe6b0', flower2='#ff9a4a', flower3='#e06a8a',
        grass='#7a7a3a', grass_dk='#5a5a2a', grass_hi='#a8a050', lantern=True, fireflies=True,
    ),
}


def ridge(r, n, rough, base, amp):
    """1D mountain profile."""
    pts = []
    phase = [r.random() * 6.28 for _ in range(4)]
    for x in range(n):
        y = base
        for k, f in enumerate((0.013, 0.031, 0.07, 0.16)):
            y += math.sin(x * f + phase[k]) * amp / (1 + k * rough)
        pts.append(int(y))
    return pts


def draw_sky(cv, P, r):
    c_top, c_bot = hexc(P['sky_top']), hexc(P['sky_bot'])
    grad(cv, 0, 0, W - 1, 44, c_top, c_bot, steps=10)
    # sun
    sx, sy = (400, 18) if P['lantern'] else (330, 12)
    glow = hexc(P['sun_glow'])
    for rad, a in ((16, 60), (12, 110)):
        cv.ellipse(sx, sy, rad, rad, (*glow[:3], a))
    cv.ellipse(sx, sy, 8, 8, hexc(P['sun']))
    # clouds
    cl, cs = hexc(P['cloud']), hexc(P['cloud_sh'])
    for (cx, cy, s) in ((60, 10, 1.0), (170, 6, 0.8), (255, 14, 1.2), (450, 8, 0.9)):
        for (ox, oy, rx, ry) in ((0, 0, 14, 4), (-8, 1, 8, 3), (9, 1, 9, 3), (-2, -3, 7, 4), (5, -2, 6, 3)):
            cv.ellipse(cx + ox * s, cy + oy, rx * s, ry, cs, lambda dx, dy: cs if dy > 0.35 else cl)


def draw_mountains(cv, P, r):
    far = ridge(r, W, 1.4, 26, 7)
    near = ridge(r, W, 1.0, 34, 5)
    cf, cn = hexc(P['mtn_far']), hexc(P['mtn_near'])
    for x in range(W):
        for y in range(far[x], 45):
            cv.put(x, y, cf if y > far[x] + 1 else shade(cf, 1.12))
        for y in range(near[x], 45):
            cv.put(x, y, cn)
    # tree line with round canopies
    tc, th = hexc(P['trees']), hexc(P['trees_hi'])
    x = -4
    while x < W + 4:
        rr = r.randint(3, 6)
        top = 40 - rr + r.randint(-1, 1)
        cv.ellipse(x, top + rr, rr, rr, tc, lambda dx, dy: th if (dx < -0.2 and dy < -0.2) else tc)
        x += rr + r.randint(1, 3)
    cv.rect(0, 41, W - 1, 44, tc)


def draw_canal(cv, P, r):
    st, sd = hexc(P['stone']), hexc(P['stone_dk'])
    ca, ch = hexc(P['canal']), hexc(P['canal_hi'])
    cv.rect(0, 44, W - 1, 44, sd)
    cv.rect(0, 45, W - 1, 48, ca)
    for x in range(0, W, 7):
        cv.put(x + r.randint(0, 3), 46 + r.randint(0, 1), ch)
        cv.put(x + r.randint(0, 3) + 1, 46 + r.randint(0, 1), ch)
    for x in range(0, W, 6):
        cv.rect(x, 49, x + 4, 49, st)
        cv.put(x + 5, 49, sd)


def tuft(cv, x, y, P, ripe_heads, r):
    """A clump of rice blades rooted at (x, y)."""
    t, th, td = hexc(P['tuft']), hexc(P['tuft_hi']), hexc(P['tuft_dk'])
    blades = [(-2, -3), (-1, -5), (0, -6), (1, -5), (2, -3)]
    for i, (dx, dy) in enumerate(blades):
        col = th if i in (1, 2) else (td if i == 4 else t)
        cv.line(x, y, x + dx, y + dy, col)
    if ripe_heads:
        hd = hexc(ripe_heads)
        for sx in (-1, 1):
            cv.put(x + sx * 1, y - 6, hd)
            cv.put(x + sx * 2, y - 5, hd)
            cv.put(x + sx * 2, y - 4, shade(hd, 0.8))
    # root reflection in water
    cv.put(x, y + 1, td)


def draw_tile(cv, tx, ty, alt, P, r):
    wa = hexc(P['water_a'] if alt else P['water_b'])
    wd, wh = hexc(P['water_dk']), hexc(P['water_hi'])
    cv.rect(tx, ty, tx + TILE_W - 1, ty + LANE_H - 4, wa)
    # soft sky reflection band
    for y in range(ty + 2, ty + 8):
        for x in range(tx, tx + TILE_W):
            if dither(x, y) < 0.18 - (y - ty) * 0.02:
                cv.put(x, y, mix(wa, wh, 0.5))
    # tile edge (low earth divider)
    cv.vline(tx, ty, ty + LANE_H - 4, wd)
    # sparkles
    for _ in range(3):
        sx, sy = tx + r.randint(3, TILE_W - 4), ty + r.randint(3, LANE_H - 7)
        cv.put(sx, sy, wh)
        cv.put(sx + 1, sy, mix(wa, wh, 0.5))
    # rice tufts in planted rows
    for row in range(2):
        for col in range(3):
            x = tx + 7 + col * 13 + (row % 2) * 6 + r.randint(-1, 1)
            y = ty + 14 + row * 17 + r.randint(-1, 1)
            if x < tx + TILE_W - 3:
                tuft(cv, x, y, P, P['head'], r)


def draw_bund(cv, x0, x1, y, P, r):
    """Earthen ridge 3px tall with grassy top."""
    b, bd, gt, gh = hexc(P['bund']), hexc(P['bund_dk']), hexc(P['bund_top']), hexc(P['bund_top_hi'])
    for x in range(x0, x1 + 1):
        cv.put(x, y, gt if r.random() > 0.2 else gh)
        cv.put(x, y + 1, b)
        cv.put(x, y + 2, bd)
        if r.random() < 0.15:
            cv.put(x, y - 1, gh)


def draw_crop_bed(cv, ly, P, r):
    s, sd, sh = hexc(P['soil']), hexc(P['soil_dk']), hexc(P['soil_hi'])
    cv.rect(CROP_X0, ly, CROP_X1, ly + LANE_H - 4, s)
    for y in range(ly + 3, ly + LANE_H - 4, 4):
        cv.hline(CROP_X0 + 1, CROP_X1 - 1, y, sd)
        cv.hline(CROP_X0 + 1, CROP_X1 - 1, y - 1, sh)
    for _ in range(10):
        cv.put(r.randint(CROP_X0, CROP_X1), r.randint(ly, ly + LANE_H - 5), sh)
    # wooden bed frame
    fr, frd = hexc('#a7743f'), hexc('#6e4a26')
    cv.rect(CROP_X0, ly, CROP_X1, ly, fr)
    cv.rect(CROP_X0, ly + LANE_H - 4, CROP_X1, ly + LANE_H - 4, frd)
    cv.vline(CROP_X0, ly, ly + LANE_H - 4, fr)
    cv.vline(CROP_X1, ly, ly + LANE_H - 4, frd)


def draw_farm_side(cv, P, r):
    path, pd, ph = hexc(P['path']), hexc(P['path_dk']), hexc(P['path_hi'])
    cv.rect(0, 50, 29, 269, path)
    for _ in range(140):
        x, y = r.randint(0, 29), r.randint(50, 269)
        cv.put(x, y, pd if r.random() < 0.6 else ph)
    # barn wall on the far left
    b, bd, bh = hexc(P['barn']), hexc(P['barn_dk']), hexc(P['barn_hi'])
    cv.rect(0, 50, 13, 269, b)
    for x in range(0, 14, 4):
        cv.vline(x, 50, 269, bd)
        cv.vline(x + 1, 50, 269, bh)
    cv.vline(13, 50, 269, bd)
    cv.vline(14, 50, 269, shade(pd, 0.8))
    # doors / windows on the barn per lane
    for i in range(LANES):
        ly = LANE_TOP + i * LANE_H
        if i % 2 == 0:
            cv.rect(3, ly + 10, 10, ly + 24, bd)
            cv.rect(4, ly + 11, 9, ly + 23, shade(bd, 0.7))
            cv.line(4, ly + 11, 9, ly + 23, bh)
            cv.line(9, ly + 11, 4, ly + 23, bh)
        else:
            cv.rect(4, ly + 12, 10, ly + 18, bd)
            cv.rect(5, ly + 13, 9, ly + 17, hexc('#ffd77a') if P['lantern'] else hexc('#2a3a4a'))
            cv.vline(7, ly + 13, ly + 17, bd)
    # hay bales and jars along the path
    hay, hd = hexc('#e2c15a'), hexc('#b08f35')
    for i in range(LANES):
        ly = LANE_TOP + i * LANE_H
        if i in (0, 3):
            cv.ellipse(21, ly + 33, 6, 4, hay, lambda dx, dy: hd if dy > 0.4 or dx > 0.6 else hay)
            for k in range(-4, 5, 3):
                cv.vline(21 + k, ly + 30, ly + 36, hd)
        elif i in (1, 4):
            jar, jd = hexc('#7a5a8a') if P['lantern'] else hexc('#4a6a8a'), hexc('#2f2f4a')
            cv.ellipse(20, ly + 32, 4, 5, jar, lambda dx, dy: jd if dx > 0.4 else jar)
            cv.rect(18, ly + 26, 22, ly + 27, jd)
    # fence between path and crop beds
    post, pdk = hexc('#9a6a3a'), hexc('#5e3e1e')
    for y in range(50, 262):
        cv.put(27, y, post if y % 2 else pdk)
    for i in range(LANES + 1):
        ly = LANE_TOP + i * LANE_H - 2
        cv.rect(25, ly - 4, 28, ly + 2, post)
        cv.vline(28, ly - 4, ly + 2, pdk)
        if P['lantern'] and i < LANES:
            cv.rect(25, ly - 8, 28, ly - 5, hexc('#ffcf5a'))
            cv.put(26, ly - 7, hexc('#fff4c0'))


def draw_wild(cv, P, r):
    wd, w, wh = hexc(P['wild_dk']), hexc(P['wild']), hexc(P['wild_hi'])
    for x in range(WILD_X0, W):
        t = (x - WILD_X0) / (W - WILD_X0)
        for y in range(50, 262):
            cv.put(x, y, mix(w, wd, t * 0.8))
    # tall grass blades
    for _ in range(70):
        x, y = r.randint(WILD_X0 + 2, W + 4), r.randint(52, 266)
        rr = r.randint(4, 8)
        cv.ellipse(x, y, rr, rr * 0.8, w, lambda dx, dy: wd if dy > 0.45 else (wh if dx < -0.1 and dy < -0.1 else w))
    for _ in range(160):
        x = r.randint(WILD_X0 - 2, W - 1)
        y = r.randint(56, 262)
        hgt = r.randint(3, 7)
        col = r.choice([wh, shade(wh, 1.15), w])
        cv.line(x, y, x + r.choice([-2, -1, 1, 2]), y - hgt, col)
    for _ in range(26):
        x, y = r.randint(WILD_X0 + 4, W - 2), r.randint(56, 258)
        cv.put(x, y, hexc(r.choice([P['flower1'], P['flower2'], P['flower3']])))
    # a few rocks
    for _ in range(6):
        x, y = r.randint(WILD_X0 + 6, W - 6), r.randint(60, 255)
        cv.ellipse(x, y, 3, 2, hexc(P['stone']), lambda dx, dy: hexc(P['stone_dk']) if dy > 0.3 else hexc(P['stone']))
    # soft edge into the field
    for y in range(50, 262):
        for x in range(WILD_X0 - 3, WILD_X0 + 1):
            if r.random() < 0.5:
                cv.put(x, y, w)


def draw_bottom(cv, P, r):
    g, gd, gh = hexc(P['grass']), hexc(P['grass_dk']), hexc(P['grass_hi'])
    cv.rect(0, 260, W - 1, 269, g)
    for _ in range(300):
        x, y = r.randint(0, W - 1), r.randint(260, 269)
        cv.put(x, y, r.choice([gd, gh]))
    for _ in range(18):
        cv.put(r.randint(0, W - 1), r.randint(262, 268), hexc(r.choice([P['flower1'], P['flower2'], P['flower3']])))


def draw_fireflies(cv, P, r):
    for _ in range(40):
        x, y = r.randint(75, 470), r.randint(52, 258)
        cv.put(x, y, (255, 240, 150, 255))
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            cv.put(x + dx, y + dy, (255, 220, 120, 90))


def render(theme, path):
    P = PALETTES[theme]
    r = rng({'monsoon': 1234, 'harvest': 777, 'spring': 2024}[theme])
    cv = Canvas(W, H, hexc('#000000'))
    draw_sky(cv, P, r)
    draw_mountains(cv, P, r)
    draw_canal(cv, P, r)
    for i in range(LANES):
        ly = LANE_TOP + i * LANE_H
        for c in range(COLS):
            draw_tile(cv, TILE_X0 + c * TILE_W, ly, (i + c) % 2 == 0, P, r)
        draw_crop_bed(cv, ly, P, r)
        # bund strip between the crop beds and the paddies
        cv.rect(CROP_X1 + 1, ly, TILE_X0 - 1, ly + LANE_H - 4, hexc(P['bund']))
        for y in range(ly, ly + LANE_H - 3):
            cv.put(CROP_X1 + 2 + r.randint(0, 2), y, hexc(P['bund_top']))
        draw_bund(cv, CROP_X0, WILD_X0 + 2, ly + LANE_H - 3, P, r)
    draw_farm_side(cv, P, r)
    draw_wild(cv, P, r)
    draw_bottom(cv, P, r)
    if P['fireflies']:
        draw_fireflies(cv, P, r)
    cv.save(path)
    return cv


if __name__ == '__main__':
    import sys, os
    out = sys.argv[1] if len(sys.argv) > 1 else '.'
    render('monsoon', os.path.join(out, 'map_monsoon.png'))
    render('harvest', os.path.join(out, 'map_harvest.png'))
    render('spring', os.path.join(out, 'map_spring.png'))
    print('maps written to', out)
