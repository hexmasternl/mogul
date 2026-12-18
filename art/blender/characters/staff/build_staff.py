"""Staff figures (game-art-detail-staff-uniforms design §1, §2; look-and-feel §7.1, §8.8 *Staff marks*): the six staff
characters, instructor, worker and medic for both sexes, on the visitor figure, rig, clips and gear.

Headless (opens visitors.blend for the rigs, clips and gear; writes staff.blend, the FBX exports and staff_report.txt):
    blender -b --factory-startup --python art/blender/characters/staff/build_staff.py

Each character is `Staff_{Sex}_{Kind}` with `_LOD0`, `_LOD1`, `_LOD2` skinned meshes, exported as
`Staff_{kind}_{sex}.fbx` (catalogue id `staff.{kind}.{sex}`) next to the visitor models, so the visitor baker puts it in
the visitor character set. The uniform colours are not in the meshes: the body regions get them from the game's fixed
staff look (StaffLook.cs, the STAFF_LOOK table below); the marks are FIXED parts with their own palette swatch.
"""
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
VISITORS = os.path.join(os.path.dirname(HERE), "visitors")
for p in (HERE, VISITORS):
    if p not in sys.path:
        sys.path.insert(0, p)

import build_visitors as bv  # noqa: E402
import export_visitors as ev  # noqa: E402
import report_visitors as rv  # noqa: E402
import visitor_kit as v  # noqa: E402
from visitor_kit import FIXED  # noqa: E402

BLEND = os.path.join(HERE, "staff.blend")
KINDS = ("Instructor", "Worker", "Medic")
SEXES = ("Female", "Male")

# Body region swatches per kind (look-and-feel §8.8 Staff marks): jacket, trousers, headwear, accent, equipment. Skin
# and hair vary per person (StaffLook.cs). Mirrored in StaffLook.cs.
STAFF_LOOK = {
    "Instructor": ["instructor-orange", "instructor-orange", "snow", "rubber", "snow"],
    "Worker": ["signal-red", "rubber", "rubber", "rubber", "concrete"],
    "Medic": ["snow", "snow", "signal-red", "signal-red", "signal-red"],
}
# Gear sets a kind uses (the largest counts against the budget): instructors ski and board, medics ski, workers none.
GEAR_SETS = {"Instructor": rv.SKI_GEAR + rv.BOARD_GEAR, "Medic": rv.SKI_GEAR, "Worker": [[]]}


def spec_of(kind, sex):
    female = sex == "Female"
    if kind == "Worker":
        s = bv.Spec(sex, "OnePiece", "Beanie", hair="ponytail" if female else "short", eyewear="sunglasses")
        s.belt = (0.985, 1.03)
    else:
        s = bv.Spec(sex, "TwoPiece", "Helmet", hair="ponytail" if female else "short")
        s.yoke = kind != "Medic"
        s.no_pockets = True   # §8.8 trim: the pocket boxes go first (budget)
    s.kind = kind
    return s


def arm_band(m, x0, x1, lod, build, proud=0.004):
    """A band round both arms from x0 to x1 along the arm, at the sleeve tube's own vertex angles."""
    rings = bv.thin(bv.ARM, lod)
    n = bv.SIDES[lod]["arm"]

    def radius(x):
        for (xa, a0, b0), (xb, a1, b1) in zip(rings, rings[1:]):
            if xa <= x <= xb:
                t = (x - xa) / (xb - xa)
                return (b0 + (b1 - b0) * t) * build, (a0 + (a1 - a0) * t) * build
        raise ValueError(x)
    for s, side in ((1, ".L"), (-1, ".R")):
        out = []
        for x, p in ((x0, 0.0), (x0 + 0.002, proud), (x1 - 0.002, proud), (x1, 0.0)):
            ra, rb = radius(x)
            out.append(((x * s, 0.0, 1.42), ra + p, rb + p, bv.arm_w(side, x)))
        m.tube(out, n, FIXED, ref=(0, 1, 0), swatch="galvanised", caps=False, smooth=False)


def marks(m, spec, lod):
    """The staff marks of §8.8, 4 mm proud and 5 mm thick on the jacket's own vertex angles (LOD0 and LOD1)."""
    jacket = m.profiles["jacket"]
    w = bv.spine_w
    if spec.kind == "Instructor":
        m.band(jacket, 1.03, 1.09, FIXED, w, swatch="snow")
        m.panel(jacket, 1.22, 1.35, 148.0, 212.0, FIXED, w, swatch="snow")
    elif spec.kind == "Medic":
        m.panel(jacket, 1.16, 1.38, 168.0, 192.0, FIXED, w, swatch="signal-red")   # upright
        for t0, t1 in ((150.0, 168.0), (192.0, 210.0)):                           # bar, either side of it
            m.panel(jacket, 1.24, 1.30, t0, t1, FIXED, w, swatch="signal-red")
    else:
        m.band(jacket, 1.20, 1.235, FIXED, w, swatch="galvanised")
        arm_band(m, 0.26, 0.30, lod, spec.build)
        for side in (".L", ".R"):
            m.band(m.profiles["leg" + side], 0.33, 0.37, FIXED, lambda z, side=side: bv.leg_w(side, z),
                   swatch="galvanised")
        # Tool pouch on the right hip (-X), hanging from the belt; LOD0 only (§8.8 trim, LOD1 budget).
        if lod == 0:
            m.panel(jacket, 0.905, 0.985, 252.0, 288.0, FIXED, w, proud=0.03, thick=0.03, swatch="rubber")


def staff_figure(name, spec, lod, col, rig):
    spec.sport = "Ski"
    m = v.Mesher(lod)
    if lod == 2:
        bv.figure_lod2(m, spec, lod)
    else:
        bv.figure(m, spec, lod)
        marks(m, spec, lod)
    return m.finish(name, col, rig, female=spec.sex == "Female")


def root_name(kind, sex):
    return f"Staff_{sex}_{kind}"


def file_name(kind, sex):
    return f"Staff_{kind.lower()}_{sex.lower()}"


def build():
    for c in [c for c in bpy.data.collections if c.name == "Staff"]:
        for o in list(c.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(c)
    col = v.collection("Staff")
    roots = {}
    for kind in KINDS:
        for sex in SEXES:
            name = root_name(kind, sex)
            root = bpy.data.objects.new(name, None)
            col.objects.link(root)
            rig = bpy.data.objects[f"VisitorRig_{sex}"]
            for lod in bv.LODS:
                staff_figure(f"{name}_LOD{lod}", spec_of(kind, sex), lod, col, rig).parent = root
            roots[(kind, sex)] = root
    return roots


def report(roots):
    lines = ["Staff figures (game-art-detail-staff-uniforms): triangles per LOD with the largest gear set, against "
             f"{rv.BUDGET[0]} / {rv.BUDGET[1]} / {rv.BUDGET[2]}", ""]
    ok = True
    for (kind, sex), root in roots.items():
        cells = []
        for lod in bv.LODS:
            body = rv.tris([rv.lod(root, lod)])
            gear = max(rv.tris([bpy.data.objects[f"{g}_LOD{lod}"] for g in s]) for s in GEAR_SETS[kind])
            total = body + gear
            over = total > rv.BUDGET[lod]
            ok &= not over
            cells.append(f"LOD{lod} {total:5d} ({body} + gear {gear}){' OVER' if over else ''}")
        regs = sorted(set(rv.regions(rv.lod(root, 0))))
        gloss_ok, gloss = rv.gloss_check(rv.lod(root, 0))
        ok &= gloss_ok
        lines.append(f"{root.name:24s} " + "  ".join(cells) + f"  regions {regs} {gloss}")
    lines += ["", "PASS" if ok else "FAIL: over budget or gloss rules broken"]
    return "\n".join(lines), ok


def export(roots):
    os.makedirs(ev.OUT, exist_ok=True)
    for o in bpy.data.objects:
        if o.type == "MESH" and "Preview" in o.data.color_attributes:
            o.data.color_attributes.remove(o.data.color_attributes["Preview"])
            o.data.color_attributes.active_color = o.data.color_attributes["Region"]
    for rig in (o for o in bpy.data.objects if o.type == "ARMATURE"):
        if rig.animation_data:
            rig.animation_data.action = None
        for pb in rig.pose.bones:
            pb.matrix_basis.identity()
    out = []
    for (kind, sex), root in roots.items():
        objs = [bpy.data.objects[f"VisitorRig_{sex}"], root] + list(root.children)
        out.append(ev.export(os.path.join(ev.OUT, file_name(kind, sex) + ".fbx"), objs))
    return out


def main():
    bpy.ops.wm.open_mainfile(filepath=os.path.join(VISITORS, "visitors.blend"))
    roots = build()
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    rep, ok = report(roots)
    with open(os.path.join(HERE, "staff_report.txt"), "w", newline="\n") as fh:
        fh.write(rep + "\n")
    print("REPORT\n" + rep)
    if "--no-export" not in v.args():
        for p in export(roots):
            print("EXPORTED", os.path.relpath(p, v.mb.MODELS), os.path.getsize(p) // 1024, "KB")
    if not ok:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
