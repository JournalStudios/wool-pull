"""Raised wool for the figure's cubes: one cube face = 2 columns x 4 rows of plump, overlapping V stitches on a soft pillow.

Everything comes from ONE height field, so light, shade and depth always agree (nothing is painted on):
  Wool_Cube.png         R = shade (creases and cube edges dark, plus faint fibres), G = height (parallax in the shader)
  Wool_Cube_Normal.png  normal map of the same height field
Run:  python Tools/wool_tex.py [output folder]      Needs numpy, Pillow, opencv-python.
"""
import os
import sys
import cv2
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "Assets", "Game", "Art", "Generated")

SIZE = 256            # final texture size
SUPER = 4             # drawn this much bigger, then averaged down (smooth edges)
COLUMNS, ROWS = 2, 4  # V columns and stitch rows on one cube face
SKEW = 0.80           # how far a stitch runs down towards the middle of its V (in rows)
LOBE = 0.10           # roundness of the stitch ends
STITCH = 0.074        # height of a stitch (1 = cube width)
PILLOW = 0.034        # how far the whole face bulges above its edges
EDGE = 0.120          # width of the rounded cube edge
MARGIN = 0.018        # the knit starts this far inside the face


def height_field(n):
    y, x = np.mgrid[0:n, 0:n].astype(np.float32) / n + 0.5 / n     # y grows downwards
    kx = (x - MARGIN) / (1 - 2 * MARGIN)
    ky = (y - MARGIN) / (1 - 2 * MARGIN)
    col = kx * COLUMNS
    inside = np.abs((col % 1.0) - 0.5) * 2                          # 0 = middle of the V, 1 = outside
    across = 1 - inside                                             # 0 outside .. 1 middle, same for both legs
    bend = LOBE * (1 - (2 * across - 1) ** 2)                       # every leg ends in its own round lobe
    along = ky * ROWS - SKEW * across - bend + 0.45
    p = along % 1.0                                                 # 0 = top of a stitch, 1 = where the next one starts
    # a stitch comes out from under the one above it: steep rise, full belly, then it dives under the next
    q = np.where(p < 0.42, p / 0.42 * 0.5, 0.5 + (p - 0.42) / 0.58 * 0.5)
    belly = np.sqrt(np.clip(1 - (2 * q - 1) ** 2, 0, 1)) ** 0.85
    side = np.sqrt(np.clip(1 - np.abs(2 * across - 1) ** 2.0, 0, 1))
    stitch = belly * side
    # fibres run along the stitch and twist a little
    rng = np.random.default_rng(7)
    streak = rng.random((24, 96)).astype(np.float32)                 # long in the stitch direction, thin across it
    lane = (across + p * 0.22) % 1.0
    stitch_id = np.floor(along) * 7 + np.floor(col * 2) * 13
    sx, sy = (lane * 95).astype(np.float32), ((stitch_id * 3.7 + p * 2.0) % 23).astype(np.float32)
    fibre = cv2.remap(streak, sx, sy, cv2.INTER_LINEAR, borderMode=cv2.BORDER_WRAP) - 0.5
    twist = 0.65 * np.sin((across * 3.5 + p * 0.9) * 2 * np.pi) + 0.7 * fibre
    edge = np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y))
    e = np.clip(edge / EDGE, 0, 1)
    pillow = np.sqrt(1 - (1 - e) ** 2)
    knit = np.clip(edge / 0.10, 0, 1)                                # stitches sink softly into the cube edge, no frame around them
    knit = 0.25 + 0.75 * knit * knit * (3 - 2 * knit)
    h = pillow * PILLOW + (stitch + twist * 0.05 * stitch) * STITCH * knit
    return h, stitch, twist, pillow, knit


def blur(a, sigma):
    return cv2.GaussianBlur(a, (0, 0), sigma, borderType=cv2.BORDER_REPLICATE)


def build():
    n = SIZE * SUPER
    h, stitch, twist, pillow, knit = height_field(n)
    soft = blur(h, n * 0.0034)
    gx = cv2.Sobel(soft, cv2.CV_32F, 1, 0, ksize=3) / 8 * n
    gy = cv2.Sobel(soft, cv2.CV_32F, 0, 1, ksize=3) / 8 * n
    normal = np.dstack([-gx, gy, np.ones_like(gx)])                 # y up, like Unity
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)

    # shade = how much lower a point is than what surrounds it, at three distances (creases, stitches, cube edge)
    shade = np.ones_like(h)
    for sigma, strength in ((0.012, 34.0), (0.030, 20.0), (0.07, 6.0)):
        shade *= np.clip(1 - np.clip(blur(h, n * sigma) - h, 0, None) * strength, 0.25, 1)
    shade *= 0.50 + 0.50 * np.clip(pillow * 1.15 - 0.1, 0, 1)
    shade *= 0.74 + 0.26 * np.clip(stitch * 1.1, 0, 1) ** 1.3        # full bellies catch the most light: plump, not carved
    shade *= 1 + 0.06 * twist * stitch
    shade = np.clip(shade, 0, 1)
    shade = np.clip(shade / np.percentile(shade, 97), 0, 1)
    top = h / h.max()

    down = lambda a: cv2.resize(a.astype(np.float32), (SIZE, SIZE), interpolation=cv2.INTER_AREA)
    nd = down(normal)
    nd /= np.linalg.norm(nd, axis=2, keepdims=True)
    to8 = lambda a: (np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)
    Image.fromarray(to8(np.dstack([down(shade), down(top), down(shade)]))).save(os.path.join(OUT, "Wool_Cube.png"))
    Image.fromarray(to8(nd * 0.5 + 0.5)).save(os.path.join(OUT, "Wool_Cube_Normal.png"))


if __name__ == "__main__":
    build()
    print("written to", OUT)
