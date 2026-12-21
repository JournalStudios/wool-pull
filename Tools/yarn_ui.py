"""Yarn UI sprites: Sand Truck's UI pieces (Tools/ui_source) turned into this game's own "knitted" look.

What changes against Sand Truck: blue parts -> ACCENT colour, cold white panels -> warm cream, knit texture on the coloured
parts, a stitched (dashed thread) line inside every edge, yarn balls on the panels, own texts and icons.
Run:  python Tools/yarn_ui.py    (writes Assets/Game/Art/UI/Yarn, then re-import in Unity)
Colour change: edit ACCENT_HUE (degrees) and run again. Needs numpy, Pillow, opencv-python.
"""
import colorsys
import os
import sys
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Tools", "ui_source")
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "Assets", "Game", "Art", "UI", "Yarn")
FONT = os.path.join(ROOT, "Assets", "Game", "Art", "Fonts", "LilitaOne-Regular.ttf")

# "Royal Navy & Gold" (developer's pick 2026-12-18 from Tools/ui_themes previews; raspberry 338 / 0.94 / 1.0 before)
ACCENT_HUE = float(os.environ.get("ACCENT_HUE", 224))   # navy wool
SOURCE_HUE = 216.0                                       # Sand Truck blue
ACCENT_SAT = float(os.environ.get("ACCENT_SAT", 0.88))   # design review: deeper royal (#3A5BB0) instead of lavender-ish
ACCENT_VAL = float(os.environ.get("ACCENT_VAL", 0.74))   # < 1 = a deeper, darker accent


def _rgb_env(name, default):
    value = os.environ.get(name)
    return np.array([float(v) for v in value.split(",")]) if value else np.array(default)


CREAM = _rgb_env("CREAM", [1.01, 1.0, 0.975])           # warm white panels (developer 2026-12-18: cream 1.05/1.0/0.88 too strong, soft ivory 1.03/1.0/0.94 not liked)
INSET = _rgb_env("INSET", [1.1828, 1.1724, 1.0460])     # warm sand picture boxes #DCCCB6 - a darker shade of the cream
# (developer 2026-12-18: the sky blue 0.88/1.13/1.48 "buht bura"; senior designer + artist pick B of
# Tools/ui_themes/inset_previews.py, 3 % deeper). Multiplies the sunk box's base colour (186, 174, 174).
THREAD = (255, 246, 226)
TEXT_OUTLINE = (15, 26, 51, 255)   # dark outline of the white titles drawn into sprites (navy-black; plum (35, 8, 24) before)
BUBBLE_SHADOW = (14, 20, 40)       # toast / tip bubble drop shadow (plum (30, 14, 46) before)
PILL_OPACITY = float(os.environ.get("PILL_OPACITY", 0.95))  # the pill's middle: nearly solid, so it looks the same on any background
# (the panels' seam colour is PANEL_STITCH below; raspberry era: (226, 150, 176))
# the toast / tip bubbles' knitted rim follows the accent too (raspberry = (240, 52, 128))
BUBBLE_RIM = tuple(int(round(c * 255)) for c in colorsys.hsv_to_rgb(((ACCENT_HUE - 2.3) % 360) / 360,
                                                                   min(1.0, 0.783 * ACCENT_SAT / 0.94), min(1.0, 0.941 * ACCENT_VAL)))
# the dark middle of the level pill / coin bar: a deep shade of the accent (raspberry = plum (0.36, 0.13, 0.25)),
# or PILL_FILL="r,g,b" (0-1) to set it directly
PILL_FILL = tuple(_rgb_env("PILL_FILL", colorsys.hsv_to_rgb(((ACCENT_HUE - 9) % 360) / 360, 0.64, 0.36)))
# the cream panels' seam: warm sand #BCA78D, one step darker than the boxes (was a pale accent blue until 2026-12-18)
PANEL_STITCH = (0xBC, 0xA7, 0x8D)
# the toast / coach bubbles keep the pale accent seam: their rim is royal blue
BUBBLE_STITCH = tuple(int(round(c * 255)) for c in colorsys.hsv_to_rgb(((ACCENT_HUE + 1.5) % 360) / 360, 0.3363, 0.8863))
if os.environ.get("PANEL_STITCH"):                        # "r,g,b" 0-255: the panels' seam in another colour
    PANEL_STITCH = tuple(int(v) for v in os.environ["PANEL_STITCH"].split(","))


# ------------------------------------------------------------------ helpers

def load(name):
    return np.asarray(Image.open(os.path.join(SRC, name + ".png")).convert("RGBA")).astype(np.float32) / 255


def save(img, name, size=None):
    im = Image.fromarray((np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA")
    if size:
        im = im.resize(size, Image.LANCZOS)
    im.save(os.path.join(OUT, name + ".png"))


def over(dst, src, x, y):
    """Alpha-composites src onto dst (both straight alpha, float)."""
    h, w = src.shape[:2]
    x0, y0, x1, y1 = max(x, 0), max(y, 0), min(x + w, dst.shape[1]), min(y + h, dst.shape[0])
    s, d = src[y0 - y:y1 - y, x0 - x:x1 - x], dst[y0:y1, x0:x1]
    sa, da = s[..., 3:], d[..., 3:]
    a = sa + da * (1 - sa)
    d[..., :3] = np.where(a > 0, (s[..., :3] * sa + d[..., :3] * da * (1 - sa)) / np.maximum(a, 1e-5), 0)
    d[..., 3:] = a


def knit(w, h, cell=26):
    """Rows of V stitches, 0 (groove) .. 1 (top of the yarn)."""
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    u = (x / cell) % 1.0
    v = y / (cell * 0.72) + np.abs(u - 0.5) * 1.15
    return (0.5 + 0.5 * np.cos(2 * np.pi * v)) * np.clip(1 - np.abs(np.abs(u - 0.5) - 0.25) * 3.2, 0.25, 1)


def recolour(img, texture=0.10):
    """Blue -> accent (with a faint knit in it), cold greys / whites -> warm ones. Alpha and shading stay."""
    rgb = np.clip(img[..., :3], 0, 1).astype(np.float32)
    hsv = cv2.cvtColor(rgb, cv2.COLOR_RGB2HSV)
    blue = np.clip((hsv[..., 1] - 0.22) / 0.16, 0, 1) * ((hsv[..., 0] > 180) & (hsv[..., 0] < 262))
    shifted = hsv.copy()
    shifted[..., 0] = (ACCENT_HUE + (hsv[..., 0] - SOURCE_HUE) * 0.45) % 360
    shifted[..., 1] = np.clip(hsv[..., 1] * ACCENT_SAT, 0, 1)
    shifted[..., 2] = np.clip(hsv[..., 2] * ACCENT_VAL, 0, 1)
    accent = cv2.cvtColor(shifted, cv2.COLOR_HSV2RGB)
    if texture > 0:
        accent = accent * (1 + (knit(img.shape[1], img.shape[0]) - 0.45)[..., None] * texture * 2)
    cold = ((hsv[..., 1] <= 0.4) & (hsv[..., 0] > 190) & (hsv[..., 0] < 275)).astype(np.float32)
    grey = hsv[..., 2:3]
    warm = np.clip(grey * CREAM * (1 - hsv[..., 1:2] * np.array([0.12, 0.42, 0.30])), 0, 1)
    out = rgb * (1 - cold[..., None]) + warm * cold[..., None]
    out = out * (1 - blue[..., None]) + accent * blue[..., None]
    return np.dstack([out, img[..., 3]])


def tint(img, hue, sat=1.0, val=1.0):
    """Turns the raspberry parts of a finished sprite into another colour (HARD = red-orange, SUPER HARD = violet); the rest stays."""
    hsv = cv2.cvtColor(np.clip(img[..., :3], 0, 1).astype(np.float32), cv2.COLOR_RGB2HSV)
    away = np.abs(((hsv[..., 0] - ACCENT_HUE + 180) % 360) - 180)
    mask = (np.clip((45 - away) / 15, 0, 1) * np.clip((hsv[..., 1] - 0.2) / 0.15, 0, 1))[..., None]
    turned = hsv.copy()
    turned[..., 0] = hue
    turned[..., 1] = np.clip(hsv[..., 1] * sat, 0, 1)
    turned[..., 2] = np.clip(hsv[..., 2] * val, 0, 1)
    out = img.copy()
    out[..., :3] = img[..., :3] * (1 - mask) + cv2.cvtColor(turned, cv2.COLOR_HSV2RGB) * mask
    return out


def stitches(img, inset, dash=20, gap=13, width=5, box=None, colour=THREAD, alpha=0.95, solid=0.85, shape=None):
    """Dashed thread that follows the shape's edge at 'inset' pixels. box = (x0, y0, x1, y1) limits it to one part.
    shape = a mask of the part to sew (default: every solid pixel) - for a part cut out of a bigger picture."""
    h, w = img.shape[:2]
    mask = (img[..., 3] > solid).astype(np.uint8) if shape is None else shape.astype(np.uint8)
    if box:
        keep = np.zeros_like(mask)
        keep[box[1]:box[3], box[0]:box[2]] = 1
        mask *= keep
    # holes inside the shape (see-through pixels) must not bend the thread
    outside, _ = cv2.findContours(mask, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    cv2.drawContours(mask, outside, -1, 1, cv2.FILLED)
    dist = cv2.distanceTransform(cv2.copyMakeBorder(mask, 1, 1, 1, 1, cv2.BORDER_CONSTANT), cv2.DIST_L2, 5)[1:-1, 1:-1]
    inner = cv2.GaussianBlur((dist >= inset).astype(np.float32), (0, 0), 2.5)
    contours, _ = cv2.findContours((inner > 0.5).astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    if not contours:
        return
    pts = max(contours, key=len)[:, 0].astype(np.float32)
    k = 9
    pad = np.vstack([pts[-k:], pts, pts[:k]])
    pts = np.stack([np.convolve(pad[:, i], np.ones(2 * k + 1) / (2 * k + 1), "valid") for i in (0, 1)], 1)
    seg = np.hypot(*np.diff(np.vstack([pts, pts[:1]]), axis=0).T)
    along = np.concatenate([[0], np.cumsum(seg)])
    total = along[-1]
    count = max(4, int(round(total / (dash + gap))))
    step = total / count
    s = 4
    layer = Image.new("L", (w * s, h * s), 0)
    draw = ImageDraw.Draw(layer)
    loop = np.vstack([pts, pts[:1]])
    for i in range(count):
        t = np.linspace(i * step, i * step + dash, 8)
        line = [(float(np.interp(v % total, along, loop[:, 0]) + 0.5) * s, float(np.interp(v % total, along, loop[:, 1]) + 0.5) * s) for v in t]
        draw.line(line, fill=255, width=width * s, joint="curve")
        for p in (line[0], line[-1]):
            r = width * s / 2
            draw.ellipse((p[0] - r, p[1] - r, p[0] + r, p[1] + r), fill=255)
    a = np.asarray(layer.resize((w, h), Image.LANCZOS)).astype(np.float32) / 255
    shadow = np.roll(a, 2, axis=0)
    over(img, np.dstack([np.zeros((h, w, 3)), shadow * 0.28]).astype(np.float32), 0, 0)
    over(img, np.dstack([np.ones((h, w, 3)) * np.array(colour) / 255, a * alpha]).astype(np.float32), 0, 0)


def slice9(tile, w, h, m):
    """Stretches the middle of a tile, keeps its corners. m = (left, top, right, bottom)."""
    th, tw = tile.shape[:2]
    xs = np.concatenate([np.arange(m[0]), np.linspace(m[0], tw - m[2] - 1, w - m[0] - m[2]), np.arange(tw - m[2], tw)]).round().astype(int)
    ys = np.concatenate([np.arange(m[1]), np.linspace(m[1], th - m[3] - 1, h - m[1] - m[3]), np.arange(th - m[3], th)]).round().astype(int)
    return tile[ys][:, xs].copy()


def text(word, size, spacing=0):
    """White Lilita One with a thick black outline and a short drop, like Sand Truck's titles."""
    s = 3
    font = ImageFont.truetype(FONT, size * s)
    stroke = int(size * 0.075 * s)
    box = font.getbbox(word, stroke_width=stroke)
    w, h = box[2] - box[0] + 8 * s, box[3] - box[1] + 16 * s
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    o = (4 * s - box[0], 4 * s - box[1])
    d.text((o[0], o[1] + 5 * s), word, font=font, fill=TEXT_OUTLINE, stroke_width=stroke, stroke_fill=TEXT_OUTLINE)
    d.text(o, word, font=font, fill=(255, 255, 255, 255), stroke_width=stroke, stroke_fill=TEXT_OUTLINE)
    im = im.resize((w // s, h // s), Image.LANCZOS)
    return np.asarray(im).astype(np.float32) / 255


def yarn_ball(size, hue, outline=True):
    """A wound ball of wool with a loose tail, drawn big and scaled down."""
    n = size * 3
    y, x = np.mgrid[0:n, 0:n].astype(np.float32)
    c, r = n * 0.46, n * 0.36
    dx, dy = (x - c) / r, (y - c) / r
    d = np.hypot(dx, dy)
    z = np.sqrt(np.clip(1 - d * d, 0, 1))
    shade = np.clip(0.62 + 0.42 * (-dx * 0.45 - dy * 0.6 + z * 0.65), 0.35, 1.12)
    wound = np.zeros((n, n), np.float32)
    # three bundles of parallel strands, each lying over the previous one
    for ang, shift, half, freq in ((0.35, 0.0, 2.0, 13), (-0.75, 0.16, 0.50, 13), (1.35, -0.28, 0.36, 13)):
        u = dx * np.cos(ang) + dy * np.sin(ang)
        v = -dx * np.sin(ang) + dy * np.cos(ang)
        band = v - shift + (u * u) * 0.30 * (1 if shift >= 0 else -1)
        inside = np.abs(band) < half
        strand = 0.5 + 0.5 * np.cos(band * freq * np.pi)
        edge = np.clip((half - np.abs(band)) / 0.05, 0, 1)
        wound = np.where(inside, (0.45 + 0.55 * strand) * (0.55 + 0.45 * edge), wound)
    hsv = np.zeros((n, n, 3), np.float32)
    hsv[..., 0] = hue
    hsv[..., 1] = np.clip(0.92 - 0.26 * wound * shade, 0, 1)
    hsv[..., 2] = np.clip((0.74 + 0.36 * wound) * (0.35 + 0.65 * shade), 0, 1)
    rgb = cv2.cvtColor(hsv, cv2.COLOR_HSV2RGB)
    alpha = np.clip((1 - d) * r / 2, 0, 1)
    img = np.zeros((n, n, 4), np.float32)
    tail = [(c + r * 0.25, c + r * 0.93), (c + r * 0.75, c + r * 1.18), (c + r * 1.15, c + r * 1.02), (c + r * 1.38, c + r * 1.24)]
    t = np.linspace(0, 1, 60)[:, None]
    p = [np.array(q, np.float32) for q in tail]
    curve = (1 - t) ** 3 * p[0] + 3 * (1 - t) ** 2 * t * p[1] + 3 * (1 - t) * t ** 2 * p[2] + t ** 3 * p[3]
    for width, colour in ((n * 0.075, (35, 8, 24, 255)), (n * 0.043, tuple(int(v * 255) for v in cv2.cvtColor(np.float32([[[hue, 0.66, 0.95]]]), cv2.COLOR_HSV2RGB)[0, 0]) + (255,))):
        im = Image.new("RGBA", (n, n), (0, 0, 0, 0))
        dr = ImageDraw.Draw(im)
        dr.line([tuple(q) for q in curve], fill=colour, width=int(width), joint="curve")
        for q in (curve[0], curve[-1]):
            dr.ellipse((q[0] - width / 2, q[1] - width / 2, q[0] + width / 2, q[1] + width / 2), fill=colour)
        over(img, np.asarray(im).astype(np.float32) / 255, 0, 0)
    if outline:
        ring = np.clip((1.085 - d) * r / 2, 0, 1)
        over(img, np.dstack([np.ones((n, n, 3)) * np.array([35, 8, 24]) / 255, ring]).astype(np.float32), 0, 0)
    over(img, np.dstack([rgb, alpha]), 0, 0)
    im = Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8), "RGBA").resize((size, size), Image.LANCZOS)
    return np.asarray(im).astype(np.float32) / 255


# ------------------------------------------------------------------ panels

PLATE_OVERLAP = 57      # the title plate sticks out this far above the panel body


def panel_parts():
    p = load("panel")
    top, row, bottom = p[PLATE_OVERLAP:215].copy(), p[600:601], p[800:1047].copy()
    top[:, 100:748] = top[:, 104:105]
    tile = np.vstack([top, np.repeat(row, 40, 0), bottom])
    inset = p[238:556, 98:752].copy()
    plate = p[0:172, 112:736].copy()
    plate[:, 62:562] = plate[:, 62:63]
    x = np.linspace(-1, 1, 500)[None, :, None]
    glow = np.clip(1 - x * x, 0, 1) * 0.09
    rows = np.clip(1 - ((np.arange(172) - 76) / 70.0) ** 2, 0, 1)[:, None, None]
    plate[:, 62:562, :3] = np.clip(plate[:, 62:562, :3] + glow * rows * (plate[:, 62:562, 2:3] > 0.5), 0, 1)
    return tile, inset, plate


def plate_face(img):
    """The coloured face of a title plate (no dark outline, no shadow, no cream around it), holes filled."""
    hsv = cv2.cvtColor(np.clip(img[..., :3], 0, 1).astype(np.float32), cv2.COLOR_RGB2HSV)
    face = ((img[..., 3] > 0.9) & (hsv[..., 1] > 0.35) & (hsv[..., 2] > 0.55)).astype(np.uint8)
    outside, _ = cv2.findContours(face, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    if outside:
        cv2.drawContours(face, [max(outside, key=cv2.contourArea)], -1, 1, cv2.FILLED)
    return face


def panel(name, height, insets, plate_width):
    tile, inset, plate = panel_parts()
    body = slice9(tile, 848, height, (110, 150, 110, 120))
    body = recolour(body, 0)
    stitches(body, 24, 22, 14, 5, box=(0, 0, 848, height - 11), colour=PANEL_STITCH, alpha=0.9)
    img = np.zeros((height + PLATE_OVERLAP, 848, 4), np.float32)
    over(img, body, 0, PLATE_OVERLAP)
    for x, y, w, h in insets:
        box = recolour(slice9(inset, w + 30, h + 30, (75, 75, 75, 75)), 0)
        dark = np.clip((0.77 - box[..., 2:3]) / 0.07, 0, 1)         # only the sunk part, not its light rim
        box[..., :3] *= 1 + dark * (INSET - 1)
        over(img, box, x - 15, y - 15)
    if plate_width:
        raw = slice9(plate, plate_width, 172, (70, 60, 70, 60))
        pl = recolour(raw, 0.11)
        # Sew along the pink face only: the cut-out also holds the panel's cream around the plate, which bent the
        # thread at the rounded ends (developer: "sahi rounded nahi").
        face = plate_face(pl)
        if face.sum() < face.size * 0.3:  # a very dark / grey accent: find the face on the untinted plate instead
            face = plate_face(raw)
        stitches(pl, 12, 20, 13, 5, shape=face)
        over(img, pl, (848 - plate_width) // 2, 0)
    save(img, name)


# ------------------------------------------------------------------ ribbon banner

def banner(name, word, size, hue=None, sat=1.0, val=1.0):
    b = load("banner_complete")
    h, w = b.shape[:2]
    ref_x, x0, x1 = 196, 200, 690

    def edges(x):
        y = np.where(b[:, x, 3] > 0.9)[0]
        return y.min(), y.max()

    xs = np.arange(x0, x1)
    tops = np.array([edges(x)[0] for x in xs], np.float32)
    bots = np.array([edges(x)[1] for x in xs], np.float32)
    fit = lambda v: np.polyval(np.polyfit(xs, v, 2), xs)
    tops, bots = fit(tops), fit(bots)
    t0, b0 = edges(ref_x)
    col, clean = b[:, ref_x].copy(), b.copy()
    yy = np.arange(h, dtype=np.float32)
    for i, x in enumerate(xs):
        src = np.interp(yy, [tops[i] - 8, tops[i], bots[i], bots[i] + 14], [t0 - 8, t0, b0, b0 + 14])
        for c in range(4):
            clean[:, x, c] = np.interp(src, yy, col[:, c])
        clean[(yy < tops[i] - 8) | (yy > bots[i] + 14), x, 3] = 0
        m = 1 + 0.07 * (1 - ((x - 445) / 250.0) ** 2)
        clean[:, x, :3] = np.clip(clean[:, x, :3] * m, 0, 1)
    img = recolour(clean, 0.11)
    # stitches along the top and bottom curve of the middle part
    curve_x = np.arange(118, 772)
    c_top, c_bot = np.polyval(np.polyfit(xs, tops, 2), curve_x) + 19, np.polyval(np.polyfit(xs, bots, 2), curve_x) - 23
    s = 4
    layer = Image.new("L", (w * s, h * s), 0)
    d = ImageDraw.Draw(layer)
    for line in (c_top, c_bot):
        for k in range(0, len(curve_x) - 20, 34):
            p = [((curve_x[k + j]) * s, line[k + j] * s) for j in range(0, 21, 4)]
            d.line(p, fill=255, width=5 * s, joint="curve")
            for q in (p[0], p[-1]):
                d.ellipse((q[0] - 2.5 * s, q[1] - 2.5 * s, q[0] + 2.5 * s, q[1] + 2.5 * s), fill=255)
    a = np.asarray(layer.resize((w, h), Image.LANCZOS)).astype(np.float32) / 255
    over(img, np.dstack([np.zeros((h, w, 3)), np.roll(a, 2, 0) * 0.28]).astype(np.float32), 0, 0)
    over(img, np.dstack([np.ones((h, w, 3)) * np.array(THREAD) / 255, a * 0.95]).astype(np.float32), 0, 0)
    # the word bends with the ribbon
    t = text(word, size)
    th, tw = t.shape[:2]
    left = (w - tw) // 2
    curve = np.polyfit(xs, (tops + bots) / 2, 2)
    mid = np.polyval(curve, np.arange(left, left + tw))
    bent = np.zeros((h, tw, 4), np.float32)
    ty = np.arange(h, dtype=np.float32)
    for x in range(tw):
        src = ty - (mid[x] - th / 2)
        for c in range(4):
            bent[:, x, c] = np.interp(src, np.arange(th), t[:, x, c], 0, 0)
    if hue is not None:
        img = tint(img, hue, sat, val)
    over(img, bent, left, 0)
    save(img, name)


# ------------------------------------------------------------------ small pieces

def bubble(name, w, h, tail):
    """Small speech bubble for toasts: cream wool patch, knitted raspberry rim, plum outline, tail in the middle pointing down."""
    s, pad = 4, 8
    mask = Image.new("L", (w * s, h * s), 0)
    d = ImageDraw.Draw(mask)
    bottom = h - tail - pad
    d.rounded_rectangle((pad * s, pad * s, (w - pad) * s, bottom * s), radius=44 * s, fill=255)
    d.polygon([((w / 2 - 26) * s, (bottom - 4) * s), ((w / 2 + 26) * s, (bottom - 4) * s), (w / 2 * s, (h - pad - 2) * s)], fill=255)
    shape = cv2.GaussianBlur(np.asarray(mask).astype(np.float32) / 255, (0, 0), 3 * s)       # rounds the tail's corners
    dist = cv2.distanceTransform((shape > 0.5).astype(np.uint8), cv2.DIST_L2, 5) / s
    layer = lambda inset: cv2.resize(np.clip((dist - inset) * s, 0, 1), (w, h), interpolation=cv2.INTER_AREA)[..., None]
    flat = lambda rgb: np.ones((h, w, 3), np.float32) * np.array(rgb, np.float32) / 255
    y = np.linspace(0, 1, h)[:, None, None]
    img = np.zeros((h, w, 4), np.float32)
    shadow = np.roll(cv2.GaussianBlur(layer(0)[..., 0], (0, 0), 3), 4, 0)[..., None] * 0.32
    over(img, np.dstack([flat(BUBBLE_SHADOW), shadow]).astype(np.float32), 0, 0)
    over(img, np.dstack([flat(TEXT_OUTLINE[:3]), layer(0)]).astype(np.float32), 0, 0)
    rim = flat(BUBBLE_RIM) * (1.08 - 0.26 * y) * (1 + (knit(w, h, 22)[..., None] - 0.45) * 0.22)
    over(img, np.dstack([rim, layer(4)]).astype(np.float32), 0, 0)
    over(img, np.dstack([flat((255, 246, 230)) * (1.0 - 0.05 * y), layer(12)]).astype(np.float32), 0, 0)
    stitches(img, 18, 13, 9, 3, box=(0, 0, w, bottom), colour=BUBBLE_STITCH, alpha=0.85)
    save(img, name)


def ring(name, size, width):
    """Soft cream ring: the ripple under the tutorial hand's fingertip."""
    s = 4
    y, x = np.mgrid[0:size * s, 0:size * s].astype(np.float32)
    r = np.hypot(x - size * s / 2 + 0.5, y - size * s / 2 + 0.5) / s
    a = np.clip(1 - np.abs(r - (size / 2 - width / 2 - 2)) / (width / 2), 0, 1) ** 0.7
    img = np.dstack([np.ones((size * s, size * s, 3), np.float32) * np.array([1.0, 0.96, 0.86], np.float32), a]).astype(np.float32)
    save(cv2.resize(img, (size, size), interpolation=cv2.INTER_AREA), name)


def sunburst(name, size, rays, width, colour, strength, alternate=1.0, power=1.25):
    """Win-screen light rays: clean wedges (sharp sides, a pixel of anti-aliasing) that fade smoothly toward the rim.
    width = share of each sector that is lit; alternate = brightness of every second ray."""
    y, x = np.mgrid[0:size, 0:size].astype(np.float32)
    dx, dy = x - size / 2 + 0.5, y - size / 2 + 0.5
    rad = np.hypot(dx, dy)
    sector = 2 * np.pi / rays
    turn = np.arctan2(dy, dx) / sector
    a = np.abs(turn - np.round(turn))
    edge = np.clip((width / 2 - a) * sector * rad / 1.4 + 0.5, 0, 1)
    k = np.clip(rad / (size / 2 - 2), 0, 1)
    fall = (1 - k) ** power * np.clip(k / 0.06, 0, 1)                 # no hard dot in the very middle
    level = np.where(np.round(turn).astype(int) % 2 == 0, 1.0, alternate)
    img = np.dstack([np.ones((size, size, 3), np.float32) * np.array(colour, np.float32) / 255, edge * fall * level * strength]).astype(np.float32)
    save(img, name)


def glow(name, size, colour, strength):
    """Soft round light that sits behind the win-screen spools (meant to be soft: it has no edge at all)."""
    y, x = np.mgrid[0:size, 0:size].astype(np.float32)
    k = np.clip(np.hypot(x - size / 2 + 0.5, y - size / 2 + 0.5) / (size / 2), 0, 1)
    a = (1 - k * k * (3 - 2 * k)) ** 1.6 * strength
    save(np.dstack([np.ones((size, size, 3), np.float32) * np.array(colour, np.float32) / 255, a]).astype(np.float32), name)


def confetti(name, cell=64):
    """Strip of 4 white party pieces (tinted in game): paper ribbon, pom-pom, star, curled streamer."""
    s = 4
    n = cell * s
    strip = Image.new("RGBA", (n * 4, n), (0, 0, 0, 0))
    d = ImageDraw.Draw(strip)
    d.rounded_rectangle((n * 0.27, n * 0.12, n * 0.73, n * 0.88), radius=n * 0.08, fill=(255, 255, 255, 255))
    d.polygon([(n * 0.27, n * 0.60), (n * 0.73, n * 0.38), (n * 0.73, n * 0.88), (n * 0.27, n * 0.88)], fill=(226, 226, 226, 255))
    d.rounded_rectangle((n * 0.27, n * 0.12, n * 0.73, n * 0.88), radius=n * 0.08, outline=(255, 255, 255, 255), width=2)
    d.ellipse((n * 1.14, n * 0.14, n * 1.86, n * 0.86), fill=(232, 232, 232, 255))
    d.ellipse((n * 1.16, n * 0.14, n * 1.80, n * 0.78), fill=(255, 255, 255, 255))
    cx, cy = n * 2.5, n * 0.53
    pts = []
    for i in range(10):
        ang = -np.pi / 2 + i * np.pi / 5
        rr = n * (0.40 if i % 2 == 0 else 0.19)
        pts.append((cx + np.cos(ang) * rr, cy + np.sin(ang) * rr))
    d.polygon(pts, fill=(255, 255, 255, 255))
    d.line(pts + pts[:2], fill=(255, 255, 255, 255), width=int(n * 0.06), joint="curve")
    t = np.linspace(0, 1, 160)
    curl = [(n * 3 + n * (0.5 + 0.20 * np.sin(v * 2 * np.pi * 1.25)), n * (0.10 + 0.80 * v)) for v in t]
    for q in curl:
        d.ellipse((q[0] - n * 0.075, q[1] - n * 0.075, q[0] + n * 0.075, q[1] + n * 0.075), fill=(255, 255, 255, 255))
    out = np.asarray(strip.resize((cell * 4, cell), Image.LANCZOS)).astype(np.float32) / 255
    out[..., :3] = np.where(out[..., 3:] > 0, out[..., :3], 1)           # white under the soft edge: no dark fringe when tinted
    save(out, name)


def corner_spool(name, source, hue=None, sat=1.0, val=1.0, tilt=0.0, size=170):
    """Full spool that peeks out at a popup's bottom corner (photo of our Spool prefab, plum outline, loose thread end).
    Colour grade so the three sit in one family with the UI's own accents (raspberry rim, teal / green buttons, gold stars):
    hue = new hue (teal is not in the game's palette), sat / val = multiply saturation / brightness."""
    pic = trimmed(source)
    if hue is not None or sat != 1.0 or val != 1.0:
        hsv = cv2.cvtColor(pic[..., :3], cv2.COLOR_RGB2HSV)
        if hue is not None:
            hsv[..., 0] = hue
        hsv[..., 1] = np.clip(hsv[..., 1] * sat, 0, 1)
        hsv[..., 2] = np.clip(hsv[..., 2] * val, 0, 1)
        pic = np.dstack([cv2.cvtColor(hsv, cv2.COLOR_HSV2RGB), pic[..., 3]]).astype(np.float32)
    pic = outlined(fit(pic, 128, 136), 4)
    if tilt:
        im = Image.fromarray((np.clip(pic, 0, 1) * 255).astype(np.uint8), "RGBA").rotate(tilt, Image.BICUBIC, expand=True)
        pic = np.asarray(im).astype(np.float32) / 255
    img = np.zeros((size, size, 4), np.float32)
    h, w = pic.shape[:2]
    x0, y0 = (size - w) // 2 - 8, (size - h) // 2 - 6
    yarn = np.float32([[[np.median(cv2.cvtColor(pic[..., :3], cv2.COLOR_RGB2HSV)[pic[..., 3] > 0.9][:, 0]), 0.62, 0.97]]])
    thread = tuple(int(v * 255) for v in cv2.cvtColor(yarn, cv2.COLOR_HSV2RGB)[0, 0]) + (255,)
    s = 3
    start, end = (x0 + w * 0.62, y0 + h * 0.80), (size - 9, size - 13)
    knots = [np.array(q, np.float32) * s for q in (start, (start[0] + 30, start[1] + 46), (end[0] - 34, end[1] - 30), end)]
    t = np.linspace(0, 1, 60)[:, None]
    curve = (1 - t) ** 3 * knots[0] + 3 * (1 - t) ** 2 * t * knots[1] + 3 * (1 - t) * t ** 2 * knots[2] + t ** 3 * knots[3]
    for width, colour in ((15 * s, (35, 8, 24, 255)), (8 * s, thread)):
        im = Image.new("RGBA", (size * s, size * s), (0, 0, 0, 0))
        dr = ImageDraw.Draw(im)
        for q in curve:                                                  # discs along the curve: a clean round thread
            dr.ellipse((q[0] - width / 2, q[1] - width / 2, q[0] + width / 2, q[1] + width / 2), fill=colour)
        over(img, np.asarray(im.resize((size, size), Image.LANCZOS)).astype(np.float32) / 255, 0, 0)
    over(img, pic, x0, y0)
    save(img, name)


def coin_sprite(img, size, outline, ss=4):
    """A coin render (Tools/coin_render.py, Blender) as a square UI sprite with the plum outline of the icons:
    outlined at 4x, then scaled down, so the edge stays smooth."""
    big = size * ss
    room = big - 2 * (outline * ss + 2)
    inner = fit(img, room, room)
    o = outlined(inner, int(round(outline * ss)))
    canvas = np.zeros((big, big, 4), np.float32)
    over(canvas, o, (big - o.shape[1]) // 2, (big - o.shape[0]) // 2)
    im = Image.fromarray((np.clip(canvas, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").resize((size, size), Image.LANCZOS)
    return np.asarray(im).astype(np.float32) / 255


def coin(name, size, outline):
    """The coin (icon view: turned a little so its thick rim shows)."""
    save(coin_sprite(trimmed("coin_icon"), size, outline), name)


def coin_spin(name, size, outline):
    """The coin turning round, one frame per coin_spin_NN render. All frames are cut by ONE common box (no jitter)."""
    frames = []
    i = 0
    while os.path.exists(os.path.join(SRC, "coin_spin_%02d.png" % i)):
        frames.append(load("coin_spin_%02d" % i))
        i += 1
    alpha = np.max([f[..., 3] for f in frames], 0)
    ys, xs = np.where(alpha > 0.02)
    box = (ys.min(), ys.max() + 1, xs.min(), xs.max() + 1)
    for i, f in enumerate(frames):
        save(coin_sprite(f[box[0]:box[1], box[2]:box[3]], size, outline), "%s_%02d" % (name, i))


def build():
    os.makedirs(OUT, exist_ok=True)
    pink, teal, yellow = ACCENT_HUE, 178, 44

    panel("yarn_panel_settings", 740, [(99, 225, 650, 220)], 560)
    panel("yarn_panel_fail", 990, [(99, 225, 650, 280)], 620)
    panel("yarn_panel_feature", 1100, [(79, 250, 690, 370)], 0)
    banner("yarn_banner_win", "WELL DONE!", 88)
    banner("yarn_banner_feature", "NEW FEATURE!", 80)
    banner("yarn_banner_booster", "NEW BOOSTER!", 80)
    banner("yarn_banner_buy", "GET MORE!", 84)                                     # buy panel (Canvas_BoosterBuy)
    banner("yarn_banner_lifelost", "LIFE LOST!", 84)                               # lives: Canvas_LifeLost (level failed)
    banner("yarn_banner_restart", "RESTART?", 84)                                  # lives: Canvas_LifeLost (confirm a restart)
    banner("yarn_banner_outoflives", "OUT OF LIVES!", 80)                          # lives: Canvas_OutOfLives
    banner("yarn_banner_hard", "HARD LEVEL!", 84, hue=12, sat=1.05)                 # warning red-orange
    banner("yarn_banner_super", "SUPER HARD!", 84, hue=272, sat=0.95, val=0.82)     # deep violet

    for name in ("green", "teal"):
        b = load("button_" + name)
        b = slice9(b, 542, 170, (60, 50, 60, 50))
        b[..., :3] *= 1 + (knit(542, 170, 30) - 0.45)[..., None] * 0.09 * (b[..., 1:2] > 0.3)
        stitches(b, 23, 20, 13, 4, colour=(255, 255, 240), alpha=0.75)
        save(b, "yarn_button_" + name)

    g = load("settings_button")
    # only the coloured button: Sand Truck's grey / white ring around it is cut away
    hsv = cv2.cvtColor(g[..., :3], cv2.COLOR_RGB2HSV)
    body = ((hsv[..., 1] > 0.5) & (g[..., 3] > 0.9)).astype(np.uint8)
    edge, _ = cv2.findContours(body, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    shape = np.zeros_like(body)
    cv2.drawContours(shape, [max(edge, key=len)], -1, 1, cv2.FILLED)
    dist = cv2.distanceTransform(cv2.resize(shape, None, fx=4, fy=4, interpolation=cv2.INTER_NEAREST), cv2.DIST_L2, 5) / 4
    soft = cv2.GaussianBlur((dist > 0.9).astype(np.float32), (0, 0), 2.5)
    g[..., 3] = cv2.resize(soft, (g.shape[1], g.shape[0]), interpolation=cv2.INTER_AREA)
    g = recolour(g, 0.10)
    save(g, "yarn_button_settings")
    save(tint(g, 12, 1.05), "yarn_button_settings_hard")                       # hard levels: the whole HUD turns
    save(tint(g, 272, 0.95, 0.82), "yarn_button_settings_super")
    lb = load("level_bar")
    bar = slice9(recolour(lb, 0), 330, 92, (46, 40, 46, 40))
    solid = cv2.erode((bar[..., 3] > 0.3).astype(np.uint8), np.ones((7, 7), np.uint8), borderType=cv2.BORDER_CONSTANT, borderValue=0)[..., None]
    inner = np.clip((1 - bar[..., 3:]) / 0.45, 0, 1) * solid     # the see-through middle, with its soft edge
    bar[..., :3] = bar[..., :3] * (1 - inner) + np.array(PILL_FILL) * inner
    bar[..., 3:] = np.maximum(bar[..., 3:], inner * PILL_OPACITY)
    stitches(bar, 16, 12, 9, 3, alpha=0.55, solid=0.3)
    save(bar, "yarn_level_bar")
    coin("yarn_coin", 96, 3)                                   # win screen, buy panel (3D render: Tools/coin_render.py)
    coin("yarn_coin_small", 68, 2.5)                           # coin bar, price on the buy button
    coin_spin("yarn_coin_spin", 96, 3)                         # the coins that fly into the coin bar
    purse = slice9(recolour(lb, 0), 250, 92, (46, 40, 46, 40)) # the coin counter's pill: the level pill, shorter
    solid = cv2.erode((purse[..., 3] > 0.3).astype(np.uint8), np.ones((7, 7), np.uint8), borderType=cv2.BORDER_CONSTANT, borderValue=0)[..., None]
    inner = np.clip((1 - purse[..., 3:]) / 0.45, 0, 1) * solid
    purse[..., :3] = purse[..., :3] * (1 - inner) + np.array(PILL_FILL) * inner
    purse[..., 3:] = np.maximum(purse[..., 3:], inner * PILL_OPACITY)
    stitches(purse, 16, 12, 9, 3, alpha=0.55, solid=0.3)
    save(purse, "yarn_coin_bar")
    # lives: the "next life in" timer bar (developer 2026-12-18: no outline, a rectangle - not a capsule). Senior
    # designer + artist pick "B" (Tools/ui_themes/timer_previews.py): 6 px corners still read as a rectangle, solid
    # navy, a quiet stitch (#9FB2D6 at 75 %, 2 px, 10 / 6 dashes, 8 px in) so the digits stay the loudest thing.
    clock_mask = Image.new("L", (270 * 4, 92 * 4), 0)
    ImageDraw.Draw(clock_mask).rounded_rectangle((0, 0, 270 * 4 - 1, 92 * 4 - 1), radius=6 * 4, fill=255)
    clock_alpha = np.asarray(clock_mask.resize((270, 92), Image.LANCZOS), np.float32) / 255
    # Developer 2026-12-18: the bar takes the colour of the heart's picture box above it - the same warm sand
    # (INSET box face #DCCCB6) with that box's soft inner shade along the top, and the panels' own sand seam, so it
    # reads as one more sunk tray of the panel; the time on it is navy ink (white would not read on sand).
    sand = np.array((0xDC, 0xCC, 0xB6), np.float32) / 255
    shade = np.clip(1.0 - np.linspace(0, 1, 92) / 0.22, 0, 1)[:, None, None] * 0.07   # darker top edge, like the box
    clock_rgb = np.ones((92, 270, 3), np.float32) * sand * (1 - shade)
    clock = np.dstack([clock_rgb, clock_alpha])
    stitches(clock, 8, 10, 6, 2, colour=PANEL_STITCH, alpha=0.9, solid=0.3)
    save(clock, "yarn_timer_bar")
    # "not enough coins" toast on the buy panel (rises from the bottom; senior designer + artist pick "B" of
    # Tools/ui_themes/toast_previews.py): 680x140 cream plate (the panels' cream), 12 px corners, 6 px royal rim #3A5BB0,
    # 2 px gap, the quiet #9FB2D6 stitch, soft navy drop shadow (40 %, 0/6, blur 10). The plate sits 11 px above the
    # sprite's centre (room for the shadow below): its children are placed against the plate, not the sprite.
    tw, th, pad_x, pad_top, pad_bottom = 680, 140, 20, 14, 36
    sw, sh = tw + pad_x * 2, th + pad_top + pad_bottom
    big = Image.new("L", (tw * 4, th * 4), 0)
    ImageDraw.Draw(big).rounded_rectangle((0, 0, tw * 4 - 1, th * 4 - 1), radius=12 * 4, fill=255)
    plate_a = np.asarray(big.resize((tw, th), Image.LANCZOS), np.float32) / 255
    big = Image.new("L", (tw * 4, th * 4), 0)
    ImageDraw.Draw(big).rounded_rectangle((6 * 4, 6 * 4, (tw - 6) * 4 - 1, (th - 6) * 4 - 1), radius=6 * 4, fill=255)
    face_a = np.asarray(big.resize((tw, th), Image.LANCZOS), np.float32)[..., None] / 255
    rim = np.array((0x3A, 0x5B, 0xB0), np.float32) / 255
    cream = np.array((245, 240, 235), np.float32) / 255
    plate = np.dstack([rim * (1 - face_a) + cream * face_a, plate_a])
    stitches(plate, 14, 14, 9, 3, colour=(0x9F, 0xB2, 0xD6), alpha=0.95, solid=0.3)
    toast_img = np.zeros((sh, sw, 4), np.float32)
    shadow = np.zeros((sh, sw), np.float32)
    shadow[pad_top + 6:pad_top + 6 + th, pad_x:pad_x + tw] = plate_a
    shadow = cv2.GaussianBlur(shadow, (0, 0), 5) * 0.40
    toast_img[..., :3] = np.array((0x0F, 0x15, 0x28), np.float32) / 255
    toast_img[..., 3] = shadow
    over(toast_img, plate.astype(np.float32), pad_x, pad_top)
    save(toast_img, "yarn_toast_coins")
    save(tint(bar, 12, 1.05), "yarn_level_bar_hard")
    save(tint(bar, 272, 0.95, 0.82), "yarn_level_bar_super")

    size = (164, 165)
    box = recolour(load("booster_box"), 0.10)
    stitches(box, 27, 13, 9, 4, alpha=0.8)
    save(box, "yarn_booster_box", size)
    save(tint(box, 12, 1.05), "yarn_booster_box_hard", size)
    save(tint(box, 272, 0.95, 0.82), "yarn_booster_box_super", size)
    locked = recolour(load("booster_locked"), 0)
    stitches(locked, 27, 13, 9, 4, alpha=0.45)
    save(locked, "yarn_booster_locked", size)
    save(recolour(load("booster_level_bar"), 0), "yarn_booster_level_bar", (118, 46))
    save(recolour(load("booster_count"), 0), "yarn_booster_count", (64, 64))
    save(load("booster_plus"), "yarn_booster_plus", (64, 64))
    bubble("yarn_toast", 468, 158, 24)
    bubble("yarn_tip", 560, 204, 26)                           # tutorial banner (Canvas_Coach)
    ring("yarn_tap_ring", 170, 16)
    fade = np.zeros((120, 16, 4), np.float32)                  # soft lower edge of the pick view's dark area
    fade[..., :3] = np.array([0.10, 0.03, 0.07])
    fade[..., 3] = (np.linspace(1, 0, 120) ** 1.4)[:, None]
    save(fade, "yarn_dim_edge")
    save(load("close"), "yarn_close")
    for name in ("sound", "music", "haptics", "red_line"):
        save(load(name), "yarn_" + name)
    for name in ("star_big", "star_left", "star_right"):
        st = load(name)
        stitches(st, 17, 13, 9, 4, colour=(255, 250, 225), alpha=0.85)
        save(st, "yarn_" + name)
    save(recolour(load("stars_inlet"), 0.08), "yarn_stars_inlet")
    save(load("flares"), "yarn_flares")                       # old soft flare, no longer on the win screen
    gold = (255, 206, 88)                                      # rich gold: stays golden when it blends over the dark plum
    sunburst("yarn_rays_big", 980, 12, 0.46, gold, 0.78, alternate=0.6, power=1.05)
    sunburst("yarn_rays_small", 700, 18, 0.26, (255, 234, 150), 0.5, power=1.4)
    glow("yarn_glow", 620, (255, 222, 120), 0.6)
    confetti("yarn_confetti")
    save(load("hand")[60:1000, 120:960], "yarn_hand", (170, 190))
    for name, hue in (("pink", pink), ("teal", teal), ("yellow", yellow)):
        save(yarn_ball(230, hue), "yarn_ball_" + name)
        save(yarn_ball(170, hue), "yarn_ball_small_" + name)




def arrow(points, width, head, size, top, bottom):
    """Fat glossy arrow along a curve (undo icon), same look as the shuffle icon: gradient, light edge, dark outline."""
    s = 4
    n = size * s
    p = np.array(points, np.float32) * s

    def shape(grow):
        im = Image.new("L", (n, n), 0)
        d = ImageDraw.Draw(im)
        w = (width + grow * 2) * s
        d.line([tuple(q) for q in p], fill=255, width=int(w), joint="curve")
        d.ellipse((p[0][0] - w / 2, p[0][1] - w / 2, p[0][0] + w / 2, p[0][1] + w / 2), fill=255)
        way = p[-1] - p[-6]
        way /= np.hypot(*way)
        side = np.array([-way[1], way[0]])
        tip, base, half = p[-1] + way * (head * 0.95 * s), p[-1] - way * (head * 0.10 * s), head * 0.82 * s
        tri = [tuple(tip), tuple(base + side * half), tuple(base - side * half)]
        d.polygon(tri, fill=255)
        r = (5 + grow) * s
        for a, b in zip(tri, tri[1:] + tri[:1]):
            d.line((a, b), fill=255, width=int(r * 2))
            d.ellipse((a[0] - r, a[1] - r, a[0] + r, a[1] + r), fill=255)
        return np.asarray(im.resize((size, size), Image.LANCZOS)).astype(np.float32) / 255

    y = np.linspace(0, 1, size)[:, None, None]
    fill = np.array(top) / 255 * (1 - y) + np.array(bottom) / 255 * y
    img = np.zeros((size, size, 4), np.float32)
    dark = np.ones((size, size, 3)) * np.array([35, 8, 24]) / 255
    body = shape(0)
    over(img, np.dstack([dark, np.roll(shape(5), 3, 0)]).astype(np.float32), 0, 0)
    over(img, np.dstack([dark, shape(5)]).astype(np.float32), 0, 0)
    over(img, np.dstack([np.broadcast_to(fill, (size, size, 3)), body]).astype(np.float32), 0, 0)
    light = np.clip(body - np.roll(body, 4, 0), 0, 1)
    over(img, np.dstack([np.ones((size, size, 3)), light * 0.75]).astype(np.float32), 0, 0)
    twist = knit(size, size, 12)
    img[..., :3] *= 1 + (twist - 0.45)[..., None] * 0.10 * body[..., None]
    return img


def trimmed(name, pad=0):
    img = load(name)
    ys, xs = np.where(img[..., 3] > 0.02)
    return img[max(ys.min() - pad, 0):ys.max() + pad, max(xs.min() - pad, 0):xs.max() + pad]


def fit(img, w, h):
    k = min(w / img.shape[1], h / img.shape[0])
    im = Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8), "RGBA").resize((int(img.shape[1] * k), int(img.shape[0] * k)), Image.LANCZOS)
    return np.asarray(im).astype(np.float32) / 255


def outlined(img, px):
    """Dark outline around a photographed prefab so it matches the drawn icons."""
    img = np.pad(img, ((px + 2,) * 2, (px + 2,) * 2, (0, 0)))
    k = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (px * 2 + 1,) * 2)
    a = cv2.GaussianBlur(cv2.dilate(img[..., 3], k), (0, 0), 0.7)
    out = np.dstack([np.ones(a.shape + (3,)) * np.array([35, 8, 24]) / 255, a]).astype(np.float32)
    over(out, img, 0, 0)
    return out


def booster_icon(name, layers, size=112, fit_to=104, outline=3.4, inner=2.0, ss=4, shift=(0, 0)):
    """Power-up icon from the Blender renders (Tools/booster_icons.py), back layer first: plum outline around the whole
    icon, a thinner one wherever a front layer crosses the one behind it."""
    renders = [load("booster_%s_%d" % (name, k)) for k in range(layers)]
    ys, xs = np.where(np.max([r[..., 3] for r in renders], 0) > 0.03)
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    big = size * ss
    k = (fit_to - 2 * outline) * ss / max(x1 - x0, y1 - y0)
    w, h = round((x1 - x0) * k), round((y1 - y0) * k)
    x, y = (big - w) // 2 + shift[0] * ss, (big - h) // 2 + shift[1] * ss
    plum = np.array([0x2C, 0x0A, 0x24], np.float32) / 255

    def ring(mask, px):
        far = cv2.distanceTransform((mask < 0.5).astype(np.uint8), cv2.DIST_L2, 5)
        return np.clip(px * ss - far + 0.5, 0, 1)[..., None]

    parts = []
    for r in renders:
        r = r[y0:y1, x0:x1].copy()
        r[..., :3] *= r[..., 3:]
        part = np.zeros((big, big, 4), np.float32)
        part[y:y + h, x:x + w] = np.clip(cv2.resize(r, (w, h), interpolation=cv2.INTER_AREA if k < 1 else cv2.INTER_CUBIC), 0, 1)
        parts.append(part)
    edge = ring(np.max([p[..., 3] for p in parts], 0), outline)
    out = np.dstack([plum * edge, edge])
    for i, part in enumerate(parts):
        if i:
            edge = ring(part[..., 3], inner)
            out = np.dstack([plum * edge, edge]) + out * (1 - edge)
        out = part + out * (1 - part[..., 3:])
    out = np.clip(cv2.resize(out, (size, size), interpolation=cv2.INTER_AREA), 0, 1)
    out[..., :3] /= np.maximum(out[..., 3:], 1e-4)
    return out.astype(np.float32)


def icons():
    """Power-up icons and popup pictures (Tools/ui_source: booster_*.png from Tools/booster_icons.py, render_*.png from
    'Thread Puzzle/UI/Render Yarn Icons')."""
    save(booster_icon("slot", 3, fit_to=101, shift=(-2, -2)), "yarn_icon_slot")  # up-left: clear of the count badge
    save(booster_icon("pick", 2), "yarn_icon_pick")
    save(booster_icon("shuffle", 2), "yarn_icon_shuffle")
    # the same icons big and sharp for the panels (NEW BOOSTER!, buy): never stretch the small ones
    save(booster_icon("slot", 3, size=300, fit_to=276, outline=8, inner=5, ss=2), "yarn_pic_slot")
    save(booster_icon("pick", 2, size=300, fit_to=276, outline=8, inner=5, ss=2), "yarn_pic_pick")
    save(booster_icon("shuffle", 2, size=300, fit_to=276, outline=8, inner=5, ss=2), "yarn_pic_shuffle")

    for name in ("mystery", "frozen", "linked", "key", "rush", "basket", "duo"):
        pic = outlined(fit(trimmed("render_" + name), 560, 300), 4)
        save(pic, "yarn_feat_" + name)
    save(outlined(fit(trimmed("render_fail"), 520, 226), 4), "yarn_pic_fail")
    corner_spool("yarn_spool_small_pink", "render_spool_pink", sat=1.35, val=0.98, tilt=-9)              # rosier: holds against the raspberry rim
    corner_spool("yarn_spool_small_yellow", "render_spool_yellow", hue=46, sat=0.84, tilt=9)             # warm gold like the stars, not lemon
    corner_spool("yarn_spool_small_teal", "render_spool_blue", hue=178, sat=0.80, val=0.90, tilt=-9)     # the RESTART button's teal, not neon


if __name__ == "__main__":
    build()
    icons()
    print("written to", OUT)
