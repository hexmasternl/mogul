"""Shared building parts on the detail kit (game-art-detail-apartments design 1; look-and-feel §7.3, §8.5, §8.6).

Run inside Blender with art/blender and art/blender/buildings on sys.path. The generic parts (walls with
real openings, windows, doors, lanterns, snow rolls, roof cap, icicles, banks, props) come from `detail_kit` (dk);
this module assembles the building parts every converted building reuses (apartments first; lodging, food and
drink, amenities and the ski school follow). The old `apartments/apartment_kit.py` stays for the buildings that
are not converted yet. The parts:

- plinth band with drip board, storey walls, corner boards, floor bands    -> plinth(), storey(), corners(), band()
- windows with shutters, sill snow plate and flower boxes                  -> window()
- entrance: door, step, canopy, lantern, house number, mat                 -> door()
- gable roof with shingles, soffit, fascia and barge boards, ridge cap,
  rafter and purlin ends, gutters and downpipes, Heavy cap and icicles     -> roof(), gable()
- chimney with cap plate, corner posts and top plate                       -> chimney()
- railings of vertical or carved boards with a capping rail                -> railing()
- balconies (slab, knee braces, railings), veranda (deck, posts, beam)     -> balcony(), veranda()
- Luxurious: cut-stone garage level with panelled doors, side stair        -> garage_level(), side_stair()
- props on LOD0 (ski rack, bench, sledge, firewood, bins) by wall side     -> prop()

Frame (Blender, while building): 1 unit = 1 m, X = width, Y = depth with the FRONT at -Y, Z up. The pivot is the
footprint centre at the bottom of the lowest level; each level is 3.0 m. A build script turns the finished bmesh
180 deg about Z before `mogul_blender.finish`, so the Detail UV is written in the exported frame (front at +Y in
Blender, Unity +Z).

Everything a Heavy snow cap needs is recorded on the Build while the parts are added: roll lines (rails, sills,
flower boxes, chimney cap, canopies, firewood roof), eave lines for icicles, and per wall side the bank line and the
gaps (doors, steps, stairs, garage doors) a bank must leave open. `snow()` turns them into snow faces (moved to the
cap by `split_snow`) and one bank bmesh per side.
"""
import math

from mathutils import Vector

import detail_kit as dk

LEVEL_H = 3.0
PITCH = 25.0
OVERHANG = 1.0
ROOF_T = 0.22
PLINTH_H = 0.9
FLOOR_Z = 0.3       # entrance threshold of a Regular living level above the ground
PLINTH_PROUD = 0.1

# (swatch, kind[, roof]) tags; a True third element puts the face in the snow-collecting roof material
PLANKS = ("timber", "planks_h")
GABLE = ("timber-light", "planks_v")
ROUGHCAST = ("concrete", "plaster")
PLASTER = ("plaster", "plaster")
CUT_STONE = ("stone", "shingle")       # coursed ashlar: the shingle rows read as stone courses on a wall
QUOIN = ("rock", "plain")
LEDGE = ("rock-dark", "plain")
DARK = ("timber-dark", "plain")
BOARD = ("timber", "planks_v")
STEEL = ("steel", "metal")
COPPER = ("copper", "metal")                # Luxurious gutters and downpipes (§6)
SHINGLE = ("slate", "shingle", True)
SOFFIT = ("timber", "planks_h")
DECK = ("deck-timber", "planks_h")
DECK_TOP = ("deck-timber", "planks_h", True)
SLATE_TOP = ("slate", "plain", True)
DARK_TOP = ("timber-dark", "plain", True)
STONE_TOP = ("rock-dark", "plain", True)
CHIMNEY = ("plaster", "plaster")
GARAGE_LEAF = ("timber", "planks_v")
NAME_BOARD = ("timber-dark", "planks_h")
PLAQUE = ("brass", "metal")

SIDES = ("front", "back", "left", "right")
ROT = {"front": 0.0, "back": math.pi, "left": -math.pi / 2, "right": math.pi / 2}   # props: back against the wall
UP = Vector((0, 0, 1))


def P(side, pos, a, z, d=0.0):
    """A point on a wall: `a` along it, `z` up, `d` out of the wall plane (dk.wall_point)."""
    return dk.wall_point(side, pos, a, z, d)


def shift(side, pos, d):
    """The plane coordinate of a wall moved `d` m outwards."""
    o = dk.OUT[side]
    return pos + (o.y if side in ("front", "back") else o.x) * d


class Build:
    """One LOD of one design: the body bmesh plus what its Heavy snow follows."""

    def __init__(self, lod):
        self.lod = lod
        self.bm = dk.new_bmesh()
        self.rolls = []                          # (p0, p1, width, height, profile lod)
        self.board_spacing = 0.15                # railing boards (§8.6); budget-tight designs space them wider
        self.icicle_share = 1.0                  # share of the eave length that gets icicles (trim step 3, §8.9)
        self.carved_spacing = 0.2                # carved boards are butted: their width is the spacing
        self.grid_step = dk.GRID_STEP            # wall grid for the vertex AO (§8.9); trim step 2 widens it
        self.eaves = []                          # (p0, p1) icicle lines
        self.bank_lines = {}                     # side -> (p0, p1, width, height, a_of_p0, direction)
        self.gaps = {s: [] for s in SIDES}       # side -> [(a0, a1)] along the wall, kept free of banks

    @property
    def detail(self):
        return self.lod == 0

    def roll(self, p0, p1, width, height, lod1=False, profile=None):
        if self.lod == 0 or lod1:
            self.rolls.append((Vector(p0), Vector(p1), width, height, self.lod if profile is None else max(self.lod, profile)))

    def gap(self, side, a0, a1):
        self.gaps[side].append((min(a0, a1), max(a0, a1)))


# --- walls --------------------------------------------------------------------------------------------------------


def _spans(a0, a1, gaps):
    out, start = [], a0
    for g0, g1 in sorted(gaps):
        if g1 <= a0 or g0 >= a1:
            continue
        if g0 > start:
            out.append((start, g0))
        start = max(start, g1)
    if start < a1:
        out.append((start, a1))
    return out


def plinth(b, side, pos, a0, a1, z0, z1, tag=ROUGHCAST, gaps=(), proud=PLINTH_PROUD, drip=True):
    """A plinth band `proud` m in front of the wall plane (a0..a1 include the corners), gridded for the AO, with
    cheeks at the gaps (doors) and a `timber-dark` drip board on top (7 cm, bevel 1.2 cm)."""
    al = dk.along_vec(side)
    outer = shift(side, pos, proud)
    for s0, s1 in _spans(a0, a1, gaps):
        dk.wall(b.bm, side, outer, s0, s1, z0, z1, [], tag, lod=b.lod)
        for a, sgn in ((s0, -1), (s1, 1)):
            if a0 + 1e-6 < a < a1 - 1e-6:
                dk._poly(b.bm, [P(side, pos, a, z0), P(side, pos, a, z0, proud), P(side, pos, a, z1, proud),
                                P(side, pos, a, z1)], tag, al * sgn)
        if drip:
            e0 = s0 - (0.03 if s0 <= a0 + 1e-6 else 0.0)
            e1 = s1 + (0.03 if s1 >= a1 - 1e-6 else 0.0)
            dk.wbox(b.bm, side, pos, e0, e1, z1, z1 + 0.07, 0.0, proud + 0.03, DARK, c=0.012, lod=b.lod)


def plinth_ring(b, x0, x1, y0, y1, z0, z1, tag=ROUGHCAST, gaps=None, proud=PLINTH_PROUD, sides=SIDES):
    gaps = gaps or {}
    e = proud
    spans = {"front": (y0, x0 - e, x1 + e), "back": (y1, x0 - e, x1 + e),
             "left": (x0, y0 - e, y1 + e), "right": (x1, y0 - e, y1 + e)}
    for side in sides:
        pos, a0, a1 = spans[side]
        plinth(b, side, pos, a0, a1, z0, z1, tag, gaps.get(side, ()), proud)


def storey(b, x0, x1, y0, y1, z0, z1, openings, tag=PLANKS, tops=None, sides=SIDES):
    """The four walls of a storey with their openings {side: [(centre, width, bottom, top)]}; `tops` lifts a
    side's top (a wall running up under the roof)."""
    tops = tops or {}
    for side, pos, a0, a1 in (("front", y0, x0, x1), ("back", y1, x0, x1), ("left", x0, y0, y1),
                              ("right", x1, y0, y1)):
        if side in sides:
            dk.wall(b.bm, side, pos, a0, a1, z0, tops.get(side, z1), openings.get(side, []), tag, step=b.grid_step,
                    lod=b.lod)


def floor(b, x0, x1, y0, y1, z, tag=DARK):
    """The underside of the building (seen on poles)."""
    dk._poly(b.bm, [(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], tag, Vector((0, 0, -1)))


def corners(b, x0, x1, y0, y1, z0, z1, width=0.18, proud=0.04):
    """Corner boards: 18 cm wide, 4 cm proud on both faces of each corner, bevel 1 cm (LOD0 only)."""
    if not b.detail:
        return
    for cx, sx in ((x0, -1), (x1, 1)):
        for cy, sy in ((y0, -1), (y1, 1)):
            dk.cbox(b.bm, (cx - sx * width, cy - sy * width, z0), (cx + sx * proud, cy + sy * proud, z1), DARK, c=0.01)


def band(b, x0, x1, y0, y1, z, h=0.16, proud=0.04, tag=DARK):
    """A floor band round the building (16 cm, 4 cm proud): a ring without top and bottom."""
    dk.gbox(b.bm, (x0 - proud, y0 - proud, z), (x1 + proud, y1 + proud, z + h), tag, step=None, skip=("+z", "-z"))


# --- windows and doors ------------------------------------------------------------------------------------------


def window(b, side, pos, a, sill, w=1.1, h=1.3, shutters=True, flower=False, seed=0, roll_profile=None):
    """dk.window in an opening `storey` cut, a thin roof-slot plate on the sill (Moderate snow), the sill's snow
    roll and on LOD0 an optional flower box with its roll (§8.5, §8.6)."""
    p0, p1 = dk.window(b.bm, side, pos, a, sill, w=w, h=h, shutters=shutters, lod=b.lod)
    l, r, z = a - w / 2 - 0.12, a + w / 2 + 0.12, sill + 0.003
    dk._poly(b.bm, [P(side, pos, l, z, -0.04), P(side, pos, r, z, -0.04), P(side, pos, r, z, 0.09),
                    P(side, pos, l, z, 0.09)], DARK_TOP, UP)
    b.roll(p0, p1, 0.16, 0.09, profile=roll_profile)
    if flower and b.detail:
        length = w + 0.1
        dk.props.flower_box(b.bm, P(side, pos, a, sill - 0.3, 0.1), ROT[side], length=length, seed=seed)
        b.roll(P(side, pos, a - length / 2 + 0.03, sill - 0.08, 0.21), P(side, pos, a + length / 2 - 0.03, sill - 0.08, 0.21),
               0.24, 0.08)


POOL_R = 1.25   # light pool radius under a lantern (2.5 m across; game-art-detail-night-look D5)


def door(b, side, pos, a, z0, w=1.0, h=2.1, ground=0.0, canopy=True, lamp=1, number=True, mat=True, step=True,
         step_tag=DECK, gap=True, pool=True):
    """An entrance per §8.6: dk.door in an opening `storey` cut, a 16 cm step, a canopy on two knee braces, a lantern
    on the `lamp` side (+1 / -1, 0 none), a house number on the other side and a door mat. `ground` is the level
    the step stands on. The lantern (all LODs) is an entrance light with a light pool on `ground` under it (LOD0,
    `pool`; game-art-detail-night-look D4, D5)."""
    dk.door(b.bm, side, pos, a, z0, w=w, h=h, lod=b.lod)
    l, r = a - w / 2, a + w / 2
    mat_z = z0
    if step and z0 - ground > 0.05:
        top = z0 - 0.15 if z0 - ground > 0.25 else z0
        lo = ground if z0 - ground > 0.25 else z0 - 0.16
        dk.wbox(b.bm, side, pos, l - 0.2, r + 0.2, lo, top, 0.0, 0.45, step_tag, c=0.01, lod=b.lod,
                over={"+z": step_tag + (True,)})
        mat_z = top if top < z0 else z0
    if canopy:
        zc = z0 + h + 0.22
        dk.wbox(b.bm, side, pos, l - 0.35, r + 0.35, zc, zc + 0.1, 0.0, 0.9, DARK, c=0.012, lod=b.lod,
                over={"+z": SLATE_TOP})
        if b.detail:
            for s in (l - 0.25, r + 0.25):
                dk.beam(b.bm, P(side, pos, s, zc - 0.55, 0.0), P(side, pos, s, zc, 0.7), 0.07, 0.07, DARK)
        b.roll(P(side, pos, l - 0.3, zc + 0.1, 0.45), P(side, pos, r + 0.3, zc + 0.1, 0.45), 0.8, 0.15)
    if lamp:
        la = a + lamp * (w / 2 + 0.35)
        seed = dk.lantern(b.bm, side, pos, la, z=z0 + 1.85, lod=b.lod)
        if pool:
            dk.light_pool(b.bm, P(side, pos, la, ground, 1.1), POOL_R, seed, lod=b.lod)
    if b.detail:
        if number:
            s = -lamp if lamp else 1
            dk.props.house_number(b.bm, P(side, pos, a + s * (w / 2 + 0.3), z0 + 1.8, 0.0), ROT[side])
        if mat:
            dk.props.door_mat(b.bm, P(side, pos, a, mat_z + 0.002, 0.3), ROT[side])
    if gap:
        b.gap(side, l - 0.7, r + 0.7)


# --- railings, balconies, veranda ----------------------------------------------------------------------------------


def _prism(bm, origin, ex, ey, pts, thick, tag):
    """A flat board: the outline `pts` (u along ex, v along ey) extruded `thick` m across."""
    n = ex.cross(ey).normalized()
    area = sum(pts[i][0] * pts[(i + 1) % len(pts)][1] - pts[(i + 1) % len(pts)][0] * pts[i][1] for i in range(len(pts)))
    sgn = 1.0 if area > 0 else -1.0
    front = [bm.verts.new(origin + ex * u + ey * v + n * (thick / 2)) for u, v in pts]
    back = [bm.verts.new(origin + ex * u + ey * v - n * (thick / 2)) for u, v in pts]
    dk._face(bm, front, tag, n)
    dk._face(bm, back, tag, -n)
    k = len(pts)
    for i in range(k):
        j = (i + 1) % k
        du, dv = pts[j][0] - pts[i][0], pts[j][1] - pts[i][1]
        dk._face(bm, [front[i], front[j], back[j], back[i]], tag, (ex * dv - ey * du) * sgn)


def carved_profile(w, h):
    """The outline of a carved balcony board (Luxurious): a waisted board; butted side by side the waists cut the
    classic row of diamond openings into the railing."""
    q = w / 2
    return [(-q, 0.0), (q, 0.0), (q * 0.45, 0.5 * h), (q, h), (-q, h), (-q * 0.45, 0.5 * h)]


def railing(b, p0, p1, height=1.0, carved=False, spacing=None, posts=True):
    """A railing from p0 to p1 (bottom line, may slope): vertical boards (10 cm every 15 cm) or carved boards
    (16 cm, butted every 18 cm), a bottom rail and a capping rail with its snow roll; LOD1 a flat panel."""
    p0, p1 = Vector(p0), Vector(p1)
    d = p1 - p0
    flat = Vector((d.x, d.y, 0.0))
    if flat.length < 0.2:
        return
    ex = flat.normalized()
    top0, top1 = p0 + UP * height, p1 + UP * height
    dk.beam(b.bm, top0 + UP * 0.025, top1 + UP * 0.025, 0.09, 0.05, DARK)
    b.roll(top0 + UP * 0.05, top1 + UP * 0.05, 0.16, 0.15, lod1=True)
    if not b.detail:
        dk.beam(b.bm, p0 + UP * (height / 2 + 0.03), p1 + UP * (height / 2 + 0.03), 0.03, height - 0.06,
                BOARD if not carved else DARK)
        return
    dk.beam(b.bm, p0 + UP * 0.06, p1 + UP * 0.06, 0.05, 0.06, DARK)
    if spacing is None:
        spacing = b.carved_spacing if carved else b.board_spacing
    n = max(1, int(flat.length / spacing))
    for i in range(n):
        t = (i + 0.5) / n
        c = p0 + d * t + UP * 0.09
        hh = height - 0.09
        if carved:
            _prism(b.bm, c, ex, UP, carved_profile(flat.length / n, hh), 0.025, BOARD)
        else:
            dk.beam(b.bm, c, c + UP * hh, 0.025, 0.1, BOARD, up=ex)
    if posts:
        for p in (p0, p1):
            dk.gbox(b.bm, p - Vector((0.05, 0.05, 0.0)), p + Vector((0.05, 0.05, height)), DARK, step=None)


def _clear_of(a, clear, lo, hi):
    """`a` moved to the nearest edge of the `clear` span it falls in (None when no free edge lies within lo..hi)."""
    hit = [(c0, c1) for c0, c1 in clear if c0 < a < c1]
    if not hit:
        return a
    edges = sorted((e for c in hit for e in c), key=lambda e: abs(e - a))
    for e in edges:
        if lo <= e <= hi and not any(c0 < e < c1 for c0, c1 in clear):
            return e
    return None


def balcony(b, side, pos, a0, a1, z, depth=1.2, carved=False, braces=True, height=1.0, clear=()):
    """A cantilevered balcony on a wall: slab 20 cm with a deck top in the roof slot, knee braces under it (LOD0,
    moved out of the `clear` spans (a0, a1) of the doors and windows below), railings on three sides."""
    dk.wbox(b.bm, side, pos, a0, a1, z - 0.2, z, 0.0, depth, DECK, c=0.015, lod=b.lod, over={"+z": DECK_TOP})
    if b.detail and braces:
        n = max(2, round((a1 - a0) / 2.4) + 1)
        placed = []
        for i in range(n):
            a = a0 + 0.2 + (a1 - a0 - 0.4) * i / (n - 1)
            a = _clear_of(a, clear, a0 + 0.2, a1 - 0.2)
            if a is None or any(abs(a - q) < 0.5 for q in placed):
                continue
            placed.append(a)
            dk.beam(b.bm, P(side, pos, a, z - 0.85, 0.0), P(side, pos, a, z - 0.2, depth * 0.7), 0.1, 0.1, DARK)
    e = depth - 0.06
    railing(b, P(side, pos, a0 + 0.06, z, e), P(side, pos, a1 - 0.06, z, e), height, carved)
    for a in (a0 + 0.06, a1 - 0.06):
        railing(b, P(side, pos, a, z, 0.05), P(side, pos, a, z, e - 0.05), height, carved, posts=False)


def veranda(b, x0, x1, y_out, y_wall, z_ground, eave, carved=False, posts=(), opening=None):
    """The covered veranda along the front (§8.6): deck from z_ground (30 cm), posts 18 x 18 at the front edge
    carrying a beam under the eave, knee braces 0.62 m (LOD0), railings 0.72 m between the posts with an opening
    (a0, a1) for the entry step, and side railings back to the wall."""
    zd = z_ground + 0.3
    dk.gbox(b.bm, (x0, y_out, z_ground), (x1, y_wall, zd), DECK, step=1.0 if b.detail else None,
            over={"+z": DECK_TOP}, skip=("-z",))
    yp = y_out + 0.12
    for x in posts:
        dk.cbox(b.bm, (x - 0.09, yp - 0.09, zd), (x + 0.09, yp + 0.09, eave - 0.2), DARK, c=0.02, lod=b.lod)
        if b.detail:
            for s in (-1, 1):
                if x0 + 0.5 < x + s * 0.6 < x1 - 0.5:
                    dk.beam(b.bm, (x + s * 0.09, yp, eave - 0.62), (x + s * 0.62, yp, eave - 0.2), 0.09, 0.09, DARK)
    dk.cbox(b.bm, (x0, yp - 0.1, eave - 0.2), (x1, yp + 0.1, eave + 0.02), DARK, c=0.02, lod=b.lod)
    ps = sorted(posts)
    for xa, xb in zip(ps, ps[1:]):
        segs = [(xa + 0.09, xb - 0.09)]
        if opening and xa < opening[0] and opening[1] < xb:
            segs = [(xa + 0.09, opening[0]), (opening[1], xb - 0.09)]
        for s0, s1 in segs:
            if s1 - s0 > 0.3:
                railing(b, (s0, yp, zd), (s1, yp, zd), 0.72, carved, posts=False)
    for x in (ps[0], ps[-1]):
        railing(b, (x, yp + 0.09, zd), (x, y_wall - 0.05, zd), 0.72, carved, posts=False)
    if opening:
        a0, a1 = opening
        dk.cbox(b.bm, (a0, y_out - 0.4, z_ground), (a1, y_out, z_ground + 0.15), DECK, c=0.01, lod=b.lod,
                over={"+z": DECK_TOP})
        b.gap("front", a0 - 0.5, a1 + 0.5)


# --- roof ---------------------------------------------------------------------------------------------------------


def roof(b, cx, cy, length, span, eave_z, along="x", pitch=PITCH, over_side=OVERHANG, over_gable=OVERHANG,
         rafters=True, gutters=True, downpipes=True, purlins=True, icicles=True, cap=True, banks=True, seed=0,
         rafter_step=1.0, gable_ends=(True, True), metal=None):
    """A gable roof per §8.6 centred on (cx, cy) with its ridge along `along`: two 22 cm slabs with `slate` shingles
    on top (roof slot), a plank soffit and `timber-dark` fascia and barge boards; a ridge cap 32 x 8 cm; on LOD0
    rafter ends (12 x 16 cm about every metre), purlin ends at the gables, `steel` gutters and downpipes; the Heavy
    cap (dk.roof_cap), icicles under both eaves and the bank lines of the two eave sides. Returns the ridge height
    (wall top at the ridge). `metal` tags gutters and downpipes (default `steel`; Luxurious passes copper)."""
    metal = metal or STEEL
    t = math.tan(math.radians(pitch))
    c, s = math.cos(math.radians(pitch)), math.sin(math.radians(pitch))
    half = span / 2 + over_side
    ridge = eave_z + span / 2 * t
    lo = eave_z - over_side * t                      # wall line extended to the eave edge
    L = length / 2 + over_gable

    def p(a, sv, z):
        return Vector((cx + a, cy + sv, z)) if along == "x" else Vector((cx + sv, cy + a, z))

    ax = Vector((1, 0, 0)) if along == "x" else Vector((0, 1, 0))
    for sgn in (-1, 1):
        if along == "x":
            normal, upslope = Vector((0, sgn * s, c)), Vector((0, -sgn * c, s))
        else:
            normal, upslope = Vector((sgn * s, 0, c)), Vector((-sgn * c, 0, s))
        centre = (p(0, sgn * half, lo + ROOF_T / 2) + p(0, 0, ridge + ROOF_T / 2)) / 2
        dk._obox(b.bm, centre, (ax, upslope, normal), (L, half / c / 2, ROOF_T / 2), SOFFIT,
                 over={"+z": SHINGLE, "+y": DARK, "-y": DARK, "+x": DARK, "-x": DARK},
                 step=2.0 if b.detail else None)
    rz = ridge + ROOF_T / c
    dk._obox(b.bm, p(0, 0, rz), (ax, Vector((0, 0, 1)).cross(ax), Vector((0, 0, 1))), (L, 0.16, 0.05), DARK,
             c=0.01 if b.detail else 0.0)
    eaves = []
    for sgn in (-1, 1):
        e0, e1 = p(-L, sgn * half, lo), p(L, sgn * half, lo)
        eaves.append((sgn, e0, e1))
    if b.detail and rafters:
        n = max(2, round(length / rafter_step))
        for i in range(n + 1):
            a = -length / 2 + length * i / n
            for sgn in (-1, 1):
                w0 = p(a, sgn * span / 2, eave_z - 0.1)
                w1 = p(a, sgn * (half - 0.04), lo - 0.1 + 0.04 * t)
                dk.beam(b.bm, w0, w1, 0.12, 0.16, DARK)
    if b.detail and purlins:
        for end, enabled in zip((-1, 1), gable_ends):
            if not enabled:
                continue
            for sv in (0.0, -span / 4, span / 4):
                z = eave_z + (span / 2 - abs(sv)) * t - 0.12
                dk.beam(b.bm, p(end * length / 2, sv, z), p(end * (L - 0.05), sv, z), 0.14, 0.2, DARK)
    if b.detail and gutters:
        gz = lo - 0.1
        for sgn, e0, e1 in eaves:
            dk.tube(b.bm, [p(-L, sgn * (half + 0.07), gz), p(L, sgn * (half + 0.07), gz)], 0.065, metal)
            if downpipes:
                for end in (-1, 1):
                    # outlet just past the gable, a swan neck back to the corner, then straight down tight against
                    # the corner board (9 cm off both wall planes) on two brackets, into the plinth / cornice
                    off = 0.09
                    a_wall = end * (length / 2 + off)
                    s_gut, s_wall = sgn * (half + 0.07), sgn * (span / 2 + off)
                    dk.tube(b.bm, [p(a_wall, s_gut, gz), p(a_wall, s_gut, gz - 0.2), p(a_wall, s_wall, gz - 0.6),
                                   p(a_wall, s_wall, 0.1)], 0.045, metal)
                    for f in (1 / 3, 2 / 3):
                        z = 0.1 + (gz - 0.7) * f
                        # a 6 x 6 x 4 cm clip from the corner board's outer edge to the pipe
                        dk.cbox(b.bm, p(end * (length / 2 + 0.03), sgn * (span / 2 + 0.03), z),
                                p(a_wall, s_wall, z + 0.04), metal, c=0.0, skip=("-z",))
    if cap:
        dk.roof_cap(b.bm, cx, cy, length, span, eave_z, along=along, pitch=pitch, over_side=over_side,
                    over_gable=over_gable, thick=ROOF_T, seed=seed, lod=b.lod)
    if b.detail and icicles:
        for sgn, e0, e1 in eaves:
            q0, q1 = e0 - UP * 0.04, e1 - UP * 0.04
            if b.icicle_share >= 1.0:
                dk.icicles(b.bm, q0, q1, seed=seed * 7 + (sgn > 0), lod=b.lod)
                continue
            # thinned: icicles on alternate runs of 2 m, `icicle_share` of the length
            n = max(1, round((q1 - q0).length / 2.0))
            for i in range(n):
                s0, s1 = i / n, (i + b.icicle_share * 2 if i % 2 == 0 else i) / n
                if s1 > s0:
                    dk.icicles(b.bm, q0.lerp(q1, s0), q0.lerp(q1, min(1.0, s1)), seed=seed * 7 + i + (sgn > 0) * 31,
                               lod=b.lod)
    if banks:
        for sgn, e0, e1 in eaves:
            side = ("front" if sgn < 0 else "back") if along == "x" else ("left" if sgn < 0 else "right")
            off = (p(0, sgn * (half + 0.45), 0) - p(0, sgn * half, 0))
            q0, q1 = Vector((e0.x, e0.y, 0)) + off, Vector((e1.x, e1.y, 0)) + off
            b.bank_lines[side] = (q0, q1, 2.4, 0.45)
    return ridge


def gable(b, side, pos, a0, a1, eave, pitch=PITCH, window=(0.9, 0.9), sill=0.45, centre=0.0, extra=(),
          tag=GABLE):
    """The gable triangle above the eave on a wall (`timber-light` vertical boards) with a small window."""
    t = math.tan(math.radians(pitch))
    mid, halfspan = (a0 + a1) / 2, (a1 - a0) / 2
    ridge = eave + halfspan * t
    openings = list(extra)
    if window:
        w, h = window
        openings.append((centre, w, eave + sill, eave + sill + h))
    dk.wall(b.bm, side, pos, a0, a1, eave, ridge, openings, tag, limit=lambda a: eave + (halfspan - abs(a - mid)) * t,
            lod=b.lod)
    if window:
        w, h = window
        dk.window(b.bm, side, pos, centre, eave + sill, w=w, h=h, shutters=False, lod=b.lod)
    return ridge


def chimney(b, x, y, z0, ridge):
    """A 60 x 60 cm plaster stack 0.9 m above the ridge (§8.6) with a slate cap plate on four stone corner posts and a
    top plate; its cap carries a 50 x 12 cm snow roll."""
    top = ridge + ROOF_T + 0.9
    dk.gbox(b.bm, (x - 0.3, y - 0.3, z0), (x + 0.3, y + 0.3, top), CHIMNEY, step=0.6 if b.detail else None,
            skip=("-z",))
    dk.cbox(b.bm, (x - 0.36, y - 0.36, top), (x + 0.36, y + 0.36, top + 0.06), ("slate", "plain"), c=0.01, lod=b.lod,
            over={"+z": SLATE_TOP})
    if b.detail:
        for sx in (-1, 1):
            for sy in (-1, 1):
                dk.gbox(b.bm, (x + sx * 0.24 - 0.05, y + sy * 0.24 - 0.05, top + 0.06),
                        (x + sx * 0.24 + 0.05, y + sy * 0.24 + 0.05, top + 0.26), ("stone", "plain"), step=None)
        dk.cbox(b.bm, (x - 0.33, y - 0.33, top + 0.26), (x + 0.33, y + 0.33, top + 0.32), ("slate", "plain"), c=0.01,
                over={"+z": SLATE_TOP})
    z = top + (0.32 if b.detail else 0.06)
    b.roll((x - 0.25, y, z), (x + 0.25, y, z), 0.5, 0.12)


# --- Luxurious ----------------------------------------------------------------------------------------------------


def garage_door(b, side, pos, a, w=3.0, h=2.45):
    """A panelled garage door recessed 15 cm into the stone level: `planks_v` leaf, 3 x 3 raised panels, a lintel."""
    l, r = a - w / 2, a + w / 2
    out = dk.OUT[side]
    dk._poly(b.bm, [P(side, pos, l, 0.0, -0.15), P(side, pos, r, 0.0, -0.15), P(side, pos, r, h, -0.15),
                    P(side, pos, l, h, -0.15)], GARAGE_LEAF, out)
    dk.wbox(b.bm, side, pos, l - 0.12, r + 0.12, h, h + 0.22, 0.0, 0.05, LEDGE, c=0.01, lod=b.lod)
    if b.detail:
        cols, rows = 3, 3
        pw, ph = (w - 0.2) / cols, (h - 0.2) / rows
        for i in range(cols):
            for j in range(rows):
                a0 = l + 0.1 + i * pw + 0.05
                z0 = 0.1 + j * ph + 0.06
                dk.wbox(b.bm, side, pos, a0, a0 + pw - 0.1, z0, z0 + ph - 0.12, -0.15, -0.12, GARAGE_LEAF)
    b.gap(side, l - 0.4, r + 0.4)


def garage_level(b, W, D, doors, window_sides=("left", "right")):
    """The 3 m cut-stone garage level of a Luxurious design: walls with real openings, `doors` panelled garage doors
    in the front, two small windows on each of `window_sides`, quoins at the corners (LOD0) and a stone cornice whose
    top takes snow."""
    x0, x1, y0, y1 = -W / 2, W / 2, -D / 2, D / 2
    xs = [0.0] if doors == 1 else [-W / 4 - 0.2, W / 4 + 0.2]
    gw, gh = 3.0, 2.45
    openings = {"front": [(x, gw, 0.0, gh) for x in xs]}
    wins = [(-D / 6, 0.7, 1.6, 0.6), (D / 6, 0.7, 1.6, 0.6)]
    for side in window_sides:
        openings[side] = [(a, w, s, s + h) for a, w, s, h in wins]
    storey(b, x0, x1, y0, y1, 0.0, LEVEL_H - 0.2, openings, CUT_STONE)
    for x in xs:
        garage_door(b, "front", y0, x, gw, gh)
    for side, pos in (("left", x0), ("right", x1)):
        if side not in window_sides:
            continue
        for a, w, s, h in wins:
            window(b, side, pos, a, s, w=w, h=h, shutters=False)
    # cornice: 20 cm, 15 cm proud, top in the roof slot
    dk.cbox(b.bm, (x0 - 0.15, y0 - 0.15, LEVEL_H - 0.2), (x1 + 0.15, y1 + 0.15, LEVEL_H), LEDGE, c=0.015, lod=b.lod,
            over={"+z": STONE_TOP}, skip=("-z",))
    if b.detail:
        for cx, sx in ((x0, -1), (x1, 1)):
            for cy, sy in ((y0, -1), (y1, 1)):
                for k in range(3):
                    z = 0.15 + k * 0.9
                    lx, ly = (0.55, 0.3) if k % 2 == 0 else (0.3, 0.55)
                    dk.cbox(b.bm, (cx - sx * lx, cy - sy * 0.0, z), (cx + sx * 0.04, cy + sy * 0.04, z + 0.6), QUOIN,
                            c=0.0)
                    dk.cbox(b.bm, (cx - sx * 0.0, cy - sy * ly, z), (cx + sx * 0.04, cy + sy * 0.04, z + 0.6), QUOIN,
                            c=0.0)
    return xs


def name_board(b, side, pos, a, z, length=1.6):
    """The name board of a Luxurious house: a dark board on two brackets with a brass plate (LOD0)."""
    if not b.detail:
        return
    dk.wbox(b.bm, side, pos, a - length / 2, a + length / 2, z, z + 0.34, 0.02, 0.07, NAME_BOARD, c=0.01)
    dk.wbox(b.bm, side, pos, a - length / 2 + 0.12, a + length / 2 - 0.12, z + 0.07, z + 0.27, 0.07, 0.08, PLAQUE)


def side_stair(b, side, wall_x, D, top_z, carved=True):
    """Exterior stone stair along a side wall from the front corner up to a landing at `top_z`, with a stringer, posts
    and railings (carved boards on Luxurious). Returns the landing centre along Y (where the side door goes)."""
    out = 1.0 if side == "right" else -1.0
    width, landing, run = 1.1, 1.4, 0.27
    steps = max(8, int(round(top_z / 0.19)))
    rise = top_z / steps
    y_start = -D / 2 + 0.2
    x0, x1 = sorted((wall_x, wall_x + out * width))
    xo = x1 if out > 0 else x0
    y_land = y_start + steps * run
    if b.detail:
        for k in range(steps):
            y, z = y_start + k * run, (k + 1) * rise
            dk.cbox(b.bm, (x0, y, z - 0.1), (x1, y + run + 0.03, z), ("stone", "plain"), c=0.0,
                    over={"+z": ("stone", "plain", True)})
    else:
        dk._obox(b.bm, ((x0 + x1) / 2, (y_start + y_land) / 2, top_z / 2),
                 ((1, 0, 0), Vector((0, steps * run, top_z)).normalized(), Vector((0, -top_z, steps * run)).normalized()),
                 (width / 2, math.hypot(steps * run, top_z) / 2, 0.12), ("stone", "plain"))
    dk.cbox(b.bm, (x0, y_land, top_z - 0.25), (x1, y_land + landing, top_z), ("stone", "plain"), c=0.015, lod=b.lod,
            over={"+z": ("stone", "plain", True)})
    dk.beam(b.bm, (xo, y_start, 0.12), (xo, y_land, top_z - 0.15), 0.16, 0.3, DARK)
    dk.gbox(b.bm, (xo - 0.12, y_land + landing - 0.24, 0), (xo + 0.12, y_land + landing, top_z - 0.25), ("stone", "plain"),
            step=None, skip=("-z",))
    xr = xo - out * 0.05
    railing(b, (xr, y_start + 0.05, rise), (xr, y_land, top_z), 0.95, carved)
    railing(b, (xr, y_land, top_z), (xr, y_land + landing - 0.05, top_z), 0.95, carved)
    b.gap(side, y_start - 0.5, y_land + landing + 0.5)
    return y_land + landing / 2


# --- props --------------------------------------------------------------------------------------------------------


def prop(b, kind, side, pos, a, z=0.0, d=0.15, **kw):
    """A dk.props prop with its back against a wall side (LOD0 only; within 1.5 m of the wall)."""
    if not b.detail:
        return None
    return getattr(dk.props, kind)(b.bm, P(side, pos, a, z, d), ROT[side], **kw)


def firewood(b, side, pos, a, z=0.0, d=0.15, length=1.6):
    if not b.detail:
        return
    res = dk.props.firewood(b.bm, P(side, pos, a, z, d), ROT[side], length=length, depth=0.5)
    if isinstance(res, tuple) and len(res) == 2 and isinstance(res[1], tuple):
        p0, p1 = res[1]
        b.roll(p0, p1, 0.6, 0.14)


# --- Heavy snow ---------------------------------------------------------------------------------------------------


def snow(b, gable_banks=True, bank_sides=SIDES, footprint=None):
    """Adds the recorded rolls to the body (snow faces; split into the cap) and returns one bank bmesh per side
    ({side: bmesh}, LOD0 only): the eave sides' banks from roof(), the gable sides' lower banks along the plinth
    when `gable_banks` (footprint = (x0, x1, y0, y1) of the walls)."""
    for p0, p1, w, h, lod in b.rolls:
        dk.snow_roll(b.bm, p0, p1, width=w, height=h, lod=lod)
    banks = {}
    if not b.detail:
        return banks
    lines = dict(b.bank_lines)
    if gable_banks and footprint:
        x0, x1, y0, y1 = footprint
        g = 0.75
        cand = {"front": ((x0 - 0.6, y0 - g, 0), (x1 + 0.6, y0 - g, 0)), "back": ((x0 - 0.6, y1 + g, 0), (x1 + 0.6, y1 + g, 0)),
                "left": ((x0 - g, y0 - 0.6, 0), (x0 - g, y1 + 0.6, 0)), "right": ((x1 + g, y0 - 0.6, 0), (x1 + g, y1 + 0.6, 0))}
        for side, (q0, q1) in cand.items():
            if side not in lines:
                lines[side] = (Vector(q0), Vector(q1), 1.3, 0.3)
    for i, side in enumerate(SIDES):
        if side not in lines or side not in bank_sides:
            continue
        q0, q1, w, h = lines[side]
        a_of = (lambda v: v.x) if side in ("front", "back") else (lambda v: v.y)
        a0 = a_of(q0)
        direction = 1.0 if a_of(q1) >= a0 else -1.0
        gaps = [((g0 - a0) * direction, (g1 - a0) * direction) for g0, g1 in b.gaps[side]]
        gaps = [(min(g), max(g)) for g in gaps]
        bm = dk.new_bmesh()
        dk.bank(bm, q0, q1, width=w, height=h, gaps=gaps, seed=11 + i, lod=b.lod)
        banks[side] = bm
    return banks
