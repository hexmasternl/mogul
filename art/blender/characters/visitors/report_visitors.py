"""Report for visitors.blend (assets-visitor-characters tasks 2.1-2.4): bone counts, heights at scale 1.0, vertex
regions, gear lengths, triangles per LOD per character including gear, and the regions present per LOD.

Standalone (prints and rewrites visitors_report.txt):
    blender -b art/blender/characters/visitors/visitors.blend --factory-startup --python art/blender/characters/visitors/report_visitors.py
"""
import os

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
REGIONS = ["Jacket", "Trousers", "Headwear", "Accent", "Equipment", "Skin", "Hair", "Fixed"]
HEIGHT_RANGE = {"Female": (1.58, 1.78), "Male": (1.70, 1.92)}
BUDGET = {0: 1500, 1: 500, 2: 150}
GEAR_LEN = {"ski": (1.50, 1.85), "pole": (1.10, 1.30), "board": (1.45, 1.65)}
SKI_GEAR = [["Skis_OnFeet", "Poles_InHands"], ["Skis_Carried"]]
BOARD_GEAR = [["Board_OnFeet"], ["Board_Carried"]]


def regions(o):
    return [d.value for d in o.data.attributes["region"].data]


def tris(objs):
    n = 0
    for o in objs:
        o.data.calc_loop_triangles()
        n += len(o.data.loop_triangles)
    return n


def max_influences(o):
    return max((sum(1 for g in vx.groups if g.weight > 0) for vx in o.data.vertices), default=0)


def body_height(o):
    """Top of skin and hair (no helmet or hat) above the lowest vertex."""
    zs = [vx.co.z for vx, r in zip(o.data.vertices, regions(o)) if r in (5, 6)]
    return max(zs) - min(vx.co.z for vx in o.data.vertices)


def lod(root, i):
    return next((c for c in root.children if c.name.endswith(f"_LOD{i}")), None)


def extent(points, axis):
    vals = [p[axis] for p in points]
    return max(vals) - min(vals)


def gear_lengths():
    lines, ok = [], True
    objs = bpy.data.objects

    def check(label, kind, value):
        nonlocal ok
        lo, hi = GEAR_LEN[kind]
        good = lo <= value <= hi
        ok &= good
        lines.append(f"  {label:32s} {value:.3f} m ({lo}-{hi}) {'ok' if good else 'OUT'}")

    for i in range(3):
        o = objs.get(f"Skis_OnFeet_LOD{i}")
        if o:
            for s, side in ((1, "L"), (-1, "R")):
                pts = [vx.co for vx, r in zip(o.data.vertices, regions(o)) if r == 4 and vx.co.x * s > 0]
                check(f"Skis_OnFeet_LOD{i} ski {side}", "ski", extent(pts, 1))
        o = objs.get(f"Poles_InHands_LOD{i}")
        if o:
            for s, side in ((1, "L"), (-1, "R")):
                pts = [vx.co for vx in o.data.vertices if vx.co.x * s > 0]
                check(f"Poles_InHands_LOD{i} pole {side}", "pole", extent(pts, 2))
        o = objs.get(f"Skis_Carried_LOD{i}")
        if o:
            pts = [vx.co for vx, r in zip(o.data.vertices, regions(o)) if r == 4]
            check(f"Skis_Carried_LOD{i} skis", "ski", extent(pts, 1))
            pts = [vx.co for vx, r in zip(o.data.vertices, regions(o)) if r == 7]
            if pts:
                check(f"Skis_Carried_LOD{i} poles", "pole", extent(pts, 1))
        o = objs.get(f"Board_OnFeet_LOD{i}")
        if o:
            pts = [vx.co for vx, r in zip(o.data.vertices, regions(o)) if r == 4]
            check(f"Board_OnFeet_LOD{i} board", "board", extent(pts, 0))
        o = objs.get(f"Board_Carried_LOD{i}")
        if o:
            pts = [vx.co for vx, r in zip(o.data.vertices, regions(o)) if r == 4]
            check(f"Board_Carried_LOD{i} board", "board", extent(pts, 1))
    return lines, ok


def report():
    lines, ok = [], True
    objs = bpy.data.objects
    # Rigs.
    rigs = [o for o in objs if o.type == "ARMATURE"]
    names = None
    for r in sorted(rigs, key=lambda o: o.name):
        bones = [b.name for b in r.data.bones]
        gear = [b for b in bones if b.startswith("Gear_")]
        same = names is None or bones == names
        names = names or bones
        ok &= same
        lines.append(f"{r.name:18s} bones {len(bones)} ({len(bones) - len(gear)} body + {len(gear)} gear)"
                     f"  hierarchy {'same' if same else 'DIFFERENT'}")
    # Meshes: regions and influences.
    meshes = [o for o in objs if o.type == "MESH" and "region" in o.data.attributes]
    all_r = [r for o in meshes for r in regions(o)]
    rmin, rmax = min(all_r), max(all_r)
    good = 0 <= rmin and rmax <= 7
    ok &= good
    infl = {i: max((max_influences(o) for o in meshes if o.name.endswith(f"_LOD{i}")), default=0) for i in range(3)}
    lines.append(f"vertex regions over {len(meshes)} meshes: {rmin}-{rmax} {'ok' if good else 'OUT OF 0-7'}"
                 f"  max bone influences LOD0/1/2: {infl[0]}/{infl[1]}/{infl[2]}")
    mats = sorted({m.name for o in meshes for m in o.data.materials if m})
    lines.append(f"materials {mats}")
    # Base bodies.
    for sex in ("Female", "Male"):
        o = objs.get(f"Body_{sex}_LOD0")
        if o:
            h = body_height(o)
            lo, hi = HEIGHT_RANGE[sex]
            good = lo <= h <= hi
            ok &= good
            present = sorted(set(regions(o)))
            lines.append(f"Body_{sex}_LOD0  height {h:.3f} m ({lo}-{hi}) {'ok' if good else 'OUT'}  tris {tris([o])}"
                         f"  regions {[REGIONS[r] for r in present]}")
    # Gear.
    gl, gok = gear_lengths()
    if gl:
        lines.append("gear lengths:")
        lines += gl
        ok &= gok
    # Characters.
    chars = sorted((o for o in objs if o.type == "EMPTY" and o.name.startswith("Visitor_")), key=lambda o: o.name)
    if chars:
        lines.append("characters (height at scale 1.0; tris per LOD incl. the largest gear set; regions per LOD):")
    for root in chars:
        sex = "Female" if "_Female_" in root.name else "Male"
        gear_sets = SKI_GEAR if "_Ski_" in root.name else BOARD_GEAR
        l0 = lod(root, 0)
        h = body_height(l0)
        lo, hi = HEIGHT_RANGE[sex]
        good = lo <= h <= hi
        parts = []
        for i in range(3):
            body = lod(root, i)
            if body is None:
                continue
            gear_t = 0
            for gs in gear_sets:
                gobjs = [objs.get(f"{g}_LOD{i}") for g in gs]
                gear_t = max(gear_t, tris([g for g in gobjs if g]))
            t = tris([body]) + gear_t
            present = set(regions(body))
            keeps = {0, 1, 2} <= present
            good &= t <= BUDGET[i] and keeps
            parts.append(f"LOD{i} {t:4d}/{BUDGET[i]} {''.join(str(r) for r in sorted(present))}")
        ok &= good
        lines.append(f"  {root.name:24s} {h:.3f} m  " + "  ".join(parts) + f"  {'ok' if good else 'FAIL'}")
    clip_ok, clip_lines = clips()
    ok &= clip_ok
    lines += clip_lines
    lines.append("ALL OK" if ok else "SOME FAIL")
    return "\n".join(lines)


CLIP_COUNT = 22


def clips():
    """Task 3.1: the 22 clips exist on both rigs, and every loop's first and last frame give the same pose
    (largest difference of any bone's armature-space matrix entry, metres or rotation)."""
    acts = [a for a in bpy.data.actions if a.name[:2] in ("M_", "F_")]
    if not acts:
        return True, ["clips: none yet (task 3.1)"]
    lines, ok = [], True
    names = {p: sorted(a.name[2:] for a in acts if a.name.startswith(p)) for p in ("M_", "F_")}
    same = names["M_"] == names["F_"] and len(names["M_"]) == CLIP_COUNT
    ok &= same
    lines.append(f"clips: {len(names['M_'])} male, {len(names['F_'])} female, "
                 f"{f'same set of {CLIP_COUNT}' if same else 'MISMATCH'} (30 fps; first frame == last frame check)")
    scene = bpy.context.scene
    for name in names["M_"]:
        parts = []
        for p, rig_name in (("M_", "VisitorRig_Male"), ("F_", "VisitorRig_Female")):
            rig = bpy.data.objects[rig_name]
            act = bpy.data.actions[p + name]
            rig.animation_data_create()
            rig.animation_data.action = act
            f0, f1 = (int(x) for x in act.frame_range)
            scene.frame_set(f0)
            first = [pb.matrix.copy() for pb in rig.pose.bones]
            scene.frame_set(f1)
            diff = max(max(abs(a[i][j] - b[i][j]) for i in range(4) for j in range(4))
                       for a, b in zip(first, [pb.matrix for pb in rig.pose.bones]))
            good = diff < 1e-4
            ok &= good
            parts.append(f"{p[0]} {f1 - f0:3d}-frame loop, first-last {diff:.1e} {'ok' if good else 'JUMP'}")
            rig.animation_data.action = None
        gear = bpy.data.actions["M_" + name].get("gear", "")
        lines.append(f"  {name:20s} " + "  ".join(parts) + f"  gear [{gear}]")
    return ok, lines


if __name__ == "__main__" and bpy.data.filepath.endswith("visitors.blend"):
    rep = report()
    with open(os.path.join(HERE, "visitors_report.txt"), "w", newline="\n") as fh:
        fh.write(rep + "\n")
    print("REPORT\n" + rep)
