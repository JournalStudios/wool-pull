"""Previews of the Out of Lives timer bar without an outline, as a rectangle (developer, 2026-12-18).
Writes Tools/ui_themes/timer/*.png; nothing in the game changes. Run: python Tools/ui_themes/timer_previews.py"""
import os
import sys

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
import yarn_ui as Y  # noqa: E402

HERE = os.path.dirname(__file__)
ROOT = os.path.join(HERE, "..", "..")
OUT = os.path.join(HERE, "timer")
W, H = 270, 92


def rect_mask(w, h, radius, s=4):
    """Anti-aliased rectangle (radius 0 = sharp corners)."""
    im = Image.new("L", (w * s, h * s), 0)
    ImageDraw.Draw(im).rounded_rectangle((0, 0, w * s - 1, h * s - 1), radius=radius * s, fill=255)
    return np.asarray(im.resize((w, h), Image.LANCZOS), np.float32) / 255


def bar(radius, stitch=True, shade=0.0, knit=0.0, fill=None, opacity=Y.PILL_OPACITY):
    a = rect_mask(W, H, radius)
    col = np.array(fill if fill is not None else Y.PILL_FILL, np.float32)
    rgb = np.ones((H, W, 3), np.float32) * col
    if shade:
        y = np.linspace(1 + shade, 1 - shade, H)[:, None, None]
        rgb = rgb * y
    if knit:
        rgb = rgb * (1 + (Y.knit(W, H) - 0.45)[..., None] * knit * 2)
    img = np.dstack([np.clip(rgb, 0, 1), a * opacity])
    if stitch:
        Y.stitches(img, 9, 12, 9, 3, alpha=0.55, solid=0.3)
    return img


VARIANTS = {
    "A_sharp_stitch": dict(radius=0),
    "B_soft6_stitch": dict(radius=6),
    "C_soft6_knit_shade": dict(radius=6, shade=0.06, knit=0.08),
    "D_soft6_plain": dict(radius=6, stitch=False),
    "E_sharp_plain": dict(radius=0, stitch=False),
}


def mock(img):
    """The bar on the cream panel with the stopwatch and a white outlined time, at game size."""
    cream = tuple(int(c) for c in (243, 238, 233))
    canvas = Image.new("RGBA", (420, 150), cream + (255,))
    bar_im = Image.fromarray((np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA")
    canvas.alpha_composite(bar_im, (100, 29))
    watch = Image.open(os.path.join(ROOT, "Assets/Game/Art/UI/Lives/stopwatch.png")).convert("RGBA")
    canvas.alpha_composite(watch, (235 - 132 - 38, 75 - 47 - 2 - 0))
    font = ImageFont.truetype(os.path.join(ROOT, "Assets/Game/Art/Fonts/LilitaOne-Regular.ttf"), 52)
    d = ImageDraw.Draw(canvas)
    d.text((257, 75), "24:40", font=font, fill=(255, 255, 255), anchor="mm", stroke_width=5, stroke_fill=(15, 26, 51))
    return canvas


def main():
    os.makedirs(OUT, exist_ok=True)
    tiles = []
    for name, kw in VARIANTS.items():
        img = bar(**kw)
        Image.fromarray((np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").save(os.path.join(OUT, name + "_bar.png"))
        m = mock(img)
        m.save(os.path.join(OUT, name + ".png"))
        tiles.append((name, m))
    sheet = Image.new("RGBA", (420 * 2 + 30, (150 + 40) * 3 + 10), (210, 205, 200, 255))
    d = ImageDraw.Draw(sheet)
    for i, (name, m) in enumerate(tiles):
        x, y = 10 + (i % 2) * 430, 10 + (i // 2) * 190
        d.text((x, y), name, fill=(20, 30, 60))
        sheet.alpha_composite(m, (x, y + 18))
    sheet.save(os.path.join(OUT, "all_timer_bars.png"))


if __name__ == "__main__":
    main()
