"""Wing of a picked spool (the Pick power-up's icon is a spool with wings): white feathers, plum outline, drawn geometrically.
python Tools/pick_wing.py  ->  Assets/Game/Art/Features/Wing.png (256 x 256; the wing's root is at the left edge, it points right)"""
import numpy as np, cv2, os
from PIL import Image, ImageDraw

W, H, S = 256, 256, 4
ROOT = (22, 150)
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Game", "Art", "Features", "Wing.png")
feathers = [(-30, 200, 24), (-10, 214, 25), (10, 188, 23), (30, 150, 20)]   # angle (degrees, down = +), length, half width


def feather(angle, length, half, outline=0):
    im = Image.new("L", (W * S, H * S), 0)
    a = np.radians(angle)
    along, across = np.array([np.cos(a), np.sin(a)]), np.array([-np.sin(a), np.cos(a)])
    centre = np.array(ROOT) + along * length / 2
    pts = [tuple((centre + along * np.cos(t) * length / 2 + across * np.sin(t) * half) * S) for t in np.linspace(0, 2 * np.pi, 60)]
    if outline:
        ImageDraw.Draw(im).line(pts + pts[:1], fill=255, width=outline * S)
    else:
        ImageDraw.Draw(im).polygon(pts, fill=255)
    return np.asarray(im.resize((W, H), Image.LANCZOS)).astype(np.float32) / 255


shape = np.max([feather(*f) for f in feathers], 0)
edge = np.clip(cv2.GaussianBlur(cv2.dilate(shape, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (15, 15))), (0, 0), 0.8), 0, 1)
img = np.zeros((H, W, 4), np.float32)
img[..., :3] = np.array([44, 10, 36], np.float32) / 255
img[..., 3] = edge
body = np.ones((H, W, 3), np.float32) * (1.0 - 0.12 * np.linspace(0, 1, H)[:, None])[..., None]
for f in feathers[1:]:                                              # a soft line where one feather lies on the next
    body *= (1 - 0.15 * feather(*f, outline=3)[..., None])
a = shape[..., None]
img[..., :3] = img[..., :3] * (1 - a) + body * a
Image.fromarray((np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").save(OUT)
print("written", os.path.abspath(OUT))
