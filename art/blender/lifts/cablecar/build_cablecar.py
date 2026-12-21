"""Builds, reports, reviews and exports the aerial cable car kit at the detail level (game-art-detail-cable-cars
1.1-4.1, 5.1, 6.1).

Headless (regenerates art/blender/lifts/cablecar/cablecar.blend, report.txt and the FBX exports):
    blender -b --factory-startup --python art/blender/lifts/cablecar/build_cablecar.py
        [-- --no-bake --no-export --no-save --review [80 100 150 Shared] --old <previous kit .blend>]

Parts are empties CableCar_{80|100|150}_{BaseStation|TopStation|Cabin|Doors_Closed|Doors_Open} and the shared
CableCar_{Bullwheel|Tower_Foot|Tower_Section|Tower_Head}, each with children ..._LOD0 and ..._LOD1 (stations also
..._SnowCap_LODn with the Heavy cap and ..._Sign_LODn with the lift sign's digits) and the named point empties of
cablecar_kit (..._Saddle_L1, ..._Stop_R, ..._Stand_001, ...), finished through the foundation (palette UV, Detail UV
in metres, baked AO, MogulDetail_* materials, station roofs on MogulDetailRoof, the cabin glass on MogulCoverGlass).
Frames and sizes: see cablecar_kit.py.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
LIFTS = os.path.dirname(HERE)
ART = os.path.dirname(LIFTS)
for p in (HERE, LIFTS, os.path.join(LIFTS, "chair"), os.path.join(LIFTS, "detachable"), ART):
    if p not in sys.path:
        sys.path.insert(0, p)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import cablecar_kit as k  # noqa: E402
import detail_kit as dk  # noqa: E402
import lift_station_kit as lsk  # noqa: E402
import mogul_blender as mb  # noqa: E402

COLLECTION = "CableCars"
EXPORT_FOLDER = os.path.join("Lifts", "CableCar")
BLEND = os.path.join(HERE, "cablecar.blend")

TYPE_PARTS = ("BaseStation", "TopStation", "Cabin", "Doors_Closed", "Doors_Open")
SHARED_PARTS = ("Bullwheel", "Tower_Foot", "Tower_Section", "Tower_Head")
STATIONS = ("BaseStation", "TopStation")
IN_AIR = ("Bullwheel", "Tower_Head", "Cabin", "Doors_Closed", "Doors_Open")

# look-and-feel §5 (mb.BUDGETS cablecar-*), game-art-detail-cable-cars 1.2: a station incl. its bullwheel, snow and
# sign 24,000; the 60 m tower (foot, 11 sections, head) 4,500; a cabin with one door pose 3,500; LOD1 at most 30 %;
# the 3,500 m line (2 stations, 3 x 60 m towers, 2 cabins and the ropes) 80,000.
STATION_CAP = mb.lod_budget("cablecar-station", 0)
TOWER_CAP = mb.lod_budget("cablecar-tower", 0)
CABIN_CAP = mb.lod_budget("cablecar-cabin", 0)
LOD1_SHARE = 0.3
LINE_CAP = 80000
ROPES = 2400      # the ropes of the 3,500 m line as Mogul/Cable ribbons (6 ropes, CableCarView.RibbonMesh), estimate
FLOOR_RANGES = {"80": (26.0, 28.0), "100": (32.0, 35.0), "150": (48.0, 52.0)}
FOOTPRINTS = {
    "BaseStation": (-k.BASE_WIDTH / 2, k.BASE_WIDTH / 2, k.BASE_AHEAD - k.BASE_LENGTH, k.BASE_AHEAD,
                    k.BASE_AHEAD - k.BASE_LENGTH - k.ENTRANCE_BEHIND_BASE),
    "TopStation": (-k.TOP_WIDTH / 2, k.TOP_WIDTH / 2, -k.TOP_AHEAD, k.TOP_LENGTH - k.TOP_AHEAD,
                   k.TOP_LENGTH - k.TOP_AHEAD + k.EXIT_BEYOND_TOP),
}


def name_of(kind, part, lod=None):
    base = f"CableCar_{part}" if kind is None else f"CableCar_{kind}_{part}"
    return base + ("" if lod is None else f"_LOD{lod}")


def _collection(name):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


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
    """Review layout: one row per type 100 m apart; base, top, cabin; the shared pieces to the west."""
    if kind is None:
        return Vector({"Bullwheel": (-40.0, 30.0, 8.2), "Tower_Foot": (-60.0, 30.0, 0.0), "Tower_Section": (-70.0, 30.0, 0.0),
                       "Tower_Head": (-80.0, 30.0, 5.0)}[part])
    y = -100.0 * list(k.TYPES).index(kind)
    return Vector({"BaseStation": (0.0, y, 0.0), "TopStation": (60.0, y, 0.0), "Cabin": (100.0, y, 1.0),
                   "Doors_Closed": (100.0, y, 1.0), "Doors_Open": (100.0, y + 20.0, 1.0)}[part])


def triangulate(bm):
    ngons = [f for f in bm.faces if len(f.verts) > 4]
    if ngons:
        bmesh.ops.triangulate(bm, faces=ngons, quad_method="BEAUTY", ngon_method="EAR_CLIP")


def cover_material():
    """Blender stand-in for MogulCoverGlass (Unity remaps it by name): smoked orange, see-through."""
    mat = bpy.data.materials.get(k.COVER_MATERIAL) or bpy.data.materials.new(k.COVER_MATERIAL)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (0.55, 0.11, 0.01, 1.0)
    bsdf.inputs["Alpha"].default_value = 0.42
    bsdf.inputs["Roughness"].default_value = 0.2
    for attr, value in (("surface_render_method", "BLENDED"), ("blend_method", "BLEND")):
        try:
            setattr(mat, attr, value)
        except (AttributeError, TypeError):
            pass
    return mat


def cover_slot(obj):
    """Moves the faces flagged COVER_LAYER into a MogulCoverGlass slot; drops unused slots."""
    mesh = obj.data
    attr = mesh.attributes.get(k.COVER_LAYER)
    if attr is not None:
        flags = [a.value for a in attr.data]
        if any(flags):
            mesh.materials.append(cover_material())
            slot = len(mesh.materials) - 1
            for poly, f in zip(mesh.polygons, flags):
                if f:
                    poly.material_index = slot
    mb._compact_materials(obj)


def finish_object(bm, name, root, col, bake, ground, split):
    triangulate(bm)
    bad = len(dk.untagged_faces(bm))
    if bad:
        print(f"[cablecar] {name}: {bad} untagged faces")
    obj = dk.to_object(bm, name, root, col)
    mb.finish(obj)
    lsk.apply_glyphs(obj)
    cap = mb.split_snow(obj) if split else None
    cover_slot(obj)
    if bake:
        mb.bake_ao(obj, cap, ground=ground, samples=32)
    return obj, cap


def parts():
    return [(None, p) for p in SHARED_PARTS] + [(kind, p) for kind in k.TYPES for p in TYPE_PARTS]


def build_all(bake=True):
    col = _collection(COLLECTION)
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for kind, part in parts():
        root = bpy.data.objects.new(name_of(kind, part), None)
        col.objects.link(root)
        root.location = layout(kind, part)
        points = {}
        for lod in (0, 1):
            body, pts, sign = part_mesh(kind, part, lod)
            if lod == 0:
                points = pts
            finish_object(body, name_of(kind, part, lod), root, col, bake, ground=part not in IN_AIR, split=part in STATIONS)
            if sign is not None and len(sign.faces):
                finish_object(sign, f"{name_of(kind, part)}_Sign_LOD{lod}", root, col, False, False, False)
            elif sign is not None:
                sign.free()
        for key, p in points.items():
            e = bpy.data.objects.new(f"{name_of(kind, part)}_{key}", None)
            col.objects.link(e)
            e.parent = root
            e.location = p
            e.empty_display_size = 0.12 if key.startswith("Stand") else 0.4
        print(f"[cablecar] built {name_of(kind, part)}", flush=True)
    show(0)


def kit_objects():
    """The kit collection's objects, walked through `objects` and `children` (Collection.all_objects keeps a cache that
    crashes Blender 5.2 once the review has appended the old kit and removed its copies)."""
    out, todo = [], [bpy.data.collections[COLLECTION]]
    while todo:
        c = todo.pop()
        out += list(c.objects)
        todo += list(c.children)
    return out


def show(lod, heavy=False):
    for o in kit_objects():
        if o.type == "MESH" and "_LOD" in o.name:
            hidden = mb.lod_of(o.name) != lod or (not heavy and "_SnowCap_" in o.name)
            o.hide_set(hidden)
            o.hide_render = hidden


# --- measuring -------------------------------------------------------------------------------------------------


def mesh(kind, part, lod=0):
    return bpy.data.objects[name_of(kind, part, lod)]


def tris(kind, part, lod=0):
    """Triangles of a part at a LOD: body, snow cap and sign."""
    root = bpy.data.objects[name_of(kind, part)]
    return sum(mb.triangles(o) for o in root.children if o.type == "MESH" and mb.lod_of(o.name) == lod)


def points(kind, part, prefix):
    root = bpy.data.objects[name_of(kind, part)]
    return {o.name[len(root.name) + 1:]: Vector(o.location) for o in root.children
            if o.type == "EMPTY" and o.name[len(root.name) + 1:].startswith(prefix)}


def faces_with(obj, swatch, normal_z=None):
    me = obj.data
    uv = me.uv_layers["UVMap"].data
    want = mb.swatch_uv(swatch)
    out = []
    for poly in me.polygons:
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


def materials():
    names = set()
    for o in kit_objects():
        if o.type == "MESH":
            names |= {m.name for m in o.data.materials if m}
    return sorted(names)


def report():
    lines = ["Cable car kit report (game-art-detail-cable-cars 1.1-4.1, cable-car-models spec)", ""]
    ok = True

    def check(cond, text):
        nonlocal ok
        ok &= bool(cond)
        lines.append(("  ok   " if cond else "  OVER ") + text)

    lines.append("Shared pieces")
    for part in SHARED_PARTS:
        t0, t1 = tris(None, part, 0), tris(None, part, 1)
        check(t1 <= LOD1_SHARE * t0, f"{part}: LOD0 {t0}, LOD1 {t1} ({t1 / t0:.0%} of LOD0)")
    head = points(None, "Tower_Head", "Saddle")
    check(abs(track_gap(head) - k.TRACK_SPACING) < 1e-3, f"tower saddles: tracks {track_gap(head):.3f} m apart")
    hm = mesh(None, "Tower_Head")
    shoe = [hm.data.vertices[i].co for p in faces_with(hm, "galvanised") for i in p.vertices]
    shoe = [v for v in shoe if min(abs(abs(v.x) - (k.TRACK + d)) for d in (-k.ROPE_HALF, k.ROPE_HALF)) <= 0.121]
    shoe_top = max(v.z for v in shoe)
    check(abs(shoe_top) < 1e-4 and all(abs(p.z) < 1e-6 for p in head.values()),
          f"tower saddle shoes top at z = {shoe_top:.3f} (the saddle line, the pivot), saddle points at x = "
          + ", ".join(f"{p.x:+.2f}" for p in sorted(head.values(), key=lambda p: p.x)))
    for h in (15, 60):
        t0, t1 = tower_tris(h), tower_tris(h, 1)
        sections = int((h - k.HEAD_DROP) / k.SECTION)
        check(t0 <= TOWER_CAP and t1 <= LOD1_SHARE * t0,
              f"{h} m tower ({sections} sections + head + foot): LOD0 {t0} <= {TOWER_CAP}, LOD1 {t1} ({t1 / t0:.0%})")
    check(all((h - k.HEAD_DROP) % k.SECTION == 0 for h in k.TOWER_HEIGHTS),
          "every height 15-60 m in 5 m steps is whole sections + head, saddle at ground + height")
    wheel = mesh(None, "Bullwheel")
    rim = max(math.hypot(v.co.x, v.co.y) for v in wheel.data.vertices)
    groove = min(math.hypot(v.co.x, v.co.y) for v in wheel.data.vertices if abs(v.co.z) < 0.025 and math.hypot(v.co.x, v.co.y) > 1.5)
    check(abs(rim - k.WHEEL_FLANGE - k.WHEEL_R) < 1e-3 and abs(groove - k.WHEEL_R) < 1e-3,
          f"bullwheel groove radius {groove:.3f} m (4 m across, CableCarLayout.BullwheelDiameter), flanges {rim:.3f} m")
    wheel_t = tris(None, "Bullwheel")
    wheel_t1 = tris(None, "Bullwheel", 1)

    for kind, spec in k.TYPES.items():
        lines.append("")
        lines.append(f"Cable car {kind} ({spec['id']}, cabin {spec['length']} x {spec['width']} m, {spec['doors']} door(s) per side)")
        body = mesh(kind, "Cabin")
        floor = sum(p.area for p in faces_with(body, k.CABIN_IN[0], 1.0) if abs(body.data.vertices[p.vertices[0]].co.z) < 1e-6)
        lo, hi = FLOOR_RANGES[kind]
        check(lo <= floor <= hi and abs(floor - k.floor_area(kind)) < 0.05, f"cabin floor {floor:.2f} m² (spec {lo:.0f}-{hi:.0f})")
        ceiling = [z for p in faces_with(body, k.CABIN_IN[0], -1.0) if (z := body.data.vertices[p.vertices[0]].co.z) < k.ROOF_TOP]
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
            check(t0 <= CABIN_CAP and t1 <= LOD1_SHARE * t0, f"cabin + {pose}: LOD0 {t0} <= {CABIN_CAP}, LOD1 {t1} ({t1 / t0:.0%})")
            check(any(m.name == k.COVER_MATERIAL for m in mesh(kind, pose).data.materials), f"{pose}: glass on {k.COVER_MATERIAL}")
        check(any(m.name == k.COVER_MATERIAL for m in body.data.materials), f"Cabin: window band on {k.COVER_MATERIAL}")
        closed = mesh(kind, "Doors_Closed").data.vertices
        check(max(abs(abs(v.co.x) - spec["width"] / 2) for v in closed) <= 0.0401, "closed doors in the wall plane")
        for station in STATIONS:
            t0, t1 = tris(kind, station, 0), tris(kind, station, 1)
            b0 = mb.triangles(mesh(kind, station, 0))
            check(t0 + wheel_t <= STATION_CAP, f"{station}: LOD0 {t0} + bullwheel {wheel_t} = {t0 + wheel_t} <= {STATION_CAP} "
                                               f"(incl. snow and sign; body {b0})")
            check(t1 + wheel_t1 <= LOD1_SHARE * (t0 + wheel_t), f"{station}: LOD1 {t1 + wheel_t1} ({(t1 + wheel_t1) / (t0 + wheel_t):.0%} of LOD0)")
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
            root = bpy.data.objects[name_of(kind, station)]
            caps = [o for o in root.children if "_SnowCap_" in o.name]
            signs = [o for o in root.children if "_Sign_" in o.name]
            check(len(caps) == 2 and len(signs) == 2, f"{station}: Heavy snow cap and lift sign per LOD ({len(caps)}, {len(signs)})")
            check(any(m.name == mb.DETAIL_ROOF_MATERIAL for m in mesh(kind, station).data.materials),
                  f"{station}: roofs on the snow-collecting detail roof slot ({mb.DETAIL_ROOF_MATERIAL})")
        plinth = points(kind, "TopStation", "Plinth")
        pxs, pys = [p.x for p in plinth.values()], [p.y for p in plinth.values()]
        check(len(plinth) == 4 and all(abs(p.z) < 1e-6 for p in plinth.values()) and abs(max(pxs) - min(pxs) - 16) < 1e-6
              and abs(max(pys) - min(pys) - 24) < 1e-6,
              f"top plinth outline {max(pxs) - min(pxs):.0f} x {max(pys) - min(pys):.0f} m at the deck bottom (z = 0)")
        bottom = min(v.co.z for lod in (0, 1) for v in mesh(kind, "TopStation", lod).data.vertices)
        check(abs(bottom) < 1e-6, f"top deck bottom at z = {bottom:.2f} (nothing below the plinth top)")
        st = tris(kind, "BaseStation") + tris(kind, "TopStation") + 2 * wheel_t
        line = st + 3 * tower_tris(60) + 2 * cabin_tris(kind) + ROPES
        check(line <= LINE_CAP, f"3,500 m line: stations {st} + 3 x 60 m towers {3 * tower_tris(60)} + 2 cabins "
                                f"{2 * cabin_tris(kind)} + ropes ~{ROPES} = {line} <= {LINE_CAP}")
    lines.append("")
    mats = materials()
    check(all(n.startswith("MogulDetail") or n == k.COVER_MATERIAL for n in mats), f"materials {', '.join(mats)}")
    missing = [o.name for o in kit_objects() if o.type == "MESH"
               and (o.data.uv_layers.get(mb.DETAIL_UV) is None or o.data.color_attributes.get(mb.AO_COLOUR) is None)]
    check(not missing, f"Detail UV and AO colour on every mesh{' MISSING ' + ', '.join(missing[:6]) if missing else ''}")
    lit = sum(1 for o in kit_objects() if o.type == "MESH"
              and o.data.attributes.get(dk.NIGHT_KIND_LAYER) is not None
              and any(a.value for a in o.data.attributes[dk.NIGHT_KIND_LAYER].data))
    check(lit == 0, f"{lit} objects tagged for night lights (stations, towers and cabins stay dark)")
    lines.append("")
    lines.append("ALL OK" if ok else "SOME OVER")
    return "\n".join(lines)


# --- review ----------------------------------------------------------------------------------------------------


def _copy(src, parent, col, name, location, rotation_z=0.0):
    ob = bpy.data.objects.new(name, src.data)
    col.objects.link(ob)
    ob.parent = parent
    ob.location = location
    ob.rotation_euler = (0.0, 0.0, rotation_z)
    return ob


def load_old(path):
    """Appends the previous (committed) kit's LOD0 meshes as objects for the old-beside-new close views."""
    if not path or not os.path.exists(path):
        return {}
    wanted = [name_of(kd, p, 0) for kd, p in parts()]
    with bpy.data.libraries.load(path, link=False) as (src, dst):
        dst.objects = [n for n in src.objects if n in wanted]
    col = _collection("CableCarOld")
    for img in bpy.data.images:
        if img.source == "FILE" and "palette" in img.name.lower():
            img.filepath = mb.PALETTE_PNG
            img.reload()
    out = {}
    for ob in dst.objects:
        if ob is None:
            continue
        ob.parent = None
        col.objects.link(ob)
        ob.hide_render = True
        out[ob.name.split(".")[0]] = ob
    return out


def _group(name, pieces, col, location):
    """An empty `name` at `location` with copies of (mesh object, offset) as LOD-suffixed children."""
    root = bpy.data.objects.new(name, None)
    col.objects.link(root)
    root.location = location
    made = [root]
    for i, (src, off) in enumerate(pieces):
        if src is None:
            continue
        cap = "_SnowCap" if "_SnowCap_" in src.name else ""     # review_kit shows the caps only in the Heavy views
        made.append(_copy(src, root, col, f"{name}_{i}{cap}_LOD{mb.lod_of(src.name.split('.')[0])}", off))
    bpy.context.view_layer.update()     # world matrices for the review's bounds
    return root, made


def review_all(which, old_blend):
    import review_kit
    area = os.path.join("lifts", "cablecar")
    old = load_old(old_blend)
    col = _collection("CableCarReviewRoots")
    out = {}
    try:
        for kind in [w for w in which if w in k.TYPES]:
            for station in STATIONS:
                wheel = points(kind, station, "Bullwheel")["Bullwheel"]
                cabin = points(kind, station, "Stop")["Stop_L"]
                pieces = []
                for lod in (0, 1):
                    root = bpy.data.objects[name_of(kind, station)]
                    pieces += [(o, (0, 0, 0)) for o in root.children if o.type == "MESH" and mb.lod_of(o.name) == lod]
                    pieces += [(mesh(None, "Bullwheel", lod), wheel), (mesh(kind, "Cabin", lod), cabin),
                               (mesh(kind, "Doors_Open", lod), cabin)]
                r, made = _group(f"Review_{kind}_{station}", pieces, col, bpy.data.objects[name_of(kind, station)].location)
                o = None
                if old:
                    o, om = _group(f"Old_{kind}_{station}", [(old.get(name_of(kind, station, 0)), (0, 0, 0)),
                                                             (old.get(name_of(None, "Bullwheel", 0)), wheel)], col, r.location)
                    made += om
                show(-1)
                try:
                    res = review_kit.review(r, "cablecar-station", old=o, area=area, model=name_of(kind, station), glow=False)
                    out[name_of(kind, station)] = res.get("triangles", "")
                finally:
                    for m in made:
                        bpy.data.objects.remove(m, do_unlink=True)
                    show(0)
            # cabins: both poses side by side, the old cabin beside them
            pieces = []
            for lod in (0, 1):
                pieces += [(mesh(kind, "Cabin", lod), (0, 0, 0)), (mesh(kind, "Doors_Closed", lod), (0, 0, 0)),
                           (mesh(kind, "Cabin", lod), (0, 9.0, 0)), (mesh(kind, "Doors_Open", lod), (0, 9.0, 0))]
            r, made = _group(f"Review_{kind}_Cabin", pieces, col, (400.0, -100.0 * list(k.TYPES).index(kind), 0.0))
            o = None
            if old:
                o, om = _group(f"Old_{kind}_Cabin", [(old.get(name_of(kind, "Cabin", 0)), (0, 0, 0)),
                                                     (old.get(name_of(kind, "Doors_Closed", 0)), (0, 0, 0))], col, r.location)
                made += om
            show(-1)
            try:
                review_kit.review(r, "cablecar-cabin", old=o, area=area, model=name_of(kind, "Cabin"), night=False, glow=False)
            finally:
                for m in made:
                    bpy.data.objects.remove(m, do_unlink=True)
                show(0)
        if "Shared" in which:
            # the line: a 15 m and a 60 m tower (sections stacked unscaled, as the game does) and a cabin under the head
            pieces = []
            for lod in (0, 1):
                for x, h in ((0.0, 15), (20.0, 60)):
                    pieces.append((mesh(None, "Tower_Foot", lod), (x, 0, 0)))
                    for s in range(int((h - k.HEAD_DROP) / k.SECTION)):
                        pieces.append((mesh(None, "Tower_Section", lod), (x, 0, s * k.SECTION)))
                    pieces.append((mesh(None, "Tower_Head", lod), (x, 0, h)))
                pieces += [(mesh("150", "Cabin", lod), (26.0, 4.0, 60 - k.HANGER)), (mesh("150", "Doors_Closed", lod), (26.0, 4.0, 60 - k.HANGER))]
            r, made = _group("Review_Line", pieces, col, (500.0, 0.0, 0.0))
            show(-1)
            try:
                review_kit.review(r, "cablecar-tower", area=area, model="CableCar_Line", night=False, report=False, glow=False)
            finally:
                for m in made:
                    bpy.data.objects.remove(m, do_unlink=True)
                show(0)
    finally:
        for c in ("CableCarOld", "CableCarReviewRoots"):
            cc = bpy.data.collections.get(c)
            if cc is not None:
                for o in list(cc.objects):
                    bpy.data.objects.remove(o, do_unlink=True)
                bpy.data.collections.remove(cc)
        for lib in list(bpy.data.libraries):
            bpy.data.libraries.remove(lib)
        bpy.data.orphans_purge(do_recursive=True)
    return out


# --- export ----------------------------------------------------------------------------------------------------


def merge_slots(obj):
    """For the export only: every MogulDetail_<kind> slot becomes one MogulDetail_plain slot; the slot order is the
    detail slot, the roof, the cover glass (whichever the object has). Returns what restore needs."""
    me = obj.data
    mats = list(me.materials)
    indices = [p.material_index for p in me.polygons]
    names = [m.name if m else "" for m in mats]
    special = {mb.DETAIL_ROOF_MATERIAL: 1, k.COVER_MATERIAL: 2}
    group = [special.get(n, 0) for n in names]
    used = sorted({group[i] for i in indices})
    order = {g: n for n, g in enumerate(used)}
    first = {}
    for i, g in enumerate(group):
        first.setdefault(g, mats[i])
    me.materials.clear()
    for g in used:
        me.materials.append(mb.detail_material("plain") if g == 0 else first[g])
    for p, i in zip(me.polygons, indices):
        p.material_index = order[group[i]]
    return mats, indices


def restore_slots(obj, saved):
    mats, indices = saved
    me = obj.data
    me.materials.clear()
    for m in mats:
        me.materials.append(m)
    for p, i in zip(me.polygons, indices):
        p.material_index = i


def export_all():
    """One FBX per part into Content/Models/Lifts/CableCar (root moved to the origin; detail slots merged; dark)."""
    col = bpy.data.collections[COLLECTION]
    for o in kit_objects():
        o.hide_set(False)
        o.hide_render = False
    paths = []
    for kind, part in parts():
        root = bpy.data.objects[name_of(kind, part)]
        saved = root.location.copy()
        root.location = (0.0, 0.0, 0.0)
        bpy.context.view_layer.update()
        kids = [c for c in root.children_recursive if c.type == "MESH"]
        slots = [merge_slots(m) for m in kids]
        try:
            paths.append(mb.export_fbx(root.name, EXPORT_FOLDER, dark=True))
        finally:
            for m, s in zip(kids, slots):
                restore_slots(m, s)
            root.location = saved
    show(0)
    return paths


def main():
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    build_all(bake="--no-bake" not in a)
    rep = report()
    with open(os.path.join(HERE, "report.txt"), "w", newline="\n") as fh:
        fh.write(rep + "\n")
    print("REPORT\n" + rep)
    if "--review" in a:
        which = [x for x in a if x in k.TYPES or x == "Shared"] or list(k.TYPES) + ["Shared"]
        print("REVIEW", review_all(which, a[a.index("--old") + 1] if "--old" in a else None))
    if "--no-export" not in a:
        print("EXPORT", len(export_all()))
    if "--no-save" not in a:
        show(0)
        bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)


if __name__ == "__main__":
    main()
