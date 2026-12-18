"""
UI colour theme PREVIEWS (developer, 2026-12-18: "pink theme achi nahi, 10 colour combinations dikhao").
Nothing in the game changes: every theme's sprites are built by Tools/yarn_ui.py into its own folder (env: ACCENT_HUE,
ACCENT_SAT, ACCENT_VAL, CREAM, INSET), then pasted over real screenshots of the game (HUD, win screen, feature panel)
at the screen's UI scale. Text, icons and pictures that sit ON a themed sprite are kept from the screenshot.

  python Tools/ui_themes/make_previews.py
Writes Tools/ui_themes/previews/<n>_<name>.png (3 screens side by side) and all_themes.png.
"""
import os
import subprocess
import sys
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
BASE = os.path.join(ROOT, "Assets", "Game", "Art", "UI", "Yarn")
WORK = os.path.join(HERE, "sprites")
OUT = os.path.join(HERE, "previews")
SHOTS = os.path.join(HERE, "shots")
FONT = os.path.join(ROOT, "Assets", "Game", "Art", "Fonts", "LilitaOne-Regular.ttf")
SC = 1.104  # canvas scale on a 1080 x 2340 screen (reference 1080 x 1920, match 0.5)

# name, accent hue, saturation, value, panel cream tint, picture-box tint, one line on the idea
THEMES = [
    ("Current Raspberry", 338, 0.94, 1.00, "1.035,1.0,0.93", "1.07,0.90,1.04", "today's look, for comparison"),
]
THEMES += [  # approved by the senior UI/UX review (2026-12-18, two passes): no clash with HARD red-orange (12),
             # SUPER HARD violet (272), the green buttons, the gold stars / coins or the purple / yellow spools
    ("Ocean Blue", 205, 0.85, 0.90, "1.02,1.0,0.95", "0.83,1.10,1.29", ""),
    ("Royal Navy & Gold", 224, 0.75, 0.78, "1.05,1.0,0.88", "0.82,1.03,1.25", ""),
    ("Teal Lagoon", 184, 0.80, 0.80, "1.02,1.0,0.94", "0.80,1.12,1.20", ""),
    ("Caramel Wool", 32, 0.50, 0.62, "1.05,1.0,0.90", "1.05,1.0,0.92", ""),
    ("Chocolate & Cream", 30, 0.55, 0.42, "1.05,1.0,0.88", "1.06,0.99,0.90", ""),
    ("Petrol Blue", 192, 0.75, 0.58, "1.04,1.0,0.92", "0.80,1.12,1.20", ""),
    ("Charcoal Slate", 220, 0.18, 0.55, "1.04,1.0,0.92", "0.88,1.06,1.15", ""),
    ("Sage Moss", 100, 0.30, 0.60, "1.03,1.0,0.92", "0.92,1.06,0.96", ""),
    ("Burgundy Wine", 345, 0.60, 0.45, "1.04,1.0,0.92", "1.04,0.92,0.96", ""),
    ("Oatmeal Linen", 36, 0.20, 0.74, "1.03,1.0,0.94", "1.03,1.0,0.95", ""),
]


def build_sprites(i, theme):
    name, hue, sat, val, cream, inset, _ = theme
    folder = os.path.join(WORK, "%02d" % i)
    if i > 0 and os.path.exists(os.path.join(folder, "yarn_banner_win.png")):
        return folder
    if i == 0:
        return BASE
    env = dict(os.environ, ACCENT_HUE=str(hue), ACCENT_SAT=str(sat), ACCENT_VAL=str(val), CREAM=cream, INSET=inset)
    subprocess.run([sys.executable, os.path.join(ROOT, "Tools", "yarn_ui.py"), folder], env=env, check=True,
                   stdout=subprocess.DEVNULL)
    return folder


def sprite(folder, name):
    img = cv2.imread(os.path.join(folder, name + ".png"), cv2.IMREAD_UNCHANGED)
    return cv2.resize(img, None, fx=SC, fy=SC, interpolation=cv2.INTER_AREA).astype(np.float32)


def paste(dst, spr, x, y):
    h, w = spr.shape[:2]
    a = spr[..., 3:4] / 255.0
    dst[y:y + h, x:x + w] = dst[y:y + h, x:x + w] * (1 - a) + spr[..., :3] * a


def swap(shot, out, name, folder, x, y, old_name=None):
    """
    Paste the theme's sprite where today's sprite is. The screen may show that sprite darkened (under a popup's dim):
    the brightness / offset it was shown with is measured and given to the new sprite too. What was drawn ON the
    sprite (text, icons, pictures) is kept from the screenshot.
    """
    old = sprite(BASE, old_name or name)
    new = sprite(folder, name)
    h, w = old.shape[:2]
    region = shot[y:y + h, x:x + w].astype(np.float32)
    solid = old[..., 3] > 250
    gain = np.ones(3, np.float32)
    offset = np.zeros(3, np.float32)
    content = np.zeros((h, w), bool)
    for _ in range(2):
        use = solid & ~content
        for c in range(3):
            A = np.stack([old[..., c][use], np.ones(use.sum())], -1)
            (gain[c], offset[c]), *_ = np.linalg.lstsq(A, region[..., c][use], rcond=None)
        shown = old[..., :3] * gain + offset
        content = (np.abs(region - shown).max(-1) > 38) & solid
    a = old[..., 3:4] / 255.0
    expected = region * (1 - a) + (old[..., :3] * gain + offset) * a
    diff = np.abs(region - expected).max(-1)
    keep = ((diff > 38) & (old[..., 3] > 30)).astype(np.uint8)
    keep = cv2.morphologyEx(keep, cv2.MORPH_OPEN, np.ones((2, 2), np.uint8))
    keep = cv2.dilate(keep, np.ones((3, 3), np.uint8))
    keep = cv2.GaussianBlur(keep.astype(np.float32), (0, 0), 0.8)[..., None]
    recoloured = new.copy()
    recoloured[..., :3] = np.clip(new[..., :3] * gain + offset, 0, 255)
    paste(out, recoloured, x, y)
    out[y:y + h, x:x + w] = out[y:y + h, x:x + w] * (1 - keep) + region * keep


def hud(shot, out, folder, boxes=(233, 449, 666)):
    swap(shot, out, "yarn_level_bar", folder, 358, 93)
    swap(shot, out, "yarn_button_settings", folder, 914, 79)
    for x in boxes:
        swap(shot, out, "yarn_booster_box", folder, x, 2138)
        cx, cy = x + 90, 2138 + 91
        swap(shot, out, "yarn_booster_count", folder, int(cx + 54 * SC - 35), int(cy + 54 * SC - 35))


def screens(folder):
    hud_img = cv2.imread(os.path.join(SHOTS, "hud.png")).astype(np.float32)
    win = cv2.imread(os.path.join(SHOTS, "win.png")).astype(np.float32)
    intro = cv2.imread(os.path.join(SHOTS, "intro.png")).astype(np.float32)
    a, b, c = hud_img.copy(), win.copy(), intro.copy()
    hud(hud_img, a, folder)
    hud(win, b, folder, boxes=(233,))  # level 3: only Pick is unlocked (the others are grey locks)
    hud(intro, c, folder)
    swap(win, b, "yarn_banner_win", folder, 49, 410)
    swap(win, b, "yarn_coin_bar", folder, 30, 93)
    swap(intro, c, "yarn_panel_feature", folder, 72, 532)
    swap(intro, c, "yarn_banner_feature", folder, 49, 509)
    return [np.clip(s, 0, 255).astype(np.uint8) for s in (a, b, c)]


def card(i, theme, shots, scale=0.38):
    tiles = [cv2.resize(s, None, fx=scale, fy=scale, interpolation=cv2.INTER_AREA) for s in shots]
    h, w = tiles[0].shape[:2]
    gap = 14
    head = 70
    img = np.full((h + head + gap, 3 * w + 4 * gap, 3), 245, np.uint8)
    for k, t in enumerate(tiles):
        img[head:head + h, gap + k * (w + gap):gap + k * (w + gap) + w] = t
    pil = Image.fromarray(cv2.cvtColor(img, cv2.COLOR_BGR2RGB))
    d = ImageDraw.Draw(pil)
    font = ImageFont.truetype(FONT, 38)
    d.text((gap, 14), "%d. %s" % (i, theme[0]) if i else "0. %s  (today)" % theme[0], font=font, fill=(60, 30, 50))
    return pil


def main():
    os.makedirs(OUT, exist_ok=True)
    cards = []
    for i, theme in enumerate(THEMES):
        folder = build_sprites(i, theme)
        c = card(i, theme, screens(folder))
        c.save(os.path.join(OUT, "%02d_%s.png" % (i, theme[0].replace(" ", "_").replace("&", "and"))))
        cards.append(c)
        print("theme", i, theme[0])
    w, h = cards[0].size
    cols = 2
    rows = (len(cards) + cols - 1) // cols
    grid = Image.new("RGB", (cols * w, rows * h), (245, 245, 245))
    for k, c in enumerate(cards):
        grid.paste(c, ((k % cols) * w, (k // cols) * h))
    grid.save(os.path.join(OUT, "all_themes.png"))


if __name__ == "__main__":
    main()
