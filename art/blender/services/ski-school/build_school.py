"""The ski school building at the look-and-feel detail level (game-art-detail-ski-school; ski-school-models spec),
built from the shared building parts (`building_parts`, as `k`) on the detail kit, with the report, the review set
and the FBX export.

Headless (regenerates school.blend, school_report.txt and SkiSchool.fbx):
    blender -b --factory-startup --python art/blender/services/ski-school/build_school.py
        [-- --no-export --no-bake --no-save --review]

Frame (Blender) while building, as the apartments and lodging: X = width (16 m), Y = depth (10 m) with the FRONT at
-Y, Z up, pivot at the footprint centre on the floor. The finished bmesh is turned 180 deg about Z before
`mb.finish`, so the entrance faces Unity +Z. Walls 13.6 x 6 m; the meeting point stands in front of them.

Design 2 (§8.6 at the school's size): a grey roughcast plinth (0.6 m) with a drip board, a mid-grey roughcast
ground floor, a planks_h upper floor with corner boards, vertical-board gables with gable windows, recessed windows
with `instructor-orange` louvre shutters, a panelled door with a step, an unlit lantern and a mat, a roof with
shingles, soffit, fascia, ridge cap, rafter ends, steel gutters and downpipes and a chimney. The meeting point is a
canopy on four 18 cm posts with knee braces and an orange fascia, two benches, two mixed racks and the instructors'
notice board under its small roof; the "SKI SCHOOL" board (orange letters, orange frame) sits above it.

Children of the empty "SkiSchool":
    SkiSchool_LOD0 / _LOD1                 body (MogulDetail_* + MogulDetailRoof, roof slot first)
    SkiSchool_SnowCap_LOD0 / _LOD1         Heavy snow (roof and canopy cap, rolls, icicles), split by mb.split_snow
    SkiSchool_SnowCap_Bank<Side>_LOD0      snow banks along the walls, a gap in front of the entrance
The distant level is the impostor baked in Unity. Night (design 10): nothing is registered for lights, so the
window glass and the lantern stay dark; no light pool.
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402

import ski_kit as s  # noqa: E402
import building_parts as k  # noqa: E402
import detail_kit as dk  # noqa: E402
import mogul_blender as mb  # noqa: E402

HERE = s.HERE
NAME = "SkiSchool"
ELEMENT = "ski-school"
BLEND = os.path.join(HERE, "school.blend")
FW, FD = 16.0, 10.0                    # footprint (SkiSchoolCatalogue.SchoolWidthM x SchoolDepthM)
X0, X1, Y0, Y1 = -6.8, 6.8, -1.6, 4.4  # walls
BASE, FLOOR2, EAVE = 0.6, 3.2, 5.8
OVER = 0.5
PITCH = 25.0
LOD1_SHARE = 0.3
BANK = "{}_SnowCap_Bank{}_LOD0"
PLINTH = ("rock-dark", "plaster")      # grey roughcast plinth
GROUND = k.ROUGHCAST                    # mid-grey roughcast ground floor (white plaster vanishes against snow)
SHUTTER = ("instructor-orange", "louvre")
CANOPY = dict(x0=-2.9, x1=2.9, y0=-4.75, z=3.0)
PROPS = []


def window(b, side, pos, a, sill, w, h, shutters=True):
    """k.window with the school's orange louvre shutters: dk.window, the sill's snow plate and its roll."""
    p0, p1 = dk.window(b.bm, side, pos, a, sill, w=w, h=h, shutters=shutters, shutter=SHUTTER, lod=b.lod)
    l, r, z = a - w / 2 - 0.12, a + w / 2 + 0.12, sill + 0.003
    dk._poly(b.bm, [k.P(side, pos, l, z, -0.04), k.P(side, pos, r, z, -0.04), k.P(side, pos, r, z, 0.09),
                    k.P(side, pos, l, z, 0.09)], k.DARK_TOP, k.UP)
    b.roll(p0, p1, 0.16, 0.09)
    if not b.detail:   # LOD1: the shutters as one orange slab each side, so the accent reads at distance
        for sgn in (-1, 1):
            c = a + sgn * (w / 2 + 0.1 + w / 4)
            dk.wbox(b.bm, side, pos, c - w / 4, c + w / 4, sill, sill + h, 0.0, 0.04, SHUTTER)


def record(b, kind, x, y):
    if b.detail:
        PROPS.append((kind, x, y))


def meeting_point(b):
    """Canopy on four 18 cm posts with knee braces and an orange fascia, benches, racks, the instructors' board."""
    bm, lod = b.bm, b.lod
    c = CANOPY
    x0, x1, y0, y1, z = c["x0"], c["x1"], c["y0"], Y0, c["z"]
    # slab with a roof-slot top (snow levels), orange fascia round the three free sides
    dk.cbox(bm, (x0, y0, z), (x1, y1, z + 0.2), ("timber", "planks_h"), c=0.01, lod=lod,
            over={"+z": ("slate", "shingle", True)})
    fz0, fz1 = z - 0.06, z + 0.26
    dk.cbox(bm, (x0 - 0.04, y0 - 0.04, fz0), (x1 + 0.04, y0 + 0.02, fz1), ORANGE_F, c=0.008, lod=lod)
    for x in (x0, x1):
        dk.cbox(bm, (x - 0.04 if x == x0 else x - 0.02, y0, fz0), (x + 0.02 if x == x0 else x + 0.04, y1, fz1),
                ORANGE_F, c=0.008, lod=lod)
    for x in (x0 + 0.25, x1 - 0.25):
        for y in (y0 + 0.25, y1 - 0.35):
            dk.cbox(bm, (x - 0.09, y - 0.09, 0.0), (x + 0.09, y + 0.09, z), s.DARK, c=0.015, lod=lod)
            if b.detail:   # knee braces from post to slab, along X towards the middle
                sx = 1 if x < 0 else -1
                dk.beam(bm, (x, y, z - 0.6), (x + sx * 0.6, y, z), 0.08, 0.08, s.DARK)
    # snow: cap over the slab, icicles under the front fascia (Heavy, into the cap)
    dk.roof_cap(bm, (x0 + x1) / 2, (y0 + y1) / 2, x1 - x0, y1 - y0, z + 0.2, along="x", pitch=2.0, over_side=0.04,
                over_gable=0.04, thick=0.06, cap=0.3, stations=8, seed=5, lod=lod)
    dk.icicles(bm, (x0, y0 - 0.06, fz0), (x1, y0 - 0.06, fz0), seed=9, lod=lod)
    b.gap("front", x0 - 0.4, x1 + 0.4)
    if not b.detail:
        return
    # benches against the wall either side of the door, under the canopy
    for x in (-1.75, 1.75):
        k.prop(b, "bench", "front", Y0, x, d=0.05, length=1.4)
        record(b, "bench", x, Y0 - 0.4)
    notice_board(b, x0 + 0.9, y0 + 0.9)


def notice_board(b, x, y):
    """The instructors' board: 1.2 x 0.9 m on two legs under a small board roof, lesson cards as palette patches."""
    bm = b.bm
    for dx in (-0.55, 0.55):
        dk.cbox(bm, (x + dx - 0.04, y - 0.04, 0.0), (x + dx + 0.04, y + 0.04, 2.05), s.DARK, c=0.01)
    dk.cbox(bm, (x - 0.6, y - 0.02, 0.95), (x + 0.6, y + 0.03, 1.85), ("timber", "planks_v"), c=0.008)
    cards = ["snow", "lift-yellow", "snow", "instructor-orange", "snow", "rental-blue"]
    for i, col in enumerate(cards):
        cx, cz = x - 0.38 + (i % 3) * 0.38, 1.12 + (i // 3) * 0.36
        dk.gbox(bm, (cx - 0.13, y - 0.03, cz), (cx + 0.13, y - 0.02, cz + 0.26), (col, "plain"), step=None)
    for sgn in (-1, 1):   # two board leaves on a ridge
        dk.beam(bm, (x + sgn * 0.78, y, 1.93), (x, y, 2.2), 0.4, 0.03, k.DARK_TOP, up=(0, 0, 1))
    b.roll((x - 0.7, y, 2.08), (x + 0.7, y, 2.08), 0.3, 0.08)
    record(b, "notice board", x, y)


ORANGE_F = ("instructor-orange", "plain")


def sign_board(b):
    """'SKI SCHOOL' in orange letters on a bevelled timber-dark board with a 4 cm orange frame, above the canopy."""
    bm, lod = b.bm, b.lod
    a0, a1, z0, z1 = -2.6, 2.6, 3.5, 4.6
    dk.wbox(bm, "front", Y0, a0, a1, z0, z1, 0.0, 0.07, ("timber-dark", "planks_h"), c=0.015, lod=lod)
    for (l, r, lo, hi) in ((a0, a1, z0, z0 + 0.04), (a0, a1, z1 - 0.04, z1), (a0, a0 + 0.04, z0, z1),
                           (a1 - 0.04, a1, z0, z1)):
        dk.wbox(bm, "front", Y0, l, r, lo, hi, 0.07, 0.09, ORANGE_F)
    if b.detail:
        s.lettering(bm, "front", Y0, "SKI SCHOOL", 0.0, 3.78, 0.11, 0.07, 0.1, ORANGE_F)
    else:
        dk.wbox(bm, "front", Y0, -2.2, 2.2, 3.85, 4.25, 0.07, 0.08, ORANGE_F)
    dk.wbox(bm, "front", Y0, a0, a1, z1, z1 + 0.003, 0.0, 0.09, k.DARK_TOP)
    b.roll(k.P("front", Y0, a0 + 0.05, z1, 0.05), k.P("front", Y0, a1 - 0.05, z1, 0.05), 0.12, 0.1)


def school(lod):
    b = k.Build(lod)
    b.icicle_share = 0.4
    b.grid_step = 2.0
    bm = b.bm
    W, D = X1 - X0, Y1 - Y0
    cy = (Y0 + Y1) / 2
    # forecourt paving in front of the walls (meeting point), its top in the roof slot (snow levels)
    dk.gbox(bm, (-FW / 2, -FD / 2, -0.25), (FW / 2, Y0, 0.0), ("stone", "plain"), step=None,
            over={"+z": ("stone", "shingle", True)}, skip=("-z", "+y"))
    door_w = 1.3
    k.plinth_ring(b, X0, X1, Y0, Y1, 0.0, BASE, tag=PLINTH, gaps={"front": [(-door_w / 2 - 0.1, door_w / 2 + 0.1)]})

    # windows: (side, pos, a, sill, w, h)
    g_sill, u_sill = 1.35, 3.75
    wins = []
    for x in (-5.2, -3.6, 3.6, 5.2):
        wins.append(("front", Y0, x, g_sill, 1.0, 1.2))
    for x in (-5.3, -3.8, 3.8, 5.3):
        wins.append(("front", Y0, x, u_sill, 0.9, 1.1))
    for x in (-4.5, -1.5, 1.5, 4.5):
        wins += [("back", Y1, x, g_sill, 1.0, 1.2), ("back", Y1, x, u_sill, 0.9, 1.1)]
    for side, pos in (("left", X0), ("right", X1)):
        for y in (-0.2, 3.0):
            wins.append((side, pos, y, g_sill, 1.0, 1.2))
    ground = {sd: [] for sd in k.SIDES}
    upper = {sd: [] for sd in k.SIDES}
    for side, pos, a, sill, w, h in wins:
        (ground if sill < FLOOR2 else upper)[side].append((a, w, sill, sill + h))
    ground["front"].append((0.0, door_w, BASE, BASE + 2.25))
    k.storey(b, X0, X1, Y0, Y1, BASE, FLOOR2, ground, GROUND)
    k.band(b, X0, X1, Y0, Y1, FLOOR2 - 0.08)
    k.storey(b, X0, X1, Y0, Y1, FLOOR2, EAVE, upper, k.PLANKS)
    k.corners(b, X0, X1, Y0, Y1, FLOOR2 + 0.08, EAVE)
    for side, pos, a, sill, w, h in wins:
        window(b, side, pos, a, sill, w, h, shutters=True)

    # entrance: panelled door with a glazed light, a two-tread step, the unlit lantern and the mat (no light pool)
    k.door(b, "front", Y0, 0.0, BASE, w=door_w, h=2.25, ground=0.0, canopy=False, lamp=1, number=False,
           step=True, step_tag=("stone", "plain"), pool=False)
    dk.wbox(bm, "front", Y0, -door_w / 2 - 0.4, door_w / 2 + 0.4, 0.0, 0.2, 0.45, 0.85, ("stone", "plain"),
            c=0.01, lod=lod, over={"+z": ("stone", "plain", True)})

    # roof, gables with windows, chimney
    ridge = k.roof(b, 0.0, cy, W, D, EAVE, along="x", pitch=PITCH, over_side=OVER, over_gable=OVER, seed=3)
    for side, pos in (("left", X0), ("right", X1)):
        k.gable(b, side, pos, Y0, Y1, EAVE, pitch=PITCH, window=(0.8, 0.8), sill=0.3, centre=cy)
    t = math.tan(math.radians(PITCH))
    k.chimney(b, 3.2, cy + 0.9, EAVE - 0.4, ridge - 0.9 * t)

    meeting_point(b)
    sign_board(b)
    # racks either side of the meeting point, in front of the building
    s.mixed_rack(b, -7.6, -4.1, -3.0, seed=0)
    s.mixed_rack(b, 4.1, 7.6, -3.0, seed=3)
    record(b, "ski rack", -5.85, -3.0)
    record(b, "board rack", 5.85, -3.0)
    # props within 1.5 m of the walls (LOD0): sledge, firewood stack, wheelie bins
    if b.detail:
        k.prop(b, "sledge", "left", X0, 1.4, d=0.1)
        record(b, "sledge", X0 - 0.4, 1.4)
        k.firewood(b, "right", X1, 1.6, d=0.1, length=1.6)
        record(b, "firewood", X1 + 0.4, 1.6)
        k.prop(b, "wheelie_bins", "right", X1, 3.5, d=0.1)   # gable, so they stay inside the 16 x 10 m footprint
        record(b, "wheelie bins", X1 + 0.5, 3.5)
    banks = k.snow(b, footprint=(X0, X1, Y0, Y1))
    return b, banks


def build(bake=True):
    PROPS.clear()
    col = s.collection(NAME)
    root = s.empty(NAME, col)
    for lod in (0, 1):
        b, banks = school(lod)
        s.turn(b.bm)
        s.finish_part(b.bm, f"{NAME}_LOD{lod}", root, col, bake=bake, split=True, samples=48)
        for side, bm in banks.items():
            s.turn(bm)
            s.triangulate(bm)
            mb.finish(dk.to_object(bm, BANK.format(NAME, side.capitalize()), root, col))
    s.show(col, 0)
    return root, col


def report(root):
    """Footprint, budget per LOD, materials, props with their distance to the walls; Blender frame turned back."""
    objs = {o.name: o for o in root.children if o.type == "MESH"}
    t0 = s.tris([o for n, o in objs.items() if mb.lod_of(n) == 0])
    t1 = s.tris([o for n, o in objs.items() if mb.lod_of(n) == 1])
    cap0 = s.tris([o for n, o in objs.items() if mb.lod_of(n) == 0 and "_SnowCap_" in n])
    budget = mb.lod_budget(ELEMENT, 0)
    lo, hi = s.bounds([objs[f"{NAME}_LOD0"]])
    fits = max(abs(lo[0]), abs(hi[0])) <= FW / 2 + 1e-3 and max(abs(lo[1]), abs(hi[1])) <= FD / 2 + 0.05  # the eave gutters reach 3 cm past the back edge
    mats = s.materials(objs.values())
    mats_ok = all(m.startswith("MogulDetail") for m in mats)
    dists = []
    for kind, x, y in PROPS:
        dx = max(X0 - x, 0.0, x - X1)
        dy = max(Y0 - y, 0.0, y - Y1)
        dists.append((kind, math.hypot(dx, dy)))
    extra = {kd for kd, d in dists if kd in ("sledge", "firewood", "wheelie bins") and d <= 1.5}
    ok = fits and t0 <= budget and t1 <= LOD1_SHARE * t0 and mats_ok and len(extra) >= 3
    return "\n".join([
        f"SkiSchool footprint {FW:.0f} x {FD:.0f} m  body x {lo[0]:+.2f}..{hi[0]:+.2f} y {lo[1]:+.2f}..{hi[1]:+.2f}"
        f" (exported frame, front +Y)  {'fits' if fits else 'OUTSIDE'}  walls {X1 - X0:.1f} x {Y1 - Y0:.1f} m"
        f"  plinth 0-{BASE} roughcast, ground floor roughcast {BASE}-{FLOOR2}, planks {FLOOR2}-{EAVE}  top {hi[2]:.2f} m",
        f"tris LOD0 {t0} (snow {cap0}) / {budget}  LOD1 {t1} ({t1 / t0:.0%} of LOD0, max 30%)"
        f"  distant: impostor baked in Unity  materials {'+'.join(mats)}",
        "props: " + ", ".join(f"{kd} {d:.2f} m" for kd, d in dists),
        "ALL OK" if ok else "SOME FAIL",
    ])


def main():
    a = s.args()
    s.reset_scene()
    root, col = build(bake="--no-bake" not in a)
    rep = report(root)
    with open(os.path.join(HERE, "school_report.txt"), "w", newline="\n") as f:
        f.write(rep + "\n")
    print("REPORT\n" + rep)
    if "--review" in a:
        import math
        import review_kit
        # The front back to -Y for the review cameras (as apartments and lodging), so the front, game and night
        # views show the entrance, sign and meeting point; turned back before the export.
        root.rotation_euler = (0.0, 0.0, math.pi)
        try:
            out = review_kit.review(root, ELEMENT, area=os.path.join("services", "ski-school"), model=NAME, glow=False)
        finally:
            root.rotation_euler = (0.0, 0.0, 0.0)
        print("REVIEW", {k_: v for k_, v in out.items() if k_ != "triangles"})
        print(out.get("triangles", ""))
    if "--no-export" not in a:
        print("EXPORT", s.export(NAME))
    if "--no-save" not in a:
        s.show(col, 0)
        s.save(BLEND)


main()
