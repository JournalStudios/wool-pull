"""Previews of the panels' picture boxes + seam in a darker shade of the cream instead of sky blue (developer,
2026-12-18: "jo panels main blue sa color hai ... cream wala usi ka dark krdo"). Runs yarn_ui.py with other INSET /
PANEL_STITCH values into a temp folder per variant (the game's sprites are not touched) and lays the settings, fail and
feature panels side by side with their pictures. Writes Tools/ui_themes/inset/*.png.
Run: python Tools/ui_themes/inset_previews.py"""
import os
import subprocess
import sys
import tempfile

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(__file__)
ROOT = os.path.join(HERE, "..", "..")
YARN = os.path.join(ROOT, "Assets/Game/Art/UI/Yarn")
OUT = os.path.join(HERE, "inset")
FONT = os.path.join(ROOT, "Assets/Game/Art/Fonts/LilitaOne-Regular.ttf")
BASE = (186, 174, 174)   # the sunk box colour with INSET 1,1,1 (measured)

# name: (box colour, seam colour) - None = today's colour
VARIANTS = {
    "0_now_sky_blue": (None, None),
    "A_latte": ((232, 222, 208), (200, 184, 162)),
    "B_sand": ((222, 208, 188), (190, 170, 145)),
    "C_biscuit": ((210, 192, 168), (176, 154, 126)),
    "D_greige": ((224, 216, 206), (188, 178, 166)),
    "E_sand_blue_seam": ((222, 208, 188), None),
}


def render(box, seam, folder):
    env = dict(os.environ)
    if box:
        env["INSET"] = ",".join("%.4f" % (c / b) for c, b in zip(box, BASE))
    if seam:
        env["PANEL_STITCH"] = ",".join(str(c) for c in seam)
    subprocess.run([sys.executable, os.path.join(ROOT, "Tools/yarn_ui.py"), folder], env=env, check=True, capture_output=True)


def scene(folder):
    """Settings (3 toggles), fail (spools) and feature (heart) panels, scaled to half size."""
    font = ImageFont.truetype(FONT, 40)
    out = Image.new("RGBA", (848 * 3 + 80, 1180), (30, 40, 62, 255))
    x = 20
    for name, pic, centre in (("yarn_panel_settings", None, (424, 335)), ("yarn_panel_fail", "yarn_pic_fail", (424, 365)),
                              ("yarn_panel_feature", "../Lives/heart_whole", (424, 435))):
        p = Image.open(os.path.join(folder, name + ".png")).convert("RGBA")
        if pic:
            im = Image.open(os.path.join(YARN, pic + ".png")).convert("RGBA")
            p.alpha_composite(im, (centre[0] - im.width // 2, centre[1] - im.height // 2))
        else:
            for i, icon in enumerate(("yarn_sound", "yarn_music", "yarn_haptics")):
                im = Image.open(os.path.join(YARN, icon + ".png")).convert("RGBA")
                p.alpha_composite(im, (424 + (i - 1) * 210 - im.width // 2, centre[1] - im.height // 2))
        d = ImageDraw.Draw(p)
        d.text((424, p.height - 260), "4 LIVES LEFT", font=font, fill=(30, 47, 90), anchor="mm")
        out.alpha_composite(p, (x, 20))
        x += 868
    return out.resize((out.width // 2, out.height // 2), Image.LANCZOS)


def main():
    os.makedirs(OUT, exist_ok=True)
    shots = []
    for name, (box, seam) in VARIANTS.items():
        with tempfile.TemporaryDirectory() as tmp:
            if box or seam:
                render(box, seam, tmp)
                folder = tmp
            else:
                folder = YARN
            s = scene(folder)
        s.save(os.path.join(OUT, name + ".png"))
        shots.append((name, s))
    sheet = Image.new("RGBA", (shots[0][1].width, (shots[0][1].height + 40) * len(shots)), (200, 196, 192, 255))
    d = ImageDraw.Draw(sheet)
    for i, (name, s) in enumerate(shots):
        y = i * (s.height + 40)
        d.text((10, y + 6), name, fill=(20, 30, 60), font=ImageFont.truetype(FONT, 26))
        sheet.alpha_composite(s, (0, y + 40))
    sheet.save(os.path.join(OUT, "all_insets.png"))


if __name__ == "__main__":
    main()
