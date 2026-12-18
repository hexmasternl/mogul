"""The visitor review set (look-and-feel §8.10, game-art-detail-visitors task 6.1) on the shared review stage.

    blender -b art/blender/characters/visitors/visitors.blend --factory-startup \
        --python art/blender/characters/visitors/review_visitors.py -- [--tag new|current] [--out <folder>]

Renders into <out> (default art/blender/characters/visitors/review/):
- visitors_<tag>_female.png, visitors_<tag>_male.png: the ten designs per sex posed with the game's Ready clip and
  gear, each in its own fixed look (seeded by its id), so running this on the current figure's blend (--tag current)
  gives the same colours and poses for comparison;
- visitors_<tag>_variety.png: female.ski.05 in eight random looks;
- visitors_<tag>_crowd_40m_x4.png: 36 random visitors from the game camera at 40 m (pitch and 60 degree field of
  view of CameraSettings), cropped at true pixel size and enlarged 4 x nearest neighbour.
Looks follow VisitorAppearanceGenerator (palette per sport, trousers never the jacket colour, headwear and accent
half neutrals, equipment bright or classic, 6 skin tones, 6 hair colours, height 0.94-1.06). The material is a
review stand-in for Mogul/Visitor: the look's swatch per region (vertex colour R/G) and roughness from the gloss
(vertex colour B).
"""
import math
import os
import random
import sys

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(os.path.dirname(HERE))
for p in (HERE, ART):
    if p not in sys.path:
        sys.path.insert(0, p)
import animate_visitors as a  # noqa: E402
import mogul_blender as mb  # noqa: E402
import review_kit as rk  # noqa: E402

CLASSIC = ["navy", "rubber", "signal-red", "snow", "concrete"]
BRIGHT = ["lemon", "turquoise", "pink", "rescue-orange", "lime"]
EARTH = ["olive", "sand", "copper", "bark", "rubber"]
JACKETS = {"classic": ["navy", "signal-red", "rubber"], "bright": BRIGHT, "earth": ["olive", "copper", "bark"]}
CLOTHING = {"classic": CLASSIC, "bright": BRIGHT, "earth": EARTH}
NEUTRALS = ["rubber", "concrete", "snow"]
SKIN = ["skin-pale", "skin", "skin-tan", "skin-olive", "skin-brown", "skin-dark"]
HAIR = ["tyre", "timber-dark", "timber", "hay", "bark-red", "concrete"]
WEIGHTS = {"Ski": (45, 40, 15), "Snowboard": (20, 35, 45)}


def look(sport, rng):
    """[jacket, trousers, headwear, accent, equipment, skin, hair] swatch names and a height scale."""
    roll = rng.randrange(100)
    c, b, _ = WEIGHTS[sport]
    palette = "classic" if roll < c else ("bright" if roll < c + b else "earth")
    clothing = CLOTHING[palette]
    jacket = rng.choice(JACKETS[palette])
    trousers = rng.choice([s for s in clothing if s != jacket])
    headwear = rng.choice(NEUTRALS) if rng.randrange(100) < 50 else rng.choice(clothing)
    accent = rng.choice(NEUTRALS) if rng.randrange(100) < 50 else rng.choice(clothing)
    swatches = [jacket, trousers, headwear, accent, rng.choice(BRIGHT + CLASSIC), rng.choice(SKIN), rng.choice(HAIR)]
    return swatches, 0.94 + rng.random() * 0.12


def linear(name):
    h = mb.COLOURS[name]
    srgb = [int(h[k:k + 2], 16) / 255.0 for k in (0, 2, 4)]
    return [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in srgb]


def material():
    mat = bpy.data.materials.get("VisitorReview")
    if mat:
        return mat
    mat = bpy.data.materials.new("VisitorReview")
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    col = nt.nodes.new("ShaderNodeAttribute")
    col.attribute_name = "Look"
    nt.links.new(col.outputs["Color"], bsdf.inputs["Base Color"])
    reg = nt.nodes.new("ShaderNodeAttribute")
    reg.attribute_name = "Region"
    sep = nt.nodes.new("ShaderNodeSeparateColor")
    nt.links.new(reg.outputs["Color"], sep.inputs["Color"])
    rough = nt.nodes.new("ShaderNodeMath")
    rough.operation = "MULTIPLY_ADD"
    rough.inputs[1].default_value = -0.6
    rough.inputs[2].default_value = 0.85
    nt.links.new(sep.outputs[2], rough.inputs[0])
    nt.links.new(rough.outputs[0], bsdf.inputs["Roughness"])
    return mat


def paint(objs, swatches):
    lin = [linear(s) for s in swatches]
    for o in objs:
        me = o.data
        reg = me.color_attributes.get("Region")
        if reg is None:
            continue
        lk = me.color_attributes.get("Look") or me.color_attributes.new("Look", "FLOAT_COLOR", "POINT")
        for i, d in enumerate(reg.data):
            r = round(d.color[0] * 255)
            c = lin[r] if r < 7 else linear(mb.SWATCHES[round(d.color[1] * 255)])
            lk.data[i].color = (*c, 1.0)
        me.materials.clear()
        me.materials.append(material())


def figure(name, clip, frame, matrix, swatches, col):
    objs = a.snapshot(name, clip, frame, matrix)
    for o in objs:
        col.objects.link(o)
    paint(objs, swatches)
    return objs


def designs(sex):
    return sorted(o.name for o in bpy.data.objects
                  if o.type == "EMPTY" and o.name.startswith(f"Visitor_{sex}_") and len(o.name.split("_")) == 4)


def ready(name):
    return "Ready_Board" if "_Snowboard_" in name else "Ready_Ski"


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    tag = args[args.index("--tag") + 1] if "--tag" in args else "new"
    out = args[args.index("--out") + 1] if "--out" in args else os.path.join(HERE, "review")
    os.makedirs(out, exist_ok=True)
    scene = bpy.context.scene
    for o in scene.objects:
        o.hide_render = True
    sun, cam = rk.build_stage(scene)
    col = bpy.data.collections.new("VisitorReview")
    scene.collection.children.link(col)
    made = []
    # Lineups: each design in its own seeded look, Ready pose with gear, facing the camera (front-left).
    for sex in ("Female", "Male"):
        names = designs(sex)
        objs = []
        for i, n in enumerate(names):
            sw, h = look("Snowboard" if "_Snowboard_" in n else "Ski", random.Random(n))
            m = Matrix.Translation(((i - (len(names) - 1) / 2) * 1.5, 0, 0)) @ Matrix.Scale(h, 4)
            objs += figure(n, ready(n), 15, m, sw, col)
        rk._aim(cam, Vector((-1.6, -10.5, 2.2)), Vector((0, 0, 0.85)), math.radians(30), (2400, 800))
        made.append(rk._render(os.path.join(out, f"visitors_{tag}_{sex.lower()}.png")))
        a.cleanup(objs)
    # One design in eight random looks.
    rng = random.Random(8)
    objs = []
    for i in range(8):
        sw, h = look("Ski", rng)
        m = Matrix.Translation(((i - 3.5) * 1.3, 0, 0)) @ Matrix.Scale(h, 4)
        objs += figure("Visitor_Female_Ski_05", "Ready_Ski", 15, m, sw, col)
    rk._aim(cam, Vector((-1.4, -8.0, 2.0)), Vector((0, 0, 0.85)), math.radians(36), (2000, 800))
    made.append(rk._render(os.path.join(out, f"visitors_{tag}_variety.png")))
    a.cleanup(objs)
    # 36 random visitors from the game camera at 40 m, true pixels x 4.
    rng = random.Random(36)
    every = designs("Female") + designs("Male")
    clips = {"Ski": ["Ready_Ski", "Run_Straight_Ski", "Stand_Hold_Ski", "Rest_Stand"],
             "Snowboard": ["Ready_Board", "Run_Straight_Board", "Stand_Hold_Board", "Rest_Stand"]}
    objs, pts = [], []
    for k in range(36):
        n = rng.choice(every)
        sport = "Snowboard" if "_Snowboard_" in n else "Ski"
        sw, h = look(sport, rng)
        x, y = (k % 6 - 2.5) * 1.6 + rng.uniform(-0.3, 0.3), (k // 6 - 2.5) * 1.8 + rng.uniform(-0.3, 0.3)
        m = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(rng.uniform(-0.6, 0.6), 4, "Z") @ Matrix.Scale(h, 4)
        objs += figure(n, rng.choice(clips[sport]), rng.randrange(30), m, sw, col)
    for o in objs:
        pts += [o.matrix_world @ Vector(c) for c in o.bound_box]
    pitch = rk.game_pitch(40.0)
    eye = rk._orbit(Vector((0, 0, 0.9)), 40.0, pitch, rk.GAME_YAW)
    rk._aim(cam, eye, Vector((0, 0, 0.9)), rk.GAME_FOV, rk.GAME_FRAME)
    frame = rk._render(os.path.join(out, f"visitors_{tag}_crowd_40m_frame.png"))
    made.append(rk.crop_true_pixels(frame, pts, cam, os.path.join(out, f"visitors_{tag}_crowd_40m_x4.png"))[0])
    os.remove(frame)
    a.cleanup(objs)
    print("RENDERS", made)


if __name__ == "__main__":
    main()
