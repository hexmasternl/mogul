"""Builds, reports, reviews and exports the detachable chair lift kit at the detail level
(game-art-detail-detachable-lifts 2.1-3.4).

Headless (regenerates detachable_lifts.blend, report.txt and the FBX files in Content/Models/Lifts/Detachable):
    blender -b --factory-startup --python art/blender/lifts/detachable/build_detachable.py
        [-- --no-bake --no-export --no-save --review [Quad Six Eight] --old <previous kit .blend> --types Quad,Six]

`--types` builds (and exports) only those types plus the shared parts, to keep one run under the time limit; the
blend is only saved when every type is built. Parts are empties Detachable_{Type}_{Part} (Detachable_Tower_
MastSegment_L for the shared mast piece) with children ..._LOD0 and ..._LOD1, finished through the foundation
(palette UV, Detail UV in metres, baked AO, MogulDetail_* materials, the curved terminal roof and the machine-house
roof on MogulDetailRoof). Terminals also carry ..._SnowCap_LOD0/1 (Heavy snow: the curved roof cap with its lip, the
cabin and machine-room caps, rolls on railings, maze and sign, icicles under the cabin eaves) and ..._Sign_LOD0/1
(the lift sign's number quads, which the game re-points at the lift's number). Chairs carry SitPoint_1..n empties
and, in the cover poses, the cover glass in its own last slot, MogulCoverGlass. Tower_Foundation is the fixed-grip
kit's (ChairLift_Tower_Foundation), reused as is; the mast segment is a unit piece, not baked.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
LIFTS = os.path.dirname(HERE)
ART = os.path.dirname(LIFTS)
for p in (HERE, LIFTS, os.path.join(LIFTS, "chair"), ART, os.path.join(ART, "buildings", "apartments")):
    if p not in sys.path:
        sys.path.insert(0, p)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import chair_kit as ck  # noqa: E402
import detach_kit as k  # noqa: E402
import detail_kit as dk  # noqa: E402
import lift_station_kit as lsk  # noqa: E402
import mogul_blender as mb  # noqa: E402

COLLECTION = "DetachableLifts"
EXPORT_FOLDER = os.path.join("Lifts", "Detachable")
BLEND = os.path.join(HERE, "detachable_lifts.blend")

CHAIR_PARTS = tuple(k.POSES)
TERMINALS = ("BaseTerminal", "TopTerminal")
TYPE_PARTS = ("BaseTerminal", "TopTerminal", "Bullwheel", "TowerHead_Support", "TowerHead_Compression") + CHAIR_PARTS
SHARED_PARTS = ("Tower_MastSegment_L",)
NO_BAKE = ("Tower_MastSegment_L",)
IN_AIR = ("Bullwheel", "TowerHead_Support", "TowerHead_Compression") + CHAIR_PARTS

# look-and-feel §5 (mb.BUDGETS detachable-*), design D8: terminal incl. its bullwheel, snow and sign 18,000; 25 m
# tower incl. head and foundation 1,800; chairs by seats, open and covered; LOD1 30 %.
TERMINAL_CAP = mb.lod_budget("detachable-terminal", 0)
TOWER_CAP = mb.lod_budget("detachable-tower", 0)
OPEN_CAP = {"Quad": 600, "Six": 700, "Eight": 800}
COVERED_CAP = {"Quad": 800, "Six": 900, "Eight": 1000}
SEAT_RANGES = {"Quad": (2.2, 2.5), "Six": (3.2, 3.6), "Eight": (4.3, 4.8)}
LINE_CAP = 260000
EIGHT_LINE = {"towers": 16, "chairs": 156, "cable": 682}     # the covered 3,000 m Eight of the sandbox (estimate)


def name_of(kind, part, lod=None):
    base = f"Detachable_{part}" if kind is None else f"Detachable_{kind}_{part}"
    return base + ("" if lod is None else f"_LOD{lod}")


def _collection(name):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def _part(kind, part, lod):
    """(body bmesh, sign bmesh or None)."""
    if kind is None:
        return k.tower_mast_segment_l(lod), None
    spec = k.TYPES[kind]
    g = spec["gauge"]
    if part == "BaseTerminal":
        return k.base_terminal(g, lod)
    if part == "TopTerminal":
        return k.top_terminal(g, lod)
    if part == "Bullwheel":
        return k.bullwheel(g, lod), None
    if part.startswith("TowerHead"):
        return k.tower_head(g, part.endswith("Compression"), spec["wheels"], lod), None
    bar, cover = k.POSES[part]
    return k.chair(spec["width"], spec["seats"], bar, cover, lod), None


def _layout(kind, part):
    """Review layout: one row per type 60 m apart; terminals, heads, then the six chairs side by side."""
    if kind is None:
        return Vector((-20.0, 0.0, 0.0))
    row = list(k.TYPES).index(kind)
    if part in CHAIR_PARTS:
        return Vector((80 + 8.0 * CHAIR_PARTS.index(part), -60.0 * row, 3.5))
    x = {"BaseTerminal": 0, "Bullwheel": 0, "TopTerminal": 36, "TowerHead_Support": 60, "TowerHead_Compression": 70}[part]
    z = 9.0 if part.startswith("TowerHead") else 0.0
    return Vector((x, -60.0 * row, z))


def triangulate(bm):
    ngons = [f for f in bm.faces if len(f.verts) > 4]
    if ngons:
        bmesh.ops.triangulate(bm, faces=ngons, quad_method="BEAUTY", ngon_method="EAR_CLIP")


def cover_material():
    """Viewport/render stand-in for MogulCoverGlass (Unity remaps it by name): smoked grey-brown tint, see-through
    (design D6: darker than the old orange so the frame does the work)."""
    mat = bpy.data.materials.get(k.COVER_MATERIAL) or bpy.data.materials.new(k.COVER_MATERIAL)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (0.107, 0.089, 0.073, 1.0)
    bsdf.inputs["Alpha"].default_value = 0.5
    bsdf.inputs["Roughness"].default_value = 0.2
    for attr, value in (("surface_render_method", "BLENDED"), ("blend_method", "BLEND")):
        try:
            setattr(mat, attr, value)
        except (AttributeError, TypeError):
            pass
    return mat


def cover_slot(obj):
    """Moves the faces flagged by detach_kit.mark_cover into the last slot, MogulCoverGlass; drops unused slots."""
    mesh = obj.data
    attr = mesh.attributes.get(k.COVER_LAYER)
    if attr is None or not any(a.value for a in attr.data):
        return False
    flags = [a.value for a in attr.data]
    mesh.materials.append(cover_material())
    slot = len(mesh.materials) - 1
    for poly, flag in zip(mesh.polygons, flags):
        if flag:
            poly.material_index = slot
    mb._compact_materials(obj)
    return True


def roof_first(obj):
    mesh = obj.data
    names = [m.name if m else "" for m in mesh.materials]
    if mb.DETAIL_ROOF_MATERIAL not in names or names.index(mb.DETAIL_ROOF_MATERIAL) == 0:
        return
    i = names.index(mb.DETAIL_ROOF_MATERIAL)
    order = [i] + [j for j in range(len(names)) if j != i]
    remap = {old: new for new, old in enumerate(order)}
    mats = [mesh.materials[j] for j in order]
    indices = [remap[p.material_index] for p in mesh.polygons]
    mesh.materials.clear()
    for m in mats:
        mesh.materials.append(m)
    for p, idx in zip(mesh.polygons, indices):
        p.material_index = idx


def finish_object(bm, name, root, col, bake, ground, split):
    triangulate(bm)
    bad = len(dk.untagged_faces(bm))
    if bad:
        print(f"[detachable] {name}: {bad} untagged faces")
    obj = dk.to_object(bm, name, root, col)
    mb.finish(obj)
    lsk.apply_glyphs(obj)
    cap = mb.split_snow(obj) if split else None
    roof_first(obj)
    cover_slot(obj)
    if bake:
        mb.bake_ao(obj, cap, ground=ground, samples=32)
    return obj, cap


def parts(kinds=None):
    return [(None, p) for p in SHARED_PARTS] + [(kind, p) for kind in (kinds or k.TYPES) for p in TYPE_PARTS]


def build_all(bake=True, kinds=None):
    """Every part, LOD0 and LOD1, laid out for review in the DetachableLifts collection."""
    col = _collection(COLLECTION)
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    found = bpy.data.objects.get("ChairLift_Tower_Foundation_LOD0")
    if found is None:
        for lod in (0, 1):
            obj, _ = finish_object(ck.tower_foundation(lod), f"ChairLift_Tower_Foundation_LOD{lod}", None,
                                   _collection("ChairFoundation"), False, True, False)
    for kind, part in parts(kinds):
        root = bpy.data.objects.new(name_of(kind, part), None)
        col.objects.link(root)
        root.location = _layout(kind, part)
        for lod in (0, 1):
            body, sign = _part(kind, part, lod)
            finish_object(body, name_of(kind, part, lod), root, col, bake and part not in NO_BAKE,
                          ground=part not in IN_AIR, split=part in TERMINALS)
            if sign is not None and len(sign.faces):
                finish_object(sign, f"{name_of(kind, part)}_Sign_LOD{lod}", root, col, False, False, False)
            elif sign is not None:
                sign.free()
        if part in CHAIR_PARTS:
            spec = k.TYPES[kind]
            for i, p in enumerate(k.sitting_points(spec["width"], spec["seats"])):
                e = bpy.data.objects.new(f"{name_of(kind, part)}_SitPoint_{i + 1}", None)
                col.objects.link(e)
                e.parent = root
                e.location = p
                e.empty_display_size = 0.15
    show(0)
    return [o.name for o in col.objects if o.type == "EMPTY" and o.parent is None]


def show(lod, heavy=False):
    for o in bpy.data.collections[COLLECTION].all_objects:
        if o.type == "MESH" and "_LOD" in o.name:
            hidden = mb.lod_of(o.name) != lod or (not heavy and "_SnowCap_" in o.name)
            o.hide_set(hidden)
            o.hide_render = hidden


# --- report -----------------------------------------------------------------------------------------------------


def _objs(kind, part, lod):
    root = bpy.data.objects[name_of(kind, part)]
    return [o for o in root.children if o.type == "MESH" and mb.lod_of(o.name) == lod]


def _tris(kind, part, lod):
    return sum(mb.triangles(o) for o in _objs(kind, part, lod))


def _mesh(kind, part, lod):
    return bpy.data.objects[name_of(kind, part, lod)]


def _foundation(lod):
    return mb.triangles(bpy.data.objects[f"ChairLift_Tower_Foundation_LOD{lod}"])


def tower_tris(kind, height, lod=0, head="TowerHead_Support"):
    return _foundation(lod) + (height - k.HEAD_OFFSET) * _tris(None, "Tower_MastSegment_L", lod) + _tris(kind, head, lod)


def _cover_slot(obj):
    names = [m.name for m in obj.data.materials if m]
    return names.index(k.COVER_MATERIAL) if k.COVER_MATERIAL in names else -1


def measurements(kind):
    spec = k.TYPES[kind]
    r = spec["gauge"] / 2
    wheel = _mesh(kind, "Bullwheel", 0)
    radii = [math.hypot(v.co.x, v.co.y) for v in wheel.data.vertices]
    groove = [math.hypot(v.co.x, v.co.y) for v in wheel.data.vertices if abs(v.co.z - k.CABLE_HEIGHT) < 1e-4
              and math.hypot(v.co.x, v.co.y) > r - 0.1]
    head = _mesh(kind, "TowerHead_Support", 0)
    sheaves = [v.co for v in head.data.vertices if abs(abs(v.co.x) - r) < 0.08 and abs(v.co.y) < 1.4
               and 0 < abs(v.co.z) < 0.45]
    chair = _mesh(kind, "Chair_BarUp", 0)
    seat = [v.co for v in chair.data.vertices if abs(v.co.z + k.GRIP_TO_SEAT) < 1e-4 and abs(v.co.y) < 0.31]
    seat_top = max(v.co.z for v in chair.data.vertices if abs(v.co.y) < 0.29 and v.co.z < -2.0 and abs(v.co.x) < spec["width"] / 2 - 0.05)
    base = _mesh(kind, "BaseTerminal", 0)
    floor = max(v.co.z for v in base.data.vertices if abs(v.co.x - r) < 1.3 and abs(v.co.y - k.LOAD_LINE) < 0.5
                and v.co.z < 0.3)
    top = _mesh(kind, "TopTerminal", 0)
    edge = max(v.co.z for v in top.data.vertices if abs(v.co.x - r) < 1.0 and abs(v.co.y + k.UNLOAD_BEFORE) < 0.08
               and v.co.z < 0.5)
    rails = {}
    for t in TERMINALS:
        pts = [v.co.x for v in _mesh(kind, t, 0).data.vertices if abs(abs(v.co.y) - k.TERMINAL) < 0.01
               and abs(v.co.z - k.RAIL_Z) < 0.12 and v.co.x > 0]
        rails[t] = (min(pts) + max(pts)) / 2 if pts else float("nan")
    covered = _mesh(kind, "Chair_BarDown_CoverClosed", 0)
    slot = _cover_slot(covered)
    cover_x = [covered.data.vertices[i].co.x for p in covered.data.polygons if p.material_index == slot for i in p.vertices]
    return {
        "bullwheel groove diameter": round(2 * min(groove), 3) if groove else None,
        "bullwheel rim diameter": round(2 * max(radii), 3),
        "sheaves at x = +-": round(sum(abs(p.x) for p in sheaves) / max(1, len(sheaves)), 3),
        "rail x at the attach/detach point (base)": round(rails["BaseTerminal"], 3),
        "rail x at the attach/detach point (top)": round(rails["TopTerminal"], 3),
        "seat width": round(max(p.x for p in seat) - min(p.x for p in seat), 3),
        "seat above the loading zone": round(k.CABLE_HEIGHT + seat_top - floor, 3),
        "seat above the unloading edge": round(k.CABLE_HEIGHT + seat_top - edge, 3),
        "grip to seat": round(-seat_top, 3),
        "passing covered chairs": round(spec["gauge"] - (max(cover_x) - min(cover_x)), 3),
        "sitting points": len([o for o in bpy.data.objects[name_of(kind, "Chair_BarUp")].children if "SitPoint" in o.name]),
    }


def materials():
    names = set()
    for o in bpy.data.collections[COLLECTION].all_objects:
        if o.type == "MESH":
            names |= {m.name for m in o.data.materials if m}
    return sorted(names)


def report(kinds=None):
    lines = ["Detachable chair lift kit report (game-art-detail-detachable-lifts 3.1)", ""]
    ok = True

    def check(cond, text):
        nonlocal ok
        ok &= bool(cond)
        lines.append(("  ok   " if cond else "  OVER ") + text)

    for part in SHARED_PARTS:
        t0, t1 = _tris(None, part, 0), _tris(None, part, 1)
        check(t1 <= 0.3 * t0, f"{part}: LOD0 {t0}, LOD1 {t1} ({t1 / t0:.0%})")
    lines.append(f"  --   Tower_Foundation (fixed-grip kit): LOD0 {_foundation(0)}, LOD1 {_foundation(1)}")
    for kind in kinds or k.TYPES:
        spec = k.TYPES[kind]
        g = spec["gauge"]
        lines.append(f"{kind} (gauge {g} m, {spec['seats']} seats, {spec['wheels']} sheaves per train)")
        m = measurements(kind)
        for key, value in m.items():
            lines.append(f"       {key:42s} {value}")
        check(abs(m["bullwheel groove diameter"] - g) <= 0.01, "bullwheel groove = gauge")
        check(abs(m["bullwheel rim diameter"] - g - 0.1) <= 0.01, "rim 5 cm beyond the groove")
        check(abs(m["sheaves at x = +-"] - g / 2) <= 0.01, "head sheaves at +-gauge/2")
        check(abs(m["rail x at the attach/detach point (base)"] - g / 2) <= 0.01
              and abs(m["rail x at the attach/detach point (top)"] - g / 2) <= 0.01, "rail meets the cable line")
        lo, hi = SEAT_RANGES[kind]
        check(lo <= m["seat width"] <= hi, f"seat width in {lo}-{hi}")
        check(0.45 <= m["seat above the loading zone"] <= 0.55, "seat 0.45-0.55 m above the loading zone")
        check(0.45 <= m["seat above the unloading edge"] <= 0.55, "seat 0.45-0.55 m above the unloading edge")
        check(abs(m["grip to seat"] - k.GRIP_TO_SEAT) < 1e-3, "grip to seat 2.9 m")
        check(m["passing covered chairs"] >= 1.5, "covered chairs pass >= 1.5 m apart")
        check(m["sitting points"] == spec["seats"], "one sitting point per place")
        wheel0, wheel1 = _tris(kind, "Bullwheel", 0), _tris(kind, "Bullwheel", 1)
        for part in TYPE_PARTS:
            t0, t1 = _tris(kind, part, 0), _tris(kind, part, 1)
            if part in TERMINALS:
                check(t0 + wheel0 <= TERMINAL_CAP, f"{part}: LOD0 {t0} + wheel {wheel0} = {t0 + wheel0} <= {TERMINAL_CAP}"
                      " (incl. snow and sign)")
                b0, b1 = mb.triangles(_mesh(kind, part, 0)), mb.triangles(_mesh(kind, part, 1))
                check(t1 + wheel1 <= 0.3 * (t0 + wheel0) and b1 <= 0.3 * b0,
                      f"{part}: LOD1 {t1 + wheel1} ({(t1 + wheel1) / (t0 + wheel0):.0%}); body {b1} ({b1 / b0:.0%})")
            elif part in CHAIR_PARTS:
                covered = bool(k.POSES[part][1])
                cap = COVERED_CAP[kind] if covered else OPEN_CAP[kind]
                check(t0 <= cap, f"{part}: LOD0 {t0} <= {cap}")
                check(t1 <= 0.3 * t0, f"{part}: LOD1 {t1} ({t1 / t0:.0%})")
                has = [_cover_slot(_mesh(kind, part, lod)) for lod in (0, 1)]
                n_slots = [len(_mesh(kind, part, lod).data.materials) for lod in (0, 1)]
                check(all((h >= 0) == covered for h in has), f"{part}: cover slot {has}, slots {n_slots}")
            else:
                check(t1 <= 0.3 * t0, f"{part}: LOD0 {t0}, LOD1 {t1} ({t1 / t0:.0%})")
        for head in ("TowerHead_Support", "TowerHead_Compression"):
            t25, t25l = tower_tris(kind, 25, 0, head), tower_tris(kind, 25, 1, head)
            check(t25 <= TOWER_CAP and t25l <= 0.3 * t25, f"25 m tower ({head[10:]}) {t25} <= {TOWER_CAP}, LOD1 {t25l} "
                  f"({t25l / t25:.0%})")
    if "Eight" in (kinds or k.TYPES):
        q = "Eight"
        st = _tris(q, "BaseTerminal", 0) + _tris(q, "TopTerminal", 0) + 2 * _tris(q, "Bullwheel", 0)
        chair = max(_tris(q, p, 0) for p in CHAIR_PARTS)
        total = st + EIGHT_LINE["towers"] * tower_tris(q, 20) + EIGHT_LINE["chairs"] * chair + EIGHT_LINE["cable"]
        check(total <= LINE_CAP, f"covered 3,000 m Eight at full detail (estimate: every tower 20 m, every chair LOD0 "
              f"covered): {st} + {EIGHT_LINE['towers']} x {tower_tris(q, 20)} + {EIGHT_LINE['chairs']} x {chair} + "
              f"{EIGHT_LINE['cable']} = {total} <= {LINE_CAP}")
    mats = materials()
    check(all(n.startswith("MogulDetail") or n == k.COVER_MATERIAL for n in mats), f"materials {', '.join(mats)}")
    lit = sum(1 for o in bpy.data.collections[COLLECTION].all_objects if o.type == "MESH"
              and o.data.attributes.get(dk.NIGHT_KIND_LAYER) is not None
              and any(a.value for a in o.data.attributes[dk.NIGHT_KIND_LAYER].data))
    check(lit == 0, f"{lit} objects tagged for night lights (stations stay dark, window seed 0)")
    lines.append("")
    lines.append("ALL OK" if ok else "SOME CHECKS FAILED")
    return "\n".join(lines)


# --- review -----------------------------------------------------------------------------------------------------


def _copy(src, parent, col, name, location, rotation_z=0.0):
    ob = bpy.data.objects.new(name, src.data)
    col.objects.link(ob)
    ob.parent = parent
    ob.location = location
    ob.rotation_euler = (0.0, 0.0, rotation_z)
    return ob


def load_old(path=BLEND):
    """Appends the previous (committed) kit's terminals and wheels as Old_* objects for the old-vs-new close views."""
    if not os.path.exists(path):
        return {}
    wanted = [name_of(kind, p, lod) for kind in k.TYPES for p in ("BaseTerminal", "TopTerminal", "Bullwheel") for lod in (0,)]
    with bpy.data.libraries.load(path, link=False) as (src, dst):
        dst.objects = [n for n in src.objects if n in wanted]
    col = _collection("DetachableOld")
    for img in bpy.data.images:          # the old palette material points at the palette by a relative path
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
        out[ob.name] = ob
    return out


def old_root(kind, terminal, old):
    """An empty holding the old terminal and its wheel (both LOD0) for review_kit's old views."""
    names = sorted(old)
    body = next((old[n] for n in names if n.startswith(name_of(kind, terminal, 0))), None)
    wheel = next((old[n] for n in names if n.startswith(name_of(kind, "Bullwheel", 0))), None)
    if body is None:
        return None
    col = _collection("DetachableOld")
    root = bpy.data.objects.new(f"Old_{kind}_{terminal}", None)
    col.objects.link(root)
    root.location = bpy.data.objects[name_of(kind, terminal)].location
    for i, src in enumerate((body, wheel)):
        if src is not None:
            _copy(src, root, col, f"Old_{kind}_{terminal}_{i}_LOD0", (0, 0, 0))
    return root


def line_review_root(kind):
    """Towers of 6 m and 25 m with the support head and a 12 m compression tower (segments stacked unscaled, as the
    game does) and the six chair poses, for the review set."""
    col = _collection(COLLECTION)
    root = bpy.data.objects.new(f"Detachable_{kind}_Line", None)
    col.objects.link(root)
    root.location = (160.0, -60.0 * list(k.TYPES).index(kind), 0.0)
    made = []
    for lod in (0, 1):
        for i, (height, head) in enumerate(((6, "Support"), (25, "Support"), (12, "Compression"))):
            x = i * 10.0
            made.append(_copy(bpy.data.objects[f"ChairLift_Tower_Foundation_LOD{lod}"], root, col,
                              f"DR_{kind}_{i}_F_LOD{lod}", (x, 0, 0)))
            for s in range(height - k.HEAD_OFFSET):
                made.append(_copy(_mesh(None, "Tower_MastSegment_L", lod), root, col, f"DR_{kind}_{i}_S{s}_LOD{lod}",
                                  (x, 0, s)))
            made.append(_copy(_mesh(kind, f"TowerHead_{head}", lod), root, col, f"DR_{kind}_{i}_H_LOD{lod}", (x, 0, height)))
        for j, part in enumerate(CHAIR_PARTS):
            made.append(_copy(_mesh(kind, part, lod), root, col, f"DR_{kind}_{part}_LOD{lod}", (34.0 + 6.0 * j, 0, 4.0)))
    bpy.context.view_layer.update()
    return root, made


def review_all(kinds=None, old_blend=BLEND):
    import review_kit
    area = os.path.join("lifts", "detachable")
    old = load_old(old_blend)
    out = {}
    for kind in kinds or k.TYPES:
        for terminal in TERMINALS:
            root = bpy.data.objects[name_of(kind, terminal)]
            wheel = bpy.data.objects[name_of(kind, "Bullwheel")]
            saved = (wheel.parent, wheel.location.copy())
            wheel.parent = root
            wheel.location = (0.0, 0.0, 0.0)
            bpy.context.view_layer.update()
            o = old_root(kind, terminal, old)
            try:
                res = review_kit.review(root, "detachable-terminal", old=o, area=area, model=name_of(kind, terminal),
                                        glow=False)
            finally:
                wheel.parent, wheel.location = saved
            out[name_of(kind, terminal)] = res.get("triangles", "")
        root, made = line_review_root(kind)
        try:
            review_kit.review(root, "detachable-tower", area=area, model=f"Detachable_{kind}_Line", night=False,
                              report=False, glow=False)
        finally:
            for o in made:
                bpy.data.objects.remove(o, do_unlink=True)
            bpy.data.objects.remove(root, do_unlink=True)
    # drop the old kit again, so the blend can be saved over the file it came from
    old_col = bpy.data.collections.get("DetachableOld")
    if old_col is not None:
        for o in list(old_col.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(old_col)
    for lib in list(bpy.data.libraries):
        bpy.data.libraries.remove(lib)
    bpy.data.orphans_purge(do_recursive=True)
    return out


def render_cover_check(path=os.path.join(HERE, "chairs_closed_cover_sitpoints.png")):
    """The closed-cover check (task 3.2): the Eight's closed chair from the front-side with red markers at its
    sitting points, which must stay visible through the smoked cover."""
    import review_kit
    scene = bpy.context.scene
    kind, part = "Eight", "Chair_BarDown_CoverClosed"
    root = bpy.data.objects[name_of(kind, part)]
    mat = bpy.data.materials.get("ReviewMarker") or bpy.data.materials.new("ReviewMarker")
    mat.use_nodes = True
    next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs[0].default_value = (0.9, 0.05, 0.05, 1)
    markers = []
    for e in [c for c in root.children if "SitPoint" in c.name]:
        me = bpy.data.meshes.new(f"Marker_{e.name}")
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.14)
        bm.to_mesh(me)
        bm.free()
        me.materials.append(mat)
        ob = bpy.data.objects.new(f"Marker_{e.name}", me)
        scene.collection.objects.link(ob)
        ob.location = root.matrix_world @ e.location + Vector((0, 0, 0.14))
        markers.append(ob)
    keep = {root, *root.children_recursive, *markers}
    hidden = {o: o.hide_render for o in scene.objects}
    for o in scene.objects:
        if o not in keep:
            o.hide_render = True
    for o in root.children:
        if o.type == "MESH":
            o.hide_render = not o.name.endswith("_LOD0")
    try:
        sun, cam = review_kit.build_stage(scene)
        target = root.matrix_world.translation + Vector((0, 0, -2.4))
        cam.location = target + Vector((2.6, 6.2, 1.2))
        cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.camera = cam
        scene.render.resolution_x, scene.render.resolution_y = 1200, 800
        scene.render.filepath = path
        bpy.ops.render.render(write_still=True)
    finally:
        review_kit._remove_stage()
        for o, h in hidden.items():
            if o.name in bpy.data.objects:
                o.hide_render = h
        for ob in markers:
            bpy.data.objects.remove(ob, do_unlink=True)
    return path


# --- export -----------------------------------------------------------------------------------------------------


def merge_slots(obj):
    """For the export only: every MogulDetail_<kind> slot becomes one MogulDetail_plain slot (as the chair lifts);
    the roof stays slot 0 and the cover the last slot, so a covered chair imports with the detail submesh 0 and the
    cover submesh 1. Returns what restore needs."""
    mesh = obj.data
    mats = list(mesh.materials)
    indices = [p.material_index for p in mesh.polygons]
    roof = [i for i, m in enumerate(mats) if m is not None and m.name == mb.DETAIL_ROOF_MATERIAL]
    cover = [i for i, m in enumerate(mats) if m is not None and m.name == k.COVER_MATERIAL]
    mesh.materials.clear()
    new = []
    if roof:
        new.append(mats[roof[0]])
    if any(i not in roof and i not in cover for i in set(indices)):
        new.append(mb.detail_material("plain"))
    if cover:
        new.append(mats[cover[0]])
    for m in new:
        mesh.materials.append(m)
    detail_slot = 1 if roof else 0
    for p, i in zip(mesh.polygons, indices):
        p.material_index = 0 if i in roof else (len(new) - 1 if i in cover else detail_slot)
    return mats, indices


def restore_slots(obj, saved):
    mats, indices = saved
    mesh = obj.data
    mesh.materials.clear()
    for m in mats:
        mesh.materials.append(m)
    for p, i in zip(mesh.polygons, indices):
        p.material_index = i


def export_all(kinds=None):
    """One FBX per part into Content/Models/Lifts/Detachable (root moved to the origin; detail slots merged; no
    face lit at night: dark, window seed 0)."""
    col = bpy.data.collections[COLLECTION]
    for o in col.all_objects:
        o.hide_set(False)
        o.hide_render = False
    paths = []
    for kind, part in parts(kinds):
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
    kinds = None
    if "--types" in a:
        kinds = [t for t in a[a.index("--types") + 1].split(",") if t in k.TYPES]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    build_all(bake="--no-bake" not in a, kinds=kinds)
    rep = report(kinds)
    name = "report.txt" if not kinds or len(kinds) == len(k.TYPES) else f"report_{'_'.join(kinds)}.txt"
    with open(os.path.join(HERE, name), "w", newline="\n") as fh:
        fh.write(rep + "\n")
    print("REPORT\n" + rep)
    if "--review" in a:
        rk = list(dict.fromkeys(x for x in a if x in k.TYPES and a[a.index(x) - 1] != "--types"))
        print("REVIEW", review_all(rk or kinds, a[a.index("--old") + 1] if "--old" in a else BLEND))
    if "--cover-check" in a:
        print("COVER", render_cover_check())
    if "--no-export" not in a:
        print("EXPORT", len(export_all(kinds)))
    if "--no-save" not in a and (not kinds or len(kinds) == len(k.TYPES)):
        show(0)
        bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)


if __name__ == "__main__":
    main()
