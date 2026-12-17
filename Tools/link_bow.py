"""Bow of the linked spools (baker's twine ribbon: cream with raspberry stripes, plum outline), drawn geometrically.
python Tools/link_bow.py  ->  Assets/Game/Art/Link/Bow.png (256 x 200, used on a small quad on each linked spool)"""
import numpy as np, cv2, os
from PIL import Image, ImageDraw

W, H, S = 256, 200, 4
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Game", "Art", "Link", "Bow.png")
PLUM, CREAM, RASP = (44, 10, 36), (255, 246, 230), (236, 52, 122)


def shape(draw):
    """Mask of one part of the bow, drawn 4x and scaled down: smooth edges."""
    im = Image.new("L", (W * S, H * S), 0)
    draw(ImageDraw.Draw(im), S)
    return np.asarray(im.resize((W, H), Image.LANCZOS)).astype(np.float32) / 255


def loop(side):
    def d(g, s):
        pts = []
        for t in np.linspace(0, 2 * np.pi, 90, endpoint=False):
            u, v = np.cos(t), np.sin(t)                    # u = +1 at the knot, -1 at the loop's round outer end
            pinch = 0.34 + 0.66 * ((1 - u) / 2) ** 0.7       # pinched at the knot, plump outside
            pts.append(((W / 2 + side * (62 - u * 56)) * s, (82 + v * 41 * pinch - (1 - u) * 6) * s))
        g.polygon(pts, fill=255)
    return d


def tail(side):
    def d(g, s):
        a, b = (W / 2 + side * 6, 96), (W / 2 + side * 58, 176)
        n = np.array([-(b[1] - a[1]), b[0] - a[0]], np.float32); n /= np.hypot(*n)
        w0, w1 = 13, 19
        tip = ((a[0] + b[0]) / 2 + (b[0] - a[0]) * 0.36, (a[1] + b[1]) / 2 + (b[1] - a[1]) * 0.36)   # the swallow-tail notch
        pts = [(a[0] + n[0] * w0, a[1] + n[1] * w0), (b[0] + n[0] * w1, b[1] + n[1] * w1), tip, (b[0] - n[0] * w1, b[1] - n[1] * w1), (a[0] - n[0] * w0, a[1] - n[1] * w0)]
        g.polygon([(x * s, y * s) for x, y in pts], fill=255)
    return d


def knot(g, s):
    g.rounded_rectangle(((W / 2 - 21) * s, 62 * s, (W / 2 + 21) * s, 108 * s), radius=15 * s, fill=255)


def over(dst, rgb, a):
    a = a[..., None]
    out = dst[..., 3:] * (1 - a) + a
    dst[..., :3] = np.where(out > 0, (dst[..., :3] * dst[..., 3:] * (1 - a) + np.array(rgb, np.float32) / 255 * a) / np.maximum(out, 1e-5), 0)
    dst[..., 3:] = out


def stripes(period, slant, phase=0.0):
    y, x = np.mgrid[0:H, 0:W].astype(np.float32)
    v = ((x + y * slant) / period + phase) % 1.0
    return np.clip((0.22 - np.abs(v - 0.5)) * period / 1.6 + 0.5, 0, 1)      # soft-edged bands


img = np.zeros((H, W, 4), np.float32)
parts = [(shape(tail(-1)), -0.9), (shape(tail(1)), 0.9), (shape(loop(-1)), 0.55), (shape(loop(1)), -0.55), (shape(knot), 0.0)]
ring = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (13, 13))
yy = np.linspace(0, 1, H)[:, None]
for mask, slant in parts:                                                    # back to front: tails, loops, knot
    over(img, PLUM, np.clip(cv2.GaussianBlur(cv2.dilate(mask, ring), (0, 0), 0.8), 0, 1))
    body = np.ones((H, W, 3), np.float32) * np.array(CREAM, np.float32) / 255
    band = stripes(40, slant)[..., None] if slant else np.zeros((H, W, 1), np.float32)
    body = body * (1 - band) + np.array(RASP, np.float32) / 255 * band
    body *= (1.06 - 0.20 * yy)[..., None]                                    # light from above
    a = mask[..., None]
    img[..., :3] = img[..., :3] * (1 - a) + np.clip(body, 0, 1) * a
img[..., :3] = np.where(img[..., 3:] > 0, img[..., :3], np.array(PLUM, np.float32) / 255)   # no pale fringe under the soft edge
Image.fromarray((np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").save(OUT)
print("written", os.path.abspath(OUT))
