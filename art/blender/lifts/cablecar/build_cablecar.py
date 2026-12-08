"""Builds, reports, reviews and exports the aerial cable car kit (game-play-cable-car tasks 5.1 and 5.2).

Headless (regenerates art/blender/lifts/cablecar/cablecar.blend, report.txt, the review PNGs and the FBX exports):
    blender -b --factory-startup --python art/blender/lifts/cablecar/build_cablecar.py [-- --no-render --no-export --no-save]

Parts are empties CableCar_{80|100|150}_{BaseStation|TopStation|Cabin|Doors_Closed|Doors_Open} and the shared
CableCar_{Bullwheel|Tower_Foot|Tower_Section|Tower_Head}, each with children ..._LOD0 and ..._LOD1 and the named point
empties of cablecar_kit (..._Saddle_L1, ..._Stop_R, ..._Stand_001, ...). Frames and sizes: see cablecar_kit.py.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(os.path.dirname(HERE))
for p in (ART, os.path.join(ART, "lifts", "tow"), os.path.join(ART, "lifts", "chair"), HERE):
    if p not in sys.path:
        sys.path.insert(0, p)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import cablecar_kit as k  # noqa: E402
import mogul_blender as mb  # noqa: E402
import tow_kit as tk  # noqa: E402

COLLECTION = "CableCars"
REVIEW = "CableCarReview"
EXPORT_FOLDER = os.path.join("Lifts", "CableCar")
BLEND = os.path.join(HERE, "cablecar.blend")
DETACHABLE_BLEND = os.path.join(ART, "lifts", "detachable", "detachable_lifts.blend")

TYPE_PARTS = ("BaseStation", "TopStation", "Cabin", "Doors_Closed", "Doors_Open")
SHARED_PARTS = ("Bullwheel", "Tower_Foot", "Tower_Section", "Tower_Head")

# Spec caps (cable-car-models): station 12,000 (with its bullwheel), 60 m tower 3,000, cabin 1,500 (body + doors),
# LOD1 at most 30 % of LOD0, the longest line (2 stations, 3 towers, 2 cabins, ropes) 45,000.
STATION_CAP = 12000
TOWER_CAP = 3000
CABIN_CAP = 1500
LINE_CAP = 45000
FLOOR_RANGES = {"80": (26.0, 28.0), "100": (32.0, 35.0), "150": (48.0, 52.0)}
ALLOWED = {"MogulPalette", tk.ROOF_MATERIAL, k.COVER_MATERIAL}
# Station footprints in the station frame (x0, x1, y0, y1, access y): CableCarLayout Base 30 x 18, 8 m ahead; Top
# 24 x 16, 6 m ahead; the entrance 10 m behind the base footprint, the exit 8 m beyond the top one (LiftEnds).
FOOTPRINTS = {
    "BaseStation": (-k.BASE_WIDTH / 2, k.BASE_WIDTH / 2, k.BASE_AHEAD - k.BASE_LENGTH, k.BASE_AHEAD,
                    k.BASE_AHEAD - k.BASE_LENGTH - k.ENTRANCE_BEHIND_BASE),
    "TopStation": (-k.TOP_WIDTH / 2, k.TOP_WIDTH / 2, -k.TOP_AHEAD, k.TOP_LENGTH - k.TOP_AHEAD, k.TOP_LENGTH - k.TOP_AHEAD + k.EXIT_BEYOND_TOP),
}


def name_of(kind, part, lod=None):
    base = f"CableCar_{part}" if kind is None else f"CableCar_{kind}_{part}"
    return base + ("" if lod is None else f"_LOD{lod}")


def collection(name):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def reset_scene():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for c in list(bpy.data.collections):
        bpy.data.collections.remove(c)
    for m in list(bpy.data.meshes):
        if m.users == 0:
            bpy.data.meshes.remove(m)


def cover_material():
    """Viewport/render stand-in for MogulCoverGlass (Unity remaps it by name): smoked, see-through."""
    mat = bpy.data.materials.get(k.COVER_MATERIAL) or bpy.data.materials.new(k.COVER_MATERIAL)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (0.75, 0.28, 0.05, 1.0)
    bsdf.inputs["Alpha"].default_value = 0.45
    bsdf.inputs["Roughness"].default_value = 0.25
    for attr, value in (("surface_render_method", "BLENDED"), ("blend_method", "BLEND")):
        try:
            setattr(mat, attr, value)
        except (AttributeError, TypeError):
            pass
    return mat


def finish(name, bm, tags, parent, col):
    """tow_kit.finish (palette UVs, ROOF faces in the MogulRoofSlate slot), then COVER faces into MogulCoverGlass."""
    cover = {f for f, t in tags.items() if t == k.COVER}
    for f in cover:
        tags[f] = "glass"
    flags = [f in cover for f in bm.faces]
    obj = tk.finish(name, bm, tags, parent, col)
    if any(flags):
        me = obj.data
        me.materials.append(cover_material())
        slot = len(me.materials) - 1
        for poly, is_cover in zip(me.polygons, flags):
            if is_cover:
                poly.material_index = slot
    return obj


def part_mesh(kind, part, lod):
    if part == "BaseStation":
        return k.base_station(kind, lod)
    if part == "TopStation":
        return k.top_station(kind, lod)
    if part == "Cabin":
        return k.cabin_body(kind, lod)
    if part.startswith("Doors"):
        return k.doors(kind, part.endswith("Open"), lod)
    return {"Bullwheel": k.bullwheel, "Tower_Foot": k.tower_foot, "Tower_Section": k.tower_section,
            "Tower_Head": k.tower_head}[part](lod)


def layout(kind, part):
    """Review layout: one row per type 100 m apart; base, top (raised on a stand-in plinth), cabin, cabin with open
    doors; the shared pieces to the west."""
    if kind is None:
        return Vector({"Bullwheel": (-40.0, 30.0, 8.4), "Tower_Foot": (-60.0, 30.0, 0.0), "Tower_Section": (-70.0, 30.0, 0.0),
                       "Tower_Head": (-80.0, 30.0, 5.0)}[part])
    y = -100.0 * list(k.TYPES).index(kind)
    return Vector({"BaseStation": (0.0, y, 0.0), "TopStation": (60.0, y, 8.0), "Cabin": (100.0, y, 1.0),
                   "Doors_Closed": (100.0, y, 1.0), "Doors_Open": (100.0, y + 20.0, 1.0)}[part])


def build_all():
    mb.palette_material()
    col = collection(COLLECTION)
    parts = [(None, p) for p in SHARED_PARTS] + [(kind, p) for kind in k.TYPES for p in TYPE_PARTS]
    for kind, part in parts:
        root = bpy.data.objects.new(name_of(kind, part), None)
        col.objects.link(root)
        root.location = layout(kind, part)
        points = {}
        for lod in (0, 1):
            bm, tags, pts = part_mesh(kind, part, lod)
            if lod == 0:
                points = pts
            obj = finish(name_of(kind, part, lod), bm, tags, root, col)
            obj.hide_set(lod != 0)
            obj.hide_render = lod != 0
        for key, p in points.items():
            e = bpy.data.objects.new(f"{name_of(kind, part)}_{key}", None)
            col.objects.link(e)
            e.parent = root
            e.location = p
            e.empty_display_size = 0.12 if key.startswith("Stand") else 0.4


# --- measuring -------------------------------------------------------------------------------------------------


def mesh(kind, part, lod=0):
    return bpy.data.objects[name_of(kind, part, lod)]


def tris(kind, part, lod=0):
    return mb.triangles(mesh(kind, part, lod))


def points(kind, part, prefix):
    root = bpy.data.objects[name_of(kind, part)]
    return {o.name[len(root.name) + 1:]: Vector(o.location) for o in root.children
            if o.type == "EMPTY" and o.name[len(root.name) + 1:].startswith(prefix)}


def faces_with(obj, swatch, normal_z=None, slot=0):
    me = obj.data
    uv = me.uv_layers.active.data
    want = mb.swatch_uv(swatch)
    out = []
    for poly in me.polygons:
        if poly.material_index != slot:
            continue
        u = uv[poly.loop_indices[0]].uv
        if abs(u[0] - want[0]) > 1e-4 or abs(u[1] - want[1]) > 1e-4:
            continue
        if normal_z is not None and (poly.normal.z * normal_z) < 0.99:
            continue
        out.append(poly)
    return out


def tower_tris(height, lod=0):
    sections = int((height - k.HEAD_DROP) / k.SECTION)
    return tris(None, "Tower_Foot", lod) + sections * tris(None, "Tower_Section", lod) + tris(None, "Tower_Head", lod)


def cabin_tris(kind, lod=0, pose="Doors_Closed"):
    return tris(kind, "Cabin", lod) + tris(kind, pose, lod)


def track_gap(pts):
    left = [p.x for n, p in pts.items() if "_L" in n]
    right = [p.x for n, p in pts.items() if "_R" in n]
    return sum(right) / len(right) - sum(left) / len(left)


def report():
    lines = ["Cable car kit report (game-play-cable-car task 5.1, cable-car-models spec)", ""]
    ok = True

    def check(cond, text):
        nonlocal ok
        ok &= bool(cond)
        lines.append(("  ok   " if cond else "  OVER ") + text)

    lines.append("Shared pieces")
    for part in SHARED_PARTS:
        t0, t1 = tris(None, part, 0), tris(None, part, 1)
        check(t1 <= 0.3 * t0, f"{part}: LOD0 {t0}, LOD1 {t1} ({t1 / t0:.0%} of LOD0)")
    head = points(None, "Tower_Head", "Saddle")
    check(abs(track_gap(head) - k.TRACK_SPACING) < 1e-3, f"tower saddles: tracks {track_gap(head):.3f} m apart")
    shoe_top = max(v.co.z for p in faces_with(mesh(None, "Tower_Head"), "galvanised") for v in
                   (mesh(None, "Tower_Head").data.vertices[i] for i in p.vertices)
                   if min(abs(abs(v.co.x) - (k.TRACK + d)) for d in (-k.ROPE_HALF, k.ROPE_HALF)) <= 0.121)
    check(abs(shoe_top) < 1e-4 and all(abs(p.z) < 1e-6 for p in head.values()),
          f"tower saddle shoes top at z = {shoe_top:.3f} (the saddle line, the pivot), saddle points at x = "
          + ", ".join(f"{p.x:+.2f}" for p in sorted(head.values(), key=lambda p: p.x)))
    for h in (15, 60):
        t0, t1 = tower_tris(h), tower_tris(h, 1)
        sections = int((h - k.HEAD_DROP) / k.SECTION)
        check(t0 <= TOWER_CAP and t1 <= 0.3 * t0,
              f"{h} m tower ({sections} sections + head): LOD0 {t0} <= {TOWER_CAP}, LOD1 {t1} ({t1 / t0:.0%})")
    check(all((h - k.HEAD_DROP) % k.SECTION == 0 for h in k.TOWER_HEIGHTS),
          "every height 15-60 m in 5 m steps is whole sections + head, saddle at ground + height")
    wheel = mesh(None, "Bullwheel")
    rim = max(math.hypot(v.co.x, v.co.y) for v in wheel.data.vertices)
    check(abs(rim - 0.08 - k.WHEEL_R) < 1e-3, f"bullwheel groove radius {rim - 0.08:.3f} m (4 m across, CableCarLayout.BullwheelDiameter)")

    for kind, spec in k.TYPES.items():
        lines.append("")
        lines.append(f"Cable car {kind} ({spec['id']}, cabin {spec['length']} x {spec['width']} m, {spec['doors']} door(s) per side)")
        body = mesh(kind, "Cabin")
        floor = sum(p.area for p in faces_with(body, "slate", 1.0) if abs(body.data.vertices[p.vertices[0]].co.z) < 1e-6)
        lo, hi = FLOOR_RANGES[kind]
        check(lo <= floor <= hi, f"cabin floor {floor:.2f} m² (spec {lo:.0f}-{hi:.0f})")
        ceiling = [body.data.vertices[p.vertices[0]].co.z for p in faces_with(body, "cladding", -1.0)]
        check(2.3 <= max(ceiling) <= 2.6, f"inside height {max(ceiling):.2f} m (spec 2.3-2.6)")
        stand = points(kind, "Cabin", "Stand")
        on_floor = all(abs(p.z) < 1e-6 and abs(p.x) < spec["width"] / 2 - 0.3 and abs(p.y) < spec["length"] / 2 - 0.4 for p in stand.values())
        check(len(stand) == spec["people"] and on_floor, f"{len(stand)} standing points, all on the floor inside the walls")
        spacing = min((a - b).length for a in stand.values() for b in stand.values() if a is not b)
        check(spacing >= 0.4, f"standing points at least {spacing:.2f} m apart")
        hanger = points(kind, "Cabin", "Hanger")["Hanger"]
        wheels = [body.data.vertices[i].co for p in faces_with(body, "tyre") for i in p.vertices]
        wheel_bottom = min(v.z for v in wheels)
        check(abs(hanger.z - k.HANGER) < 1e-6 and abs(wheel_bottom - k.HANGER - 0.03) < 1e-3,
              f"carriage wheels on the track ropes {hanger.z:.2f} m above the floor (wheel bottoms {wheel_bottom:.3f}), "
              f"at x = +-{max(abs(v.x) for v in wheels) - 0.06:.2f}")
        open_x = max(abs(v.co.x) for v in mesh(kind, "Doors_Open").data.vertices)
        body_x = max(abs(v.co.x) for v in body.data.vertices if v.co.z < k.ROOF_TOP + 0.01)
        width = 2 * max(open_x, body_x)
        check(k.TRACK_SPACING - width >= 3.0, f"passing cabins {k.TRACK_SPACING - width:.2f} m apart (widest {width:.2f} m, doors open)")
        for pose in ("Doors_Closed", "Doors_Open"):
            t0, t1 = cabin_tris(kind, 0, pose), cabin_tris(kind, 1, pose)
            check(t0 <= CABIN_CAP and t1 <= 0.3 * t0, f"cabin + {pose}: LOD0 {t0} <= {CABIN_CAP}, LOD1 {t1} ({t1 / t0:.0%})")
            check(any(m.name == k.COVER_MATERIAL for m in mesh(kind, pose).data.materials), f"{pose}: glass on {k.COVER_MATERIAL}")
        for part in ("Cabin", "Doors_Closed", "Doors_Open"):
            t0, t1 = tris(kind, part, 0), tris(kind, part, 1)
            check(t1 <= 0.3 * t0, f"{part}: LOD0 {t0}, LOD1 {t1} ({t1 / t0:.0%} of LOD0)")
        closed = mesh(kind, "Doors_Closed").data.vertices
        check(max(abs(abs(v.co.x) - spec["width"] / 2) for v in closed) <= 0.0401, "closed doors in the wall plane")
        wheel_t = tris(None, "Bullwheel")
        for station in ("BaseStation", "TopStation"):
            t0, t1 = tris(kind, station, 0), tris(kind, station, 1)
            check(t0 + wheel_t <= STATION_CAP, f"{station}: LOD0 {t0} + bullwheel {wheel_t} = {t0 + wheel_t} <= {STATION_CAP}")
            check(t1 <= 0.3 * t0, f"{station}: LOD1 {t1} ({t1 / t0:.0%} of LOD0)")
            saddles = points(kind, station, "Saddle")
            stops = points(kind, station, "Stop")
            check(abs(track_gap(saddles) - k.TRACK_SPACING) < 1e-3 and abs(track_gap(stops) - k.TRACK_SPACING) < 1e-3,
                  f"{station}: tracks {track_gap(stops):.2f} m apart (saddles {track_gap(saddles):.2f})")
            dz = [s.z - stops["Stop_L"].z for s in saddles.values()]
            check(all(abs(d - k.HANGER) < 1e-6 for d in dz),
                  f"{station}: saddles {dz[0]:.2f} m above the platform (cabin floor + hanger), front at y = {next(iter(saddles.values())).y:+.1f}")
            fp = FOOTPRINTS[station]
            vs = [v.co for lod in (0, 1) for v in mesh(kind, station, lod).data.vertices]
            inside = all(fp[0] - 1e-3 <= v.x <= fp[1] + 1e-3 and fp[2] - 1e-3 <= v.y <= fp[3] + 1e-3 for v in vs)
            check(inside, f"{station}: extent x {min(v.x for v in vs):+.2f}..{max(v.x for v in vs):+.2f}, "
                          f"y {min(v.y for v in vs):+.2f}..{max(v.y for v in vs):+.2f} inside the footprint x {fp[0]:+.0f}..{fp[1]:+.0f}, "
                          f"y {fp[2]:+.0f}..{fp[3]:+.0f} (CableCarLayout), top {max(v.z for v in vs):.1f} m")
            sp = points(kind, station, "Stop")
            check(all(abs(p.y) < 1e-6 and abs(p.z - k.PLATFORM_Z) < 1e-6 for p in sp.values()),
                  f"{station}: cabins stop at the line point (y = 0), floor at the {k.PLATFORM_Z:.1f} m platform")
            access = points(kind, station, "Entrance" if station == "BaseStation" else "Exit")
            check(len(access) == 1 and abs(next(iter(access.values())).y - fp[4]) < 1e-6,
                  f"{station}: {next(iter(access))} at y = {next(iter(access.values())).y:+.0f} (LiftEnds)")
        plinth = points(kind, "TopStation", "Plinth")
        pxs, pys = [p.x for p in plinth.values()], [p.y for p in plinth.values()]
        check(len(plinth) == 4 and all(abs(p.z) < 1e-6 for p in plinth.values()),
              f"top plinth outline {max(pxs) - min(pxs):.0f} x {max(pys) - min(pys):.0f} m at the deck bottom (z = 0)")
        bottom = min(v.co.z for lod in (0, 1) for v in mesh(kind, "TopStation", lod).data.vertices)
        check(abs(bottom) < 1e-6, f"top deck bottom at z = {bottom:.2f} (nothing below the plinth top)")
        line = 2 * (tris(kind, "BaseStation") + wheel_t) + 3 * tower_tris(60) + 2 * cabin_tris(kind)
        check(line <= LINE_CAP, f"3,500 m line without ropes: 2 stations + 3 x 60 m towers + 2 cabins = {line} "
                                f"(leaves {LINE_CAP - line} of {LINE_CAP} for the ropes)")
    materials = sorted({m.name for o in bpy.data.collections[COLLECTION].objects if o.type == "MESH" for m in o.data.materials})
    lines.append("")
    check(set(materials) <= ALLOWED, f"materials {materials} (MogulCable is the ropes' material in Unity)")
    roofs = [name_of(kd, s) for kd in k.TYPES for s in ("BaseStation", "TopStation")
             if not any(m.name == tk.ROOF_MATERIAL for m in mesh(kd, s).data.materials)]
    check(not roofs, "station roofs on the snow-collecting roof slot (MogulRoofSlate)")
    lines.append("")
    lines.append("ALL OK" if ok else "SOME OVER")
    return "\n".join(lines)


# --- review ----------------------------------------------------------------------------------------------------


def show_lod(lod):
    for o in bpy.data.collections[COLLECTION].objects:
        if o.type == "MESH":
            hidden = not o.name.endswith(f"_LOD{lod}")
            o.hide_set(hidden)
            o.hide_render = hidden


def instance(src, col, location, name, rot_z=0.0):
    obj = bpy.data.objects.new(name, src.data)
    col.objects.link(obj)
    obj.location = location
    obj.rotation_euler = (0.0, 0.0, rot_z)
    return obj


def stand_in(col, name, lo, hi, rgb):
    """Review-only solid (plinth, rope) in a flat colour."""
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    tk.box(bm, {}, lo, hi, "rock")
    bm.to_mesh(me)
    bm.free()
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs[0].default_value = rgb + (1.0,)
    me.materials.append(mat)
    obj = bpy.data.objects.new(name, me)
    col.objects.link(obj)
    return obj


def rope(col, name, p0, p1, w=0.08):
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    tk.beam(bm, {}, p0, p1, w, "rubber")
    bm.to_mesh(me)
    bm.free()
    mat = bpy.data.materials.get("ReviewRope") or bpy.data.materials.new("ReviewRope")
    mat.use_nodes = True
    next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs[0].default_value = (0.05, 0.05, 0.05, 1.0)
    me.materials.append(mat)
    obj = bpy.data.objects.new(name, me)
    col.objects.link(obj)
    return obj


def sag_rope(col, name, a, b, sag, n=24):
    """A rope stand-in from a to b sagging `sag` at mid-span (parabola), as short beams."""
    a, b = Vector(a), Vector(b)
    prev = a
    for i in range(1, n + 1):
        t = i / n
        p = a.lerp(b, t) - Vector((0, 0, 4 * sag * t * (1 - t)))
        rope(col, f"{name}_{i}", prev, p)
        prev = p


def cabin_at(col, kind, location, pose, name):
    instance(mesh(kind, "Cabin"), col, location, f"{name}_Body")
    instance(mesh(kind, pose), col, location, f"{name}_Doors")


def markers(col, kind, origin):
    mat = bpy.data.materials.get("ReviewMarker") or bpy.data.materials.new("ReviewMarker")
    mat.use_nodes = True
    next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs[0].default_value = (0.9, 0.05, 0.05, 1)
    me = bpy.data.meshes.get("ReviewMarkerMesh")
    if me is None:
        me = bpy.data.meshes.new("ReviewMarkerMesh")
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.12)
        bm.to_mesh(me)
        bm.free()
        me.materials.append(mat)
    for n, p in points(kind, "Cabin", "Stand").items():
        o = bpy.data.objects.new(f"Marker_{kind}_{n}", me)
        col.objects.link(o)
        o.location = Vector(origin) + p + Vector((0, 0, 0.12))


def review_stage():
    import build_chair as bc
    bc.review_stage()
    scene = bpy.context.scene
    scene.eevee.taa_render_samples = 16
    ground = bpy.data.objects["ReviewGround"]
    ground.scale = (4.0, 4.0, 1.0)


def render(path, eye, target, lens=35.0, resolution=(1600, 900), vertical_fov=None, clip_start=0.1, crop=None):
    scene = bpy.context.scene
    cam = bpy.data.objects.get("ReviewCamera")
    if cam is None:
        cam = bpy.data.objects.new("ReviewCamera", bpy.data.cameras.new("ReviewCamera"))
        scene.collection.objects.link(cam)
    cam.location = Vector(eye)
    cam.rotation_euler = (Vector(target) - Vector(eye)).to_track_quat("-Z", "Y").to_euler()
    cam.data.clip_start = clip_start
    cam.data.clip_end = 3000
    if vertical_fov is not None:
        # The default game camera: vertical field of view, whatever the aspect.
        cam.data.sensor_fit = "VERTICAL"
        cam.data.sensor_height = 24.0
        cam.data.lens = 12.0 / math.tan(math.radians(vertical_fov / 2))
    else:
        cam.data.sensor_fit = "AUTO"
        cam.data.lens = lens
    scene.camera = cam
    scene.render.resolution_x, scene.render.resolution_y = resolution
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = path
    scene.render.use_border = crop is not None
    scene.render.use_crop_to_border = crop is not None
    if crop is not None:
        scene.render.border_min_x, scene.render.border_max_x, scene.render.border_min_y, scene.render.border_max_y = crop
    bpy.ops.render.render(write_still=True)
    scene.render.use_border = False
    return path


def game_eye(target, distance, pitch=42.0, yaw=200.0):
    p, y = math.radians(pitch), math.radians(yaw)
    return Vector(target) + Vector((math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), math.sin(p))) * distance


def append_detachable(col, location):
    """The detachable Six base terminal and bullwheel next to the cable car stations, for the told-apart check."""
    if not os.path.exists(DETACHABLE_BLEND):
        return False
    want = ["Detachable_Six_BaseTerminal_LOD0", "Detachable_Six_Bullwheel_LOD0"]
    with bpy.data.libraries.load(DETACHABLE_BLEND, link=False) as (src, dst):
        dst.objects = [n for n in src.objects if n in want]
    for o in dst.objects:
        if o is None:
            continue
        col.objects.link(o)
        o.parent = None
        o.location = location
        o.hide_set(False)
        o.hide_render = False
    return True


def render_reviews(folder=HERE):
    review_stage()
    col = collection(REVIEW)
    show_lod(0)
    out = []
    # Doors_Closed roots overlay the cabins; Doors_Open sit beside a second body.
    for kind in k.TYPES:
        o = bpy.data.objects[name_of(kind, "Doors_Open")].location
        instance(mesh(kind, "Cabin"), col, o, f"R_{kind}_OpenBody")
    # Stations: cabins at the platforms, the bullwheels in place, the top raised on a rock plinth stand-in.
    for kind in k.TYPES:
        base = bpy.data.objects[name_of(kind, "BaseStation")].location
        top = bpy.data.objects[name_of(kind, "TopStation")].location
        for st, at in (("BaseStation", base), ("TopStation", top)):
            wheel = points(kind, st, "Bullwheel")["Bullwheel"]
            instance(mesh(None, "Bullwheel"), col, at + wheel, f"R_{kind}_{st}_Wheel")
            stop = points(kind, st, "Stop")
            cabin_at(col, kind, at + stop["Stop_L"], "Doors_Open", f"R_{kind}_{st}_Cabin")
        stand_in(col, f"R_{kind}_Plinth", (top.x - 8.0, top.y - 6.0, -0.5), (top.x + 8.0, top.y + 18.0, top.z), (0.32, 0.3, 0.29))
    # Towers 15 m and 60 m in a row with ropes over their saddles and a cabin passing the tall one.
    t0 = Vector((-60.0, 30.0, 0.0))
    for i, h in enumerate((15, 60)):
        at = t0 + Vector((0.0, 120.0 * i, 0.0))
        instance(mesh(None, "Tower_Foot"), col, at, f"R_T{h}_Foot")
        for s in range(int((h - k.HEAD_DROP) / k.SECTION)):
            instance(mesh(None, "Tower_Section"), col, at + Vector((0, 0, s * k.SECTION)), f"R_T{h}_S{s}")
        instance(mesh(None, "Tower_Head"), col, at + Vector((0, 0, h)), f"R_T{h}_Head")
    ends = [t0 + Vector((0, -150.0, 25.0)), t0 + Vector((0, 0, 15.0)), t0 + Vector((0, 120.0, 60.0)), t0 + Vector((0, 300.0, 70.0))]
    for xr in (-6.5, -5.5, 5.5, 6.5):
        for a, b in zip(ends, ends[1:]):
            span = (b - a).length
            sag_rope(col, f"R_Rope_{xr}_{a.y:.0f}", a + Vector((xr, 0, 0)), b + Vector((xr, 0, 0)), 0.04 * span * 0.5)
    for xr in (-6.0, 6.0):
        for a, b in zip(ends, ends[1:]):
            span = (b - a).length
            sag_rope(col, f"R_Haul_{xr}_{a.y:.0f}", a + Vector((xr, 0, k.HAUL_ABOVE)), b + Vector((xr, 0, k.HAUL_ABOVE)), 0.04 * span * 0.5)
    tall = t0 + Vector((0, 120.0, 60.0))
    cabin_at(col, "150", tall + Vector((6.0, 0.0, -k.HANGER)), "Doors_Closed", "R_TowerCabin")
    # Standing point markers: the three cabins side by side with the doors open, seen from above through a clipped roof.
    for i, kind in enumerate(k.TYPES):
        at = Vector((200.0 + 9.0 * i, 0.0, 0.0))
        cabin_at(col, kind, at, "Doors_Open", f"R_{kind}_Stand")
        markers(col, kind, at)

    for kind in k.TYPES:
        y = -100.0 * list(k.TYPES).index(kind)
        if kind == "100":
            out.append(render(os.path.join(folder, "base_station_front.png"), (30, y + 42, 16), (0, y + 2, 5), lens=28))
            out.append(render(os.path.join(folder, "base_station_back.png"), (-30, y - 50, 24), (0, y - 12, 6), lens=28))
            out.append(render(os.path.join(folder, "base_station_drive_room.png"), (30, y - 22, 14), (0, y - 11.5, 8), lens=26))
            out.append(render(os.path.join(folder, "base_station_platforms.png"), (14, y + 26, 9), (0, y - 2, 2.5), lens=24))
            out.append(render(os.path.join(folder, "top_station_front.png"), (84, y - 40, 24), (60, y + 4, 12), lens=28))
            out.append(render(os.path.join(folder, "top_station_back.png"), (36, y + 48, 26), (60, y + 8, 8), lens=28))
        out.append(render(os.path.join(folder, f"cabin_{kind}_doors_closed_open.png"), (126, y + 2, 6), (100, y + 10, 3.2), lens=30))
    out.append(render(os.path.join(folder, "cabins_standing_points.png"), (209, 0, 60), (209, 0.01, 0), lens=55,
                      resolution=(1400, 1000), clip_start=57.7))
    out.append(render(os.path.join(folder, "towers_15m_60m.png"), (60, 80, 38), (-60, 90, 32), lens=24, resolution=(1600, 1000)))
    out.append(render(os.path.join(folder, "tower_60m_head_cabin.png"), (-40, 136, 66), (-58, 150, 58), lens=30))

    # Default game camera: base and top of the Cable car 100 side by side with a detachable Six base terminal.
    hide = [o for o in col.objects] + [o for o in bpy.data.collections[COLLECTION].objects]
    for o in hide:
        o.hide_render = True
    gc = collection("CableCarGameCamera")
    at_base, at_top, at_det = Vector((300.0, 0.0, 0.0)), Vector((345.0, 0.0, 6.0)), Vector((300.0, 55.0, 0.0))
    instance(mesh("100", "BaseStation"), gc, at_base, "G_Base")
    instance(mesh(None, "Bullwheel"), gc, at_base + points("100", "BaseStation", "Bullwheel")["Bullwheel"], "G_BaseWheel")
    instance(mesh("100", "TopStation"), gc, at_top, "G_Top")
    instance(mesh(None, "Bullwheel"), gc, at_top + points("100", "TopStation", "Bullwheel")["Bullwheel"], "G_TopWheel")
    stand_in(gc, "G_Plinth", (at_top.x - 8.0, at_top.y - 6.0, -0.5), (at_top.x + 8.0, at_top.y + 18.0, at_top.z), (0.32, 0.3, 0.29))
    cabin_at(gc, "100", at_base + points("100", "BaseStation", "Stop")["Stop_R"], "Doors_Open", "G_BaseCabin")
    cabin_at(gc, "100", at_top + points("100", "TopStation", "Stop")["Stop_L"], "Doors_Open", "G_TopCabin")
    has_det = append_detachable(gc, at_det)
    target = Vector((322.0, 12.0, 4.0))
    for d in (150, 350):
        out.append(render(os.path.join(folder, f"game_camera_{d}m.png"), game_eye(target, d), target, resolution=(1920, 1080),
                          vertical_fov=60.0))
    # The middle 40 % of the 150 m view, at 2.5 x the resolution: the same perspective, closer for the review.
    out.append(render(os.path.join(folder, "game_camera_150m_crop.png"), game_eye(target, 150), target, resolution=(4800, 2700),
                      vertical_fov=60.0, crop=(0.3, 0.7, 0.3, 0.7)))
    for o in list(gc.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(gc)
    for o in hide:
        o.hide_render = False
    show_lod(0)
    for o in col.objects:
        o.hide_render = False

    show_lod(1)
    for o in col.objects:
        o.hide_render = True
    out.append(render(os.path.join(folder, "kit_lod1.png"), (60, -330, 90), (50, -100, 2), lens=30))
    show_lod(0)
    for o in col.objects:
        o.hide_render = False
    print("DETACHABLE NEIGHBOUR", has_det)
    return out


def clear_review():
    col = bpy.data.collections.get(REVIEW)
    if col is not None:
        for o in list(col.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(col)
    for m in list(bpy.data.meshes):
        if m.users == 0:
            bpy.data.meshes.remove(m)


# --- export ----------------------------------------------------------------------------------------------------


def export_all():
    """One FBX per part into Content/Models/Lifts/CableCar, the root moved to the origin while exporting."""
    col = bpy.data.collections[COLLECTION]
    for o in col.objects:
        o.hide_set(False)
        o.hide_render = False
    paths = []
    parts = [(None, p) for p in SHARED_PARTS] + [(kind, p) for kind in k.TYPES for p in TYPE_PARTS]
    for kind, part in parts:
        root = bpy.data.objects[name_of(kind, part)]
        saved = root.location.copy()
        root.location = (0.0, 0.0, 0.0)
        bpy.context.view_layer.update()
        try:
            paths.append(mb.export_fbx(root.name, EXPORT_FOLDER))
        finally:
            root.location = saved
    show_lod(0)
    return paths


def main(args=None):
    if args is None:
        args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    reset_scene()
    build_all()
    rep = report()
    with open(os.path.join(HERE, "report.txt"), "w", newline="\n") as f:
        f.write(rep + "\n")
    print("REPORT\n" + rep)
    if "--no-render" not in args:
        print("RENDERS", render_reviews())
        clear_review()
    if "--no-export" not in args:
        print("EXPORTS", export_all())
    if "--no-save" not in args:
        bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
        print("SAVED", BLEND)


if __name__ == "__main__":
    main()
