"""The three power-up icons as real 3D renders (Blender, no external art): chunky twisted yarn, plush arrow heads, a spool
with wings (Pick), a spool dropping into an empty rack socket (+1 Slot). Each icon is rendered in layers (back to front) so yarn_ui.py can outline them.

1. "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup -P Tools/booster_icons.py
   (optional: -- <out folder> <pixels> <samples> <pick,shuffle,slot>)  -> Tools/ui_source/booster_<icon>_<layer>.png
2. python Tools/yarn_ui.py  -> Assets/Game/Art/UI/Yarn/yarn_icon_*.png

Colours against the raspberry button: pick = golden spool with white wings, shuffle = cyan + warm orange, slot = lavender socket + green spool.
"""
import bpy, bmesh, math, os, sys
from mathutils import Vector

TOOLS = os.path.dirname(os.path.abspath(__file__))
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = args[0] if len(args) > 0 else os.path.join(TOOLS, "ui_source")
SIZE = int(args[1]) if len(args) > 1 else 640
SAMPLES = int(args[2]) if len(args) > 2 else 128
NAMES = args[3].split(",") if len(args) > 3 else ["pick", "shuffle", "slot"]
FONT = os.path.join(TOOLS, "..", "Assets", "Game", "Art", "Fonts", "LilitaOne-Regular.ttf")

def srgb(h):
    h = h.lstrip("#"); c = [int(h[i:i+2], 16) / 255 for i in (0, 2, 4)]
    return tuple((x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4) for x in c) + (1,)

def material(name, light, dark, rough=0.42, coat=0.35, bump=0.0):
    """Two-tone: lit parts in 'light', parts turned down / away in the hue-shifted 'dark'."""
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    geo = nt.nodes.new("ShaderNodeNewGeometry"); dot = nt.nodes.new("ShaderNodeVectorMath"); dot.operation = "DOT_PRODUCT"
    dot.inputs[1].default_value = Vector((-0.45, -0.35, 0.82)).normalized()
    ramp = nt.nodes.new("ShaderNodeValToRGB"); ramp.color_ramp.elements[0].position = 0.18; ramp.color_ramp.elements[1].position = 0.72
    ramp.color_ramp.elements[0].color = srgb(dark); ramp.color_ramp.elements[1].color = srgb(light)
    rng = nt.nodes.new("ShaderNodeMapRange"); rng.inputs[1].default_value = -1; rng.inputs[2].default_value = 1
    nt.links.new(geo.outputs["Normal"], dot.inputs[0]); nt.links.new(dot.outputs["Value"], rng.inputs[0])
    nt.links.new(rng.outputs[0], ramp.inputs[0]); nt.links.new(ramp.outputs[0], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = rough; b.inputs["Coat Weight"].default_value = coat; b.inputs["Coat Roughness"].default_value = 0.18
    nt.links.new(ramp.outputs[0], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = 0.16
    return m

def curve(points, radius, mat, cyclic=False, radii=None):
    c = bpy.data.curves.new("c", "CURVE"); c.dimensions = "3D"; c.bevel_depth = radius; c.bevel_resolution = 8; c.use_fill_caps = True
    s = c.splines.new("POLY"); s.points.add(len(points) - 1); s.use_cyclic_u = cyclic
    for i, p in enumerate(points):
        s.points[i].co = (*p, 1); s.points[i].radius = radii[i] if radii else 1
    o = bpy.data.objects.new("c", c); bpy.context.collection.objects.link(o); c.materials.append(mat)
    c.use_path = False
    for sp in c.splines: sp.use_smooth = True
    return o

def ball(p, r, mat, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=24, radius=r, location=p)
    o = bpy.context.object; o.scale = scale; bpy.ops.object.shade_smooth(); o.data.materials.append(mat); return o

def rope(path, strand, offset, twist, mats, round_start=True, taper=0.0, taper_len=1.2):
    """Thick yarn: strands twisted around the path (points in the XZ plane, Y = toward the camera is negative)."""
    n = len(path); lens = [0]
    for i in range(1, n): lens.append(lens[-1] + (path[i] - path[i-1]).length)
    k = len(mats)
    for s, mat in enumerate(mats):
        pts, rad = [], []
        for i, p in enumerate(path):
            t = (path[min(i+1, n-1)] - path[max(i-1, 0)]).normalized(); side = t.cross(Vector((0, 1, 0))).normalized(); up = Vector((0, 1, 0))
            a = lens[i] * twist + s * 2 * math.pi / k
            e = 1.0
            if round_start: # strands close into a round end
                e = math.sqrt(max(0.0, 1 - max(0, 1 - lens[i] / (strand * 1.5)) ** 2)); e = max(e, 0.05)
            thin = 1 - taper * max(0, 1 - lens[i] / taper_len)
            pts.append(p + (side * math.cos(a) + up * math.sin(a)) * offset * e * thin); rad.append((0.35 + 0.65 * e) * thin)
        curve(pts, strand, mat, radii=rad)
    return lens[-1]

HEAD_FRONT = -0.42

def head(tip, back_dir, length, width, mat, trim_mat, depth=0.40, trim=0.125):
    """Plush arrow head: pillowy rounded triangle with a yarn cord sewn around its edge."""
    tip = tip + Vector((0, HEAD_FRONT, 0))                # nearer to the camera, so the rope slips in under it
    d = -back_dir.normalized(); side = d.cross(Vector((0, 1, 0))).normalized()
    corners = [tip, tip - d * length + side * width / 2, tip - d * length - side * width / 2]
    mid = sum(corners, Vector()) / 3
    ring = []; r = 0.20
    for i in range(3):
        a, b, c = corners[i-1], corners[i], corners[(i+1) % 3]
        u, v = (a - b).normalized(), (c - b).normalized(); half = math.acos(max(-1, min(1, u.dot(v)))) / 2
        off = r / math.tan(half); centre = b + (u + v).normalized() * (r / math.sin(half))
        p0, p1 = b + u * off - centre, b + v * off - centre
        for j in range(13):
            q = (p0 * (1 - j / 12) + p1 * (j / 12)).normalized() * r; ring.append(centre + q)
    dense = []
    for i, p in enumerate(ring):
        q = ring[(i+1) % len(ring)]; m = max(1, int((q - p).length / 0.04))
        dense += [p.lerp(q, j / m) for j in range(m)]
    # pillow: rings shrinking to the middle, bulging toward the camera and away from it
    bm = bmesh.new(); L = 14; layers = []
    for sign in (-1, 1):
        rows = []
        for l in range(L):
            f = l / L; rows.append([bm.verts.new(mid + (p - mid) * (1 - f) + Vector((0, sign * depth * math.sqrt(1 - (1 - f) ** 2), 0))) for p in dense])
        top = bm.verts.new(mid + Vector((0, sign * depth, 0)))
        for l in range(L - 1):
            for i in range(len(dense)):
                j = (i+1) % len(dense); bm.faces.new((rows[l][i], rows[l][j], rows[l+1][j], rows[l+1][i]))
        for i in range(len(dense)): bm.faces.new((rows[-1][i], rows[-1][(i+1) % len(dense)], top))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("h"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("h", me); bpy.context.collection.objects.link(o)
    for f in me.polygons: f.use_smooth = True
    me.materials.append(mat)
    if trim_mat: curve([p + (p - mid).normalized() * 0.0 for p in dense], trim, trim_mat, cyclic=True)

def arc(cx, cz, r, a0, a1, n=160, y=0):
    return [Vector((cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), y, cz + r * math.sin(math.radians(a0 + (a1 - a0) * i / n)))) for i in range(n + 1)]

def stage(scale, pitch=0):
    s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.samples = SAMPLES; s.cycles.use_denoising = True
    s.render.resolution_x = s.render.resolution_y = SIZE; s.render.film_transparent = True
    s.view_settings.view_transform = "Standard"; s.view_settings.look = "None"
    s.world = bpy.data.worlds.new("w"); s.world.use_nodes = True; s.world.node_tree.nodes["Background"].inputs[0].default_value = (0.80, 0.86, 1, 1); s.world.node_tree.nodes["Background"].inputs[1].default_value = 0.55
    def light(loc, power, size, col):
        l = bpy.data.lights.new("l", "AREA"); l.energy = power; l.size = size; l.color = col; o = bpy.data.objects.new("l", l); o.location = loc
        o.rotation_euler = (-Vector(loc)).to_track_quat("-Z", "Y").to_euler(); bpy.context.collection.objects.link(o)
    light((-4, -5, 6), 420, 2.4, (1, 0.97, 0.92)); light((5, -4, 1), 90, 4, (1, 0.8, 0.9)); light((2, 4, 5), 260, 3, (1, 1, 1))
    c = bpy.data.cameras.new("c"); c.type = "ORTHO"; c.ortho_scale = scale; o = bpy.data.objects.new("c", c)
    p = math.radians(pitch); o.location = (0, -12 * math.cos(p), 12 * math.sin(p)); o.rotation_euler = (math.radians(90) - p, 0, 0)
    bpy.context.collection.objects.link(o); s.camera = o

def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)

GOLD = [("#FFDF3C", "#F2940F"), ("#FFEC7A", "#F7A51C"), ("#FFD228", "#EA820C")]
TEAL = [("#35E6DC", "#0E8FB0"), ("#7BF5EA", "#18A6C0"), ("#1FD3CF", "#0B7FA3")]
ORANGE = [("#FFC23C", "#F27A12"), ("#FFDA7C", "#F79422"), ("#FFB22C", "#EA6C0E")]
LIME = [("#9BE86A", "#2FA04A"), ("#C9F7A0", "#55BC62")]

def mats(pairs, n): return [material(n + str(i), *p) for i, p in enumerate(pairs)]

def bobbin(x, z0, k0, yarn, disc_m, hole, rows=3):
    """A small spool: two glossy discs and fat two-ply yarn."""
    def disc(r, h): return [(r-.17, -h), (r-.07, -h+.03), (r-.015, -h+.09), (r, 0), (r-.015, h-.09), (r-.07, h-.03), (r-.17, h), (r*.52, h-.015), (r*.44, h-.05), (0.02, h-.05)]
    S = lambda prof: [(a * k0, b * k0) for a, b in prof]
    lathe(S(disc(1.06, 0.19)), disc_m, x, z0 + 0.80 * k0); lathe(S(disc(1.06, 0.19)), disc_m, x, z0 - 0.72 * k0)
    lathe([(0.02, 0), (0.20, 0), (0.20, 0.02), (0.02, 0.02)], hole, x, z0 + 0.945 * k0)
    R = 0.74 * k0
    for k in range(rows):
        z = z0 + (0.46 - k * 0.42) * k0; tilt = 0.06 * (1 if k % 2 else -1)
        for st, mt in ((0, yarn[0]), (math.pi, yarn[1])):
            pts = []
            for i in range(240):
                a = 2*math.pi*i/240; rad = Vector((math.cos(a), math.sin(a), 0)); w = a * 8 + st
                pts.append(Vector((x, 0, z + tilt * math.cos(a))) + rad * R + (rad * math.cos(w) + Vector((0, 0, 1)) * math.sin(w)) * 0.105 * k0)
            curve(pts, 0.15 * k0, mt, cyclic=True)

def pick(layer):
    """Any spool, flying to the rack: a golden spool with two fluffy wings."""
    stage(5.0, pitch=24)
    if layer == 0: # wings: fat rounded feathers fanned out, the top one longest
        light = material("feather", "#FFFFFF", "#8FC4F2", rough=0.35, coat=0.4); soft = material("feather2", "#E6F5FF", "#6FAEE8", rough=0.35, coat=0.4)
        for side in (-1, 1):
            for k, (angle, length, width) in enumerate(((66, 1.78, 0.38), (42, 1.72, 0.36), (17, 1.42, 0.33), (-9, 1.02, 0.29))):
                a = math.radians(angle); root = Vector((side * 0.62, 0.25 - k * 0.12, 0.18 - k * 0.16)); d = Vector((side * math.cos(a), 0, math.sin(a)))
                n = 40; pts = [root + d * length * i / n + Vector((0, 0, 1)) * 0.16 * math.sin(math.pi * i / n) for i in range(n + 1)]
                rad = [0.42 + 0.58 * math.sin(math.pi * min(1, 0.16 + 0.70 * i / n)) for i in range(n + 1)]
                rad[-1] *= 0.62; rad[-2] *= 0.84
                curve(pts, width, (light, soft)[k % 2], radii=rad); ball(pts[-1], width * rad[-1], (light, soft)[k % 2])
    else:
        bobbin(0, -0.10, 0.90, mats(GOLD, "g"), material("disc", "#FFD93B", "#E8800F", rough=0.25, coat=0.6), material("hole", "#B9650B", "#6E3606", rough=0.6, coat=0))

def shuffle(layer):
    stage(4.9)
    def s_path(z0, z1):
        pts = []
        for i in range(161):
            t = i / 160; x = -2.15 + 2.75 * t; k = max(0, min(1, (t - 0.05) / 0.84)); k = k * k * (3 - 2 * k)
            pts.append(Vector((x, 0, z0 + (z1 - z0) * k)))
        return pts
    m = mats(TEAL, "t") if layer == 0 else mats(ORANGE, "o"); z = 0.84 if layer == 0 else -0.84
    path = s_path(z, -z); rope(path, 0.195, 0.175, 3.0, m); e = path[-1]
    head(e + Vector((1.10, 0, 0)), Vector((-1, 0, 0)), 1.26, 1.50, m[0], m[1])

def lathe(prof, mat, x, z):
    bm = bmesh.new(); N = 96; rows = [[bm.verts.new((r * math.cos(2*math.pi*i/N), r * math.sin(2*math.pi*i/N), h)) for i in range(N)] for r, h in prof]
    for a in range(len(rows) - 1):
        for i in range(N): bm.faces.new((rows[a][i], rows[a][(i+1) % N], rows[a+1][(i+1) % N], rows[a+1][i]))
    bm.faces.new(rows[-1]); bm.faces.new(rows[0][::-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("l"); bm.to_mesh(me); bm.free(); ob = bpy.data.objects.new("l", me); bpy.context.collection.objects.link(ob); me.materials.append(mat)
    for f in me.polygons: f.use_smooth = True
    ob.location = (x, 0, z); return ob

def slot(layer):
    P = 34; stage(4.6, pitch=P); X = -0.12; R0 = 1.46; Z0 = -1.15
    if layer == 0: # the rack's empty place: deep dark hole with a raised ring (the rack's purple, brighter)
        dark = material("dark", "#4A2A66", "#1C0A2A", rough=0.7, coat=0); rim = material("rim", "#CDBBFF", "#6A4BC0", rough=0.28, coat=0.6)
        lathe([(0.02, 0), (R0, 0), (R0, 0.02), (0.02, 0.02)], dark, X, Z0)
        curve([Vector((X + R0 * math.cos(a), R0 * math.sin(a), Z0 + 0.02)) for a in [2*math.pi*i/128 for i in range(128)]], 0.22, rim, cyclic=True)
    elif layer == 1: # a small spool dropping into it
        x = -0.54; z0 = 0.09; k0 = 0.74
        lime = mats(LIME, "l"); disc_m = material("disc", "#74D94C", "#1F8440", rough=0.25, coat=0.6); hole = material("hole", "#1F7038", "#0F4A28", rough=0.6, coat=0)
        bobbin(x, z0, k0, lime, disc_m, hole)
    else: # puffy "+1": the two signs apart, shaded toward the base
        white = material("white", "#FFFFFF", "#B9A9DC", rough=0.25, coat=0.6); nt = white.node_tree; b = nt.nodes["Principled BSDF"]
        tc = nt.nodes.new("ShaderNodeTexCoord"); sp = nt.nodes.new("ShaderNodeSeparateXYZ"); g = nt.nodes.new("ShaderNodeValToRGB") # cool shade toward the base
        g.color_ramp.elements[0].position = 0.0; g.color_ramp.elements[0].color = srgb("#B7A8E6"); g.color_ramp.elements[1].position = 0.62; g.color_ramp.elements[1].color = srgb("#FFFFFF")
        nt.links.new(tc.outputs["Generated"], sp.inputs[0]); nt.links.new(sp.outputs[1], g.inputs[0]); nt.links.new(g.outputs[0], b.inputs["Base Color"]); b.inputs["Emission Strength"].default_value = 0.05
        p = math.radians(P); up = Vector((0, math.sin(p), math.cos(p))); front = Vector((0, -math.cos(p), math.sin(p)))
        for text, u, v, size in (("+", 0.68, 0.80, 1.55), ("1", 1.52, 0.66, 1.95)):
            f = bpy.data.curves.new("t", "FONT"); f.body = text; f.font = bpy.data.fonts.load(FONT); f.size = size; f.extrude = 0.12; f.bevel_depth = 0.11; f.bevel_resolution = 8; f.align_x = "CENTER"
            o = bpy.data.objects.new("t", f); bpy.context.collection.objects.link(o); f.materials.append(white); o.rotation_euler = (math.radians(90) - p, 0, 0)
            o.location = Vector((u, 0, 0)) + up * v + front * 3

LAYERS = {"pick": 2, "shuffle": 2, "slot": 3}
RECIPES = {"pick": pick, "shuffle": shuffle, "slot": slot}
for n in NAMES:
    for k in range(LAYERS[n]):
        clear(); RECIPES[n](k); bpy.context.scene.render.filepath = "%s/booster_%s_%d.png" % (OUT, n, k); bpy.ops.render.render(write_still=True)
    print("DONE", n)
