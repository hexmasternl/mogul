"""Snow-laden conifers for the base map: spruce (3), pine (3) and bare larch (2), each with LOD0, LOD1 and a
crossed-quad impostor (LOD2).

Run inside Blender: import this module, then build_all(); render_impostors() and build_impostors() make the
LOD2 quads and game/Assets/Mogul/Content/Textures/TreeImpostors.png; export_all() writes the FBX files.
Everything is generated from fixed seeds, so the models can be rebuilt exactly.
Budgets (design section 13): spruce/pine <= 1,500 / 500 tris, larch <= 1,200 / 400, impostor 4.
"""
import math
import os
import random

import bmesh
import bpy
from mathutils import Vector

import mogul_blender as mb

HERE = os.path.dirname(os.path.abspath(__file__))
IMPOSTOR_TILES = os.path.join(HERE, "nature", "impostor_tiles")
IMPOSTOR_PNG = os.path.join(mb.REPO, "game", "Assets", "Mogul", "Content", "Textures", "TreeImpostors.png")
IMPOSTOR_SLOTS = 8
UP = Vector((0, 0, 1))


# ---------------------------------------------------------------------------------------------------------
# Mesh helpers


def _root(name):
    root = bpy.data.objects.get(name)
    if root is None:
        root = bpy.data.objects.new(name, None)
        bpy.context.scene.collection.objects.link(root)
    return root


def _finish(name, bm, tags, parent):
    """Writes the bmesh to a new object under parent and paints each face with its tagged swatch."""
    swatches = [tags[f] for f in bm.faces]
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    obj.parent = parent
    for swatch in set(swatches):
        mb.paint(obj, swatch, faces={i for i, s in enumerate(swatches) if s == swatch})
    return obj


def _outward(faces, centre):
    """Flips the faces of a closed blob so their normals point away from its centre."""
    for f in faces:
        f.normal_update()
        if (f.calc_center_median() - centre).dot(f.normal) < 0:
            f.normal_flip()
            f.normal_update()


def _tube(bm, tags, base, top, r0, r1, sides, swatch, snow_up=None, cap=True):
    """Tapered tube from base to top. With snow_up, side faces whose normal z exceeds it carry snow."""
    axis = (top - base).normalized()
    ref = UP if abs(axis.z) < 0.9 else Vector((1, 0, 0))
    u = axis.cross(ref).normalized()
    v = axis.cross(u).normalized()
    ring0, ring1 = [], []
    for i in range(sides):
        a = 2 * math.pi * i / sides
        d = u * math.cos(a) + v * math.sin(a)
        ring0.append(bm.verts.new(base + d * r0))
        ring1.append(bm.verts.new(top + d * max(r1, 1e-4)))
    centre = (base + top) / 2
    for i in range(sides):
        j = (i + 1) % sides
        f = bm.faces.new((ring0[i], ring0[j], ring1[j], ring1[i]))
        _outward([f], centre)
        tags[f] = "snow" if snow_up is not None and f.normal.z > snow_up else swatch
    if cap and r1 > 1e-3:
        f = bm.faces.new(ring1)
        _outward([f], centre)
        tags[f] = "snow" if snow_up is not None else swatch


def _polyline(points, radii, bm, tags, sides, swatches, snow_up=None):
    """A bent limb: one tube per segment, each with its own swatch."""
    for k in range(len(points) - 1):
        last = k == len(points) - 2
        _tube(bm, tags, points[k], points[k + 1], radii[k], radii[k + 1], sides, swatches[k], snow_up, cap=last)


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
    """Point on a polyline at height z (the polyline rises monotonically)."""
    for a, b in zip(points, points[1:]):
        if a.z <= z <= b.z:
            t = (z - a.z) / max(1e-6, b.z - a.z)
            return a.lerp(b, t)
    return points[-1].copy()


# ---------------------------------------------------------------------------------------------------------
# Spruce: tiers of drooping fronds around a dark core, snow pillows on top, green tips and undersides.


def _frond(bm, tags, rng, root, angle, length, droop, snow, simple):
    d = Vector((math.cos(angle), math.sin(angle), 0))
    s = Vector((-math.sin(angle), math.cos(angle), 0))
    w = length * rng.uniform(0.2, 0.27)
    t = length * 0.06
    mid = root + d * length * 0.5 + Vector((0, 0, length * 0.06 - droop * 0.3))
    tip = root + d * length + Vector((0, 0, -droop))
    pile = t * (1.0 + 2.5 * snow) * rng.uniform(0.7, 1.2)
    ml = bm.verts.new(mid + s * w - UP * t * 0.5)
    mr = bm.verts.new(mid - s * w - UP * t * 0.5)
    mc = bm.verts.new(mid + UP * pile)
    tv = bm.verts.new(tip)
    centre = (root + mid + tip) / 3
    tip_snow = "snow" if rng.random() < snow * (0.7 if not simple else 0.9) else "pine-light"
    under = "pine-dark" if rng.random() < 0.6 else "pine"
    if simple:
        rv = bm.verts.new(root)
        top =[((rv, ml, mc), "snow"), ((rv, mc, mr), "snow"), ((ml, tv, mc), tip_snow), ((mc, tv, mr), tip_snow)]
        bottom = [((rv, tv, ml), under), ((rv, mr, tv), under)]
    else:
        rl = bm.verts.new(root + s * w * 0.3)
        rr = bm.verts.new(root - s * w * 0.3)
        mb_ = bm.verts.new(mid - UP * t * 1.6)
        inner = "snow" if rng.random() < 0.55 + 0.45 * snow else "pine-light"
        top = [((rl, rr, mc), "snow"), ((rl, mc, ml), inner), ((rr, mr, mc), inner),
               ((ml, mc, tv), tip_snow), ((mc, mr, tv), tip_snow)]
        bottom = [((rl, mb_, rr), under), ((rl, ml, mb_), under), ((rr, mb_, mr), under),
                  ((ml, tv, mb_), "pine"), ((mb_, tv, mr), "pine")]
    faces = []
    for verts, swatch in top + bottom:
        f = bm.faces.new(verts)
        tags[f] = swatch
        faces.append(f)
    _outward(faces, centre)


def spruce(name, seed, height, lod, width=0.24, crown_base=0.08, snow=0.7, droop=0.3, gaps=0.08, lean=0.0):
    rng = random.Random(seed * 10 + lod)
    root = _root(name)
    bm, tags = bmesh.new(), {}
    simple = lod > 0
    tiers = 15 if not simple else 9
    lean_v = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0)).normalized() * lean
    trunk = _bent_line(rng, Vector((0, 0, 0)), height * 0.97, 3 if not simple else 1, height * 0.004, lean_v)
    r0 = height * 0.02
    _polyline(trunk, [r0 * (1 - 0.9 * p.z / height) for p in trunk], bm, tags, 6 if not simple else 4, ["bark"] * 3)
    z0 = height * crown_base
    for t in range(tiers):
        f = t / (tiers - 1)
        z = z0 + (height * 0.93 - z0) * f + rng.uniform(-0.15, 0.15)
        reach = (height * width * (1 - f) ** 0.85 + 0.35) * rng.uniform(0.9, 1.1)
        count = round((10 - 5 * f) if not simple else (6 - 2 * f))
        spin = rng.uniform(0, 2 * math.pi)
        axis = _at_height(trunk, z)
        for i in range(count):
            if not simple and f < 0.8 and rng.random() < gaps:
                continue
            a = spin + 2 * math.pi * i / count + rng.uniform(-0.25, 0.25)
            length = reach * rng.uniform(0.8, 1.1)
            # The lowest tiers rest on the snow rather than droop into the ground.
            sag = min(length * droop * rng.uniform(0.7, 1.3), max(0.0, axis.z - 0.1 - 0.05 * length))
            _frond(bm, tags, rng, axis.copy(), a, length, sag, snow, simple)
    # Dark core so the gaps between fronds read as depth, not sky; a snow-capped leader on top.
    _tube(bm, tags, trunk[0] + UP * z0, _at_height(trunk, height * 0.95), height * width * (0.4 if not simple else 0.25),
          0.05, 8 if not simple else 5, "pine-dark" if not simple else "pine", cap=False)
    top = _at_height(trunk, height * 0.88)
    _tube(bm, tags, top, top + UP * height * 0.12 + lean_v * 0.05, height * 0.012, 0.0, 4 if not simple else 3,
          "pine", snow_up=0.3 if not simple else None, cap=False)
    return _finish(f"{name}_LOD{lod}", bm, tags, root)


# ---------------------------------------------------------------------------------------------------------
# Pine: a bent trunk, red-brown higher up, with limbs that end in snow-topped cushions of needles.


def _cushion(bm, tags, rng, centre, radius, flat, snow, sides):
    rim, upper = [], []
    spin = rng.uniform(0, 2 * math.pi)
    for i in range(sides):
        a = spin + 2 * math.pi * i / sides
        r = radius * rng.uniform(0.8, 1.15)
        d = Vector((math.cos(a), math.sin(a), 0))
        rim.append(bm.verts.new(centre + d * r - UP * rng.uniform(0.05, 0.25) * radius))
        upper.append(bm.verts.new(centre + d * r * 0.55 + UP * flat * radius * rng.uniform(0.5, 0.7)))
    apex = bm.verts.new(centre + UP * flat * radius * (0.8 + 0.25 * snow))
    bottom = bm.verts.new(centre - UP * flat * radius * 0.45)
    faces = []
    for i in range(sides):
        j = (i + 1) % sides
        f = bm.faces.new((apex, upper[i], upper[j]))
        tags[f] = "snow"
        faces.append(f)
        f = bm.faces.new((upper[i], rim[i], rim[j], upper[j]))
        tags[f] = "snow" if rng.random() < 0.1 + 0.5 * snow else ("pine-light" if rng.random() < 0.5 else "pine")
        faces.append(f)
        f = bm.faces.new((rim[i], bottom, rim[j]))
        tags[f] = "pine-dark" if rng.random() < 0.6 else "pine"
        faces.append(f)
    _outward(faces, centre)


def pine(name, seed, height, lod, crown_start=0.55, limbs=9, spread=0.16, snow=0.65, lean=0.6, flag=0.0):
    """flag > 0 bends the crown downwind (a pine shaped by the wind near the treeline)."""
    rng = random.Random(seed * 10 + lod)
    root = _root(name)
    bm, tags = bmesh.new(), {}
    simple = lod > 0
    wind = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0)).normalized()
    lean_v = wind * lean
    trunk = _bent_line(rng, Vector((0, 0, 0)), height * 0.86, 4 if not simple else 2, height * 0.012, lean_v)
    r0 = height * 0.024
    radii = [r0 * (1 - 0.75 * p.z / height) for p in trunk]
    bark = ["bark" if (a.z + b.z) / 2 < height * 0.45 else "bark-red" for a, b in zip(trunk, trunk[1:])]
    _polyline(trunk, radii, bm, tags, 6 if not simple else 4, bark)
    n = limbs if not simple else max(3, round(limbs * 0.75))
    sides = 8 if not simple else 6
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
        if not simple:
            _polyline([start, bend, end], [height * 0.008, height * 0.006, height * 0.004], bm, tags, 4,
                      ["bark-red", "bark-red"], snow_up=0.6)
        clump = height * rng.uniform(0.08, 0.1) * (1.1 - 0.3 * f)
        _cushion(bm, tags, rng, end, clump * (1.15 if simple else 1.0), rng.uniform(0.45, 0.6), snow, sides)
        if simple:
            _cushion(bm, tags, rng, bend.lerp(end, 0.5) + UP * clump * 0.2, clump * 0.8, 0.55, snow, 5)
        else:
            for _ in range(rng.choice((1, 2, 2))):
                off = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0)).normalized() * clump * 0.9
                _cushion(bm, tags, rng, bend.lerp(end, 0.55) + off + UP * clump * 0.2, clump * 0.75,
                         rng.uniform(0.45, 0.6), snow, sides - 2)
    top = trunk[-1]
    _cushion(bm, tags, rng, top + UP * height * 0.02, height * 0.1 * (1.2 if simple else 1.0), 0.55, snow, sides)
    return _finish(f"{name}_LOD{lod}", bm, tags, root)


# ---------------------------------------------------------------------------------------------------------
# Larch: bare in winter. A crooked trunk with whorls of branches that droop and turn up at the tips, with
# side twigs; the upper faces of every branch carry a stripe of snow.


def larch(name, seed, height, lod, width=0.22, crook=0.1, whorls=13, per=4, lean=0.3):
    rng = random.Random(seed * 10 + lod)
    root = _root(name)
    bm, tags = bmesh.new(), {}
    simple = lod > 0
    lean_v = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), 0)).normalized() * lean
    trunk = _bent_line(rng, Vector((0, 0, 0)), height, 6 if not simple else 3, height * 0.006 * crook * 10, lean_v)
    r0 = height * 0.024
    _polyline(trunk, [r0 * (1 - 0.95 * p.z / height) for p in trunk], bm, tags, 6 if not simple else 4,
              ["bark"] * 6, snow_up=0.75 if not simple else None)
    rows = whorls if not simple else max(5, whorls // 2)
    for w in range(rows):
        f = (w + 0.5) / rows
        z = height * (0.16 + 0.78 * f) + rng.uniform(-0.3, 0.3)
        start = _at_height(trunk, z)
        count = per if not simple else max(2, per - 1)
        spin = rng.uniform(0, 2 * math.pi)
        for b in range(count):
            if not simple and rng.random() < 0.12:
                continue
            a = spin + 2 * math.pi * (b + rng.uniform(-0.3, 0.3)) / count
            d = Vector((math.cos(a), math.sin(a), 0))
            length = (height * width * (1 - f) ** 0.7 + 0.45) * rng.uniform(0.6, 1.2)
            mid = start + d * length * 0.5 + UP * length * rng.uniform(-0.3, -0.08)
            tip = start + d * length + UP * length * rng.uniform(-0.2, 0.15)
            if simple:
                _tube(bm, tags, start, tip, height * 0.009, 0.0, 3, "larch-twig", cap=False)
                continue
            _polyline([start, mid, tip], [height * 0.011, height * 0.007, 0.0], bm, tags, 3,
                      ["larch-twig", "larch-twig"], snow_up=0.55)
            if f < 0.65:
                side = Vector((-d.y, d.x, 0)) * rng.choice((-1, 1))
                twig_end = mid + (d * 0.6 + side * 0.8).normalized() * length * rng.uniform(0.3, 0.45) - UP * length * rng.uniform(0.05, 0.2)
                _tube(bm, tags, mid, twig_end, height * 0.005, 0.0, 3, "larch-twig", snow_up=0.6, cap=False)
    return _finish(f"{name}_LOD{lod}", bm, tags, root)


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

BUDGETS = {"Spruce": (1500, 500), "Pine": (1500, 500), "Larch": (1200, 400)}


def build_all(spacing=14.0):
    """Builds every tree with LOD0 and LOD1 in a row; LOD1 stands 10 m behind LOD0 for review."""
    for o in list(bpy.data.objects):
        if o.name.split("_LOD")[0] in [t[0] for t in TREES] or o.name in [t[0] for t in TREES]:
            bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes):
        if m.users == 0:
            bpy.data.meshes.remove(m)
    report = []
    for i, (name, make, seed, height, shape) in enumerate(TREES):
        lods = [make(name, seed, height, lod, **shape) for lod in (0, 1)]
        bpy.data.objects[name].location = (i * spacing, 0, 0)
        lods[1].location = (0, 10.0, 0)
        tris = [mb.triangles(o) for o in lods]
        budget = BUDGETS[name.split("_")[0]]
        report.append((name, tris, "ok" if tris[0] <= budget[0] and tris[1] <= budget[1] else "OVER"))
    return report


def render_impostors():
    """Renders each LOD0 from the side into impostor_tiles/<name>.png (256 x 512, transparent).
    Returns the frame height in metres per tree; the frame is 1 wide by 2 high."""
    scene = bpy.context.scene
    names = [t[0] for t in TREES]
    for n in names:
        bpy.data.objects[n].location = (0, 0, 0)
        bpy.data.objects[n + "_LOD1"].location = (0, 0, 0)
    cam_data = bpy.data.cameras.get("ImpostorCam") or bpy.data.cameras.new("ImpostorCam")
    cam_data.type = "ORTHO"
    cam = bpy.data.objects.get("ImpostorCam") or bpy.data.objects.new("ImpostorCam", cam_data)
    if cam.name not in scene.collection.objects:
        scene.collection.objects.link(cam)
    previous_camera = scene.camera
    scene.camera = cam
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

    report = {}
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
        report[n] = mb.triangles(o)
    return report


def export_all():
    return [mb.export_fbx(t[0], "Nature") for t in TREES]
