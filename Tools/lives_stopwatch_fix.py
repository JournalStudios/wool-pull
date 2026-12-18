"""Cleans Sand Truck's stopwatch (Tools/lives_source/stopwatch.png): its right orange button was cut off and an orange
smear stuck out on the right edge. The silhouette is symmetric about the crown (x = 62 in the 126 px source), so the
right button is rebuilt as the mirror of the left one (behind the blue body) and anything outside the mirrored outline
is removed. Its soft edge was also tinted orange-brown all round (left over from the cut-out), so the edge pixels take the
colour of the solid part next to them (blue by the body, orange by the buttons) and the faint glow is trimmed; the small
game copy gets a light sharpen so it stays crisp at 76 px.
Writes Tools/lives_source/stopwatch_clean.png; the game copy (Art/UI/Lives/stopwatch.png) is scaled from it.
Run: python Tools/lives_stopwatch_fix.py"""
import cv2
import numpy as np
from PIL import Image, ImageFilter

AXIS2 = 124          # x' = AXIS2 - x mirrors around x = 62
BUTTON = (76, 22, 126, 66)   # right button box (x0, y0, x1, y1)


def is_body(p):
    r, g, b, a = p
    return a > 200 and not (r > 170 and b < 130)   # blue rim / white face / hand: in front of the button


def main():
    src = Image.open("Tools/lives_source/stopwatch.png").convert("RGBA")
    w, h = src.size
    sp = src.load()
    out = src.copy()
    op = out.load()
    for y in range(h):
        for x in range(AXIS2 // 2 + 1, w):
            mx = AXIS2 - x
            m = sp[mx, y] if 0 <= mx < w else (0, 0, 0, 0)
            o = sp[x, y]
            x0, y0, x1, y1 = BUTTON
            if x0 <= x < x1 and y0 <= y < y1 and not is_body(o):
                op[x, y] = (m[0], m[1], m[2], m[3])
            else:
                op[x, y] = (o[0], o[1], o[2], min(o[3], m[3]))
    out = defringe(out)
    out.save("Tools/lives_source/stopwatch_clean.png")
    size = (76, round(h * 76 / w))
    small = out.resize(size, Image.LANCZOS)
    rgb = small.convert("RGB").filter(ImageFilter.UnsharpMask(radius=1.0, percent=70, threshold=1))
    rgb.putalpha(small.getchannel("A"))
    rgb.save("Assets/Game/Art/UI/Lives/stopwatch.png")


SOLID = 0.92      # alpha above this = the real paint
TRIM = (0.18, 0.80)  # alpha below 0.18 goes, 0.18..0.80 is stretched to 0..1: a tighter, cleaner edge


def defringe(im):
    """Edge pixels take the colour of the nearest solid paint (bleed outwards), then the faint halo is trimmed."""
    a = np.asarray(im, np.float32) / 255
    rgb, alpha = a[..., :3], a[..., 3]
    solid = (alpha > SOLID).astype(np.float32)
    fill = rgb * solid[..., None]
    weight = solid.copy()
    for r in (1, 2, 3, 5, 8):          # grow the solid colours outwards, nearest first
        k = 2 * r + 1
        f = cv2.blur(rgb * solid[..., None], (k, k))
        wgt = cv2.blur(solid, (k, k))
        take = (weight == 0) & (wgt > 1e-4)
        fill[take] = f[take] / wgt[take][..., None]
        weight[take] = 1
    edge = alpha <= SOLID
    rgb = np.where(edge[..., None], fill, rgb)
    alpha = np.where(edge, np.clip((alpha - TRIM[0]) / (TRIM[1] - TRIM[0]), 0, 1) * SOLID, alpha)
    return Image.fromarray((np.dstack([rgb, alpha]) * 255 + 0.5).astype(np.uint8), "RGBA")


if __name__ == "__main__":
    main()
