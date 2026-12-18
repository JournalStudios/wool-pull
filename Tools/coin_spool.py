"""
Sand Truck's coin with a SPOOL instead of the truck (developer, 2026-12-18: "har cheez same rahy bus truck ki jaga
spool"). Everything else of Sand Truck's painted coin stays: rim, gloss, orange inner disc, colours.

  python Tools/coin_spool.py

Reads the untouched Sand Truck copies in Tools/coin_spool/source (COIN IMAGE -> bar icon, CoinSpin_Frames -> 16 spin
frames), and for each picture:
  1. finds the inner orange disc (an ellipse; the 4 edge-on spin frames are measured by hand below),
  2. paints the truck out (OpenCV inpaint from the orange around it),
  3. draws ONE spool emblem in the truck's own paint - yellow flanges like the truck body, the yarn barrel like the
     truck's glossy window, dark orange outline, deep shadow under it - mapped onto that disc's ellipse, then refined by
     ECC alignment against the front-view icon so the tilt matches the painted perspective.
Writes Assets/Game/Art/UI/Coin/st_coin_bar_icon.png and st_coin_spin.png (same sizes / sprite rects as Sand Truck's).
"""
import os
import cv2
import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Tools", "coin_spool", "source")
OUT = os.path.join(ROOT, "Assets", "Game", "Art", "UI", "Coin")
FRAME = 269
SS = 4  # emblem drawn 4x bigger, then scaled down (smooth edges)
USE_ECC = os.environ.get("COIN_ECC", "1") == "1"
CANVAS = 512
THIN_RING = 400  # fewer plain-orange pixels than this = an edge-on frame  # unit-disc canvas size (px)
SIZE_HALF = CANVAS / 2

# truck paint (sampled from Sand Truck's front frame)
BODY_TOP = (253, 243, 160)
BODY_MID = (253, 226, 48)
BODY_LOW = (252, 214, 20)
BODY_EDGE = (251, 248, 140)
WIN_TOP = (252, 190, 40)
WIN_LOW = (251, 141, 2)
WIN_SHINE = (253, 253, 239)
OUTLINE = (206, 70, 4)
SHADOW = (120, 22, 0)
EXTRUDE = (196, 76, 2)
YARN_LINE = (200, 70, 2)

# edge-on frames: the inner disc measured by hand ((cx, cy), (w, h), angle) in frame pixels
EDGE = {2: ((164, 134), (38, 192), 1.5), 3: ((103, 135), (14, 198), 0.0)}
SAME_POSE = {9: 1, 10: 2, 11: 3}


def rgba(path):
    return cv2.cvtColor(cv2.imread(path, cv2.IMREAD_UNCHANGED), cv2.COLOR_BGRA2RGBA)


def save(path, img):
    cv2.imwrite(path, cv2.cvtColor(img, cv2.COLOR_RGBA2BGRA))


def find_disc(img):
    r = img[..., 0].astype(float)
    g = img[..., 1].astype(float)
    a = img[..., 3]
    m = (((g / (r + 1)) < 0.64) & (r > 140) & (a > 200)).astype(np.uint8) * 255
    m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8))
    h, w = m.shape
    ff = m.copy()
    cv2.floodFill(ff, np.zeros((h + 2, w + 2), np.uint8), (0, 0), 255)
    filled = m | cv2.bitwise_not(ff)
    n, lab, st, _ = cv2.connectedComponentsWithStats(filled)
    k = 1 + int(np.argmax(st[1:, cv2.CC_STAT_AREA]))
    cs, _ = cv2.findContours((lab == k).astype(np.uint8) * 255, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    return cv2.fitEllipse(max(cs, key=cv2.contourArea))


def ellipse_affine(e):
    """
    2x3 matrix: unit disc (u right, v down) -> the ellipse. A circle maps onto an ellipse in many ways (any turn first);
    the coin spins about an upright axis, so the emblem's own vertical line stays upright on screen: pick the turn
    that maps v straight down.
    """
    (cx, cy), (w, h), ang = e
    t = np.radians(ang)
    M0 = np.array([[np.cos(t) * w / 2, -np.sin(t) * h / 2], [np.sin(t) * w / 2, np.cos(t) * h / 2]])
    phi = np.arctan2(M0[0, 1], M0[0, 0])
    R = np.array([[np.cos(phi), -np.sin(phi)], [np.sin(phi), np.cos(phi)]])
    M = M0 @ R
    if M[1, 1] < 0:
        M[:, 1] = -M[:, 1]
    if M[0, 0] < 0:
        M[:, 0] = -M[:, 0]
    return np.array([[M[0, 0], M[0, 1], cx], [M[1, 0], M[1, 1], cy]], np.float32)


def front_affine(e):
    """A coin seen straight on (the bar icon): the disc is a circle - centre and mean radius, no turn."""
    (cx, cy), (w, h), _ = e
    r = (w + h) / 4
    return np.array([[r, 0, cx], [0, r, cy]], np.float32)


def rr(canvas, x0, y0, x1, y1, r, val):
    """filled rounded rect on a float mask (pixel coords)"""
    x0, y0, x1, y1, r = [int(round(v)) for v in (x0, y0, x1, y1, r)]
    cv2.rectangle(canvas, (x0 + r, y0), (x1 - r, y1), val, -1, cv2.LINE_AA)
    cv2.rectangle(canvas, (x0, y0 + r), (x1, y1 - r), val, -1, cv2.LINE_AA)
    for cx, cy in ((x0 + r, y0 + r), (x1 - r, y0 + r), (x0 + r, y1 - r), (x1 - r, y1 - r)):
        cv2.circle(canvas, (cx, cy), r, val, -1, cv2.LINE_AA)


def vgrad(h, w, stops):
    """vertical colour gradient through (pos 0-1, rgb) stops"""
    y = np.linspace(0, 1, h)[:, None]
    out = np.zeros((h, w, 3), float)
    for c in range(3):
        out[..., c] = np.interp(y, [s[0] for s in stops], [s[1][c] for s in stops])
    return out


def emblem(size):
    """The spool in the truck's paint on a size x size canvas; the inner disc is the circle of radius size/2."""
    S = size
    u = lambda v: S / 2 + v * S / 2
    rgb = np.zeros((S, S, 3), float)
    alpha = np.zeros((S, S), float)

    def layer(mask, colour):
        nonlocal rgb, alpha
        m = mask[..., None]
        rgb = rgb * (1 - m) + colour * m
        alpha = alpha * (1 - mask) + mask

    flange = [(-0.62, -0.70, 0.62, -0.44), (-0.62, 0.40, 0.62, 0.66)]
    barrel = (-0.40, -0.48, 0.40, 0.46)
    corner = 0.12

    sil = np.zeros((S, S), np.float32)
    for f in flange:
        rr(sil, u(f[0]), u(f[1]), u(f[2]), u(f[3]), corner * S / 2, 1.0)
    rr(sil, u(barrel[0]), u(barrel[1]), u(barrel[2]), u(barrel[3]), 0.06 * S / 2, 1.0)

    # deep shadow under the raised emblem (like the truck's)
    # the raised emblem's thickness + shadow under it (like the truck's): solid dark extrusion, then a soft shadow
    thick = cv2.dilate(sil, np.ones((int(0.045 * S) | 1, int(0.045 * S) | 1), np.uint8))
    soft = cv2.GaussianBlur(cv2.warpAffine(thick, np.float32([[1, 0, 0.0], [0, 1, 0.07 * S]]), (S, S)), (0, 0), 0.02 * S)
    layer(soft * 0.45, np.array(SHADOW, float))
    for k in range(1, 9):
        step = cv2.warpAffine(thick, np.float32([[1, 0, 0.0], [0, 1, 0.05 * S * k / 8]]), (S, S))
        layer(cv2.GaussianBlur(step, (0, 0), 0.003 * S), np.array(EXTRUDE, float))

    # outline = silhouette grown a little, dark orange
    grown = thick
    layer(cv2.GaussianBlur(grown, (0, 0), 0.004 * S), np.array(OUTLINE, float))

    # yarn barrel = the truck's glossy window
    bar = np.zeros((S, S), np.float32)
    rr(bar, u(barrel[0]), u(barrel[1]), u(barrel[2]), u(barrel[3]), 0.06 * S / 2, 1.0)
    grad = vgrad(S, S, [(0.0, WIN_TOP), (0.40, WIN_TOP), (0.60, WIN_LOW), (1.0, WIN_LOW)])
    layer(bar, grad)
    for k in (-0.20, 0.03, 0.26):  # wound yarn: soft darker lines, a little slanted
        line = np.zeros((S, S), np.float32)
        cv2.line(line, (int(u(-0.36)), int(u(k - 0.03))), (int(u(0.36)), int(u(k + 0.03))), 1.0, max(1, int(0.022 * S)), cv2.LINE_AA)
        layer(cv2.GaussianBlur(line, (0, 0), 0.004 * S) * bar * 0.75, np.array(YARN_LINE, float))
    shine = np.zeros((S, S), np.float32)  # the window's diagonal gloss streak
    pts = np.array([[u(-0.30), u(-0.40)], [u(-0.14), u(-0.40)], [u(-0.30), u(0.05)], [u(-0.38), u(0.05)]], np.int32)
    cv2.fillConvexPoly(shine, pts, 1.0, cv2.LINE_AA)
    layer(cv2.GaussianBlur(shine, (0, 0), 0.008 * S) * bar * 0.35, np.array(WIN_SHINE, float))
    rim = np.zeros((S, S), np.float32)  # dark inner rim along the top of the window, like the truck's
    cv2.line(rim, (int(u(-0.36)), int(u(-0.45))), (int(u(0.36)), int(u(-0.45))), 1.0, max(1, int(0.03 * S)), cv2.LINE_AA)
    layer(cv2.GaussianBlur(rim, (0, 0), 0.004 * S) * bar * 0.8, np.array(OUTLINE, float))
    low = np.zeros((S, S), np.float32)  # light line along the window's bottom edge
    cv2.line(low, (int(u(-0.33)), int(u(0.44))), (int(u(0.33)), int(u(0.44))), 1.0, max(1, int(0.02 * S)), cv2.LINE_AA)
    layer(low * 0.8, np.array(WIN_SHINE, float))

    # flanges = the truck body
    for f in flange:
        fm = np.zeros((S, S), np.float32)
        rr(fm, u(f[0]), u(f[1]), u(f[2]), u(f[3]), corner * S / 2, 1.0)
        top, bot = int(u(f[1])), int(u(f[3]))
        g = np.zeros((S, S, 3), float)
        g[top:bot + 1] = vgrad(bot - top + 1, S, [(0.0, BODY_TOP), (0.35, BODY_MID), (1.0, BODY_LOW)])
        layer(fm, g)
        edge = np.zeros((S, S), np.float32)  # bright lip along the lower edge
        cv2.line(edge, (int(u(f[0] + 0.08)), int(u(f[3] - 0.03))), (int(u(f[2] - 0.08)), int(u(f[3] - 0.03))), 1.0, max(1, int(0.018 * S)), cv2.LINE_AA)
        layer(edge * fm * 0.8, np.array(BODY_EDGE, float))

    out = np.zeros((S, S, 4), np.float32)
    out[..., :3] = rgb
    out[..., 3] = np.clip(alpha, 0, 1) * 255
    return out


def truck_mask(size):
    """Where the truck + its shadow are, in the unit-disc canvas (painted out before the spool goes on)."""
    m = np.zeros((size, size), np.uint8)
    u = lambda v: int(round(size / 2 + v * size / 2))
    cv2.rectangle(m, (u(-0.84), u(-0.78)), (u(0.84), u(0.90)), 255, -1)
    circle = np.zeros_like(m)
    cv2.circle(circle, (size // 2, size // 2), int(size / 2 * 0.90), 255, -1)
    return m & circle


def smooth_fill(rgb, hole, M):
    """
    The orange disc under the truck, rebuilt from the disc itself: a smooth colour surface (in the disc's own u, v)
    fitted on the plain orange just inside the rim, where no truck part or bevel light is.
    """
    h, w = hole.shape
    ys, xs = np.mgrid[0:h, 0:w].astype(np.float32)
    A = np.vstack([M, [0, 0, 1]])
    inv = np.linalg.inv(A)
    u = inv[0, 0] * xs + inv[0, 1] * ys + inv[0, 2]
    v = inv[1, 0] * xs + inv[1, 1] * ys + inv[1, 2]
    u = u / (u.max() if False else 1)
    r = np.sqrt(((u / SIZE_HALF) - 1) ** 2 + ((v / SIZE_HALF) - 1) ** 2)
    uu = u / SIZE_HALF - 1
    vv = v / SIZE_HALF - 1
    red = rgb[..., 0]
    green = rgb[..., 1]
    plain = (green / (red + 1) > 0.45) & (green / (red + 1) < 0.66) & (red > 200)
    ring = (r > 0.70) & (r < 0.86) & plain & ~hole
    if ring.sum() < 12:
        ring = (r < 0.9) & plain & ~hole
    if ring.sum() < 6:
        return rgb

    if ring.sum() < THIN_RING:  # an edge-on disc: too little orange to fit a surface - fill from the neighbours
        bgr = cv2.cvtColor(np.clip(rgb, 0, 255).astype(np.uint8), cv2.COLOR_RGB2BGR)
        mask = cv2.dilate(hole.astype(np.uint8) * 255, np.ones((3, 3), np.uint8))
        return cv2.cvtColor(cv2.inpaint(bgr, mask, 3, cv2.INPAINT_TELEA), cv2.COLOR_BGR2RGB).astype(np.float32)
    thin = False

    def basis(x, y):
        if thin:
            return np.stack([np.ones_like(x), y], -1)
        return np.stack([np.ones_like(x), x, y, y * y, x * x], -1)

    B = basis(uu[ring], vv[ring])
    out = rgb.copy()
    full = basis(uu[hole], vv[hole])
    for c in range(3):
        coef, *_ = np.linalg.lstsq(B, rgb[..., c][ring], rcond=None)
        out[..., c][hole] = np.clip(full @ coef, 0, 255)
    return out


def paint(img, affine, size=CANVAS):
    """Paints the truck out and the spool in, mapped by affine (unit disc canvas of 'size' px -> image)."""
    scale = np.float32([[2.0 / size, 0, -1], [0, 2.0 / size, -1], [0, 0, 1]])
    A = np.vstack([affine, [0, 0, 1]]) @ scale
    M = A[:2].astype(np.float32)
    h, w = img.shape[:2]
    mask = cv2.warpAffine(truck_mask(size), M, (w, h), flags=cv2.INTER_LINEAR)
    mask = (mask > 40).astype(np.uint8) * 255
    filled = smooth_fill(img[..., :3].astype(np.float32), mask > 0, M)
    emb = emblem(size * SS)
    emb = cv2.resize(emb, (size, size), interpolation=cv2.INTER_AREA)
    warped = cv2.warpAffine(emb, M, (w, h), flags=cv2.INTER_LINEAR)
    a = warped[..., 3:4] / 255.0
    out = img.astype(np.float32).copy()
    out[..., :3] = filled * (1 - a) + warped[..., :3] * a
    return np.clip(out, 0, 255).astype(np.uint8)


def refine(template, tmpl_affine, frame, guess):
    """ECC: improves the unit-disc -> frame mapping by matching the front-view icon's face to the frame's face."""
    # warp maps template pixels -> frame pixels; start from guess o inverse(template mapping)
    T = np.vstack([tmpl_affine, [0, 0, 1]])
    G = np.vstack([guess, [0, 0, 1]])
    W = (G @ np.linalg.inv(T))[:2].astype(np.float32)
    tg = cv2.cvtColor(template[..., :3], cv2.COLOR_RGB2GRAY).astype(np.float32)
    fg = cv2.cvtColor(frame[..., :3], cv2.COLOR_RGB2GRAY).astype(np.float32)
    disc = np.zeros(tg.shape, np.uint8)
    c = tmpl_affine[:, 2]
    r = float(np.linalg.norm(tmpl_affine[:, 0]))
    cv2.circle(disc, (int(c[0]), int(c[1])), int(r * 0.95), 255, -1)
    try:
        _, W = cv2.findTransformECC(tg, fg, W, cv2.MOTION_AFFINE,
                                    (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 200, 1e-5), disc, 3)
    except cv2.error:
        return guess
    return (np.vstack([W, [0, 0, 1]]) @ T)[:2].astype(np.float32)


def main():
    icon = rgba(os.path.join(SRC, "coin_bar_icon.png"))
    icon_aff = front_affine(find_disc(icon))
    save(os.path.join(OUT, "st_coin_bar_icon.png"), paint(icon, icon_aff))

    sheet = rgba(os.path.join(SRC, "coin_spin.png"))
    scaled = cv2.resize(icon, None, fx=1.9, fy=1.9, interpolation=cv2.INTER_CUBIC)  # front view, frame-sized
    big = np.zeros((FRAME, FRAME, 4), np.uint8)
    oy, ox = (FRAME - scaled.shape[0]) // 2, (FRAME - scaled.shape[1]) // 2
    big[oy:oy + scaled.shape[0], ox:ox + scaled.shape[1]] = scaled
    big_aff = front_affine(find_disc(big))
    out = sheet.copy()
    poses = {}
    for i in range(16):
        x, y = (i % 4) * FRAME, (i // 4) * FRAME
        f = sheet[y:y + FRAME, x:x + FRAME]
        if i in EDGE:
            aff = ellipse_affine(EDGE[i])
        elif i in SAME_POSE:
            aff = None
        else:
            guess = ellipse_affine(find_disc(f))
            aff = refine(big, big_aff, f, guess) if USE_ECC else guess
        poses[i] = aff
    for i, j in SAME_POSE.items():
        poses[i] = poses[j]
    for i in range(16):
        x, y = (i % 4) * FRAME, (i // 4) * FRAME
        out[y:y + FRAME, x:x + FRAME] = paint(sheet[y:y + FRAME, x:x + FRAME], poses[i])
    save(os.path.join(OUT, "st_coin_spin.png"), out)
    print("written: st_coin_bar_icon.png, st_coin_spin.png")


if __name__ == "__main__":
    main()
