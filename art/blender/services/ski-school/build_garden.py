"""The ski garden (assets-ski-school design §8, task 3.1): safety netting on posts with the bottom entrance, the
30 m conveyor belt (magic carpet) with its loading and unloading ramps and supports, and five ski-through boards.

Headless (regenerates garden.blend, garden_report.txt, the review renders and SkiGarden.fbx):
    blender -b --factory-startup --python art/blender/services/ski-school/build_garden.py [-- --no-export --no-render]

Frame (Blender) = the garden frame of SkiSchoolCatalogue: X = width (20 m, -10..+10), Y = length uphill (40 m,
-20..+20, the bottom edge with the entrance at -Y), Z up, pivot at the footprint centre on the ground. Exported
WITHOUT the 180° turn, so Blender +Y is Unity +Z (uphill) and the conveyor stays on the local -X side.
The conveyor centre line is x = -10 + 1 + 0.5 = -8.5 m, from y = -15 (5 m in from the bottom) to y = +15.

Objects under the empty "SkiGarden" (the view drapes netting and conveyor vertices over the terrain and stands
each board on its own sampled height, task 4.1):
    SkiGarden_Netting_LOD0/_LOD1      posts every 4 m (1.3 m) and orange panels (1.2 m), 3 m entrance at the bottom
    SkiGarden_Conveyor_LOD0/_LOD1     belt (rubber, no snow), skirts (galvanised, tops in the roof slot), ramps, legs;
                                      cut in 2 m sections so it can follow the slope
    SkiGarden_Board_<Shape>_LOD0/_LOD1  bear, mountain, sun, snowman, star: 1.8 m plywood with a 1.1 x 1.25 m hole
                                      from the ground, on two timber legs; each board's pivot is its foot centre
    SkiGarden_LOD2                    distant level: the netting outline strip and a conveyor box
Board tops and skirt tops use the shared roof slot so they show the building snow level; the belt never does.
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bmesh  # noqa: E402
import bpy  # noqa: E402

import ski_kit as s  # noqa: E402
from ski_kit import ROOF, box  # noqa: E402

HERE = s.HERE
NAME = "SkiGarden"
BLEND = os.path.join(HERE, "garden.blend")
W, L = 20.0, 40.0                         # netted area (SkiSchoolCatalogue.GardenWidthM x GardenLengthM)
POST_STEP, NET_H, POST_H, ENTRANCE = 4.0, 1.2, 1.3, 3.0
CONV_X, CONV_Y0, CONV_LEN, CONV_W, CONV_H = -8.5, -15.0, 30.0, 1.0, 0.25
RAMP = 1.2
HOLE_W, HOLE_H, BOARD_H, BOARD_T = 1.1, 1.25, 1.8, 0.04
BUDGET = 12000
NET = "netting-orange"
SHAPES = ("Bear", "Mountain", "Sun", "Snowman", "Star")
# Board foot centres in the garden (x, y): in the skiing area right of the conveyor, staggered down the slope.
BOARD_SPOTS = {"Bear": (3.0, -11.0), "Mountain": (-2.5, -4.0), "Sun": (5.0, 2.5), "Snowman": (-0.5, 9.0),
               "Star": (4.0, 14.5)}


# --- netting ---------------------------------------------------------------------------------------------------


def post_positions():
    """(x, y) of every post: corners, every 4 m along the sides, both sides of the 3 m bottom entrance."""
    hw, hl = W / 2, L / 2
    pts = []
    n_long = int(L / POST_STEP)
    for i in range(n_long + 1):
        y = -hl + i * POST_STEP
        pts += [(-hw, y), (hw, y)]
    for i in range(1, int(W / POST_STEP)):
        x = -hw + i * POST_STEP
        pts.append((x, hl))
    for x in (-6.0, -ENTRANCE / 2, ENTRANCE / 2, 6.0):
        pts.append((x, -hl))
    return pts


def runs():
    """Netting runs as polylines between posts: left, top, right, bottom-right and bottom-left of the entrance."""
    hw, hl = W / 2, L / 2
    ys = [-hl + i * POST_STEP for i in range(int(L / POST_STEP) + 1)]
    xs = [-hw + i * POST_STEP for i in range(int(W / POST_STEP) + 1)]
    return [
        [(-hw, y) for y in ys],
        [(x, hl) for x in xs],
        [(hw, y) for y in reversed(ys)],
        [(hw, -hl), (6.0, -hl), (ENTRANCE / 2, -hl)],
        [(-ENTRANCE / 2, -hl), (-6.0, -hl), (-hw, -hl)],
    ]


def panel(bm, tags, a, b, z0, z1, t):
    """A thin vertical slab from a to b (plan points) between z0 and z1."""
    (x0, y0), (x1, y1) = a, b
    dx, dy = x1 - x0, y1 - y0
    n = math.hypot(dx, dy)
    nx, ny = -dy / n * t / 2, dx / n * t / 2
    return s.hexa(bm, tags, [(x0 - nx, y0 - ny, z0), (x1 - nx, y1 - ny, z0), (x1 + nx, y1 + ny, z0),
                             (x0 + nx, y0 + ny, z0), (x0 - nx, y0 - ny, z1), (x1 - nx, y1 - ny, z1),
                             (x1 + nx, y1 + ny, z1), (x0 + nx, y0 + ny, z1)], NET)


def netting(lod):
    bm, tags = bmesh.new(), {}
    if lod == 0:
        for x, y in post_positions():
            box(bm, tags, (x - 0.05, y - 0.05, 0.0), (x + 0.05, y + 0.05, POST_H), "timber-dark")
            box(bm, tags, (x - 0.07, y - 0.07, POST_H), (x + 0.07, y + 0.07, POST_H + 0.04), "timber-dark", top=ROOF)
        for run in runs():
            for a, b in zip(run, run[1:]):
                # Mesh net: a lower panel, a gap and a top rope band read as netting from the game camera.
                panel(bm, tags, a, b, 0.05, NET_H - 0.22, 0.02)
                panel(bm, tags, a, b, NET_H - 0.14, NET_H, 0.03)
    else:
        for run in runs():
            for a, b in zip(run, run[1:]):
                panel(bm, tags, a, b, 0.0, NET_H, 0.03)
    return bm, tags


# --- conveyor --------------------------------------------------------------------------------------------------


def conveyor(lod):
    bm, tags = bmesh.new(), {}
    x0, x1 = CONV_X - CONV_W / 2, CONV_X + CONV_W / 2
    y0, y1 = CONV_Y0, CONV_Y0 + CONV_LEN
    step = 2.0
    n = int(CONV_LEN / step)
    if lod == 0:
        sk = 0.12  # side skirt width
        for i in range(n):
            a, b = y0 + i * step, y0 + (i + 1) * step
            box(bm, tags, (x0 + 0.02, a, 0.0), (x1 - 0.02, b, CONV_H - 0.02), "rubber")       # belt and body
            for xs in (x0 - sk, x1):                                                          # skirts
                box(bm, tags, (xs, a, 0.0), (xs + sk, b, CONV_H + 0.05), "galvanised", top=ROOF)
        for i in range(n + 1):                                                                # supports / feet
            y = y0 + i * step
            for xs in (x0 - 0.1, x1 + 0.1):
                box(bm, tags, (xs - 0.06, y - 0.06, -0.15), (xs + 0.06, y + 0.06, 0.06), "steel")
        # Loading ramp (bottom) and unloading ramp (top): wedges from the ground up to the belt.
        for ya, yb, za, zb in ((y0 - RAMP, y0, 0.0, CONV_H), (y1, y1 + RAMP, CONV_H, 0.0)):
            s.hexa(bm, tags, [(x0 - 0.12, ya, 0.0), (x1 + 0.12, ya, 0.0), (x1 + 0.12, yb, 0.0), (x0 - 0.12, yb, 0.0),
                              (x0 - 0.12, ya, za + 0.01), (x1 + 0.12, ya, za + 0.01), (x1 + 0.12, yb, zb + 0.01),
                              (x0 - 0.12, yb, zb + 0.01)], "galvanised", top="rubber")
        # Drive housing at the top end and a yellow stop sign post.
        box(bm, tags, (x0 - 0.15, y1 - 0.6, 0.0), (x1 + 0.15, y1, CONV_H + 0.2), "lift-yellow", top=ROOF)
        box(bm, tags, (x1 + 0.3, y1 + 0.2, 0.0), (x1 + 0.36, y1 + 0.26, 1.4), "steel")
        box(bm, tags, (x1 + 0.2, y1 + 0.2, 1.1), (x1 + 0.46, y1 + 0.24, 1.4), "signal-red")
    else:
        rings = []
        for i in range(n + 1):
            y = y0 + i * step
            rings.append(y)
        verts = []
        for y in rings:
            verts.append([bm.verts.new(p) for p in ((x0 - 0.12, y, 0.0), (x1 + 0.12, y, 0.0),
                                                    (x1 + 0.12, y, CONV_H), (x0 - 0.12, y, CONV_H))])
        faces = []
        for r0, r1 in zip(verts, verts[1:]):
            for i in range(3):  # two sides and the top (no bottom)
                faces.append(bm.faces.new((r0[i], r0[i + 1], r1[i + 1], r1[i])))
        s._tag(bm, tags, faces, "rubber")
        for f in faces:
            f.normal_update()
            if abs(f.normal.z) < 0.5:
                tags[f] = "galvanised"
        for ya, yb, za, zb in ((y0 - RAMP, y0, 0.0, CONV_H), (y1, y1 + RAMP, CONV_H, 0.0)):
            s.hexa(bm, tags, [(x0 - 0.12, ya, 0.0), (x1 + 0.12, ya, 0.0), (x1 + 0.12, yb, 0.0), (x0 - 0.12, yb, 0.0),
                              (x0 - 0.12, ya, za + 0.01), (x1 + 0.12, ya, za + 0.01), (x1 + 0.12, yb, zb + 0.01),
                              (x0 - 0.12, yb, zb + 0.01)], "galvanised", top="rubber")
    return bm, tags


# --- boards ----------------------------------------------------------------------------------------------------


def arc(cx, cz, r, a0, a1, n):
    return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cz + r * math.sin(math.radians(a0 + (a1 - a0) * i / n)))
            for i in range(n + 1)]


def upper(shape, lod):
    """The board outline above and beside the hole, from the right foot over the top to the left foot."""
    q = 1 if lod == 0 else 2  # LOD1 uses every second arc point
    if shape == "Bear":
        head = arc(0.0, 1.0, 0.8, -12, 192, 16 // q)
        return [(0.8, 0.0)] + head + [(-0.8, 0.0)]
    if shape == "Mountain":
        return [(1.05, 0.0), (0.85, 1.05), (0.45, 1.8), (0.15, 1.45), (-0.2, 1.62), (-0.62, 1.4), (-0.95, 0.9),
                (-1.05, 0.0)]
    if shape == "Sun":
        pts = []
        rays = 14 // q
        for i in range(rays + 1):
            a = -15 + 210 * i / rays
            r = 0.8 if i % 2 == 0 else 0.66
            pts.append((r * math.cos(math.radians(a)), 1.0 + r * math.sin(math.radians(a))))
        return [(0.75, 0.0)] + pts + [(-0.75, 0.0)]
    if shape == "Snowman":
        body = arc(0.0, 0.72, 0.8, 0, 55, 5 // q)
        head = arc(0.0, 1.43, 0.37, -10, 190, 10 // q)
        left = [(-x, z) for x, z in reversed(body)]
        return [(0.8, 0.0)] + body + head + left + [(-0.8, 0.0)]
    if shape == "Star":
        pts = []
        for i in range(5):  # outer points at 18, 90, 162 degrees, inner ones between
            a = 18 + 36 * i
            r = 0.6 if i % 2 == 0 else 0.27
            pts.append((r * math.cos(math.radians(a)), 1.2 + r * math.sin(math.radians(a))))
        return [(0.74, 0.0), (0.74, 1.3)] + pts + [(-0.74, 1.3), (-0.74, 0.0)]
    raise KeyError(shape)


COLOUR = {"Bear": "timber-light", "Mountain": "stone", "Sun": "lift-yellow", "Snowman": "snow", "Star": "brass"}


def board(shape, lod):
    """One board around its foot centre: outline with the keyhole cut-out, painted face details, two timber legs."""
    bm, tags = bmesh.new(), {}
    h = HOLE_W / 2
    outline = upper(shape, lod) + [(-h, 0.0), (-h, HOLE_H), (h, HOLE_H), (h, 0.0)]
    # Outline order above runs right -> left over the top; make it a simple polygon starting at the right foot.
    s.prism_y(bm, tags, outline, -BOARD_T / 2, BOARD_T / 2, COLOUR[shape], rim=ROOF)
    # Legs behind the board, into the ground.
    for x in (-(h + 0.12), h + 0.12):
        box(bm, tags, (x - 0.045, BOARD_T / 2, -0.2), (x + 0.045, BOARD_T / 2 + 0.07, 1.35), "timber-dark")
    if lod == 0:
        f = -BOARD_T / 2  # front face (downhill, -Y)

        def dot(x, z, r, sw):
            box(bm, tags, (x - r, f - 0.012, z - r), (x + r, f, z + r), sw)

        if shape == "Bear":
            for ex, ez in ((-0.62, 1.62), (0.62, 1.62)):                       # ears
                s.prism_y(bm, tags, s.ellipse(ex, ez, 0.2, 0.2, 8), -BOARD_T / 2, BOARD_T / 2, "timber-light", rim=ROOF)
                dot(ex, ez, 0.08, "timber-dark")
            for ex in (-0.28, 0.28):
                dot(ex, 1.52, 0.06, "rubber")
            dot(0.0, 1.38, 0.08, "rubber")
        elif shape == "Mountain":
            s.prism_y(bm, tags, [(0.45, 1.8), (0.62, 1.52), (0.45, 1.58), (0.3, 1.52)], f - 0.012, f, "snow")
            s.prism_y(bm, tags, [(-0.2, 1.62), (-0.08, 1.48), (-0.2, 1.52), (-0.33, 1.47)], f - 0.012, f, "snow")
        elif shape == "Sun":
            for ex in (-0.22, 0.22):
                dot(ex, 1.52, 0.06, "rubber")
            box(bm, tags, (-0.25, f - 0.012, 1.33), (0.25, f, 1.38), "signal-red")
        elif shape == "Snowman":
            for ex in (-0.12, 0.12):
                dot(ex, 1.52, 0.04, "rubber")
            s.prism_y(bm, tags, [(0.0, 1.43), (0.0, 1.38), (0.22, 1.41)], f - 0.015, f, "lift-orange")
            box(bm, tags, (-0.3, f - 0.012, 1.74), (0.3, f, 1.78), "rubber")              # hat brim
            box(bm, tags, (-0.18, f - 0.012, 1.78), (0.18, f, 1.8), "rubber")
            for bx in (-0.66, 0.66):
                dot(bx, 0.9, 0.05, "rubber")                                               # buttons on the body
        elif shape == "Star":
            for ex in (-0.1, 0.1):
                dot(ex, 1.4, 0.04, "rubber")
    return bm, tags


# --- distant level ---------------------------------------------------------------------------------------------


def distant():
    """Outline strip (both faces, 10 m segments, 1.2 m) and a conveyor box: about 70 triangles."""
    bm, tags = bmesh.new(), {}
    hw, hl = W / 2, L / 2
    loop = [(-hw, -hl), (-hw, -hl / 2), (-hw, 0), (-hw, hl / 2), (-hw, hl), (0, hl), (hw, hl), (hw, hl / 2),
            (hw, 0), (hw, -hl / 2), (hw, -hl), (ENTRANCE / 2, -hl)]
    segs = list(zip(loop, loop[1:])) + [((-ENTRANCE / 2, -hl), (-hw, -hl))]
    for a, b in segs:
        vs = [bm.verts.new((a[0], a[1], 0.0)), bm.verts.new((b[0], b[1], 0.0)),
              bm.verts.new((b[0], b[1], NET_H)), bm.verts.new((a[0], a[1], NET_H))]
        f1 = bm.faces.new(vs)
        f2 = bm.faces.new(list(reversed([bm.verts.new(v.co) for v in vs])))
        tags[f1] = tags[f2] = NET
    x0, x1 = CONV_X - CONV_W / 2 - 0.12, CONV_X + CONV_W / 2 + 0.12
    ys = [CONV_Y0 - RAMP, CONV_Y0 + 10, CONV_Y0 + 20, CONV_Y0 + CONV_LEN + RAMP]
    rings = [[bm.verts.new(p) for p in ((x0, y, 0.0), (x1, y, 0.0), (x1, y, CONV_H), (x0, y, CONV_H))] for y in ys]
    faces = []
    for r0, r1 in zip(rings, rings[1:]):
        for i in range(3):
            faces.append(bm.faces.new((r0[i], r0[i + 1], r1[i + 1], r1[i])))
    s._tag(bm, tags, faces, "rubber")
    return bm, tags


# --- scene, report, review -------------------------------------------------------------------------------------


def build():
    col = s.collection("SkiGarden")
    root = s.k.empty(NAME, col)
    for lod in (0, 1):
        s.finish(f"{NAME}_Netting_LOD{lod}", *netting(lod), root, col)
        s.finish(f"{NAME}_Conveyor_LOD{lod}", *conveyor(lod), root, col)
        for shape in SHAPES:
            o = s.finish(f"{NAME}_Board_{shape}_LOD{lod}", *board(shape, lod), root, col)
            o.location = (*BOARD_SPOTS[shape], 0.0)
    s.finish(f"{NAME}_LOD2", *distant(), root, col)
    s.show(col, 0)
    return root, col


def hole_size(obj):
    """Width x height of the opening at the foot of a board: the free span at z = 0.6 m between the two legs."""
    me = obj.data
    xs = []
    for p in me.polygons:
        if abs(p.normal.x) > 0.9:
            vs = [me.vertices[i].co for i in p.vertices]
            if min(v.z for v in vs) < 0.6 < max(v.z for v in vs) and abs(vs[0].x) < 0.7:
                xs.append(vs[0].x)
    # Lowest point above the ground within the opening's width: the hole top (an outline dipping into it shows up).
    tops = [v.co.z for v in me.vertices if abs(v.co.x) <= HOLE_W / 2 + 1e-3 and v.co.z > 0.05]
    width = min(x for x in xs if x > 0) - max(x for x in xs if x < 0)
    return width, min(tops)


def report(root):
    lines, ok = [], True
    l0, l1, l2 = (s.lod_objects(root, i) for i in range(3))
    t0, t1, t2 = s.tris(l0), s.tris(l1), s.tris(l2)
    net = bpy.data.objects[f"{NAME}_Netting_LOD0"]
    lo, hi = s.bounds([net])
    posts = post_positions()
    area = (max(p[0] for p in posts) - min(p[0] for p in posts), max(p[1] for p in posts) - min(p[1] for p in posts))
    conv = bpy.data.objects[f"{NAME}_Conveyor_LOD0"]
    belt = [conv.data.vertices[i].co for p in conv.data.polygons if p.normal.z > 0.9 for i in p.vertices
            if abs(conv.data.vertices[i].co.z - (CONV_H - 0.02)) < 1e-4]
    belt_len = max(v.y for v in belt) - min(v.y for v in belt)
    clo, chi = s.bounds([conv])
    lines.append(f"netted area {area[0]:.2f} x {area[1]:.2f} m between post centres (outer faces x {lo[0]:+.2f}..{hi[0]:+.2f},"
                 f" y {lo[1]:+.2f}..{hi[1]:+.2f})"
                 f"  posts {len(post_positions())}  entrance {ENTRANCE:.1f} m at the bottom (-Y)")
    lines.append(f"conveyor belt {belt_len:.2f} m at x {CONV_X:+.2f} from y {min(v.y for v in belt):+.2f}"
                 f"  with ramps y {clo[1]:+.2f}..{chi[1]:+.2f}  height {CONV_H:.2f} m")
    ok &= abs(area[0] - W) < 0.05 and abs(area[1] - L) < 0.05 and abs(belt_len - CONV_LEN) < 1e-3
    for shape in SHAPES:
        o = bpy.data.objects[f"{NAME}_Board_{shape}_LOD0"]
        w, h = hole_size(o)
        blo, bhi = s.bounds([o])
        good = w >= 1.0 and h >= 1.2
        ok &= good
        lines.append(f"board {shape:8s} {bhi[0] - blo[0]:.2f} m wide, {bhi[2]:.2f} m high, hole {w:.2f} x {h:.2f} m"
                     f"  tris {mb_tris(o)} / LOD1 {mb_tris(bpy.data.objects[f'{NAME}_Board_{shape}_LOD1'])}"
                     f"  {'ok' if good else 'HOLE TOO SMALL'}")
    for part in ("Netting", "Conveyor"):
        lines.append(f"{part:8s} tris LOD0 {mb_tris(bpy.data.objects[f'{NAME}_{part}_LOD0'])}"
                     f" LOD1 {mb_tris(bpy.data.objects[f'{NAME}_{part}_LOD1'])}")
    good = t0 <= BUDGET and t1 <= 0.3 * t0
    ok &= good
    lines.append(f"SkiGarden tris LOD0 {t0} / {BUDGET}  LOD1 {t1} ({t1 / t0:.0%} of LOD0, max 30%)  LOD2 {t2}"
                 f"  materials {s.materials(l0 + l1 + l2)}  {'ok' if good else 'OVER'}")
    lines.append("ALL OK" if ok else "SOME OVER")
    return "\n".join(lines)


def mb_tris(o):
    return s.mb.triangles(o)


def render_reviews(col):
    s.k.review_stage(size=300.0)
    bpy.context.scene.eevee.taa_render_samples = 16
    s.show(col, 0)
    out = [s.k.render_review(os.path.join(HERE, "garden_review.png"), (-28.0, -42.0, 26.0), (0.0, -2.0, 0.0),
                             lens=30, resolution=(1800, 1100))]
    out.append(s.k.render_review(os.path.join(HERE, "garden_boards.png"), (2.0, -24.0, 2.2), (2.0, 0.0, 1.0),
                                 lens=35, resolution=(1800, 900)))
    s.show(col, 1)
    out.append(s.k.render_review(os.path.join(HERE, "garden_lod1.png"), (-28.0, -42.0, 26.0), (0.0, -2.0, 0.0),
                                 lens=30, resolution=(1200, 700)))
    s.show(col, 0)
    return out


def main():
    a = s.args()
    s.reset_scene()
    root, col = build()
    rep = report(root)
    with open(os.path.join(HERE, "garden_report.txt"), "w", newline="\n") as f:
        f.write(rep + "\n")
    print("REPORT\n" + rep)
    if "--no-render" not in a:
        print("RENDERS", render_reviews(col))
    if "--no-export" not in a:
        print("EXPORT", s.export(NAME))
    s.show(col, 0)
    s.save(BLEND)


main()
