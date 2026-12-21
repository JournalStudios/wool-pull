"""App icon concepts + final export for wool-pull.

Layers are real photos of the game's spool / knitted cubes (Unity: Thread Puzzle/UI/Render App Icon Layers ->
Tools/app_icon/renders). This script adds the background (colour theory: warm yarn on a cool complementary field),
a soft key light behind the subject, a contact shadow and a gentle vignette, then writes:
  concepts/<name>.png            1024 px full-bleed square per concept
  concepts/all_concepts.png      sheet: each concept as iOS rounded square, Android circle, 180 / 96 / 48 px
  final/                         (python app_icon.py final <concept>) the store sizes for the approved one
Nothing in the game changes. Run from the project root: python Tools/app_icon/app_icon.py
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
RENDERS = os.path.join(HERE, "renders")
OUT = os.path.join(HERE, "concepts")
FINAL = os.path.join(HERE, "final")
FONT = os.path.join(HERE, "..", "..", "Assets", "Game", "Art", "Fonts", "LilitaOne-Regular.ttf")
S = 1024

# name: (render layer, centre colour, edge colour, glow colour, glow strength, subject scale, offset)
CONCEPTS = {
    "A_royal_raspberry": ("hero_red", (74, 112, 214), (22, 36, 92), (255, 204, 90), 0.30, 1.12, (28, 14)),
    "B_teal_orange": ("hero_orange", (64, 168, 178), (12, 66, 78), (255, 230, 170), 0.26, 1.12, (28, 14)),
    # APPROVED (senior creative manager, 2026-12-18): cool glow (a warm one went muddy on blue), deeper edge, subject up + smaller
    "C_heart_navy": ("heart_red", (70, 104, 200), (18, 28, 78), (118, 150, 236), 0.22, 0.90, (0, -30)),
    "D_unravel_blue": ("unravel_orange", (70, 108, 206), (20, 34, 88), (255, 214, 120), 0.26, 1.0, (0, 0)),
    "E_heart_teal": ("heart_pink", (58, 150, 160), (12, 58, 70), (255, 236, 200), 0.24, 1.0, (0, 0)),
    "F_pink_navy": ("hero_pink", (66, 98, 190), (18, 30, 78), (255, 210, 160), 0.26, 1.12, (28, 14)),
}


def radial(centre, edge, focus=(0.5, 0.42), power=1.25):
    y, x = np.mgrid[0:S, 0:S].astype(np.float32) / S
    d = np.sqrt((x - focus[0]) ** 2 + (y - focus[1]) ** 2) / 0.78
    t = np.clip(d, 0, 1) ** power
    c = np.array(centre, np.float32)
    e = np.array(edge, np.float32)
    return c * (1 - t[..., None]) + e * t[..., None]


def compose(layer, centre, edge, glow, glow_strength, scale=1.0, offset=(0, 0)):
    bg = radial(centre, edge)
    # soft key light behind the subject (warm, so the yarn feels lit and pops off the cool field)
    y, x = np.mgrid[0:S, 0:S].astype(np.float32) / S
    g = np.exp(-(((x - 0.5) ** 2) + ((y - 0.45) ** 2)) / (2 * 0.2 ** 2)) * glow_strength
    bg = bg * (1 - g[..., None]) + np.array(glow, np.float32) * g[..., None]
    # gentle vignette into the corners
    v = np.clip((np.sqrt((x - 0.5) ** 2 + (y - 0.5) ** 2) - 0.45) / 0.3, 0, 1) * 0.18
    bg = bg * (1 - v[..., None])
    # 1/255 dither so the gradient never bands
    bg = bg + (np.random.default_rng(7).random((S, S, 1)) - 0.5)
    img = Image.fromarray(np.clip(bg, 0, 255).astype(np.uint8), "RGB").convert("RGBA")

    sub = Image.open(os.path.join(RENDERS, layer + ".png")).convert("RGBA")
    if scale != 1.0:
        sub = sub.resize((int(S * scale), int(S * scale)), Image.LANCZOS)
    pos = ((S - sub.width) // 2 + offset[0], (S - sub.height) // 2 + offset[1])
    # contact shadow: the subject's silhouette, dark navy, blurred and dropped
    a = sub.getchannel("A")
    shadow = Image.new("RGBA", sub.size, (8, 14, 38, 0))
    shadow.putalpha(a.point(lambda v: int(v * 0.45)).filter(ImageFilter.GaussianBlur(18)))
    img.alpha_composite(shadow, (pos[0] + 10, pos[1] + 22))
    img.alpha_composite(sub, pos)
    return img


def mask(img, kind):
    m = Image.new("L", (S * 2, S * 2), 0)
    d = ImageDraw.Draw(m)
    if kind == "ios":
        d.rounded_rectangle((0, 0, S * 2 - 1, S * 2 - 1), radius=int(S * 2 * 0.2237), fill=255)
    else:
        d.ellipse((0, 0, S * 2 - 1, S * 2 - 1), fill=255)
    m = m.resize((S, S), Image.LANCZOS)
    out = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    out.paste(img, (0, 0), m)
    return out


def sheet(images):
    font = ImageFont.truetype(FONT, 30) if os.path.exists(FONT) else None
    cell_w, cell_h = 360 + 180 + 96 + 48 + 80, 400
    out = Image.new("RGBA", (cell_w, cell_h * len(images)), (236, 232, 226, 255))
    d = ImageDraw.Draw(out)
    for i, (name, img) in enumerate(images):
        y = i * cell_h
        d.text((16, y + 8), name, fill=(20, 30, 60), font=font)
        ios = mask(img, "ios")
        out.alpha_composite(ios.resize((300, 300), Image.LANCZOS), (16, y + 56))
        circ = mask(img, "android")
        out.alpha_composite(circ.resize((180, 180), Image.LANCZOS), (336, y + 56))
        x = 336
        for size in (96, 48):
            out.alpha_composite(ios.resize((size, size), Image.LANCZOS), (x, y + 260))
            x += size + 20
    return out


def play_grid(icon):
    """The final check: our icon in a mock Play Store row of 48 / 96 px icons in other genres' colours."""
    others = [(52, 120, 220), (230, 70, 60), (40, 170, 90), (250, 180, 40), (120, 70, 200), (30, 30, 40), (240, 120, 170)]
    out = Image.new("RGBA", (9 * 116 + 20, 300), (255, 255, 255, 255))
    for row, size in enumerate((96, 48)):
        x = 20
        for i in range(8):
            if i == 3:
                tile = mask(icon, "ios").resize((size, size), Image.LANCZOS)
            else:
                c = others[i % len(others)]
                tile = mask(Image.new("RGBA", (S, S), c + (255,)), "ios").resize((size, size), Image.LANCZOS)
            out.alpha_composite(tile, (x, 20 + row * 150))
            x += size + 20
    out.save(os.path.join(FINAL, "check_play_grid.png"))


def final(name):
    """Store sizes for the approved concept: Android 512 / launcher sizes, adaptive layers, iOS 1024 (no alpha)."""
    layer, centre, edge, glow, strength, scale, offset = CONCEPTS[name]
    os.makedirs(FINAL, exist_ok=True)
    full = compose(layer, centre, edge, glow, strength, scale, offset)
    full.convert("RGB").save(os.path.join(FINAL, "icon_1024.png"))           # iOS App Store + Unity default icon (no alpha)
    full.convert("RGB").resize((512, 512), Image.LANCZOS).save(os.path.join(FINAL, "icon_512_play_store.png"))
    for size in (432, 192, 144, 96, 72, 48):
        full.resize((size, size), Image.LANCZOS).save(os.path.join(FINAL, f"icon_{size}.png"))
    # legacy launcher icons: square (rounded like the store shows it) and round
    for size in (192, 144, 96, 72, 48):
        mask(full, "ios").resize((size, size), Image.LANCZOS).save(os.path.join(FINAL, f"legacy_square_{size}.png"))
        mask(full, "android").resize((size, size), Image.LANCZOS).save(os.path.join(FINAL, f"legacy_round_{size}.png"))
    # Android adaptive (108 dp, xxxhdpi = 432 px): background = the field only, foreground = the subject inside the
    # 66 % safe circle (launchers crop up to a third), offset scaled with it
    k = 0.66
    bg = compose(layer, centre, edge, glow, strength, 0.001, offset)
    fg = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    sub = Image.open(os.path.join(RENDERS, layer + ".png")).convert("RGBA")
    sub = sub.resize((int(S * k * scale), int(S * k * scale)), Image.LANCZOS)
    a = sub.getchannel("A")
    shadow = Image.new("RGBA", sub.size, (8, 14, 38, 0))
    shadow.putalpha(a.point(lambda v: int(v * 0.45)).filter(ImageFilter.GaussianBlur(12)))
    p = ((S - sub.width) // 2 + int(offset[0] * k), (S - sub.height) // 2 + int(offset[1] * k))
    fg.alpha_composite(shadow, (p[0] + 7, p[1] + 14))
    fg.alpha_composite(sub, p)
    # monochrome (Android 13 themed icons): the subject's silhouette in one flat colour, the system tints it
    mono = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    flat = Image.new("RGBA", sub.size, (255, 255, 255, 0))
    flat.putalpha(a.point(lambda v: 255 if v > 110 else 0))
    mono.alpha_composite(flat, p)
    for size, tag in ((S, "1024"), (432, "432")):
        bg.convert("RGB").resize((size, size), Image.LANCZOS).save(os.path.join(FINAL, f"adaptive_background_{tag}.png"))
        fg.resize((size, size), Image.LANCZOS).save(os.path.join(FINAL, f"adaptive_foreground_{tag}.png"))
        mono.resize((size, size), Image.LANCZOS).save(os.path.join(FINAL, f"adaptive_monochrome_{tag}.png"))
    play_grid(full)
    print("final icon written to", FINAL)


def main():
    if len(sys.argv) > 2 and sys.argv[1] == "final":
        final(sys.argv[2])
        return

    os.makedirs(OUT, exist_ok=True)
    images = []
    for name, (layer, centre, edge, glow, strength, scale, offset) in CONCEPTS.items():
        img = compose(layer, centre, edge, glow, strength, scale, offset)
        img.convert("RGB").save(os.path.join(OUT, name + ".png"))
        images.append((name, img))
    sheet(images).save(os.path.join(OUT, "all_concepts.png"))
    print("concepts written to", OUT)


if __name__ == "__main__":
    main()
