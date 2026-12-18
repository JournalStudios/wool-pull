"""Cleans Sand Truck's stopwatch (Tools/lives_source/stopwatch.png): its right orange button was cut off and an orange
smear stuck out on the right edge. The silhouette is symmetric about the crown (x = 62 in the 126 px source), so the
right button is rebuilt as the mirror of the left one (behind the blue body) and anything outside the mirrored outline
is removed. Writes Tools/lives_source/stopwatch_clean.png; the game copy (Art/UI/Lives/stopwatch.png) is scaled from it.
Run: python Tools/lives_stopwatch_fix.py"""
from PIL import Image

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
    out.save("Tools/lives_source/stopwatch_clean.png")
    size = (76, round(h * 76 / w))
    out.resize(size, Image.LANCZOS).save("Assets/Game/Art/UI/Lives/stopwatch.png")


if __name__ == "__main__":
    main()
