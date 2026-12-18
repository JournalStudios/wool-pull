"""Previews of the "not enough coins" toast that rises from the bottom (developer, 2026-12-18: the red line over the
buy button "acha nahi"). Writes Tools/ui_themes/toast/*.png on a screenshot of the buy panel; nothing in the game changes.
Run: python Tools/ui_themes/toast_previews.py"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
import yarn_ui as Y  # noqa: E402

HERE = os.path.dirname(__file__)
ROOT = os.path.join(HERE, "..", "..")
OUT = os.path.join(HERE, "toast")
FONT = os.path.join(ROOT, "Assets/Game/Art/Fonts/LilitaOne-Regular.ttf")
COIN = os.path.join(ROOT, "Assets/Game/Art/UI/Coin/st_coin_bar_icon.png")
NAVY_INK = (15, 26, 51)


def plate(w, h, radius, fill, stitch=None, rim=None, opacity=1.0):
    s = 4
    m = Image.new("L", (w * s, h * s), 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, w * s - 1, h * s - 1), radius=radius * s, fill=255)
    a = np.asarray(m.resize((w, h), Image.LANCZOS), np.float32) / 255
    img = np.dstack([np.ones((h, w, 3), np.float32) * np.array(fill, np.float32) / 255, a * opacity])
    if rim:
        inner = Image.new("L", (w * s, h * s), 0)
        ImageDraw.Draw(inner).rounded_rectangle((rim[0] * s, rim[0] * s, (w - rim[0]) * s - 1, (h - rim[0]) * s - 1), radius=max(1, radius - rim[0]) * s, fill=255)
        ia = np.asarray(inner.resize((w, h), Image.LANCZOS), np.float32)[..., None] / 255
        img[..., :3] = img[..., :3] * ia + np.array(rim[1], np.float32) / 255 * (1 - ia)
    if stitch:
        Y.stitches(img, stitch[0], 12, 8, 3, colour=stitch[1], alpha=stitch[2], solid=0.3)
    return Image.fromarray((np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA")


def toast(kind):
    w, h = 640, 128
    if kind == "A":     # navy bar like the timer bar / HUD pills
        p = plate(w, h, 10, (33, 58, 92), stitch=(9, (0x9F, 0xB2, 0xD6), 0.75))
        ink, out, sub = (255, 255, 255), NAVY_INK, (200, 214, 238)
    elif kind == "B":   # cream bubble like the booster toast (no tail), navy rim
        p = plate(w, h, 22, (250, 243, 229), stitch=(14, (165, 178, 214), 0.9), rim=(7, (52, 84, 170)))
        ink, out, sub = (30, 47, 90), None, (43, 58, 94)
    elif kind == "C":   # warning red bar
        p = plate(w, h, 10, (196, 48, 58), stitch=(9, (255, 200, 200), 0.6))
        ink, out, sub = (255, 255, 255), (90, 14, 22), (255, 226, 226)
    else:               # D: navy snackbar, wider, low on the screen
        w = 900
        p = plate(w, h, 10, (33, 58, 92), stitch=(9, (0x9F, 0xB2, 0xD6), 0.75))
        ink, out, sub = (255, 255, 255), NAVY_INK, (200, 214, 238)
    coin = Image.open(COIN).convert("RGBA").resize((92, 94), Image.LANCZOS)
    p.alpha_composite(coin, (22, (h - 94) // 2))
    d = ImageDraw.Draw(p)
    big = ImageFont.truetype(FONT, 50)
    small = ImageFont.truetype(FONT, 32)
    cx = 22 + 92 + (w - 22 - 92) // 2
    d.text((cx, 48), "NOT ENOUGH COINS!", font=big, fill=ink, anchor="mm", stroke_width=5 if out else 0, stroke_fill=out)
    d.text((cx, 94), "Win levels to earn more", font=small, fill=sub, anchor="mm")
    return p


PLACES = {"A": 1905, "B": 1905, "C": 1905, "D": 2150}  # toast centre y on the 1080x2340 screen (panel ends ~1790)


def main():
    base = Image.open(os.path.join(OUT, "_base_buy_panel.png")).convert("RGBA")
    shots = []
    for kind, y in PLACES.items():
        shot = base.copy()
        t = toast(kind)
        # ghost of where it starts (below the screen edge) + an arrow: it rises from the bottom
        ghost = t.copy()
        ghost.putalpha(ghost.getchannel("A").point(lambda v: v * 0.25))
        shot.alpha_composite(ghost, ((1080 - t.width) // 2, 2340 - t.height // 3))
        d = ImageDraw.Draw(shot)
        d.line((1080 - 70, 2300, 1080 - 70, y + 70), fill=(255, 220, 90, 255), width=8)
        d.polygon([(1080 - 92, y + 92), (1080 - 48, y + 92), (1080 - 70, y + 55)], fill=(255, 220, 90, 255))
        shot.alpha_composite(t, ((1080 - t.width) // 2, y - t.height // 2))
        shot.save(os.path.join(OUT, kind + ".png"))
        shots.append((kind, shot))
    sheet = Image.new("RGBA", (540 * 4 + 50, 1170 + 50), (200, 196, 192, 255))
    d = ImageDraw.Draw(sheet)
    for i, (kind, shot) in enumerate(shots):
        sheet.alpha_composite(shot.resize((540, 1170), Image.LANCZOS), (10 + i * 550, 40))
        d.text((10 + i * 550, 8), kind, fill=(20, 30, 60), font=ImageFont.truetype(FONT, 28))
    sheet.save(os.path.join(OUT, "all_toasts.png"))
    crops = Image.new("RGBA", (1080, 4 * 300), (200, 196, 192, 255))
    for i, (kind, shot) in enumerate(shots):
        y = PLACES[kind]
        crops.alpha_composite(shot.crop((0, y - 150, 1080, y + 150)), (0, i * 300))
    crops.save(os.path.join(OUT, "all_toasts_close.png"))


if __name__ == "__main__":
    main()
