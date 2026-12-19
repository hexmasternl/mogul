"""Snow-laden conifers for the base map: spruce (3), pine (3) and bare larch (2), each with LOD0, LOD1 and a
crossed-quad impostor (LOD2), at the look-and-feel §7.12 detail level (game-art-detail-nature design D1, D6, D7).

Spruce: per whorl, branch cards fanning out and drooping (the old frond placement and seeds), each with two side
cards, the `needles` stripe of the atlas along them, and a snow strip on the upper side. Pine: cards in rosettes at the
limb ends (the old cushion clusters) with the long-needle stripe, bark-red limbs. Larch: bare tube branches with
`twigs` cards at their ends and snow along the upper side of the branches. Trunks are `strata` tubes (bark mapping).
LOD1 keeps about a third of the cards, larger, each with a simple snow strip so the snow reads the same from afar
(decision: the design drops LOD1 strips, but without them LOD1 would lose its standing snow at game start).

Build with art/blender/nature/build_nature.py (headless). Budgets: mb.BUDGETS tree-spruce / tree-pine 2,500 / 750,
tree-larch 2,000 / 600; the impostor is 4 triangles. Everything comes from fixed seeds.
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
for p in (HERE, os.path.join(HERE, "nature")):
    if p not in sys.path:
        sys.path.insert(0, p)
import mogul_blender as mb  # noqa: E402
import nature_kit as nk  # noqa: E402

IMPOSTOR_TILES = os.path.join(HERE, "nature", "impostor_tiles")
IMPOSTOR_PNG = os.path.join(mb.REPO, "game", "Assets", "Mogul", "Content", "Textures", "TreeImpostors.png")
IMPOSTOR_SLOTS = 8
UP = Vector((0, 0, 1))
BARK = ("bark", "strata")
BARK_RED = ("bark-red", "strata")
CORE = ("pine-dark", "plain")


def _bent_line(rng, base, height, segments, crook, lean):
    """Trunk points from base up to height, wandering by crook and leaning by lean (both in metres)."""
    pts = [base.copy()]
    drift = Vector((0, 0, 0))
    for k in range(1, segments + 1):
        f = k / segments
        drift += Vector((rng.uniform(-crook, crook), rng.uniform(-crook, crook), 0))
        pts.append(base + Vector((0, 0, height * f)) + drift + lean * f * f)
    return pts


def _at_height(points, z):
    for a, b in zip(points, points[1:]):
        if a.z <= z <= b.z:
            t = (z - a.z) / max(1e-6, b.z - a.z)
            return a.lerp(b, t)
    return points[-1].copy()


def _needle_swatch(rng, f):
    r = rng.random()
    return "pine-dark" if r < 0.35 - 0.2 * f else ("pine-light" if r > 0.85 - 0.2 * f else "pine")


# ---------------------------------------------------------------------------------------------------------
# Spruce


def spruce(name, seed, height, lod, width=0.24, crown_base=0.08, snow=0.7, droop=0.3, gaps=0.08, lean=0.0, density=1.0):
    rng = random.Random(seed * 10 + lod)
    b = nk.Build()
    simple = lod > 0
    tiers = 15 if not simple else 8
    lean_v = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0)).normalized() * lean
    trunk = _bent_line(rng, Vector((0, 0, 0)), height * 0.97, 3 if not simple else 1, height * 0.004, lean_v)
    r0 = height * 0.02
    b.tube(trunk, [r0 * (1 - 0.9 * p.z / height) for p in trunk], 6 if not simple else 4, BARK)
    z0 = height * crown_base
    for t in range(tiers):
        f = t / (tiers - 1)
        z = z0 + (height * 0.93 - z0) * f + rng.uniform(-0.15, 0.15)
        reach = (height * width * (1 - f) ** 0.85 + 0.35) * rng.uniform(0.9, 1.1)
        count = round((8 - 3 * f) if not simple else (5 - 2 * f))
        spin = rng.uniform(0, 2 * math.pi)
        axis = _at_height(trunk, z)
        for i in range(count):
            if not simple and f < 0.8 and rng.random() < gaps:
                continue
            a = spin + 2 * math.pi * i / count + rng.uniform(-0.25, 0.25)
            d = Vector((math.cos(a), math.sin(a), rng.uniform(-0.05, 0.12)))
            length = reach * rng.uniform(0.8, 1.1) * (1.08 if simple else 1.0)
            sag = min(length * droop * rng.uniform(0.7, 1.3), max(0.0, axis.z - 0.1 - 0.05 * length))
            w = max(0.45, length * (0.5 if not simple else 0.75))
            swatch = _needle_swatch(rng, f)
            sec = b.card(axis.copy(), d, length, w, sag, 3 if not simple else 2, "needles", swatch,
                         roll=rng.uniform(-0.25, 0.25))
            if rng.random() < 0.35 + 0.65 * snow:
                b.snow_strip(sec, lift=0.06 + 0.06 * snow, share=0.55 + 0.25 * snow)
            if not simple and rng.random() < density:
                for s in (-1, 1):
                    c, side, hw = sec[1]
                    sd = (d + Vector((-d.y, d.x, 0)) * s * 0.8).normalized()
                    b.card(c + UP * 0.03, sd, length * 0.5, w * 0.6, sag * 0.4, 2, "needles", swatch,
                           roll=rng.uniform(-0.3, 0.3))
    # A dark core so the gaps between the cards read as depth, not sky; a leader with a crossed card on top.
    b.tube([trunk[0] + UP * z0, _at_height(trunk, height * 0.95)], [height * width * (0.3 if not simple else 0.22), 0.05],
           8 if not simple else 5, CORE, bark=False)
    top = _at_height(trunk, height * 0.9)
    for r in (0.0, math.pi / 2):
        b.card(top, UP + Vector((0.02, 0, 0)), height * 0.1, height * 0.03, 0.0, 2, "needles", "pine", roll=r)
    return b


# ---------------------------------------------------------------------------------------------------------
# Pine


def _rosette(b, rng, centre, radius, snow, simple, cards=9):
    spin = rng.uniform(0, 2 * math.pi)
    n = cards if not simple else 5
    radius *= 1.3
    for k in range(n):
        a = spin + 2 * math.pi * k / n + rng.uniform(-0.2, 0.2)
        d = Vector((math.cos(a), math.sin(a), rng.uniform(0.05, 0.5)))
        start = centre - d.normalized() * radius * 0.25
        sec = b.card(start, d, radius * 1.35, radius * 0.9, radius * 0.12, 2 if not simple else 1, "needles_long",
                     _needle_swatch(rng, 0.5), roll=rng.uniform(-0.3, 0.3))
        if k % 2 == 0 and rng.random() < 0.4 + 0.6 * snow:
            b.snow_strip(sec, lift=0.05 + 0.05 * snow, share=0.6, start=0.15, end=0.8)


def pine(name, seed, height, lod, crown_start=0.55, limbs=9, spread=0.16, snow=0.65, lean=0.6, flag=0.0, density=1.0):
    """flag > 0 bends the crown downwind (a pine shaped by the wind near the treeline)."""
    rng = random.Random(seed * 10 + lod)
    b = nk.Build()
    simple = lod > 0
    wind = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0)).normalized()
    trunk = _bent_line(rng, Vector((0, 0, 0)), height * 0.86, 4 if not simple else 2, height * 0.012, wind * lean)
    r0 = height * 0.024
    radii = [r0 * (1 - 0.75 * p.z / height) for p in trunk]
    split = max(1, sum(1 for p in trunk if p.z < height * 0.45))
    b.tube(trunk[:split + 1], radii[:split + 1], 6 if not simple else 4, BARK)
    b.tube(trunk[split:], radii[split:], 6 if not simple else 4, BARK_RED)
    n = limbs if not simple else max(3, round(limbs * 0.75))
    for k in range(n):
        f = (k + rng.uniform(0.1, 0.9)) / n
        z = height * (crown_start + (0.86 - crown_start) * f)
        start = _at_height(trunk, z)
        a = rng.uniform(0, 2 * math.pi)
        d = Vector((math.cos(a), math.sin(a), 0))
        if flag > 0:
            d = (d * (1 - flag) + wind * flag * 1.6).normalized()
        reach = height * spread * (1.15 - 0.6 * f) * rng.uniform(0.7, 1.1)
        bend = start + d * reach * 0.55 + UP * reach * 0.15
        end = start + d * reach + UP * reach * rng.uniform(0.2, 0.45)
        b.tube([start, bend, end], [height * 0.008, height * 0.006, height * 0.004], 4 if not simple else 3, BARK_RED,
               snow_up=0.6 if not simple else None)
        clump = height * rng.uniform(0.08, 0.1) * (1.1 - 0.3 * f)
        _rosette(b, rng, end, clump * (1.25 if simple else 1.0), snow, simple)
        if not simple:
            for _ in range(rng.choice((1, 2, 2)) if rng.random() < density else 0):
                off = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0)).normalized() * clump * 0.9
                _rosette(b, rng, bend.lerp(end, 0.55) + off + UP * clump * 0.2, clump * 0.75, snow, simple, cards=7)
    _rosette(b, rng, trunk[-1] + UP * height * 0.02, height * 0.1 * (1.2 if simple else 1.0), snow, simple, cards=10)
    return b


# ---------------------------------------------------------------------------------------------------------
# Larch: bare in winter


def larch(name, seed, height, lod, width=0.22, crook=0.1, whorls=13, per=4, lean=0.3, density=1.0):
    rng = random.Random(seed * 10 + lod)
    b = nk.Build()
    simple = lod > 0
    lean_v = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0)).normalized() * lean
    trunk = _bent_line(rng, Vector((0, 0, 0)), height, 6 if not simple else 3, height * 0.006 * crook * 10, lean_v)
    r0 = height * 0.024
    b.tube(trunk, [r0 * (1 - 0.95 * p.z / height) for p in trunk], 6 if not simple else 4, BARK,
           snow_up=0.75 if not simple else None)
    twig = ("larch-twig", "plain")
    rows = whorls if not simple else max(5, whorls // 2)
    for w in range(rows):
        f = (w + 0.5) / rows
        z = height * (0.16 + 0.78 * f) + rng.uniform(-0.3, 0.3)
        start = _at_height(trunk, z)
        count = per if not simple else max(2, per - 1)
        spin = rng.uniform(0, 2 * math.pi)
        for k in range(count):
            if not simple and rng.random() < 0.12:
                continue
            a = spin + 2 * math.pi * (k + rng.uniform(-0.3, 0.3)) / count
            d = Vector((math.cos(a), math.sin(a), 0))
            length = (height * width * (1 - f) ** 0.7 + 0.45) * rng.uniform(0.6, 1.2)
            mid = start + d * length * 0.5 + UP * length * rng.uniform(-0.3, -0.08)
            tip = start + d * length + UP * length * rng.uniform(-0.2, 0.15)
            if simple:
                b.tube([start, tip], [height * 0.009, height * 0.003], 3, twig, bark=False)
                b.card(tip.lerp(start, 0.45), tip - start, length * 0.6, length * 0.4, 0.0, 1, "twigs", "larch-twig",
                       roll=rng.uniform(-0.6, 0.6), taper=False)
                continue
            b.tube([start, mid, tip], [height * 0.011, height * 0.007, height * 0.002], 3, twig, snow_up=0.55, bark=False)
            for r in (rng.uniform(-0.3, 0.3), math.pi / 2):
                b.card(mid.lerp(tip, 0.4), tip - mid, length * 0.45, length * 0.3, length * 0.05, 1 if r > 1 else 2,
                       "twigs", "larch-twig", roll=r)
            if f < 0.65 and rng.random() < density:
                side = Vector((-d.y, d.x, 0)) * rng.choice((-1, 1))
                twig_end = mid + (d * 0.6 + side * 0.8).normalized() * length * rng.uniform(0.3, 0.45) - UP * length * rng.uniform(0.05, 0.2)
                b.card(mid, twig_end - mid, (twig_end - mid).length, length * 0.25, 0.0, 1, "twigs", "larch-twig",
                       roll=rng.uniform(-0.4, 0.4))
    return b


# ---------------------------------------------------------------------------------------------------------
# The set. Order is the impostor atlas slot order.

TREES = [
    # name, builder, seed, height, shape
    ("Spruce_A", spruce, 101, 18.0, dict(width=0.17, crown_base=0.06, snow=0.85, droop=0.4, gaps=0.1)),   # tall, slender, heavy snow
    ("Spruce_B", spruce, 202, 13.0, dict(width=0.38, crown_base=0.02, snow=0.55, droop=0.26, gaps=0.05)),   # broad, full to the ground
    ("Spruce_C", spruce, 303, 7.0, dict(width=0.3, crown_base=0.02, snow=0.75, droop=0.2, gaps=0.02)),    # young and dense
    ("Pine_A", pine, 404, 17.0, dict(crown_start=0.6, limbs=10, spread=0.26, snow=0.7, lean=0.5)),       # tall Scots pine, umbrella crown
    ("Pine_B", pine, 505, 12.0, dict(crown_start=0.38, limbs=12, spread=0.22, snow=0.55, lean=0.3)),       # fuller crown, lower down
    ("Pine_C", pine, 606, 9.0, dict(crown_start=0.4, limbs=10, spread=0.3, snow=0.6, lean=1.6, flag=0.75)),  # wind-bent, near the treeline
    ("Larch_A", larch, 707, 15.0, dict(width=0.2, crook=0.08, whorls=17, per=4, lean=0.2)),              # tall and narrow
    ("Larch_B", larch, 808, 11.0, dict(width=0.32, crook=0.2, whorls=13, per=5, lean=0.8)),               # old, broad and crooked
]


def element(name):
    return "tree-" + name.split("_")[0].lower()


def build_tree(name, make, seed, height, shape):
    """LOD0 and LOD1 of one tree, trimmed (fewer side cards / clusters) until both fit the §5 budget."""
    parent = nk.root(name)
    lods = []
    for lod in (0, 1):
        density = 1.0
        while True:
            b = make(name, seed, height, lod, density=density, **shape)
            obj = b.write(f"{name}_LOD{lod}", parent)
            if mb.triangles(obj) <= mb.lod_budget(element(name), lod) or density <= 0.0:
                break
            bpy.data.objects.remove(obj, do_unlink=True)
            density = round(density - 0.1, 2)
        lods.append(obj)
    return lods


def build_all(spacing=16.0):
    """Builds every tree with LOD0 and LOD1 in a row (LOD1 12 m behind); returns the LOD objects."""
    nk.remove([t[0] for t in TREES])
    out = []
    for i, (name, make, seed, height, shape) in enumerate(TREES):
        lods = build_tree(name, make, seed, height, shape)
        bpy.data.objects[name].location = (i * spacing, 0, 0)
        lods[1].location = (0, 12.0, 0)
        out += lods
    return out


def report(path=None):
    lines = []
    for name, *_ in TREES:
        text, over = mb.triangle_report(name, element(name))
        lines.append(text)
    text = "\n\n".join(lines)
    if path:
        with open(path, "w", encoding="utf-8") as fh:
            fh.write(text + "\n")
    return text


def render_impostors():
    """Renders each LOD0 from the side into impostor_tiles/<name>.png (256 x 512, transparent).
    Returns the frame height in metres per tree; the frame is 1 wide by 2 high."""
    scene = bpy.context.scene
    names = [t[0] for t in TREES]
    placed = {}
    for n in names:
        placed[n] = tuple(bpy.data.objects[n].location)
        bpy.data.objects[n].location = (0, 0, 0)
    nk.light_stage()
    cam_data = bpy.data.cameras.get("ImpostorCam") or bpy.data.cameras.new("ImpostorCam")
    cam_data.type = "ORTHO"
    cam = bpy.data.objects.get("ImpostorCam") or bpy.data.objects.new("ImpostorCam", cam_data)
    if cam.name not in scene.collection.objects:
        scene.collection.objects.link(cam)
    previous_camera = scene.camera
    scene.camera = cam
    try:
        scene.render.engine = "CYCLES"
        scene.cycles.samples = 32
        scene.cycles.device = "CPU"
    except (TypeError, AttributeError):
        pass
    scene.render.film_transparent = True
    scene.render.resolution_x, scene.render.resolution_y = 256, 512
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    os.makedirs(IMPOSTOR_TILES, exist_ok=True)
    hidden = {o.name: o.hide_render for o in bpy.data.objects}
    frames = {}
    for n in names:
        lod0 = bpy.data.objects[n + "_LOD0"]
        verts = lod0.data.vertices
        height = max(v.co.z for v in verts)
        half_w = max(max(abs(v.co.x), abs(v.co.y)) for v in verts)
        scale = max(height * 1.02, 4 * half_w * 1.02)
        for o in bpy.data.objects:
            if o.type == "MESH":
                o.hide_render = o.name != n + "_LOD0"
        cam_data.ortho_scale = scale
        cam.location = (0, -50, scale / 2)
        cam.rotation_euler = (math.radians(90), 0, 0)
        scene.render.filepath = os.path.join(IMPOSTOR_TILES, n + ".png")
        bpy.ops.render.render(write_still=True)
        frames[n] = scale
    for o in bpy.data.objects:
        o.hide_render = hidden.get(o.name, False)
    for n in names:
        bpy.data.objects[n].location = placed[n]
    scene.camera = previous_camera
    return frames


def build_impostors(frames):
    """Packs the tiles into TreeImpostors.png (8 slots of 256 x 512) and adds a crossed-quad LOD2 per tree."""
    names = [t[0] for t in TREES]
    width, height = 256 * IMPOSTOR_SLOTS, 512
    atlas = bpy.data.images.get("TreeImpostors") or bpy.data.images.new("TreeImpostors", width, height, alpha=True)
    if tuple(atlas.size) != (width, height):
        atlas.scale(width, height)
    px = [0.0] * (width * height * 4)
    for i, n in enumerate(names):
        tile = bpy.data.images.load(os.path.join(IMPOSTOR_TILES, n + ".png"), check_existing=False)
        tp = list(tile.pixels)
        tw, th = tile.size
        for y in range(th):
            dst = (y * width + i * 256) * 4
            px[dst:dst + tw * 4] = tp[y * tw * 4:(y + 1) * tw * 4]
        bpy.data.images.remove(tile)
    atlas.pixels = px
    atlas.filepath_raw = IMPOSTOR_PNG
    atlas.file_format = "PNG"
    atlas.save()

    mat = bpy.data.materials.get("MogulImpostor") or bpy.data.materials.new("MogulImpostor")
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    bsdf = next(nd for nd in nodes if nd.type == "BSDF_PRINCIPLED")
    tex = next((nd for nd in nodes if nd.type == "TEX_IMAGE"), None) or nodes.new("ShaderNodeTexImage")
    tex.image = atlas
    mat.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    mat.node_tree.links.new(tex.outputs["Alpha"], bsdf.inputs["Alpha"])
    mat.use_backface_culling = False

    out = {}
    for i, n in enumerate(names):
        old = bpy.data.objects.get(n + "_LOD2")
        if old:
            bpy.data.objects.remove(old, do_unlink=True)
        s = frames[n]
        hw = s / 4.0
        u0, u1 = i / IMPOSTOR_SLOTS, (i + 1) / IMPOSTOR_SLOTS
        bm = bmesh.new()
        uv = bm.loops.layers.uv.new("UVMap")
        for axis in ("x", "y"):
            corners = [(-hw, 0), (hw, 0), (hw, s), (-hw, s)]
            vs = [bm.verts.new((c[0], 0, c[1]) if axis == "x" else (0, c[0], c[1])) for c in corners]
            f = bm.faces.new(vs)
            for loop, (uu, vv) in zip(f.loops, [(u0, 0), (u1, 0), (u1, 1), (u0, 1)]):
                loop[uv].uv = (uu, vv)
        me = bpy.data.meshes.new(n + "_LOD2")
        bm.to_mesh(me)
        bm.free()
        me.materials.append(mat)
        o = bpy.data.objects.new(n + "_LOD2", me)
        bpy.context.scene.collection.objects.link(o)
        o.parent = bpy.data.objects[n]
        out[n] = mb.triangles(o)
    return out


def export_all():
    return [mb.export_fbx(t[0], "Nature", dark=True) for t in TREES]
