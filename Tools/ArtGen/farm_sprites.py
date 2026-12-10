"""Crops, new creatures, projectiles, icons and UI panels for the Farm levels.

Everything is drawn at 1 art pixel = 4 UI units (the importer uses 25 pixels per unit).
Pests face LEFT (they walk toward the farm), allies face RIGHT.
"""
import math, os, sys
from pix import Canvas, hexc, mix, shade, rng

OUT = sys.argv[1] if len(sys.argv) > 1 else '.'
INK = hexc('#2a1a12')          # shared outline colour
PLANT_INK = hexc('#1f3317')


def save(cv, name):
    cv.save(os.path.join(OUT, name + '.png'))


# ----------------------------------------------------------------------------------------- crops
CW, CH = 32, 40
GROUND = 35


def mound(cv, wet=False):
    s, sd, sh = hexc('#7a4a2a'), hexc('#4e2c16'), hexc('#a06a40')
    cv.ellipse(16, GROUND + 1, 11, 3.2, s, lambda dx, dy: sh if dy < -0.3 else (sd if dy > 0.4 else s))


def blade(cv, x, y, length, lean, col, col_hi=None):
    """Curved leaf from (x,y) up, leaning sideways."""
    for i in range(length):
        t = i / max(1, length - 1)
        px = x + lean * (t ** 1.6)
        cv.put(round(px), y - i, col_hi if (col_hi and i > length * 0.55) else col)


def rice(stage):
    cv = Canvas(CW, CH)
    g, gh, gd = hexc('#3f9a3c'), hexc('#8ad35a'), hexc('#2b6e2e')
    gold, goldd = hexc('#f2c64c'), hexc('#c08a28')
    if stage == 'dead':
        mound(cv)
        for x in range(9, 24, 3):
            blade(cv, x, GROUND, 5, (x - 16) / 3, hexc('#8a6a3a'), hexc('#b8955a'))
    elif stage == 0:
        mound(cv)
        blade(cv, 14, GROUND - 1, 4, -1, g, gh)
        blade(cv, 18, GROUND - 1, 5, 1, g, gh)
    else:
        mound(cv)
        n, hgt = {1: (5, 10), 2: (9, 22), 3: (9, 24)}[stage]
        for i in range(n):
            t = i / (n - 1) - 0.5
            col = [gd, g, gh][i % 3]
            ln = int(hgt * (1 - abs(t) * 0.5))
            if stage == 3:
                col = [hexc('#7f9a3a'), hexc('#a8b048'), hexc('#c9c05a')][i % 3]
            blade(cv, 16 + t * 6, GROUND - 1, ln, t * 14, col, None)
        if stage == 3:
            # drooping golden panicles
            for sx, top in ((-1, 8), (1, 8), (-1, 13), (1, 12), (0, 10)):
                bx = 16 + sx * 5
                for k in range(7):
                    px = bx + sx * (k * 0.6) + (1 if sx == 0 and k > 3 else 0)
                    py = top + k
                    cv.put(round(px), py, gold if k % 2 == 0 else goldd)
                    cv.put(round(px) + (1 if sx >= 0 else -1), py + 1, goldd if k % 3 == 0 else None)
    cv.outline(PLANT_INK)
    return cv


def corn(stage):
    cv = Canvas(CW, CH)
    g, gh, gd = hexc('#4aa040'), hexc('#97d860'), hexc('#2c6b2c')
    stalk = hexc('#6fa83f')
    if stage == 'dead':
        mound(cv)
        cv.line(16, GROUND, 18, GROUND - 9, hexc('#8a6a3a'))
        cv.line(16, GROUND - 4, 11, GROUND - 6, hexc('#a8855a'))
        cv.line(17, GROUND - 6, 22, GROUND - 4, hexc('#a8855a'))
    elif stage == 0:
        mound(cv)
        blade(cv, 16, GROUND - 1, 5, -2, g, gh)
        blade(cv, 16, GROUND - 1, 4, 2, gd, g)
    else:
        mound(cv)
        hgt = {1: 13, 2: 27, 3: 31}[stage]
        top = GROUND - hgt
        cv.rect(15, top, 16, GROUND - 1, stalk)
        cv.vline(15, top, GROUND - 1, gd)
        # leaves alternate sides
        for k, y in enumerate(range(GROUND - 4, top + 2, -5)):
            side = -1 if k % 2 == 0 else 1
            ln = 9 if stage > 1 else 6
            for i in range(ln):
                px = 16 + side * i
                py = y - int(i * 0.6) + int((i / ln) ** 2 * 5)
                cv.put(px, py, g if i < ln * 0.6 else gh)
                cv.put(px, py + 1, gd)
        if stage == 3:
            # tassel
            tas = hexc('#d8b45a')
            for dx in (-2, -1, 0, 1, 2):
                cv.line(16, top, 16 + dx * 2, top - 3 + abs(dx), tas)
            # cob
            cob, cobd, husk = hexc('#ffd84a'), hexc('#d9a020'), hexc('#7fc050')
            cv.ellipse(21, GROUND - 15, 3, 6, cob, lambda dx, dy: cobd if (int((dy + 1) * 6) % 2 == 0 and dx > -0.2) else cob)
            cv.line(18, GROUND - 10, 20, GROUND - 21, husk)
            cv.line(19, GROUND - 9, 24, GROUND - 13, husk)
            cv.put(21, GROUND - 22, hexc('#b05a2a'))
    cv.outline(PLANT_INK)
    return cv


def cabbage(stage):
    cv = Canvas(CW, CH)
    outer, outer_d = hexc('#4f9e4a'), hexc('#2f6e34')
    head, head_hi, vein = hexc('#a8e07a'), hexc('#d6f5a8'), hexc('#7bbf5a')
    mound(cv)
    if stage == 'dead':
        cv.ellipse(16, GROUND - 2, 7, 3, hexc('#8a7a3a'), lambda dx, dy: hexc('#6a5a2a') if dy > 0 else hexc('#a8955a'))
        for x in (11, 15, 20):
            cv.put(x, GROUND - 3, hexc('#4a3a1a'))
    elif stage == 0:
        blade(cv, 15, GROUND - 1, 3, -2, outer, head)
        blade(cv, 17, GROUND - 1, 3, 2, outer, head)
    else:
        size = {1: 5, 2: 8, 3: 11}[stage]
        cy = GROUND - size * 0.8
        # outer leaves
        for ang in (-150, -110, -70, -30, 0, 180):
            a = math.radians(ang)
            cv.ellipse(16 + math.cos(a) * size * 0.75, cy + math.sin(a) * size * 0.45 + 1, size * 0.55, size * 0.4,
                       outer, lambda dx, dy: outer_d if dy > 0.3 else outer)
        if stage >= 2:
            r = size * 0.75
            cv.ellipse(16, cy - 1, r, r * 0.85, head,
                       lambda dx, dy: head_hi if (dx < -0.3 and dy < -0.2) else (vein if dy > 0.55 else head))
            for k in (-1, 0, 1):
                cv.line(16, cy + r * 0.5, 16 + k * r * 0.6, cy - r * 0.6, vein)
    cv.outline(PLANT_INK)
    return cv


def chili(stage):
    cv = Canvas(CW, CH)
    g, gh, gd = hexc('#3e8e3a'), hexc('#7cc85a'), hexc('#25602a')
    red, redh, redd = hexc('#e8342a'), hexc('#ff8a6a'), hexc('#a01e18')
    mound(cv)
    if stage == 'dead':
        cv.line(16, GROUND, 15, GROUND - 8, hexc('#7a5a3a'))
        cv.line(15, GROUND - 5, 11, GROUND - 7, hexc('#7a5a3a'))
        cv.line(16, GROUND - 6, 20, GROUND - 9, hexc('#7a5a3a'))
    elif stage == 0:
        blade(cv, 15, GROUND - 1, 4, -2, g, gh)
        blade(cv, 17, GROUND - 1, 4, 2, g, gh)
    else:
        hgt = {1: 9, 2: 17, 3: 19}[stage]
        cv.line(16, GROUND - 1, 16, GROUND - hgt + 3, hexc('#5a7a2a'))
        rad = hgt * 0.45
        for (ox, oy, rr) in ((0, 0, 1.0), (-4, 3, 0.7), (4, 3, 0.7), (-2, -3, 0.6), (3, -2, 0.6)):
            cv.ellipse(16 + ox * hgt / 18, GROUND - hgt * 0.6 + oy * hgt / 18, rad * rr, rad * rr * 0.75, g,
                       lambda dx, dy: gh if (dx < -0.2 and dy < -0.3) else (gd if dy > 0.45 else g))
        if stage == 2:
            for (x, y) in ((12, GROUND - 12), (20, GROUND - 14), (16, GROUND - 18), (22, GROUND - 9)):
                cv.put(x, y, hexc('#ffffff'))
                cv.put(x + 1, y, hexc('#f4f0c8'))
        if stage == 3:
            for (x, y, d) in ((10, GROUND - 10, -1), (21, GROUND - 12, 1), (15, GROUND - 7, 0), (24, GROUND - 6, 1), (12, GROUND - 16, -1)):
                cv.put(x, y - 1, gd)
                for k in range(5):
                    cv.put(x + (d if k > 2 else 0), y + k, red if k < 3 else redd)
                    cv.put(x + 1 + (d if k > 2 else 0), y + k, redh if k == 1 else red)
    cv.outline(PLANT_INK)
    return cv


# ----------------------------------------------------------------------------------- new pests
def aphid(frame):
    cv = Canvas(16, 13)
    body, bh, bd = hexc('#9ad64a'), hexc('#d4f58a'), hexc('#5e9a2a')
    cv.ellipse(9, 7, 5, 3.6, body, lambda dx, dy: bh if (dx < -0.1 and dy < -0.3) else (bd if dy > 0.5 else body))
    cv.ellipse(4, 6, 2.3, 2.1, hexc('#7ac03a'))
    cv.put(3, 5, hexc('#1a1a1a'))                         # eye
    cv.line(3, 4, 1, 1, bd)                               # antennae
    cv.line(4, 4, 6, 1, bd)
    cv.put(13, 4, bd); cv.put(14, 3, bd)                  # cornicles
    for i, x in enumerate((6, 9, 12)):
        off = (frame + i) % 2
        cv.line(x, 10, x - 1 + off, 12, bd)
    cv.outline(INK)
    return cv


def armyworm(frame):
    cv = Canvas(36, 16)
    body, bh, bd, stripe = hexc('#7d6a3c'), hexc('#a8925a'), hexc('#4e3f22'), hexc('#e8d8a0')
    n = 7
    for i in range(n):
        x = 6 + i * 4
        hump = math.sin((i / (n - 1)) * math.pi) * (3 if frame == 1 else 0.6)
        y = 9 - hump
        cv.ellipse(x, y, 3.3, 3.2, body, lambda dx, dy: bh if dy < -0.35 else (bd if dy > 0.45 else body))
        cv.put(x, y - 1, stripe)
        cv.put(x + 1, y + 1, stripe if i % 2 else None)
        cv.put(x, y + 3, bd)                              # prolegs
        cv.put(x + 1, y - 3, hexc('#2a2014') if i % 2 == 0 else None)   # spots
    # head (left)
    cv.ellipse(3, 9, 3, 3, hexc('#3a2a1a'))
    cv.put(2, 8, hexc('#e8d8a0')); cv.put(3, 7, hexc('#e8d8a0')); cv.put(4, 8, hexc('#e8d8a0'))   # the "Y" mark
    cv.outline(INK)
    return cv


def rat(frame):
    cv = Canvas(40, 22)
    fur, fh, fd = hexc('#8a7a6a'), hexc('#b4a494'), hexc('#5a4a3e')
    pink = hexc('#e8a0a0')
    # tail
    for i in range(14):
        cv.put(27 + i, 14 - int(math.sin(i / 13 * math.pi) * 4) + (1 if frame and i > 8 else 0), pink if i % 3 else shade(pink, 0.8))
    cv.ellipse(20, 12, 10, 6, fur, lambda dx, dy: fh if dy < -0.4 else (fd if dy > 0.5 else fur))
    cv.ellipse(9, 10, 6, 4.5, fur, lambda dx, dy: fh if dy < -0.3 else fur)
    cv.ellipse(3, 11, 3, 2.2, fur)
    cv.put(0, 11, pink); cv.put(1, 11, pink)               # nose
    cv.ellipse(11, 5, 2.6, 2.6, fd)                        # ear
    cv.ellipse(11, 5, 1.4, 1.4, pink)
    cv.put(7, 9, hexc('#101010')); cv.put(7, 8, hexc('#ffffff'))
    for x in (2, 3, 4):
        cv.put(x, 13, hexc('#d0c8c0'))                     # whiskers
    legs = [(13, 17), (25, 17)]
    for i, (x, y) in enumerate(legs):
        o = 1 if (frame + i) % 2 else -1
        cv.line(x, y, x + o, y + 3, fd)
        cv.put(x + o - 1, y + 3, pink)
    cv.outline(INK)
    return cv


# ----------------------------------------------------------------------------------- new allies
def ladybug(frame):
    cv = Canvas(20, 16)
    red, rh, rd = hexc('#e2382a'), hexc('#ff8a6e'), hexc('#a01c14')
    blk = hexc('#151515')
    for i, x in enumerate((6, 9, 12)):
        o = (frame + i) % 2
        cv.line(x, 12, x - 1 + o, 14, blk)
    if frame == 2:   # attacking: wing cases lift
        cv.ellipse(8, 6, 6, 4.5, rd)
        cv.ellipse(11, 5, 6, 4.5, red, lambda dx, dy: rh if (dx < -0.3 and dy < -0.3) else red)
        cv.line(4, 9, 10, 12, hexc('#d0e8f0'))
    else:
        cv.ellipse(9, 8, 7, 5.5, red, lambda dx, dy: rh if (dx < -0.3 and dy < -0.4) else (rd if dy > 0.55 else red))
        cv.vline(9, 3, 13, blk)
        for (x, y) in ((6, 6), (12, 6), (5, 10), (13, 10), (9, 8)):
            cv.put(x, y, blk); cv.put(x + 1, y, blk); cv.put(x, y + 1, blk)
    cv.ellipse(16, 8, 3, 3, blk)                          # head (right)
    cv.put(17, 7, hexc('#ffffff')); cv.put(15, 9, hexc('#ffffff'))
    cv.line(17, 5, 19, 3, blk)
    cv.outline(INK)
    return cv


def duck(frame):
    cv = Canvas(32, 30)
    body, bh, bd = hexc('#a7794e'), hexc('#d0a676'), hexc('#6e4a2c')
    head, hh = hexc('#2e7a4e'), hexc('#58b07a')
    bill, feet = hexc('#f2a62e'), hexc('#f08a28')
    dip = 5 if frame == 2 else 0
    # feet
    o = 1 if frame == 1 else 0
    cv.line(13 - o, 25, 13 - o, 28, feet); cv.hline(12 - o, 15 - o, 28, feet)
    cv.line(18 + o, 25, 18 + o, 28, feet); cv.hline(17 + o, 20 + o, 28, feet)
    # body
    cv.ellipse(14, 19, 11, 7, body, lambda dx, dy: bh if dy < -0.35 else (bd if dy > 0.5 else body))
    cv.line(4, 15, 1, 12, bd); cv.line(5, 16, 2, 14, bd)  # tail
    # wing
    cv.ellipse(12, 18, 7, 4, bd, lambda dx, dy: hexc('#3a5a9a') if (dx > 0.3 and dy > -0.2) else bd)
    # neck + head
    nx, ny = 22, 12 + dip
    cv.rect(20, ny, 23, 19, body)
    cv.hline(20, 23, ny + 3, hexc('#ffffff'))             # white neck ring
    cv.ellipse(23, ny - 2, 4.5, 4, head, lambda dx, dy: hh if (dx < -0.2 and dy < -0.2) else head)
    cv.put(25, ny - 3, hexc('#101010')); cv.put(25, ny - 4, hexc('#ffffff'))
    cv.rect(27, ny - 1, 30, ny, bill)
    cv.put(30, ny + 1 if frame == 2 else ny, bill)
    cv.outline(INK)
    return cv


# -------------------------------------------------------------------------------- projectiles/fx
def web():
    cv = Canvas(12, 12)
    w = hexc('#ffffff'); g = hexc('#cfe0ea')
    cv.ellipse(6, 6, 5, 5, (255, 255, 255, 70))
    for a in range(0, 360, 45):
        r_ = math.radians(a)
        cv.line(6, 6, 6 + math.cos(r_) * 5, 6 + math.sin(r_) * 5, w)
    for rr in (2, 4):
        for a in range(0, 360, 20):
            r_ = math.radians(a)
            cv.put(round(6 + math.cos(r_) * rr), round(6 + math.sin(r_) * rr), g)
    return cv


def feather():
    cv = Canvas(14, 7)
    d, m, l = hexc('#1c2230'), hexc('#3a4560'), hexc('#6a7a9a')
    cv.line(0, 3, 13, 3, d)
    for i in range(2, 13):
        cv.put(i, 2, m if i % 2 else l)
        cv.put(i, 4, m)
        if 4 < i < 11:
            cv.put(i, 1, d); cv.put(i, 5, d)
    return cv


def puff(frame):
    cv = Canvas(16, 16)
    c = hexc('#f4ead8'); s = hexc('#cbbca0')
    r = [3, 5, 6][frame]
    a = [255, 220, 130][frame]
    for (ox, oy) in ((0, 0), (-3, 1), (3, 1), (0, -2)):
        cv.ellipse(8 + ox * (frame + 1) / 2, 9 + oy * (frame + 1) / 2, r * 0.6, r * 0.5, (*c[:3], a),
                   lambda dx, dy: (*s[:3], a) if dy > 0.3 else (*c[:3], a))
    return cv


def chomp():
    cv = Canvas(11, 11)
    y = hexc('#fff3a0'); o = hexc('#ffb02e')
    for a in range(0, 360, 45):
        r_ = math.radians(a)
        L = 5 if a % 90 == 0 else 3
        cv.line(5, 5, 5 + math.cos(r_) * L, 5 + math.sin(r_) * L, y if a % 90 == 0 else o)
    cv.put(5, 5, hexc('#ffffff'))
    return cv


# ---------------------------------------------------------------------------------------- icons
def grain_icon():
    cv = Canvas(16, 16)
    sack, sh, sd = hexc('#d8b070'), hexc('#f0d098'), hexc('#9a7040')
    cv.ellipse(8, 10, 6, 5.5, sack, lambda dx, dy: sh if (dx < -0.2 and dy < -0.2) else (sd if dy > 0.5 else sack))
    cv.rect(6, 3, 10, 5, sack)
    cv.hline(5, 11, 5, sd)
    gold = hexc('#ffd24a')
    for (x, y) in ((6, 1), (8, 0), (10, 1), (7, 2), (9, 2)):
        cv.put(x, y, gold)
    cv.put(8, 10, sd); cv.put(7, 9, sd); cv.put(9, 9, sd)  # stitched rice mark
    cv.outline(INK)
    return cv


def heart_icon(full=True):
    rows = ["..XXX...XXX..",
            ".XXXXX.XXXXX.",
            "XXXXXXXXXXXXX",
            "XXXXXXXXXXXXX",
            "XXXXXXXXXXXXX",
            ".XXXXXXXXXXX.",
            "..XXXXXXXXX..",
            "...XXXXXXX...",
            "....XXXXX....",
            ".....XXX.....",
            "......X......"]
    cv = Canvas(15, 13)
    c = hexc('#e8343a') if full else hexc('#5a4a4a')
    hi = hexc('#ff9a9a') if full else hexc('#7a6a6a')
    dk = hexc('#a81e24') if full else hexc('#3e3232')
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch == 'X':
                cv.put(x + 1, y + 1, dk if (y >= 6 and x > 6) else c)
    cv.put(3, 2, hi); cv.put(4, 2, hi); cv.put(2, 3, hi); cv.put(3, 3, hi)
    cv.outline(INK)
    return cv


def flag_icon():
    cv = Canvas(12, 16)
    cv.vline(2, 1, 15, hexc('#6a4a2a'))
    for y in range(2, 8):
        for x in range(3, 11 - (y - 2) // 2):
            cv.put(x, y, hexc('#e8443a') if (x + y) % 5 else hexc('#ff7a6a'))
    cv.outline(INK)
    return cv


def bug_icon():
    cv = Canvas(12, 12)
    cv.ellipse(6, 7, 4, 4, hexc('#6a3a2a'), lambda dx, dy: hexc('#9a5a3a') if dy < -0.3 else hexc('#6a3a2a'))
    cv.ellipse(6, 2.5, 2, 1.8, hexc('#3a2018'))
    for y in (5, 7, 9):
        cv.put(1, y, INK); cv.put(10, y, INK)
    cv.outline(INK)
    return cv


def book_icon():
    cv = Canvas(16, 14)
    cv.rect(1, 2, 14, 12, hexc('#8a3a2a'))
    cv.rect(2, 1, 7, 11, hexc('#f4ead0')); cv.rect(8, 1, 13, 11, hexc('#f4ead0'))
    cv.vline(7, 1, 12, hexc('#6a2a1a'))
    for y in (3, 5, 7, 9):
        cv.hline(3, 6, y, hexc('#b8a888')); cv.hline(9, 12, y, hexc('#b8a888'))
    cv.outline(INK)
    return cv


def lock_icon():
    cv = Canvas(12, 14)
    for a in range(0, 181, 10):
        r_ = math.radians(a)
        cv.put(round(6 + math.cos(r_) * 3), round(5 - math.sin(r_) * 3.5), hexc('#9aa0a8'))
    cv.rect(1, 6, 10, 12, hexc('#e0a030'))
    cv.rect(5, 8, 6, 10, hexc('#5a3a10'))
    cv.outline(INK)
    return cv


HAND = [
    "....##..........",
    "...#WW#.........",
    "...#WW#.........",
    "...#WW#.........",
    "...#WW###.......",
    "...#WW#WW##.....",
    "...#WW#WW#W##...",
    ".###WW#WW#W#W#..",
    "#WW#WWWWWWWWWS#.",
    "#WWWWWWWWWWWWS#.",
    ".#WWWWWWWWWWWS#.",
    "..#WWWWWWWWWWS#.",
    "..#WWWWWWWWWS#..",
    "...#WWWWWWWWS#..",
    "....#WWWWWWS#...",
    "....#WWWWWWS#...",
    "....#########...",
]


def hand_icon():
    """Pointing-hand cursor used by the demo autopilot."""
    cv = Canvas(16, 17)
    pal = {'#': INK, 'W': hexc('#fff4dc'), 'S': hexc('#e0c49a')}
    for y, row in enumerate(HAND):
        for x, ch in enumerate(row):
            if ch in pal:
                cv.put(x, y, pal[ch])
    return cv


def ring_fx():
    cv = Canvas(20, 20)
    for a in range(0, 360, 4):
        r_ = math.radians(a)
        for rr in (8.0, 8.8):
            cv.put(round(9.5 + math.cos(r_) * rr), round(9.5 + math.sin(r_) * rr), hexc('#ffe9a0'))
    return cv


# ------------------------------------------------------------------------------- 9-slice panels
def panel(kind):
    cv = Canvas(24, 24)
    if kind == 'wood':
        base, hi, dk, edge = hexc('#9a6a3e'), hexc('#c08a54'), hexc('#6e4826'), hexc('#3e2614')
        cv.rect(0, 0, 23, 23, edge)
        cv.rect(1, 1, 22, 22, dk)
        cv.rect(2, 2, 21, 21, base)
        for y in range(4, 20, 4):
            cv.hline(3, 20, y, shade(base, 0.86))
        cv.hline(2, 21, 2, hi); cv.vline(2, 2, 21, hi)
        cv.rect(4, 4, 19, 19, base)
        cv.rect(5, 5, 18, 18, hexc('#5a3a20'))
        cv.rect(6, 6, 17, 17, hexc('#4a2e18'))
        for (x, y) in ((3, 3), (20, 3), (3, 20), (20, 20)):
            cv.put(x, y, hexc('#e0c080'))
    elif kind == 'paper':
        base, edge, dk = hexc('#f6ead0'), hexc('#5a3a20'), hexc('#d8c49a')
        cv.rect(0, 0, 23, 23, edge)
        cv.rect(1, 1, 22, 22, hexc('#b08850'))
        cv.rect(3, 3, 20, 20, base)
        cv.hline(3, 20, 20, dk); cv.vline(20, 3, 20, dk)
        cv.rect(2, 2, 2, 21, hexc('#e8d4a8'))
    elif kind == 'card':
        base, hi, dk, edge = hexc('#a8743f'), hexc('#d6a060'), hexc('#6e4826'), hexc('#3e2614')
        cv.rect(0, 0, 23, 23, edge)
        cv.rect(1, 1, 22, 22, hi)
        cv.rect(2, 2, 21, 21, dk)
        cv.rect(3, 3, 20, 20, hexc('#5e3e24'))
        cv.rect(4, 4, 19, 19, hexc('#e8d6a8'))
        cv.rect(5, 5, 18, 18, hexc('#f4e6c2'))
    elif kind in ('btn_green', 'btn_red', 'btn_gold', 'btn_blue'):
        cols = {'btn_green': ('#58b04a', '#8fdc6a', '#3a7a30'), 'btn_red': ('#d0463a', '#f08a6a', '#8a2a22'),
                'btn_gold': ('#e0a832', '#ffd77a', '#9a6a1a'), 'btn_blue': ('#4a8ad0', '#8ac0f0', '#2a5a8a')}[kind]
        base, hi, dk = hexc(cols[0]), hexc(cols[1]), hexc(cols[2])
        cv.rect(0, 0, 23, 23, INK)
        cv.rect(1, 1, 22, 22, dk)
        cv.rect(1, 1, 22, 19, base)
        cv.hline(2, 21, 2, hi); cv.hline(2, 21, 3, hi)
        cv.vline(1, 2, 19, hi)
    elif kind == 'bar_bg':
        cv.rect(0, 0, 23, 23, INK)
        cv.rect(1, 1, 22, 22, hexc('#3a2a1e'))
        cv.hline(1, 22, 1, hexc('#24180f'))
    elif kind == 'bar_fill':
        cv.rect(0, 0, 23, 23, hexc('#7ac84a'))
        cv.rect(0, 0, 23, 6, hexc('#b8f08a'))
        cv.rect(0, 18, 23, 23, hexc('#4e9a32'))
    elif kind == 'tile_hl':
        for y in range(24):
            for x in range(24):
                if x < 2 or y < 2 or x > 21 or y > 21:
                    cv.put(x, y, (255, 255, 200, 230))
                else:
                    cv.put(x, y, (255, 255, 200, 50))
    elif kind == 'shadow':
        cv = Canvas(24, 8)
        cv.ellipse(12, 4, 11, 3.5, (20, 30, 20, 90))
    return cv


def white():
    cv = Canvas(4, 4)
    cv.rect(0, 0, 3, 3, (255, 255, 255, 255))
    return cv


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for name, fn in (('rice', rice), ('corn', corn), ('cabbage', cabbage), ('chili', chili)):
        for st in (0, 1, 2, 3, 'dead'):
            save(fn(st), f'crop_{name}_{st}')
    for f in range(2):
        save(aphid(f), f'pest_aphid_{f}')
        save(armyworm(f), f'pest_armyworm_{f}')
        save(rat(f), f'pest_rat_{f}')
    for f in range(3):
        save(ladybug(f), f'ally_ladybug_{f}')
        save(duck(f), f'ally_duck_{f}')
        save(puff(f), f'fx_puff_{f}')
    save(web(), 'fx_web')
    save(feather(), 'fx_feather')
    save(chomp(), 'fx_chomp')
    save(grain_icon(), 'icon_grain')
    save(heart_icon(True), 'icon_heart')
    save(heart_icon(False), 'icon_heart_empty')
    save(flag_icon(), 'icon_flag')
    save(bug_icon(), 'icon_bug')
    save(book_icon(), 'icon_book')
    save(lock_icon(), 'icon_lock')
    save(hand_icon(), 'icon_hand')
    save(ring_fx(), 'fx_ring')
    for k in ('wood', 'paper', 'card', 'btn_green', 'btn_red', 'btn_gold', 'btn_blue', 'bar_bg', 'bar_fill', 'tile_hl', 'shadow'):
        save(panel(k), f'ui_{k}')
    save(white(), 'ui_white')
    print('sprites written to', OUT)
