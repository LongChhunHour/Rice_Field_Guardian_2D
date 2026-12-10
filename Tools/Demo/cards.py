"""Renders the demo's caption bands and title/end cards as 1920x1080 RGBA PNGs."""
import sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter

import os

FONT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Font", "PixelifySans-VariableFont_wght.ttf")
W, H = 1920, 1080
GAME = (128, 18, 1664, 936)            # x, y, w, h of the game picture inside the frame
BG = (24, 34, 22)
GOLD = (255, 214, 90)
CREAM = (255, 246, 220)
INK = (42, 26, 18)


def font(size, weight=700):
    f = ImageFont.truetype(FONT, size)
    try:
        f.set_variation_by_axes([weight])
    except Exception:
        pass
    return f


def outlined(d, xy, text, f, fill, outline=INK, width=4, anchor="mm"):
    d.text(xy, text, font=f, fill=fill, anchor=anchor, stroke_width=width, stroke_fill=outline)


def caption(path, title, sub=""):
    """Transparent frame: dark background around the game area plus a caption band."""
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    x, y, w, h = GAME
    d.rectangle([0, 0, W, y], fill=BG + (255,))
    d.rectangle([0, y + h, W, H], fill=BG + (255,))
    d.rectangle([0, 0, x, H], fill=BG + (255,))
    d.rectangle([x + w, 0, W, H], fill=BG + (255,))
    # thin gold frame around the game
    d.rectangle([x - 4, y - 4, x + w + 3, y + h + 3], outline=(120, 90, 40, 255), width=4)
    band_y = y + h + 10
    if sub:
        outlined(d, (W // 2, band_y + 42), title, font(44), GOLD)
        outlined(d, (W // 2, band_y + 92), sub, font(30, 500), CREAM, width=3)
    else:
        outlined(d, (W // 2, band_y + 62), title, font(48), GOLD)
    im.save(path)


def card(path, bg_frame, lines, kicker=None):
    """Full-screen card over a blurred, darkened game frame."""
    base = Image.open(bg_frame).convert("RGB").resize((W, H)).filter(ImageFilter.GaussianBlur(10))
    shade = Image.new("RGB", (W, H), (12, 16, 10))
    im = Image.blend(base, shade, 0.62).convert("RGBA")
    d = ImageDraw.Draw(im)
    y = 330 if kicker else 380
    if kicker:
        outlined(d, (W // 2, 250), kicker, font(40, 600), CREAM, width=3)
    for text, size, colour in lines:
        outlined(d, (W // 2, y), text, font(size), colour, width=max(3, size // 14))
        y += int(size * 1.35)
    im.save(path)


if __name__ == "__main__":
    import json
    spec = json.load(open(sys.argv[1], encoding="utf-8"))
    for c in spec["captions"]:
        caption(c["path"], c["title"], c.get("sub", ""))
    for c in spec["cards"]:
        card(c["path"], c["bg"], [(t, s, tuple(col)) for t, s, col in c["lines"]], c.get("kicker"))
    print("rendered", len(spec["captions"]), "captions,", len(spec["cards"]), "cards")
