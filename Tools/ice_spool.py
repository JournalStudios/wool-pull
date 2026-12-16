"""Ice-covered spool for the frozen feature, cut out of the developer's own picture (Tools/ui_source/ice_spool_ref.webp).

Cuts the spool off its background, wipes the "21" and the broken snowflake painted on the top disc (the disc's own blue is
fitted and filled in), then draws one clean snowflake there. The live number is a text in the game, on the same spot.
Run:  python Tools/ice_spool.py     -> Assets/Game/Art/Ice/IceSpool.png       Needs numpy, Pillow, opencv-python.
"""
import os
import cv2
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SOURCE = os.path.join(ROOT, "Tools", "ui_source", "ice_spool_ref.webp")
OUT = os.path.join(ROOT, "Assets", "Game", "Art", "Ice", "IceSpool.png")

DISC = (609, 362)            # middle of the top disc in the picture
FACE = (300, 268)            # half width / half height of its flat face
ARMS = [(298, 222, 415, 385), (298, 398, 415, 556), (815, 232, 932, 392), (815, 398, 932, 556), (528, 92, 704, 215), (528, 530, 704, 660)]  # painted snowflake
GLOSS = (505, 115, 60, 34)   # the shine at the top left stays
KEEP = [(430, 195, 27), (813, 177, 27), (372, 391, 14), (861, 395, 11), (501, 171, 9), (731, 168, 9), (488, 581, 14), (436, 579, 9), (731, 579, 11)]
SIZE = 512                   # final picture (square)
MARGIN = 10


def cut_out(rgb):
    """Alpha of the spool: strongly coloured or inside such an outline; the soft shadow below is darker and stays out."""
    hsv = cv2.cvtColor(rgb, cv2.COLOR_RGB2HSV)
    solid = ((hsv[..., 1] > 135) & (hsv[..., 2] > 150)).astype(np.uint8)
    solid = cv2.morphologyEx(solid, cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8))
    outlines, _ = cv2.findContours(solid, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    mask = np.zeros_like(solid)
    cv2.drawContours(mask, [max(outlines, key=cv2.contourArea)], -1, 1, cv2.FILLED)
    mask = cv2.morphologyEx(mask, cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7)))
    return np.clip(cv2.GaussianBlur(mask.astype(np.float32), (0, 0), 1.6) * 1.6 - 0.55, 0, 1)


def wipe_disc(rgb):
    h, w = rgb.shape[:2]
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    u, v = (x - DISC[0]) / FACE[0], (y - DISC[1]) / FACE[1]
    face = (u * u + v * v) <= 1
    hsv = cv2.cvtColor(rgb, cv2.COLOR_RGB2HSV)
    painted = ((hsv[..., 1] < 125) | (hsv[..., 2] < 185)) & face
    painted |= (x > 392) & (x < 832) & (y > 188) & (y < 552)        # the number with its navy outline
    for ax0, ay0, ax1, ay1 in ARMS:
        painted |= (x > ax0) & (x < ax1) & (y > ay0) & (y < ay1)
    gloss = ((x - GLOSS[0]) / GLOSS[2]) ** 2 + ((y - GLOSS[1]) / GLOSS[3]) ** 2 < 1
    painted &= ~gloss
    for kx, ky, kr in KEEP:                                           # small flakes and dots stay
        painted &= (x - kx) ** 2 + (y - ky) ** 2 > kr * kr
    painted = cv2.dilate(painted.astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (15, 15))) > 0
    for kx, ky, kr in KEEP:
        painted &= (x - kx) ** 2 + (y - ky) ** 2 > kr * kr
    painted &= ((u * u + v * v) <= 1.09) & ~gloss
    clean = face & ~painted & (hsv[..., 1] > 140)
    terms = lambda a, b: np.stack([np.ones_like(a), a, b, a * a, a * b, b * b, a ** 3, a * a * b, a * b * b, b ** 3], -1)
    basis = terms(u[clean], v[clean])
    out = rgb.astype(np.float32)
    fitted = np.empty_like(out)
    for c in range(3):
        k, *_ = np.linalg.lstsq(basis, out[..., c][clean], rcond=None)
        fitted[..., c] = terms(u, v) @ k
    soft = cv2.GaussianBlur(painted.astype(np.float32), (0, 0), 5)[..., None]
    return np.clip(out * (1 - soft) + np.clip(fitted, 0, 255) * soft, 0, 255)


def snowflake(img):
    """Six even arms with two pairs of twigs each: pale, with a darker blue lower lip like the painted one."""
    s = 2
    h, w = img.shape[:2]

    def stroke(dy, grow):
        layer = np.zeros((h * s, w * s), np.uint8)
        point = lambda a, r: (int((DISC[0] + np.cos(a) * r) * s), int((DISC[1] + dy - np.sin(a) * r * 0.93) * s))
        for i in range(6):
            a = np.pi / 2 + i * np.pi / 3
            cv2.line(layer, point(a, 0), point(a, 246), 255, int((32 + grow) * s), cv2.LINE_AA)
            for base, length in ((128, 66), (190, 60)):
                foot = np.array([np.cos(a) * base, np.sin(a) * base])
                for turn in (np.pi / 4.2, -np.pi / 4.2):
                    tip = foot + np.array([np.cos(a + turn), np.sin(a + turn)]) * length
                    p = lambda q: (int((DISC[0] + q[0]) * s), int((DISC[1] + dy - q[1] * 0.93) * s))
                    cv2.line(layer, p(foot), p(tip), 255, int((27 + grow) * s), cv2.LINE_AA)
        return cv2.resize(layer, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32)[..., None] / 255

    y = np.linspace(0, 1, h, dtype=np.float32)[:, None, None]
    lip, top = stroke(9, 2), stroke(0, 0)
    img = img * (1 - lip * 0.75) + np.array([96, 178, 246], np.float32) * lip * 0.75
    pale = np.array([226, 244, 255], np.float32) * (1 - y * 0.25) + np.array([168, 222, 255], np.float32) * y * 0.25
    return img * (1 - top * 0.86) + pale * top * 0.86


def main():
    rgb = np.asarray(Image.open(SOURCE).convert("RGB"))
    alpha = cut_out(rgb)
    img = snowflake(wipe_disc(rgb))
    # no background colour in the soft edge: push the inside colour outwards
    solid = (alpha > 0.95).astype(np.float32)[..., None]
    spread = cv2.GaussianBlur(img * solid, (0, 0), 4) / np.maximum(cv2.GaussianBlur(solid, (0, 0), 4)[..., None], 1e-3)
    img = np.where(alpha[..., None] > 0.95, img, spread)
    ys, xs = np.where(alpha > 0.02)
    x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
    cut = np.dstack([img, alpha * 255])[y0:y1, x0:x1].astype(np.float32)
    k = (SIZE - 2 * MARGIN) / max(cut.shape[:2])
    size = (round(cut.shape[1] * k), round(cut.shape[0] * k))
    cut[..., :3] *= cut[..., 3:] / 255
    cut = cv2.resize(cut, size, interpolation=cv2.INTER_AREA)
    cut[..., :3] /= np.maximum(cut[..., 3:] / 255, 1e-3)
    out = np.zeros((SIZE, SIZE, 4), np.float32)
    out[..., :3] = (120, 220, 255)
    px, py = (SIZE - size[0]) // 2, (SIZE - size[1]) // 2
    part = out[py:py + size[1], px:px + size[0]]
    part[..., 3] = cut[..., 3]
    part[..., :3] = np.where(cut[..., 3:] > 0.5, cut[..., :3], part[..., :3])
    Image.fromarray(np.clip(out + 0.5, 0, 255).astype(np.uint8)).save(OUT)
    print("written", OUT, "spool", size, "source box", (x0, y0, x1, y1))


if __name__ == "__main__":
    main()
