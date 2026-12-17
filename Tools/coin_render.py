"""The coin as a real 3D render (Blender, no external art), same look as the power-up icons (booster_icons.py):
a chunky gold coin with a raised rim, a reeded edge (so it reads as a thick coin while it turns) and an embossed ball
of yarn with a loose strand in the middle - the game's own mark.

1. "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup -P Tools/coin_render.py
   (optional: -- <out folder> <icon pixels> <frame pixels> <samples> <frames>)
   -> Tools/ui_source/coin_icon.png (turned a little, for the coin bar / buttons) and coin_spin_00..NN.png (one full turn)
2. python Tools/yarn_ui.py  -> Assets/Game/Art/UI/Yarn/yarn_coin*.png, yarn_coin_spin_*.png
"""
import bpy, math, os, sys
from mathutils import Vector, Matrix

TOOLS = os.path.dirname(os.path.abspath(__file__))
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = os.path.abspath(args[0]) if len(args) > 0 else os.path.join(TOOLS, "ui_source")  # absolute: Blender runs from its own folder
ICON = int(args[1]) if len(args) > 1 else 512
FRAME = int(args[2]) if len(args) > 2 else 256
SAMPLES = int(args[3]) if len(args) > 3 else 96
FRAMES = int(args[4]) if len(args) > 4 else 12

THICK = 0.30          # coin thickness (radius 1)
RIM_IN = 0.80         # where the raised rim starts
REEDS = 56            # notches around the edge


def srgb(h):
    h = h.lstrip("#"); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple((x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4) for x in c) + (1,)


def material(name, light, dark, rough=0.3, metal=0.35, coat=0.5):
    """Two-tone gold: faces toward the key light in 'light', faces turned away in the warmer 'dark' (as the icons)."""
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    geo = nt.nodes.new("ShaderNodeNewGeometry"); dot = nt.nodes.new("ShaderNodeVectorMath"); dot.operation = "DOT_PRODUCT"
    dot.inputs[1].default_value = Vector((-0.45, -0.55, 0.70)).normalized()
    ramp = nt.nodes.new("ShaderNodeValToRGB"); ramp.color_ramp.elements[0].position = 0.15; ramp.color_ramp.elements[1].position = 0.75
    ramp.color_ramp.elements[0].color = srgb(dark); ramp.color_ramp.elements[1].color = srgb(light)
    rng = nt.nodes.new("ShaderNodeMapRange"); rng.inputs[1].default_value = -1; rng.inputs[2].default_value = 1
    nt.links.new(geo.outputs["Normal"], dot.inputs[0]); nt.links.new(dot.outputs["Value"], rng.inputs[0])
    nt.links.new(rng.outputs[0], ramp.inputs[0]); nt.links.new(ramp.outputs[0], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    b.inputs["Coat Weight"].default_value = coat; b.inputs["Coat Roughness"].default_value = 0.12
    nt.links.new(ramp.outputs[0], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = 0.22
    return m


def smooth(o, bevel=0.0, segments=4):
    if bevel > 0:
        mod = o.modifiers.new("b", "BEVEL"); mod.width = bevel; mod.segments = segments; mod.limit_method = "ANGLE"
    for p in o.data.polygons:
        p.use_smooth = True
    return o


def cylinder(r, depth, y, mat, verts=96, bevel=0.0):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=depth, location=(0, y, 0), rotation=(math.pi / 2, 0, 0))
    o = bpy.context.object; o.data.materials.append(mat); return smooth(o, bevel)


def torus(major, minor, y, mat):
    bpy.ops.mesh.primitive_torus_add(major_segments=96, minor_segments=16, major_radius=major, minor_radius=minor,
                                     location=(0, y, 0), rotation=(math.pi / 2, 0, 0))
    o = bpy.context.object; o.data.materials.append(mat); return smooth(o)


def curve(points, radius, mat):
    c = bpy.data.curves.new("c", "CURVE"); c.dimensions = "3D"; c.bevel_depth = radius; c.bevel_resolution = 6; c.use_fill_caps = True
    s = c.splines.new("POLY"); s.points.add(len(points) - 1)
    for i, p in enumerate(points):
        s.points[i].co = (*p, 1)
    s.use_smooth = True
    o = bpy.data.objects.new("c", c); bpy.context.collection.objects.link(o); c.materials.append(mat)
    return o


def yarn_ball(face, mat, wrap):
    """Embossed ball of yarn on one face (face = -1 front, +1 back): a dome with strands wound round it and a loose end."""
    y0 = face * (THICK / 2)
    r = 0.40
    bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=24, radius=r, location=(0, y0, 0.02))
    dome = bpy.context.object; dome.scale = (1, 0.38, 1); dome.data.materials.append(mat); smooth(dome)  # low relief: edge-on it still reads as a coin
    # wraps: two bundles of parallel strands crossing each other (how a ball of yarn is drawn), plus its outline
    rings = [(0.0, 0.0, 0.0)]
    for tilt, turn in ((1.0, 0.45), (-0.95, -0.55)):
        for d in (-0.2, -0.07, 0.07, 0.2):
            rings.append((tilt, turn, d))
    for tilt, turn, d in rings:
        rot = Matrix.Rotation(turn, 3, "Y") @ Matrix.Rotation(tilt, 3, "X")
        rr = math.sqrt(max(0.0, (r + 0.01) ** 2 - d * d))
        pts = []
        for i in range(73):
            a = 2 * math.pi * i / 72
            p = rot @ Vector((math.cos(a) * rr, math.sin(a) * rr, d))
            p = Vector((p.x, p.z, p.y))                       # ring stands facing the camera
            if p.y * face < 0:                                 # only the half that stands out of this face
                pts.append(None); continue
            pts.append(Vector((p.x, y0 + p.y * 0.44, p.z + 0.02)))   # a little above the dome: the strands stand out
        if pts[0] is not None and pts[-1] is not None:         # a run that wraps past the start: join it
            k = pts.index(None) if None in pts else len(pts)
            pts = pts[k:] + pts[1:k]
        run = []
        for p in pts + [None]:
            if p is None:
                if len(run) > 3:
                    curve(run, 0.03, wrap)
                run = []
            else:
                run.append(p)
    # the loose strand: leaves the ball at the lower right and curls along the field
    tail = []
    for i in range(40):
        t = i / 39
        a = -0.55 - t * 2.6
        rad = r * (1.0 + 0.55 * t)
        tail.append(Vector((math.cos(a) * rad, y0 + face * (0.012 - 0.01 * t), math.sin(a) * rad * 0.95 + 0.02)))
    curve(tail, 0.036, wrap)


def coin():
    gold = material("gold", "#FFE173", "#E8901C")
    rim = material("rim", "#FFF0A6", "#F0A126", rough=0.24)
    deep = material("deep", "#F6B93A", "#C8670E", rough=0.4)
    ball = material("ball", "#FFB84A", "#C8650C", rough=0.5, metal=0.1, coat=0.15)  # the ball of yarn: warm amber, solid
    wrap = material("wrap", "#C9620E", "#7A3005", rough=0.55, metal=0.05, coat=0.1)  # its strands: darker, so they read   # deeper amber: the yarn reads even at 60 px
    cylinder(1.0, THICK, 0, gold, bevel=0.06)                                # body
    cylinder(RIM_IN, THICK + 0.012, 0, deep)                                  # the sunk field (slightly darker)
    for face in (-1, 1):
        torus((1.0 + RIM_IN) / 2, (1.0 - RIM_IN) / 2 * 0.62, face * THICK / 2, rim)  # raised rim, both faces
        yarn_ball(face, ball, wrap)
    for i in range(REEDS):                                                     # reeded edge
        a = 2 * math.pi * i / REEDS
        bpy.ops.mesh.primitive_cube_add(size=1, location=(math.cos(a) * 0.985, 0, math.sin(a) * 0.985), rotation=(0, -a, 0))
        o = bpy.context.object; o.scale = (0.03, THICK * 0.7, 0.026)   # grooves sunk into the edge, not teeth; o.data.materials.append(deep)
    bpy.ops.object.select_all(action="SELECT")
    cam = bpy.context.scene.camera
    if cam:
        cam.select_set(False)
    for o in bpy.context.scene.objects:
        if o.type == "LIGHT":
            o.select_set(False)
    root = bpy.data.objects.new("coin", None); bpy.context.collection.objects.link(root)
    for o in bpy.context.selected_objects:
        o.parent = root
    return root


def stage(scale):
    s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.samples = SAMPLES; s.cycles.use_denoising = True
    s.render.film_transparent = True
    s.view_settings.view_transform = "Standard"; s.view_settings.look = "None"
    s.world = bpy.data.worlds.new("w"); s.world.use_nodes = True
    s.world.node_tree.nodes["Background"].inputs[0].default_value = (0.95, 0.88, 0.75, 1); s.world.node_tree.nodes["Background"].inputs[1].default_value = 0.6

    def light(loc, power, size, col):
        l = bpy.data.lights.new("l", "AREA"); l.energy = power; l.size = size; l.color = col
        o = bpy.data.objects.new("l", l); o.location = loc; bpy.context.collection.objects.link(o)
        o.rotation_euler = (Vector((0, 0, 0)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()

    light((-4, -5, 6), 520, 2.4, (1, 0.97, 0.9)); light((5, -4, 1), 110, 4, (1, 0.85, 0.75)); light((2, 4, 5), 260, 3, (1, 1, 1))
    c = bpy.data.cameras.new("c"); c.type = "ORTHO"; c.ortho_scale = scale
    o = bpy.data.objects.new("cam", c); o.location = (0, -10, 0); o.rotation_euler = (math.pi / 2, 0, 0)
    bpy.context.collection.objects.link(o); s.camera = o


def render(path, size):
    s = bpy.context.scene; s.render.resolution_x = s.render.resolution_y = size
    s.render.filepath = path; bpy.ops.render.render(write_still=True)


bpy.ops.wm.read_factory_settings(use_empty=True)
stage(2.45)
root = coin()
root.rotation_euler = (math.radians(8), 0, math.radians(-16))     # the icon: turned a little, so the rim shows it is thick
render(os.path.join(OUT, "coin_icon.png"), ICON)
for i in range(FRAMES):                                              # one full turn round the upright axis
    root.rotation_euler = (math.radians(6), 0, 2 * math.pi * i / FRAMES)
    render(os.path.join(OUT, "coin_spin_%02d.png" % i), FRAME)
print("coin rendered to", OUT)
