"""The ski garden at the look-and-feel detail level (game-art-detail-ski-school; ski-school-models spec): sagging
safety netting on capped posts with the bottom entrance, the 30 m magic carpet with side walls, hoops, ridge rail and
a canopy over its loading end, five faceless ski-through boards and the slalom gates, arches and tunnel.

Headless (regenerates garden.blend, garden_report.txt and SkiGarden.fbx):
    blender -b --factory-startup --python art/blender/services/ski-school/build_garden.py
        [-- --no-export --no-bake --no-save --review]

Frame (Blender) = the garden frame of SkiSchoolCatalogue: X = width (20 m, -10..+10), Y = length uphill (40 m,
-20..+20, the bottom edge with the entrance at -Y), Z up, pivot at the footprint centre on the ground. Exported
WITHOUT the 180 deg turn, so Blender +Y is Unity +Z (uphill) and the conveyor stays on the local -X side.
The conveyor centre line is x = -10 + 1 + 0.5 = -8.5 m, from y = -15 (5 m in from the bottom) to y = +15.

Objects under the empty "SkiGarden" (the view drapes netting and conveyor vertices over the terrain and stands
each board and figure on its own sampled height):
    SkiGarden_Netting_LOD0/_LOD1      bevelled capped posts every 4 m, orange net sagging between them (4 segments
                                      per span, 13 cm top / 4 cm bottom sag) with a rubber top rope; LOD1 2 segments
    SkiGarden_Conveyor_LOD0/_LOD1     belt (rubber, never snow), galvanised side walls with capping rails, hoops
                                      every 2 m with a ridge rail, lift-yellow canopy over the 4 m loading end,
                                      ramps, drive housing, stop sign; all vertices on the 2 m sections
    SkiGarden_Board_<Shape>_LOD0/_LOD1  Arch, Mountain, Sun, Snowman, Star: 1.8 m plywood with a 1.1 x 1.25 m hole
                                      from the ground, on two legs, no faces; pivot = foot centre
    SkiGarden_Figure_<Name>_LOD0/_LOD1  Gate1..6 (red / blue pole pairs with a flag panel), Arch1..2, Tunnel;
                                      pivot = foot centre
    SkiGarden_LOD2                    distant level: the netting outline strip and a conveyor box
Snow (design 8): board and figure tops, post caps, the capping rails, the hoop ridge and the canopy are in the
shared roof slot (MogulDetailRoof), so they show the building snow level including Heavy; the belt never does.
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import ski_kit as s  # noqa: E402
import detail_kit as dk  # noqa: E402
import mogul_blender as mb  # noqa: E402

HERE = s.HERE
NAME = "SkiGarden"
ELEMENT = "ski-garden"
BLEND = os.path.join(HERE, "garden.blend")
W, L = 20.0, 40.0                         # netted area (SkiSchoolCatalogue.GardenWidthM x GardenLengthM)
POST_STEP, NET_H, POST_H, ENTRANCE = 4.0, 1.2, 1.3, 3.0
CONV_X, CONV_Y0, CONV_LEN, CONV_W, CONV_H = -8.5, -15.0, 30.0, 1.0, 0.25
STEP = 2.0                                # conveyor sections
RAMP = 1.2
WALL_H, HOOP_TOP, CANOPY_LEN = 0.5, 2.3, 4.0
HOLE_W, HOLE_H, BOARD_H, BOARD_T = 1.1, 1.25, 1.8, 0.04
LOD1_SHARE = 0.3
SHAPES = ("Arch", "Mountain", "Sun", "Snowman", "Star")
# Board foot centres in the garden (x, y): in the skiing area right of the conveyor, staggered down the slope.
BOARD_SPOTS = {"Arch": (3.0, -11.0), "Mountain": (-2.5, -4.0), "Sun": (5.0, 2.5), "Snowman": (-0.5, 9.0),
               "Star": (4.0, 14.5)}
# Figures (design 6): slalom gates in a line on the right, arches on the left of the boards, the tunnel low down;
# all in the skiing area, clear of the conveyor (x <= -7.7) and at least 3 m from the entrance (y = -20).
FIGURE_SPOTS = {"Gate1": (7.5, -13.0), "Gate2": (6.0, -8.0), "Gate3": (7.5, -3.0), "Gate4": (6.5, 6.0),
                "Gate5": (7.5, 10.5), "Gate6": (7.0, 17.0), "Arch1": (-4.5, -10.0), "Arch2": (-4.0, 3.0),
                "Tunnel": (0.0, -15.5)}
POST = ("timber-dark", "plain")
POST_TOP = ("timber-dark", "plain", True)


# --- netting ---------------------------------------------------------------------------------------------------


def post_positions():
    """(x, y) of every post: corners, every 4 m along the sides, both sides of the 3 m bottom entrance."""
    hw, hl = W / 2, L / 2
    pts = []
    for i in range(int(L / POST_STEP) + 1):
        y = -hl + i * POST_STEP
        pts += [(-hw, y), (hw, y)]
    for i in range(1, int(W / POST_STEP)):
        pts.append((-hw + i * POST_STEP, hl))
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


def netting(lod):
    bm = dk.new_bmesh()
    for x, y in post_positions():
        dk.cbox(bm, (x - 0.05, y - 0.05, -0.05), (x + 0.05, y + 0.05, POST_H), POST, c=0.02, lod=lod, skip=("-z",))
        if lod == 0:
            dk.cbox(bm, (x - 0.07, y - 0.07, POST_H), (x + 0.07, y + 0.07, POST_H + 0.04), POST, c=0.01,
                    over={"+z": POST_TOP}, skip=("-z",))
    for run in runs():
        for a, b in zip(run, run[1:]):
            if lod == 0:
                s.net_span(bm, a, b, 0.05, NET_H, 4, 0.13, 0.04, rope=True, lod=0)
            else:
                s.net_span(bm, a, b, 0.0, NET_H, 2, 0.13, 0.04, rope=False, lod=1)
    return bm


# --- conveyor --------------------------------------------------------------------------------------------------


def conveyor(lod):
    """Belt and body, side walls with capping rails, hoops, ridge rail, loading-end canopy, ramps, drive housing and
    stop sign; every long part has a vertex at each 2 m section so the draping follows the slope (design 5)."""
    bm = dk.new_bmesh()
    x0, x1 = CONV_X - CONV_W / 2, CONV_X + CONV_W / 2
    y0, y1 = CONV_Y0, CONV_Y0 + CONV_LEN
    n = int(CONV_LEN / STEP)
    wl, wr = x0 - 0.12, x1 + 0.12            # wall centre lines, outside the 1.0 m belt
    for i in range(n):
        a, b = y0 + i * STEP, y0 + (i + 1) * STEP
        dk.gbox(bm, (x0 + 0.02, a, 0.0), (x1 - 0.02, b, CONV_H - 0.02), ("rubber", "plain"), step=None,
                skip=("-z", "-y", "+y"))
        for xc in (wl, wr):
            if lod == 0:
                dk.gbox(bm, (xc - 0.02, a, 0.0), (xc + 0.02, b, WALL_H), s.GALV, step=None, skip=("-z", "-y", "+y"))
                dk.gbox(bm, (xc - 0.035, a, WALL_H), (xc + 0.035, b, WALL_H + 0.05), s.GALV, step=None,
                        over={"+z": s.GALV_TOP}, skip=("-y", "+y"))
            else:   # flat strips
                for sgn in (-1, 1):
                    dk._poly(bm, [(xc, a, 0.0), (xc, b, 0.0), (xc, b, WALL_H), (xc, a, WALL_H)], s.GALV,
                             Vector((sgn, 0, 0)))
    # hoops: every 2 m on LOD0 (with a ridge rail), every 4 m on LOD1
    hoops = [y0 + i * STEP for i in range(n + 1)] if lod == 0 else [y0 + i * 2 * STEP for i in range(n // 2 + 1)]
    prof = s.hoop_points(wl, wr, WALL_H, HOOP_TOP, n=4 if lod == 0 else 2)
    for y in hoops:
        if lod == 0:
            dk.tube(bm, [(x, y, z) for x, z in prof], 0.025, s.GALV, sides=4)
        else:
            for p, q in zip(prof, prof[1:]):
                dk.beam(bm, (p[0], y, p[1]), (q[0], y, q[1]), 0.05, 0.05, s.GALV)
    if lod == 0:
        dk.tube(bm, [(CONV_X, y, HOOP_TOP + 0.03) for y in hoops], 0.03, s.GALV_TOP, sides=4)
    # canopy over the loading end (4 m), solid lift-yellow, roof-slot top, a vertex every 2 m
    cz = HOOP_TOP + 0.05
    ys = [y0 + i * STEP for i in range(int(CANOPY_LEN / STEP) + 1)]
    if lod == 0:
        for a, b in zip(ys, ys[1:]):
            for sgn in (-1, 1):   # two pitched leaves on the hoop tops
                e = wr + 0.15 if sgn > 0 else wl - 0.15
                lo = HOOP_TOP - 0.55
                dk._poly(bm, [(CONV_X, a, cz), (CONV_X, b, cz), (e, b, lo), (e, a, lo)], ("lift-yellow", "metal", True),
                         Vector((sgn * 0.5, 0, 1)))
                dk._poly(bm, [(CONV_X, a, cz - 0.04), (CONV_X, b, cz - 0.04), (e, b, lo - 0.04), (e, a, lo - 0.04)],
                         ("lift-yellow", "metal"), Vector((0, 0, -1)))
            for e in (wl - 0.15, wr + 0.15):   # fascia strips
                dk._poly(bm, [(e, a, HOOP_TOP - 0.59), (e, b, HOOP_TOP - 0.59), (e, b, HOOP_TOP - 0.55),
                              (e, a, HOOP_TOP - 0.55)], ("lift-yellow", "metal"), Vector((1 if e > CONV_X else -1, 0, 0)))
        for e in (wl - 0.15, wr + 0.15):       # canopy legs at the loading end
            dk.cbox(bm, (e - 0.04, y0 - 0.04, 0.0), (e + 0.04, y0 + 0.04, HOOP_TOP - 0.55), s.GALV, c=0.01)
    else:
        dk.gbox(bm, (wl - 0.15, ys[0], HOOP_TOP - 0.3), (wr + 0.15, ys[-1], HOOP_TOP), ("lift-yellow", "metal"),
                step=STEP, over={"+z": ("lift-yellow", "metal", True)})
    # feet under the section joints (LOD0)
    if lod == 0:
        for i in range(n + 1):
            y = y0 + i * STEP
            dk.gbox(bm, (wl - 0.08, y - 0.06, -0.15), (wr + 0.08, y + 0.06, 0.02), ("steel", "metal"), step=None,
                    skip=("-z",))
    # loading and unloading ramps: wedges from the ground up to the belt
    for ya, yb, za, zb in ((y0 - RAMP, y0, 0.0, CONV_H), (y1, y1 + RAMP, CONV_H, 0.0)):
        top = [(wl, ya, za + 0.01), (wr, ya, za + 0.01), (wr, yb, zb + 0.01), (wl, yb, zb + 0.01)]
        dk._poly(bm, top, ("rubber", "plain"), Vector((0, 0, 1)))
        for xc, sgn in ((wl, -1), (wr, 1)):
            dk._poly(bm, [(xc, ya, 0.0), (xc, yb, 0.0), (xc, yb, zb + 0.01), (xc, ya, za + 0.01)], s.GALV,
                     Vector((sgn, 0, 0)))
    if lod == 0:
        # drive housing at the top end and the red stop sign
        dk.cbox(bm, (wl - 0.05, y1 - 0.6, 0.0), (wr + 0.05, y1, CONV_H + 0.25), ("lift-yellow", "metal"), c=0.02,
                over={"+z": ("lift-yellow", "metal", True)}, skip=("-z",))
        dk.tube(bm, [(x1 + 0.4, y1 + 0.3, 0.0), (x1 + 0.4, y1 + 0.3, 1.4)], 0.025, ("steel", "metal"), sides=6)
        dk.cbox(bm, (x1 + 0.22, y1 + 0.25, 1.05), (x1 + 0.58, y1 + 0.28, 1.4), ("signal-red", "plain"), c=0.01)
        dk.gbox(bm, (x1 + 0.27, y1 + 0.245, 1.19), (x1 + 0.53, y1 + 0.25, 1.26), ("snow", "plain"), step=None)
    return bm


# --- boards ----------------------------------------------------------------------------------------------------


def arc(cx, cz, r, a0, a1, n):
    return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cz + r * math.sin(math.radians(a0 + (a1 - a0) * i / n)))
            for i in range(n + 1)]


def upper(shape, lod):
    """The board outline above and beside the hole, from the right foot over the top to the left foot."""
    q = 1 if lod == 0 else 2  # LOD1 uses every second arc point
    if shape == "Arch":
        return [(0.85, 0.0), (0.85, 1.05)] + arc(0.0, 1.05, 0.85, 0, 180, 12 // q) + [(-0.85, 1.05), (-0.85, 0.0)]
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


COLOUR = {"Arch": "rental-blue", "Mountain": "stone", "Sun": "lift-yellow", "Snowman": "snow", "Star": "brass"}


def board(shape, lod):
    """One board around its foot centre: outline with the hole, painted details (no faces, design 7), two legs."""
    bm = dk.new_bmesh()
    h = HOLE_W / 2
    col = COLOUR[shape]
    outline = upper(shape, lod) + [(-h, 0.0), (-h, HOLE_H), (h, HOLE_H), (h, 0.0)]
    rim = "rental-blue" if shape == "Snowman" else col    # a white board edge reads weakly on snow (design review)
    s.prism(bm, outline, -BOARD_T / 2, BOARD_T / 2, (col, "plain"), rim=(rim, "plain", True))
    for x in (-(h + 0.12), h + 0.12):   # legs behind the board, into the ground
        dk.cbox(bm, (x - 0.045, BOARD_T / 2, -0.2), (x + 0.045, BOARD_T / 2 + 0.07, 1.35), POST, c=0.01, lod=lod)
    if lod == 0:
        f = -BOARD_T / 2  # front face (downhill, -Y)

        def patch(pts, sw, d=0.012):
            s.prism(bm, pts, f - d, f, (sw, "plain"))

        if shape == "Arch":     # painted white border inside the arch top
            outer = [(0.72, 1.32), (0.72, 1.05)] + arc(0.0, 1.05, 0.72, 0, 180, 12) + [(-0.72, 1.05), (-0.72, 1.32)]
            inner = arc(0.0, 1.05, 0.6, 180, 0, 12)
            patch([(0.72, 1.05)] + arc(0.0, 1.05, 0.72, 0, 180, 12)[1:] + [(-0.6, 1.05)] + inner[1:], "snow")
            del outer
        elif shape == "Mountain":
            patch([(0.45, 1.8), (0.62, 1.52), (0.45, 1.58), (0.3, 1.52)], "snow")
            patch([(-0.2, 1.62), (-0.08, 1.48), (-0.2, 1.52), (-0.33, 1.47)], "snow")
        elif shape == "Sun":    # an orange inner disc, no face
            patch(arc(0.0, 1.3, 0.38, 0, 180, 8), "lift-orange")   # a half disc above the hole
        elif shape == "Snowman":  # hat, scarf band and buttons (allowed by the spec), no eyes, nose or mouth
            patch([(-0.3, 1.74), (0.3, 1.74), (0.3, 1.78), (-0.3, 1.78)], "graphite")
            patch([(-0.18, 1.78), (0.18, 1.78), (0.18, 1.98), (-0.18, 1.98)], "graphite")
            patch([(-0.32, 1.27), (0.32, 1.27), (0.32, 1.35), (-0.32, 1.35)], "signal-red")
            for bx in (-0.66, 0.66):
                patch([(bx - 0.05, 0.85), (bx + 0.05, 0.85), (bx + 0.05, 0.95), (bx - 0.05, 0.95)], "rubber")
        elif shape == "Star":   # a white inner star line, no face
            patch([(0.0, 1.62), (0.1, 1.3), (0.0, 1.36), (-0.1, 1.3)], "snow")
    return bm


# --- figures -------------------------------------------------------------------------------------------------------


def figure(name, lod):
    """A figure around its foot centre (design 6): slalom gate, plywood arch or plastic tunnel."""
    bm = dk.new_bmesh()
    sides = 6 if lod == 0 else 4
    if name.startswith("Gate"):
        col = "signal-red" if int(name[-1]) % 2 else "rental-blue"
        for x in (-0.5, 0.5):
            dk.tube(bm, [(x, 0.0, -0.1), (x, 0.0, 1.6)], 0.02, (col, "plain"), sides=sides)
            if lod == 0:
                dk.cbox(bm, (x - 0.03, -0.03, 1.6), (x + 0.03, 0.03, 1.64), (col, "plain", True), c=0.005)
        dk.cbox(bm, (-0.48, -0.006, 1.0), (0.48, 0.006, 1.5), (col, "fabric"), c=0.0,
                over={"+z": (col, "fabric", True)})
        if lod == 0:   # a white band across the flag
            dk.gbox(bm, (-0.48, -0.012, 1.2), (0.48, -0.006, 1.3), ("snow", "fabric"), step=None)
    elif name.startswith("Arch"):
        col = "lift-yellow" if name.endswith("1") else "lime"
        n = 10 if lod == 0 else 5
        outer = [(1.0, 0.0), (1.0, 1.2)] + arc(0.0, 1.2, 1.0, 0, 180, n)[1:-1] + [(-1.0, 1.2), (-1.0, 0.0)]
        inner = [(-0.8, 0.0), (-0.8, 1.2)] + arc(0.0, 1.2, 0.8, 180, 0, n)[1:-1] + [(0.8, 1.2), (0.8, 0.0)]
        s.prism(bm, outer + inner, -0.03, 0.03, (col, "plain"), rim=(col, "plain", True))
        for x in (-0.9, 0.9):   # feet
            dk.cbox(bm, (x - 0.12, -0.25, 0.0), (x + 0.12, 0.25, 0.06), POST, c=0.01, lod=lod)
    elif name == "Tunnel":
        n = 10 if lod == 0 else 6
        ro, ri = 1.2, 1.12
        outer = arc(0.0, 0.0, ro, 0, 180, n)
        inner = arc(0.0, 0.0, ri, 180, 0, n)
        s.prism(bm, outer + inner, -1.5, 1.5, ("signal-red", "plain"), rim=("signal-red", "plain", True), rim_up=0.5)
        if lod == 0:   # two yellow hoops at the mouths
            for y in (-1.5, 1.5):
                o2 = arc(0.0, 0.0, ro + 0.03, 0, 180, n)
                i2 = arc(0.0, 0.0, ri - 0.01, 180, 0, n)
                s.prism(bm, o2 + i2, y - 0.06, y + 0.06, ("lift-yellow", "plain"), rim=("lift-yellow", "plain", True),
                        rim_up=0.5)
    else:
        raise KeyError(name)
    return bm


# --- distant level ---------------------------------------------------------------------------------------------


def distant():
    """Outline strip (both faces, 10 m segments, 1.2 m) and a conveyor box: about 70 triangles."""
    bm = dk.new_bmesh()
    hw, hl = W / 2, L / 2
    loop = [(-hw, -hl), (-hw, -hl / 2), (-hw, 0), (-hw, hl / 2), (-hw, hl), (0, hl), (hw, hl), (hw, hl / 2),
            (hw, 0), (hw, -hl / 2), (hw, -hl), (ENTRANCE / 2, -hl)]
    segs = list(zip(loop, loop[1:])) + [((-ENTRANCE / 2, -hl), (-hw, -hl))]
    for a, b in segs:
        pts = [(a[0], a[1], 0.0), (b[0], b[1], 0.0), (b[0], b[1], NET_H), (a[0], a[1], NET_H)]
        nrm = Vector((-(b[1] - a[1]), b[0] - a[0], 0)).normalized()
        dk._poly(bm, pts, s.NET, nrm)
        dk._poly(bm, pts, s.NET, -nrm)
    x0, x1 = CONV_X - CONV_W / 2 - 0.12, CONV_X + CONV_W / 2 + 0.12
    ys = [CONV_Y0 - RAMP, CONV_Y0 + 10, CONV_Y0 + 20, CONV_Y0 + CONV_LEN + RAMP]
    for a, b in zip(ys, ys[1:]):
        dk._poly(bm, [(x0, a, CONV_H), (x1, a, CONV_H), (x1, b, CONV_H), (x0, b, CONV_H)], ("rubber", "plain"),
                 Vector((0, 0, 1)))
        for x, sgn in ((x0, -1), (x1, 1)):
            dk._poly(bm, [(x, a, 0.0), (x, b, 0.0), (x, b, CONV_H), (x, a, CONV_H)], s.GALV, Vector((sgn, 0, 0)))
    return bm


# --- scene, report, review -------------------------------------------------------------------------------------


def build(bake=True):
    col = s.collection(NAME)
    root = s.empty(NAME, col)
    for lod in (0, 1):
        s.finish_part(netting(lod), f"{NAME}_Netting_LOD{lod}", root, col, bake=bake)
        s.finish_part(conveyor(lod), f"{NAME}_Conveyor_LOD{lod}", root, col, bake=bake)
        for shape in SHAPES:
            o, _ = s.finish_part(board(shape, lod), f"{NAME}_Board_{shape}_LOD{lod}", root, col, bake=bake)
            o.location = (*BOARD_SPOTS[shape], 0.0)
        for fig in FIGURE_SPOTS:
            o, _ = s.finish_part(figure(fig, lod), f"{NAME}_Figure_{fig}_LOD{lod}", root, col, bake=bake)
            o.location = (*FIGURE_SPOTS[fig], 0.0)
    s.finish_part(distant(), f"{NAME}_LOD2", root, col, bake=False)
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
    tops = [v.co.z for v in me.vertices if abs(v.co.x) <= HOLE_W / 2 - 1e-3 and v.co.z > 0.05]
    width = min(x for x in xs if x > 0) - max(x for x in xs if x < 0)
    return width, min(tops)


def sag(obj):
    """Top edge height at a post and at mid-span of the first left-side span (x = -10, y -20..-16)."""
    zs = {}
    for v in obj.data.vertices:
        if abs(v.co.x + W / 2) < 0.05 and v.co.z > NET_H - 0.2 and v.co.z <= NET_H + 1e-4:
            zs.setdefault(round(v.co.y, 2), []).append(v.co.z)
    return max(zs.get(-20.0, [0])), max(zs.get(-18.0, [0]))


def report(root):
    lines, ok = [], True
    objs = {o.name: o for o in root.children if o.type == "MESH"}
    t0, t1, t2 = (s.tris([o for n, o in objs.items() if mb.lod_of(n) == i]) for i in range(3))
    budget = mb.lod_budget(ELEMENT, 0)
    net = objs[f"{NAME}_Netting_LOD0"]
    at_post, mid = sag(net)
    lines.append(f"netting: posts {len(post_positions())}, entrance {ENTRANCE:.1f} m at the bottom (-Y), top edge"
                 f" {at_post:.2f} m at the post, {mid:.2f} m at mid-span (sag {at_post - mid:.2f} m)")
    ok &= at_post - mid > 0.05
    conv = objs[f"{NAME}_Conveyor_LOD0"]
    belt = [v.co for v in conv.data.vertices if abs(v.co.z - (CONV_H - 0.02)) < 1e-4]
    belt_len = max(v.y for v in belt) - min(v.y for v in belt)
    lines.append(f"conveyor belt {belt_len:.2f} m at x {CONV_X:+.2f}, walls {WALL_H} m, hoops every {STEP:.0f} m to"
                 f" {HOOP_TOP} m, canopy {CANOPY_LEN:.0f} m over the loading end")
    ok &= abs(belt_len - CONV_LEN) < 1e-3
    for shape in SHAPES:
        o = objs[f"{NAME}_Board_{shape}_LOD0"]
        w, h = hole_size(o)
        good = w >= 1.0 and h >= 1.2
        ok &= good
        lines.append(f"board {shape:8s} hole {w:.2f} x {h:.2f} m  tris {mb.triangles(o)} / LOD1"
                     f" {mb.triangles(objs[f'{NAME}_Board_{shape}_LOD1'])}  {'ok' if good else 'HOLE TOO SMALL'}")
    for fig, (x, y) in FIGURE_SPOTS.items():
        clear = x > CONV_X + CONV_W / 2 + 0.8 and y > -L / 2 + 3.0
        ok &= clear
        lines.append(f"figure {fig:7s} at ({x:+.1f}, {y:+.1f})  tris {mb.triangles(objs[f'{NAME}_Figure_{fig}_LOD0'])}"
                     f" / LOD1 {mb.triangles(objs[f'{NAME}_Figure_{fig}_LOD1'])}  {'ok' if clear else 'TOO CLOSE'}")
    for part in ("Netting", "Conveyor"):
        lines.append(f"{part:8s} tris LOD0 {mb.triangles(objs[f'{NAME}_{part}_LOD0'])}"
                     f" LOD1 {mb.triangles(objs[f'{NAME}_{part}_LOD1'])}")
    mats = s.materials(objs.values())
    good = t0 <= budget and t1 <= LOD1_SHARE * t0 and all(m.startswith("MogulDetail") for m in mats)
    ok &= good
    lines.append(f"SkiGarden tris LOD0 {t0} / {budget}  LOD1 {t1} ({t1 / t0:.0%} of LOD0, max 30%)  LOD2 {t2}"
                 f"  materials {'+'.join(mats)}  {'ok' if good else 'OVER'}")
    lines.append("ALL OK" if ok else "SOME FAIL")
    return "\n".join(lines)


def main():
    a = s.args()
    s.reset_scene()
    root, col = build(bake="--no-bake" not in a)
    rep = report(root)
    with open(os.path.join(HERE, "garden_report.txt"), "w", newline="\n") as f:
        f.write(rep + "\n")
    print("REPORT\n" + rep)
    if "--review" in a:
        import review_kit
        out = review_kit.review(root, ELEMENT, area=os.path.join("services", "ski-school"), model=NAME, glow=False)
        print("REVIEW", sorted(out))
        print(out.get("triangles", ""))
    if "--no-export" not in a:
        print("EXPORT", s.export(NAME))
    if "--no-save" not in a:
        s.show(col, 0)
        s.save(BLEND)


main()
