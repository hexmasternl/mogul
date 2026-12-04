"""The ski school building (assets-ski-school design §8, task 3.2): a two-storey timber chalet on a plastered ground
floor, pitched roof, a "SKI SCHOOL" board, orange window shutters, a covered meeting point with a sign post at the
entrance, and ski and board racks.

Headless (regenerates school.blend, school_report.txt, the review renders and SkiSchool.fbx):
    blender -b --factory-startup --python art/blender/services/ski-school/build_school.py [-- --no-export --no-render]

Frame (Blender), as the apartments and service buildings: X = width (16 m), Y = depth (10 m) with the FRONT at -Y,
Z up, pivot at the footprint centre on the floor. The export turns the meshes 180° about Z so the entrance faces
Unity +Z. Everything (walls, roof, canopy, racks) stays inside the 16 x 10 m footprint.

Children of the empty "SkiSchool":
    SkiSchool_LOD0 / _LOD1                 body (palette + MogulBuildingRoof, remapped to BuildingRoof_{level})
    SkiSchool_SnowCap_LOD0 / _LOD1         Heavy snow cap (palette "snow") on the roof and the meeting-point canopy
The distant level is the 12-triangle impostor baked in Unity (task 3.5), as for the service buildings.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bmesh  # noqa: E402
import bpy  # noqa: E402

import ski_kit as s  # noqa: E402
from ski_kit import ROOF, SNOW, box, k  # noqa: E402

HERE = s.HERE
NAME = "SkiSchool"
BLEND = os.path.join(HERE, "school.blend")
FW, FD = 16.0, 10.0                  # footprint (SkiSchoolCatalogue.SchoolWidthM x SchoolDepthM)
X0, X1, Y0, Y1 = -6.8, 6.8, -1.6, 4.4  # walls
BASE, FLOOR2, EAVE = 0.6, 3.2, 5.8
BUDGET = 6000
ORANGE = "instructor-orange"

# 3 x 5 block letters: rectangles (x0, z0, x1, z1) in letter units.
GLYPHS = {
    "S": [(0, 4, 3, 5), (0, 2, 1, 5), (0, 2, 3, 3), (2, 0, 3, 3), (0, 0, 3, 1)],
    "K": [(0, 0, 1, 5), (1, 2, 2, 3), (2, 3, 3, 5), (2, 0, 3, 2)],
    "I": [(1, 0, 2, 5), (0, 4, 3, 5), (0, 0, 3, 1)],
    "C": [(0, 0, 1, 5), (0, 4, 3, 5), (0, 0, 3, 1)],
    "H": [(0, 0, 1, 5), (2, 0, 3, 5), (1, 2, 2, 3)],
    "O": [(0, 0, 1, 5), (2, 0, 3, 5), (1, 4, 2, 5), (1, 0, 2, 1)],
    "L": [(0, 0, 1, 5), (1, 0, 3, 1)],
}


def lettering(bm, tags, text, cx, z0, unit, wall_y, d0, d1, swatch):
    adv = 4 * unit
    width = len(text) * adv - unit
    x = cx - width / 2
    for ch in text:
        for a0, b0, a1, b1 in GLYPHS.get(ch, []):
            box(bm, tags, (x + a0 * unit, wall_y - d1, z0 + b0 * unit), (x + a1 * unit, wall_y - d0, z0 + b1 * unit),
                swatch)
        x += adv


def shuttered(bm, tags, side, pos, along, zc, w, h, detail):
    """A window with orange shutters (the school's accent) on both lods; LOD1: one orange slab under the glass."""
    if not detail:
        k.wall_slab(bm, tags, side, pos, along, w + 0.1, zc - h / 2, zc + h / 2, 0.0, 0.05, ORANGE)
        k.wall_slab(bm, tags, side, pos, along, w / 2, zc - h / 2, zc + h / 2, 0.05, 0.07, "glass")
        return
    k.window(bm, tags, side, pos, along, zc, w, h, shutters=False, detail=detail)
    for sgn in (-1, 1):
        a = along + sgn * (w / 2 + 0.1 + w / 4)
        k.wall_slab(bm, tags, side, pos, a, w / 4, zc - h / 2, zc + h / 2, 0.02, 0.07, ORANGE)
        if detail:  # a timber-dark rail across each shutter
            k.wall_slab(bm, tags, side, pos, a, w / 4 - 0.04, zc - 0.04, zc + 0.04, 0.07, 0.085, "timber-dark")


def ski_rack(bm, tags, x0, x1, y, boards, detail):
    """Two posts and a rail at 1.1 m with skis (pairs) or snowboards leaning on it."""
    for x in (x0, x1):
        box(bm, tags, (x - 0.06, y - 0.06, 0.0), (x + 0.06, y + 0.06, 1.2), "timber-dark")
    box(bm, tags, (x0, y - 0.05, 1.05), (x1, y + 0.05, 1.15), "timber-dark", top=ROOF)
    colours = ["chair-steel", "signal-red", "lift-yellow", "rubber", ORANGE, "motor-green"]
    if boards:
        n = 5 if detail else 3
        for i in range(n):
            x = x0 + 0.35 + i * (x1 - x0 - 0.7) / (n - 1)
            k.hexa(bm, tags, [(x - 0.13, y - 0.35, 0.0), (x + 0.13, y - 0.35, 0.0), (x + 0.13, y - 0.31, 0.0),
                              (x - 0.13, y - 0.31, 0.0), (x - 0.13, y - 0.07, 1.45), (x + 0.13, y - 0.07, 1.45),
                              (x + 0.13, y - 0.03, 1.45), (x - 0.13, y - 0.03, 1.45)], colours[i % len(colours)])
    else:
        n = 8 if detail else 4
        for i in range(n):
            x = x0 + 0.25 + i * (x1 - x0 - 0.5) / (n - 1)
            for dx in ((-0.05, 0.05) if detail else (0.0,)):
                w = 0.04 if detail else 0.09
                k.hexa(bm, tags, [(x + dx - w, y - 0.32, 0.0), (x + dx + w, y - 0.32, 0.0), (x + dx + w, y - 0.3, 0.0),
                                  (x + dx - w, y - 0.3, 0.0), (x + dx - w, y - 0.07, 1.7), (x + dx + w, y - 0.07, 1.7),
                                  (x + dx + w, y - 0.05, 1.7), (x + dx - w, y - 0.05, 1.7)],
                       colours[i % len(colours)])


def school(lod):
    detail = lod == 0
    bm, tags = bmesh.new(), {}
    W, D = X1 - X0, Y1 - Y0
    cy = (Y0 + Y1) / 2
    # Forecourt / meeting point paving, plinth, plastered ground floor, timber upper floor.
    box(bm, tags, (-FW / 2, -FD / 2, -0.25), (FW / 2, Y0, 0.0), "stone")
    box(bm, tags, (X0 - 0.06, Y0 - 0.06, 0.0), (X1 + 0.06, Y1 + 0.06, BASE), "stone", top="rock-dark")
    box(bm, tags, (X0, Y0, BASE), (X1, Y1, FLOOR2), "plaster")
    box(bm, tags, (X0, Y0, FLOOR2), (X1, Y1, EAVE), "timber")
    if detail:
        box(bm, tags, (X0 - 0.08, Y0 - 0.08, FLOOR2 - 0.15), (X1 + 0.08, Y1 + 0.08, FLOOR2), "timber-dark")
        for x in (X0, X1):  # corner posts of the timber floor
            for y in (Y0, Y1):
                box(bm, tags, (x - 0.1, y - 0.1, FLOOR2), (x + 0.1, y + 0.1, EAVE), "timber-dark")
    roof = dict(cx=0.0, cy=cy, length=W, span=D, eave_z=EAVE, along="x", over_side=0.5, over_gable=0.5)
    ridge = k.gable_roof(bm, tags, **roof, ridge_cap=detail)
    for a in (X0, X1):
        k.gable_wall(bm, tags, 0.0, cy, a, D, EAVE, ridge, "x", swatch="timber")
    if detail:
        k.rafter_ends(bm, tags, W, D, EAVE, "x", over_side=0.5, cx=0.0, cy=cy)

    # Entrance: double glass door under the meeting-point canopy.
    k.wall_slab(bm, tags, "front", Y0, 0.0, 1.0, BASE, BASE + 2.3, 0.0, 0.05, "timber-dark")
    k.wall_slab(bm, tags, "front", Y0, 0.0, 0.88, BASE, BASE + 2.2, 0.05, 0.08, "glass")
    if detail:
        k.wall_slab(bm, tags, "front", Y0, 0.0, 0.03, BASE, BASE + 2.2, 0.08, 0.1, "timber-dark")
        box(bm, tags, (-1.4, Y0 - 1.2, 0.0), (1.4, Y0, BASE), "stone")       # steps up to the door
        box(bm, tags, (-1.4, Y0 - 0.6, BASE), (1.4, Y0, BASE), "stone")
    # Covered meeting point: canopy on four posts, its top in the roof slot.
    cz, cy0, cy1 = 3.0, -4.7, Y0
    box(bm, tags, (-2.8, cy0, cz), (2.8, cy1, cz + 0.22), "timber-dark", top=ROOF)
    for x in (-2.55, 2.55):
        box(bm, tags, (x - 0.12, cy0 + 0.15, 0.0), (x + 0.12, cy0 + 0.39, cz), "timber-dark")
        if detail:
            box(bm, tags, (x - 0.08, cy0 + 0.2, cz - 0.5), (x + 0.08, cy1, cz - 0.38), "timber-dark")  # braces
    if detail:  # benches under the canopy
        for x in (-1.9, 1.9):
            box(bm, tags, (x - 0.6, -3.6, 0.42), (x + 0.6, -3.2, 0.48), "timber-light", top=ROOF)
            for dx in (-0.5, 0.5):
                box(bm, tags, (x + dx - 0.04, -3.55, 0.0), (x + dx + 0.04, -3.25, 0.42), "timber-dark")
    # Sign post at the meeting point: orange board with a white stripe.
    box(bm, tags, (-3.3, -4.75, 0.0), (-3.2, -4.65, 2.9), "steel")
    box(bm, tags, (-3.8, -4.79, 2.1), (-2.7, -4.75, 2.85), ORANGE)
    box(bm, tags, (-3.8, -4.81, 2.38), (-2.7, -4.79, 2.56), "snow")

    # "SKI SCHOOL" board on the upper floor above the canopy: orange field, white letters.
    k.wall_slab(bm, tags, "front", Y0, 0.0, 2.6, 3.55, 4.65, 0.0, 0.08, ORANGE)
    if detail:
        k.wall_slab(bm, tags, "front", Y0, 0.0, 2.7, 3.47, 3.55, 0.0, 0.1, "timber-dark")
        k.wall_slab(bm, tags, "front", Y0, 0.0, 2.7, 4.65, 4.73, 0.0, 0.1, "timber-dark", top=ROOF)
        lettering(bm, tags, "SKI SCHOOL", 0.0, 3.85, 0.1, Y0, 0.08, 0.1, "snow")
    else:
        k.wall_slab(bm, tags, "front", Y0, 0.0, 2.2, 3.95, 4.25, 0.08, 0.09, "snow")
    # Windows with orange shutters: ground floor and upper floor, front, back and gables.
    for x in (-5.2, -3.3, 3.3, 5.2):
        shuttered(bm, tags, "front", Y0, x, 1.9, 1.0, 1.2, detail)
    for x in (-5.0, -3.3, 3.3, 5.0):
        shuttered(bm, tags, "front", Y0, x, 4.5, 0.9, 1.1, detail)
    for x in (-4.5, -1.5, 1.5, 4.5):
        shuttered(bm, tags, "back", Y1, x, 1.9, 1.0, 1.2, detail)
        shuttered(bm, tags, "back", Y1, x, 4.5, 0.9, 1.1, detail)
    for side, pos in (("left", X0), ("right", X1)):
        for y in (-0.2, 3.0):
            shuttered(bm, tags, side, pos, y, 1.9, 1.0, 1.2, detail)
        shuttered(bm, tags, side, pos, cy, 4.5, 0.9, 1.1, detail)
    # Ski rack (left of the canopy) and board rack (right), in front of the building.
    ski_rack(bm, tags, -7.6, -4.1, -3.0, False, detail)
    ski_rack(bm, tags, 4.1, 7.6, -3.0, True, detail)

    cap, cap_tags = bmesh.new(), {}
    k.roof_snow_cap(cap, cap_tags, lod=lod, **roof)
    box(cap, cap_tags, (-2.75, cy0 + 0.05, cz + 0.22), (2.75, cy1 - 0.05, cz + 0.55), SNOW)
    return bm, tags, cap, cap_tags


def build():
    col = s.collection("SkiSchool")
    root = k.empty(NAME, col)
    for lod in (0, 1):
        bm, tags, cap, cap_tags = school(lod)
        s.finish(f"{NAME}_LOD{lod}", bm, tags, root, col)
        s.finish(f"{NAME}_SnowCap_LOD{lod}", cap, cap_tags, root, col)
    return root, col


def report(root):
    b0 = bpy.data.objects[f"{NAME}_LOD0"]
    l0, l1 = s.lod_objects(root, 0), s.lod_objects(root, 1)
    t0, t1 = s.tris(l0), s.tris(l1)
    lo, hi = s.bounds([b0])
    fits = lo[0] >= -FW / 2 - 1e-3 and hi[0] <= FW / 2 + 1e-3 and lo[1] >= -FD / 2 - 1e-3 and hi[1] <= FD / 2 + 1e-3
    clo, chi = s.bounds([bpy.data.objects[f"{NAME}_SnowCap_LOD0"]])
    ok = fits and t0 <= BUDGET and t1 <= 0.3 * t0
    return "\n".join([
        f"SkiSchool footprint {FW:.0f} x {FD:.0f} m  body x {lo[0]:+.2f}..{hi[0]:+.2f} y(front -) {lo[1]:+.2f}..{hi[1]:+.2f}"
        f"  {'fits' if fits else 'OUTSIDE'}  walls {X1 - X0:.1f} x {Y1 - Y0:.1f} m  storeys 2 (plaster 0.6-3.2 m,"
        f" timber 3.2-{EAVE:.1f} m)  top {hi[2]:.2f} m  cap x {clo[0]:+.2f}..{chi[0]:+.2f} y {clo[1]:+.2f}..{chi[1]:+.2f}",
        f"tris LOD0 {t0} (cap {s.mb.triangles(bpy.data.objects[f'{NAME}_SnowCap_LOD0'])}) / {BUDGET}"
        f"  LOD1 {t1} ({t1 / t0:.0%} of LOD0, max 30%)  distant: 12-triangle impostor baked in Unity"
        f"  materials {s.materials(l0 + l1)}",
        "ALL OK" if ok else "SOME OVER",
    ])


def render_reviews(root, col):
    """Front three-quarter, and next to a Regular Small apartment from the default game camera (pitch 42°, 60° FOV)."""
    k.review_stage(size=400.0)
    bpy.context.scene.eevee.taa_render_samples = 16
    s.show(col, 0)
    for o in col.objects:
        if "_SnowCap_" in o.name:
            o.hide_render = True
    out = [k.render_review(os.path.join(HERE, "school_review.png"), (-14.0, -24.0, 9.0), (0.0, 0.0, 3.0), lens=32,
                           resolution=(1800, 1100))]
    # The Regular Small apartment for comparison, 14 m to the right of the school.
    apt = os.path.join(s.ART, "buildings", "apartments", "apartments.blend")
    with bpy.data.libraries.load(apt, link=False) as (src, dst):
        dst.objects = [n for n in src.objects if n.startswith("Apartment_Small_Regular")]
    ref = bpy.data.collections.new("Reference")
    bpy.context.scene.collection.children.link(ref)
    for o in dst.objects:
        if o is None:
            continue
        ref.objects.link(o)
        if o.parent is None:
            o.location = (16.0, 0.0, 0.0)
        o.hide_render = o.type == "MESH" and not o.name.endswith("_LOD0")
    k.set_roof_look(True)
    import math
    pitch = math.radians(42)
    lens = 18 / math.tan(math.radians(30))
    c = (8.0, -2.0, 2.0)
    dist = 150.0
    eye = (c[0], c[1] - dist * math.cos(pitch), c[2] + dist * math.sin(pitch))
    out.append(k.render_review(os.path.join(HERE, "school_game_camera_150m.png"), eye, c, lens=lens,
                               resolution=(1920, 1080)))
    out.append(k.render_review(os.path.join(HERE, "school_game_camera_close.png"), eye, c, lens=lens * 3.5,
                               resolution=(1600, 900)))
    k.roof_material()
    for o in list(ref.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(ref)
    return out


def main():
    a = s.args()
    s.reset_scene()
    root, col = build()
    rep = report(root)
    with open(os.path.join(HERE, "school_report.txt"), "w", newline="\n") as f:
        f.write(rep + "\n")
    print("REPORT\n" + rep)
    if "--no-render" not in a:
        print("RENDERS", render_reviews(root, col))
    if "--no-export" not in a:
        print("EXPORT", s.export(NAME, turn=True))
    s.show(col, 0)
    s.save(BLEND)


main()
