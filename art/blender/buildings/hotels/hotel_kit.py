"""Hotel kit (assets-hotel-assets design §3, game-art-detail-hotels): the modular pieces every hotel is assembled from.

Run inside Blender with art/blender, art/blender/buildings and art/blender/buildings/hotels on sys.path.

Frame (Blender, exported as is, like the tow kit): 1 unit = 1 m, Blender +X = Unity +X along the building to
the right, Blender +Y = Unity +Z = the FRONT, Z up. Each piece's pivot is its module's front-left joint corner at
the bottom of the piece; the module's depth (16 m) runs to -Y. The Unity assembler places pieces from
HotelGeometry (Mogul.Simulation.Accommodation.Hotels) with module position, yaw and story offset only.

Modules (all 16 m deep)
- Section            8 m, joints both sides
- EndCapLeft/Right   8 m, a joint on the inner side, a closed outer side wall and a hipped roof end
- EntranceStraight   12 m, joints both sides, main entrance in the ground floor
- EntranceAngled     a wedge: 12 m front, joint faces square to wings turned 15 deg (30 deg between them)

Pieces per module (game-art-detail-hotels design D2, D3, D5): Ground (4.5 m), Guest / GuestB / GuestC (3.2 m, one
story; A plain, B chairs and a table on a balcony, C a ski bag and towel over the rail, Luxurious C a lounger),
Roof (22 deg, ridge along the wing, 0.8 m eaves), SnowCap (the Heavy cap that matches Roof, with its lip and
icicles) and SnowBank (the Heavy banks at the foot of the walls and the snow rolls on the ground-floor sills).
LOD 0 of every piece; LOD 1 of Ground, Guest (one variant), Roof, SnowCap and SnowBank.

Every face is tagged through the shared detail kit (detail_kit.py): a palette swatch and a detail kind, the roof
flag on snow-collecting faces, and night tags on glazing, lanterns, canopy lamps, the name board and light pools.
mogul_blender.finish turns the tags into the palette UV, the `Detail` UV, the `AO` colour and the materials.

Seamless joints: every piece is built from the module's joint faces. A joint face is the plane through the
joint's front corner O along its back direction b (unit, in the XY plane). Wall lines, story bands, eaves,
gutters, ridge, snow-cap points and bank stations at a joint are all O + d * b at fixed d and heights, so two
neighbouring modules produce identical points there, also at the 15 deg joints of the Angled entrance. Walls are
cut at the same heights on every module (the window sill and head heights of the variant), so a joint edge has
the same vertices on both sides. Icicles and rafter ends are spaced from the joints, never on them.
"""
import math
import random

import bmesh
import bpy
from mathutils import Vector

import building_parts as bp
import detail_kit as dk
import detail_kit_props as props
import mogul_blender as mb

DEPTH = 16.0
GROUND_H = 4.5
GUEST_H = 3.2
PITCH = 22.0
EAVE = 0.8              # eave overhang, measured along the joint faces
ROOF_DZ = 0.25          # roof slab thickness (vertical)
CAP_DZ = 0.4            # Heavy cap thickness (vertical; design 0.3-0.5 m)
CAP_OVER = 0.25         # the cap reaches this far past the roof eave
TURN = 15.0             # each wing of an Angled hotel turns this far toward the front
REVEAL = 0.14           # window reveal depth
GLASS_D = -0.12         # glass plane behind the wall face
MODULES = ("EndCapLeft", "Section", "EntranceStraight", "EntranceAngled", "EndCapRight")
GUESTS = ("Guest", "GuestB", "GuestC")
PIECES = ("Ground", "Guest", "GuestB", "GuestC", "Roof", "SnowCap", "SnowBank")
LOD1_PIECES = ("Ground", "Guest", "Roof", "SnowCap", "SnowBank")
VARIANTS = ("Regular", "Luxurious")

T = math.tan(math.radians(PITCH))
UP, DOWN = Vector((0, 0, 1)), Vector((0, 0, -1))

GLASS = ("glass", "glass")
SNOW = dk.SNOW
ICE = dk.ICE
LIT = ("lit-warm", "lit")


def pieces(lod):
    return PIECES if lod == 0 else LOD1_PIECES


def v2(x, y):
    return Vector((x, y))


# --- module frames -------------------------------------------------------------------------------------------


class Frame:
    """A module in its piece frame: front corners, back directions at the joints, walls and roof outline."""

    def __init__(self, kind):
        self.kind = kind
        s, c = math.sin(math.radians(TURN)), math.cos(math.radians(TURN))
        straight = v2(0, -1)
        if kind == "EntranceAngled":
            self.width = 12.0
            self.bL, self.bR = v2(-s, -c), v2(s, -c)
            self.cos = c
        else:
            self.width = 12.0 if kind == "EntranceStraight" else 8.0
            self.bL = self.bR = straight
            self.cos = 1.0
        self.OL, self.OR = v2(0, 0), v2(self.width, 0)
        # Which ends are joints; end caps have a closed outer end.
        self.outer = "left" if kind == "EndCapLeft" else "right" if kind == "EndCapRight" else None
        self.entrance = kind.startswith("Entrance")
        self.seed = MODULES.index(kind) * 101

    def at(self, side, d):
        """The point d metres along the joint face on one side (negative d is in front of the front wall)."""
        return (self.OL + self.bL * d) if side == "L" else (self.OR + self.bR * d)

    def lerp(self, d, f):
        """The point a fraction f from the left to the right joint face, d metres along them."""
        return self.at("L", d).lerp(self.at("R", d), f)

    def walls(self):
        """[(name, a, b, outward n, end direction at a, end direction at b)]: wall lines from a to b. End
        directions point outward along the joint face (bands are mitred to it) or are None at a closed corner."""
        out = []
        jl = self.outer != "left"
        jr = self.outer != "right"
        out.append(("front", self.OL, self.OR, v2(0, 1), -self.bL if jl else None, -self.bR if jr else None))
        out.append(("back", self.at("L", DEPTH), self.at("R", DEPTH), v2(0, -1),
                    self.bL if jl else None, self.bR if jr else None))
        if self.outer == "right":
            out.append(("side", v2(self.width, 0), v2(self.width, -DEPTH), v2(1, 0), None, None))
        elif self.outer == "left":
            out.append(("side", v2(0, -DEPTH), v2(0, 0), v2(-1, 0), None, None))
        return out


# --- low-level geometry -----------------------------------------------------------------------------------------


def poly(bm, pts, tag, want):
    """One face through 3D points, turned to face `want`, tagged through the detail kit."""
    return dk._poly(bm, [Vector(p) for p in pts], tag, Vector(want))


class Wall:
    """A wall line from a to b with outward normal n. In detail-kit terms the hotel front (+Y out) is the kit's
    "back" side and the hotel back (-Y out) the kit's "front"; `A(s)` maps s along the wall to the kit's `a`."""

    def __init__(self, name, a, b, n, ea, eb):
        self.name, self.a, self.b, self.n = name, a, b, n
        self.length = (b - a).length
        self.u = (b - a) / self.length
        self.ea, self.eb = ea, eb
        if n.y > 0.5:
            self.side, self.pos = "back", a.y
        elif n.y < -0.5:
            self.side, self.pos = "front", a.y
        elif n.x > 0:
            self.side, self.pos = "right", a.x
        else:
            self.side, self.pos = "left", a.x

    def A(self, s):
        q = self.a + self.u * s
        return q.x if self.side in ("front", "back") else q.y

    def p(self, s, z, d=0.0):
        """A 3D point s along the wall, z up, d out of the wall."""
        q = self.a + self.u * s + self.n * d
        return Vector((q.x, q.y, z))

    def point(self, s, d, mitre):
        base = self.a + self.u * s
        end = self.ea if s <= 1e-6 else self.eb if s >= self.length - 1e-6 else None
        if mitre and end is not None and d != 0.0:
            # On the joint face at d along it: the very point the neighbouring module's band ends at.
            return base + end * d
        return base + self.n * d

    @property
    def n3(self):
        return Vector((self.n.x, self.n.y, 0.0))


def plate(bm, wall, s0, s1, z0, z1, d0, d1, tag, top=None, mitre=False, back=None, ends=True, caps=True):
    """A box on the outside of a wall: s along the wall, z up, d out from the wall plane. Mitred ends follow the
    joint faces (story bands). The face against the wall is left out unless the plate floats (d0 > 0); `ends`
    False leaves out the faces at s0 and s1 (or a pair of flags, one per end), `caps` False the top and bottom
    (pieces stacked per floor)."""
    with_back = back if back is not None else d0 > 1e-6
    e0, e1 = ends if isinstance(ends, tuple) else (ends, ends)
    p = {}
    for i, s in enumerate((s0, s1)):
        for j, d in enumerate((d0, d1)):
            q = wall.point(s, d, mitre)
            for k, z in enumerate((z0, z1)):
                p[i, j, k] = Vector((q.x, q.y, z))
    centre = sum(p.values(), Vector()) / 8
    quads = [([p[0, 1, 0], p[1, 1, 0], p[1, 1, 1], p[0, 1, 1]], tag)]                  # front
    if caps:
        quads.append(([p[0, 0, 1], p[1, 0, 1], p[1, 1, 1], p[0, 1, 1]], top or tag))   # top
        quads.append(([p[0, 0, 0], p[1, 0, 0], p[1, 1, 0], p[0, 1, 0]], tag))          # bottom
    if e0:
        quads.append(([p[0, 0, 0], p[0, 1, 0], p[0, 1, 1], p[0, 0, 1]], tag))          # end at s0
    if e1:
        quads.append(([p[1, 0, 0], p[1, 1, 0], p[1, 1, 1], p[1, 0, 1]], tag))          # end at s1
    if with_back:
        quads.append(([p[0, 0, 0], p[1, 0, 0], p[1, 0, 1], p[0, 0, 1]], tag))
    for pts, tg in quads:
        mid = sum(pts, Vector()) / 4
        poly(bm, pts, tg, mid - centre)


def flat(bm, wall, s0, s1, z0, z1, d, tag):
    """A single quad parallel to the wall (LOD1 walls and window strips)."""
    poly(bm, [wall.p(s0, z0, d), wall.p(s1, z0, d), wall.p(s1, z1, d), wall.p(s0, z1, d)], tag, wall.n3)


def hwall(bm, wall, z0, z1, openings, tag, zcuts=(), reveal=REVEAL, reveal_tag=None):
    """The wall face with real openings (s, w, bottom, top) and their reveals. The grid is cut only at the opening
    edges and at `zcuts`, so every module of a variant has the same vertices on its joint edges."""
    ss = sorted({0.0, wall.length, *[x for s, w, b, t in openings for x in (s - w / 2, s + w / 2)
                                     if 1e-6 < x < wall.length - 1e-6]})
    zs = sorted({z0, z1, *[z for z in zcuts if z0 < z < z1],
                 *[x for s, w, b, t in openings for x in (b, t) if z0 + 1e-6 < x < z1 - 1e-6]})
    verts = {}

    def vert(s, z):
        key = (round(s, 5), round(z, 5))
        if key not in verts:
            verts[key] = bm.verts.new(wall.p(s, z))
        return verts[key]

    out = wall.n3
    for s_a, s_b in zip(ss, ss[1:]):
        for z_a, z_b in zip(zs, zs[1:]):
            sm, zm = (s_a + s_b) / 2, (z_a + z_b) / 2
            if any(s - w / 2 < sm < s + w / 2 and b < zm < t for s, w, b, t in openings):
                continue
            dk._face(bm, [vert(s_a, z_a), vert(s_b, z_a), vert(s_b, z_b), vert(s_a, z_b)], tag, out)
    rtag = reveal_tag or tag
    along = Vector((wall.u.x, wall.u.y, 0.0))
    for s, w, b, t in openings:
        l, r = s - w / 2, s + w / 2
        poly(bm, [wall.p(l, b), wall.p(l, t), wall.p(l, t, -reveal), wall.p(l, b, -reveal)], rtag, along)
        poly(bm, [wall.p(r, b), wall.p(r, t), wall.p(r, t, -reveal), wall.p(r, b, -reveal)], rtag, -along)
        if b > z0 + 1e-6:
            poly(bm, [wall.p(l, b), wall.p(r, b), wall.p(r, b, -reveal), wall.p(l, b, -reveal)], rtag, UP)
        poly(bm, [wall.p(l, t), wall.p(r, t), wall.p(r, t, -reveal), wall.p(l, t, -reveal)], rtag, DOWN)


def glazing(bm, wall, s, b, t, w, st, ring=True, sill=True, mullion=True, transom=None):
    """The parts of a window or glazed door in an opening hwall cut: glass, a frame as one inset ring, a mullion,
    an optional transom bar and a sill. Returns the sill's top line (p0, p1) or None."""
    l, r = s - w / 2, s + w / 2
    out = wall.n3
    poly(bm, [wall.p(l, b, GLASS_D), wall.p(r, b, GLASS_D), wall.p(r, t, GLASS_D), wall.p(l, t, GLASS_D)], GLASS, out)
    fd, fw = -0.07, 0.07
    if ring:
        for a0, a1, za, zb in ((l, l + fw, b, t), (r - fw, r, b, t), (l + fw, r - fw, b, b + fw), (l + fw, r - fw, t - fw, t)):
            poly(bm, [wall.p(a0, za, fd), wall.p(a1, za, fd), wall.p(a1, zb, fd), wall.p(a0, zb, fd)], st["frame"], out)
    if mullion:
        poly(bm, [wall.p(s - 0.03, b, fd - 0.01), wall.p(s + 0.03, b, fd - 0.01), wall.p(s + 0.03, t, fd - 0.01),
                  wall.p(s - 0.03, t, fd - 0.01)], st["frame"], out)
    if transom is not None:
        poly(bm, [wall.p(l, transom - 0.03, fd - 0.01), wall.p(r, transom - 0.03, fd - 0.01),
                  wall.p(r, transom + 0.03, fd - 0.01), wall.p(l, transom + 0.03, fd - 0.01)], st["frame"], out)
    if sill:
        plate(bm, wall, l - 0.08, r + 0.08, b - 0.06, b, GLASS_D, 0.07, st["sill"], top=st["sill_top"], back=False)
        dm = (GLASS_D + 0.07) / 2
        return wall.p(l - 0.08, b, dm), wall.p(r + 0.08, b, dm)
    return None


def lod1_wall(bm, wall, z0, z1, openings, sill, head, tag, reveal_tag):
    """A LOD1 wall that keeps the recessed windows as geometry (look-and-feel §5, §7.5) on few triangles: the wall
    in three bands (below the sills, split only at openings that reach z0; between sill and head, split at every
    opening; above the heads, whole), every opening (s, w, bottom, top) a pane that leans back from the
    wall face at the bottom to GLASS_D at the head, closed by two triangular side reveals (4 triangles per opening;
    a full box recess with a sill reveal took 8 and put the guest pieces' LOD1 over 25 % of LOD0). No frame ring,
    mullion or sill; the recess is deepest under the head, where its shadow reads from the game camera above. Every
    opening runs from z0 or `sill` up to `head`, so each joint edge is cut at z0, sill, head and z1
    on every module of a variant."""
    def band(z_a, z_b, cuts):
        x = 0.0
        for l, r in sorted(cuts) + [(wall.length, wall.length)]:
            if l - x > 1e-6:
                flat(bm, wall, x, l, z_a, z_b, 0.0, tag)
            x = max(x, r)

    band(z0, sill, [(s - w / 2, s + w / 2) for s, w, b, t in openings if b <= z0 + 1e-6])
    band(sill, head, [(s - w / 2, s + w / 2) for s, w, b, t in openings])
    flat(bm, wall, 0.0, wall.length, head, z1, 0.0, tag)
    along = Vector((wall.u.x, wall.u.y, 0.0))
    for s, w, b, t in openings:
        l, r = s - w / 2, s + w / 2
        poly(bm, [wall.p(l, b), wall.p(r, b), wall.p(r, t, GLASS_D), wall.p(l, t, GLASS_D)], GLASS, wall.n3)
        poly(bm, [wall.p(l, b), wall.p(l, t), wall.p(l, t, GLASS_D)], reveal_tag, along)
        poly(bm, [wall.p(r, b), wall.p(r, t), wall.p(r, t, GLASS_D)], reveal_tag, -along)


# --- facade pieces ----------------------------------------------------------------------------------------------


STYLE = {
    "Regular": dict(ground=bp.PLASTER, plinth=bp.ROUGHCAST, guest=("timber-light", "planks_h"), band=bp.DARK,
                    frame=bp.DARK, cornice=bp.DARK, corner=("timber-dark", "planks_v"), sill=bp.DARK,
                    sill_top=bp.DARK, balcony_depth=1.1, fascia=bp.DARK, gutter=bp.STEEL, ridge=bp.SLATE_TOP,
                    slab=bp.DARK, deck=bp.DECK_TOP, panel=("timber", "planks_v"), rail=bp.DARK, rail_top=bp.DARK_TOP,
                    long_balcony=True,
                    shutter=("motor-green", "louvre"), window=(1.2, 0.85, 2.35), door=1.0, ground_window=(1.4, 0.9, 3.3)),
    "Luxurious": dict(ground=bp.CUT_STONE, plinth=("rock", "shingle"), guest=bp.PLASTER, band=("stone", "plain"),
                      frame=bp.DARK, cornice=("rock", "plain"), corner=bp.QUOIN, sill=("stone", "plain"),
                      sill_top=("stone", "plain"), balcony_depth=1.6, fascia=bp.COPPER, gutter=bp.COPPER,
                      ridge=bp.COPPER, slab=("stone", "plain"), deck=bp.DECK_TOP, panel=("timber-light", "planks_v"),
                      rail=("copper", "metal"), rail_top=("copper", "metal"), shutter=None, long_balcony=False,
                      window=(1.5, 0.6, 2.45), door=1.3, ground_window=(1.4, 0.9, 3.3)),
}


def window_spots(frame, wall):
    """Window centres along a wall: the 2 m grid from 1 m off the joints; evenly spread on the Angled entrance's
    longer back wall; four on an end cap's side wall."""
    if wall.name == "side":
        return [3.0, 7.0, 9.0, 13.0]
    if wall.name == "back" and frame.kind == "EntranceAngled":
        n = 10
        return [(i + 0.5) * wall.length / n for i in range(n)]
    return [1.0 + 2.0 * i for i in range(int(round(wall.length / 2.0)))]


def door_spots(frame, wall):
    """The balcony doors on the front only: one room (two bays) wide per front room, one wide one in the middle of
    an entrance; the windows within half a width of a spot become doors."""
    if wall.name != "front":
        return []
    if frame.entrance:
        return [(6.0, 2.4)]
    if frame.outer is not None:
        return [(4.0, 1.6)]
    return [(2.0, 1.6), (6.0, 1.6)]


CAP_BALCONY_GAP = 0.35   # a long balcony stops this far before an end cap's outer corner


def balcony_spans(frame, wall, st):
    """[(s0, s1)] of the balconies of a guest floor wall. Regular (look-and-feel §7.5): one long balcony per module
    from joint to joint, so neighbouring modules join into one balcony along the whole front, stopping
    CAP_BALCONY_GAP before an end cap's outer corner. Luxurious: one per front room, at the door spots."""
    if wall.name != "front":
        return []
    if not st["long_balcony"]:
        return [(c - h, c + h) for c, h in door_spots(frame, wall)]
    s0 = CAP_BALCONY_GAP if wall.ea is None else 0.0
    s1 = wall.length - (CAP_BALCONY_GAP if wall.eb is None else 0.0)
    return [(s0, s1)]


def guest_openings(frame, wall, st):
    """[(s, w, bottom, top, is_door)] of one guest floor wall: balcony doors at the door spots, windows elsewhere
    (on the Regular long balcony also behind its balustrade)."""
    ww, sill, head = st["window"]
    out = []
    doors = door_spots(frame, wall)
    for s in window_spots(frame, wall):
        door = any(abs(s - c) < h for c, h in doors)
        out.append((s, st["door"], 0.0, head, True) if door else (s, ww, sill, head, False))
    return out


def shutters(bm, wall, s, w, b, t, st):
    """Flat louvre shutters either side of every Regular window and balcony door, 0.34 m wide so the shutters of
    openings on the 2 m grid (0.8 m piers) never overlap, also across a joint. Left out on a window whose shutter would run into an
    end cap's corner board or downpipe (within 0.3 m of a closed corner)."""
    lo = 0.3 if wall.ea is None else 0.0
    hi = wall.length - (0.3 if wall.eb is None else 0.0)
    pair = ((s - w / 2 - 0.38, s - w / 2 - 0.04), (s + w / 2 + 0.04, s + w / 2 + 0.38))
    if pair[0][0] < lo - 1e-6 or pair[1][1] > hi + 1e-6:
        return
    for a0, a1 in pair:
        poly(bm, [wall.p(a0, b, 0.03), wall.p(a1, b, 0.03), wall.p(a1, t, 0.03), wall.p(a0, t, 0.03)], st["shutter"],
             wall.n3)


def balcony(bm, wall, s0, s1, variant, st, guest, with_props=True):
    """Slab with an edge, brackets, a solid balustrade with side returns and a capping rail (design D2), and the
    props of the Guest variant (design D3). At a joint the balcony ends open on the joint face (slab, balustrade
    and rail mitred to it, no side return), so it continues into the neighbouring module's balcony."""
    depth = st["balcony_depth"]
    j0 = s0 <= 1e-6 and wall.ea is not None
    j1 = s1 >= wall.length - 1e-6 and wall.eb is not None
    ends = (not j0, not j1)
    c = (s0 + s1) / 2
    plate(bm, wall, s0, s1, -0.15, 0.05, 0.0, depth, st["slab"], top=st["deck"], mitre=True, ends=ends)
    if s1 - s0 > 4.0:
        brackets = [2.0 + 4.0 * k - 0.04 for k in range(int(wall.length / 4.0) + 1)
                    if s0 + 0.3 < 2.0 + 4.0 * k < s1 - 0.3]
    else:
        brackets = [s0 + 0.25, s1 - 0.33]
    for e in brackets:
        plate(bm, wall, e, e + 0.08, -0.5, -0.15, 0.0, 0.55, st["slab"], caps=False)
    pd = depth - 0.05
    plate(bm, wall, s0, s1, 0.05, 0.95, pd, depth, st["panel"], caps=False, mitre=True, ends=ends)
    for s, sign, joint in ((s0, -1.0, j0), (s1, 1.0, j1)):
        if joint:
            continue
        along = Vector((wall.u.x, wall.u.y, 0.0)) * sign
        poly(bm, [wall.p(s, 0.05, 0.0), wall.p(s, 0.05, pd), wall.p(s, 0.95, pd), wall.p(s, 0.95, 0.0)], st["panel"], along)
    plate(bm, wall, s0 - (0.0 if j0 else 0.02), s1 + (0.0 if j1 else 0.02), 0.95, 1.02, pd - 0.03, depth + 0.02,
          st["rail"], top=st["rail_top"], back=True, mitre=True, ends=ends)
    if not with_props:
        return
    if guest == "GuestB":
        # Two chairs and a small table (design D3).
        seat, wood = ("timber", "plain"), ("timber-dark", "plain")
        for s in (c - 0.6, c + 0.6):
            plate(bm, wall, s - 0.22, s + 0.22, 0.05, 0.47, 0.35, 0.8, seat, back=True)
            poly(bm, [wall.p(s - 0.2, 0.47, 0.33), wall.p(s + 0.2, 0.47, 0.33), wall.p(s + 0.2, 0.92, 0.3),
                      wall.p(s - 0.2, 0.92, 0.3)], seat, wall.n3)
        plate(bm, wall, c - 0.05, c + 0.05, 0.05, 0.68, 0.6, 0.7, wood, back=True, caps=False)
        plate(bm, wall, c - 0.3, c + 0.3, 0.68, 0.72, 0.35, 0.95, wood, back=True)
    elif guest == "GuestC":
        if variant == "Luxurious":
            # A lounger along the balustrade: frame and cushion, the back raised.
            dk.cbox(bm, wall.p(c - 1.0, 0.05, pd - 0.75), wall.p(c + 0.5, 0.35, pd - 0.1), ("timber-dark", "plain"),
                    c=0.0, skip=("-z",))
            dk.cbox(bm, wall.p(c + 0.5, 0.05, pd - 0.75), wall.p(c + 0.85, 0.75, pd - 0.1), ("snow", "fabric"),
                    c=0.0, skip=("-z",))
        else:
            # A ski bag and a towel over the rail, in muted colours so they read as life, not as signal spots
            # (design review): a graphite bag and a bark-red towel.
            dk.cbox(bm, wall.p(c + 0.2, 0.45, depth - 0.02), wall.p(c + 0.5, 1.07, depth + 0.1), ("graphite", "fabric"),
                    c=0.0, skip=("-z",))
            dk.cbox(bm, wall.p(c - 0.8, 0.6, pd - 0.06), wall.p(c - 0.3, 1.04, depth + 0.05), ("bark-red", "fabric"),
                    c=0.0, skip=("-z",))


def corner_boards(bm, frame, wall, z0, z1, st, caps=False):
    """Corner boards (Regular) or quoins (Luxurious) at an end cap's outer corners, on the walls meeting there."""
    if frame.outer is None:
        return
    w = 0.22
    if wall.name == "side":
        plate(bm, wall, -0.04, w, z0, z1, 0.0, 0.04, st["corner"], caps=caps)
        plate(bm, wall, wall.length - w, wall.length + 0.04, z0, z1, 0.0, 0.04, st["corner"], caps=caps)
    elif (wall.ea is None) or (wall.eb is None):
        s0 = 0.0 if wall.ea is None else wall.length - w
        plate(bm, wall, s0, s0 + w, z0, z1, 0.0, 0.04, st["corner"], caps=caps)


def downpipes(bm, frame, wall, z0, z1, st):
    """Downpipes at an end cap's outer corners, front and back (stacked per floor; no caps)."""
    if frame.outer is None or wall.name == "side":
        return
    s = 0.35 if wall.ea is None else wall.length - 0.45
    plate(bm, wall, s, s + 0.1, z0, z1, 0.06, 0.16, st["gutter"], caps=False, back=False)


def guest_piece(frame, variant, lod, guest="Guest"):
    st = STYLE[variant]
    bm = dk.new_bmesh()
    ww, sill, head = st["window"]
    for wall in (Wall(*w) for w in frame.walls()):
        if lod == 0:
            ops = guest_openings(frame, wall, st)
            hwall(bm, wall, 0.0, GUEST_H, [(s, w, b, t) for s, w, b, t, _ in ops], st["guest"], zcuts=(sill, head),
                  reveal_tag=st["sill"])
            ext = 0.0 if wall.name != "side" else 0.04
            plate(bm, wall, -ext, wall.length + ext, GUEST_H - 0.2, GUEST_H, 0.0, 0.06, st["band"], mitre=True)
            for s, w, b, t, door in ops:
                detail = wall.name != "back"
                glazing(bm, wall, s, b, t, w, st, ring=detail, sill=not door, mullion=True)
                if st["shutter"]:     # every window and balcony door (design review)
                    shutters(bm, wall, s, w, b, t, st)
            for i, (s0, s1) in enumerate(balcony_spans(frame, wall, st)):
                # The GuestC props on one balcony per piece (design review).
                balcony(bm, wall, s0, s1, variant, st, guest, with_props=guest != "GuestC" or i == 0)
            corner_boards(bm, frame, wall, 0.0, GUEST_H, st)
            downpipes(bm, frame, wall, 0.0, GUEST_H, st)
        else:
            ops = guest_openings(frame, wall, st)
            lod1_wall(bm, wall, 0.0, GUEST_H, [(s, w, b, t) for s, w, b, t, _ in ops], sill, head, st["guest"],
                      st["sill"])
            for s0, s1 in balcony_spans(frame, wall, st):
                j0 = s0 <= 1e-6 and wall.ea is not None
                j1 = s1 >= wall.length - 1e-6 and wall.eb is not None
                plate(bm, wall, s0, s1, -0.15, 1.0, 0.0, st["balcony_depth"], st["slab"], top=st["deck"], mitre=True,
                      ends=(not j0, not j1))
    return bm


def ground_openings(frame, wall, variant, st):
    """[(s, w, bottom, top, kind)] of a ground-floor wall; kind "window", "wide" (Luxurious wellness glazing) or
    "door" (the main entrance)."""
    ww, sill, head = st["ground_window"]
    entrance = frame.entrance and wall.name == "front"
    lux_cap = variant == "Luxurious" and frame.outer is not None
    out = []
    if lux_cap and wall.name == "side":
        return [(2.7, 4.2, sill, head, "wide"), (8.0, 4.2, sill, head, "wide"),
                (13.3, 4.2, sill, head, "wide")]
    for s in window_spots(frame, wall):
        if entrance and 3.5 < s < 8.5:
            continue
        if lux_cap and wall.name == "front":
            outer_s = wall.length if frame.outer == "right" else 0.0
            if abs(s - outer_s) < 4.0:
                continue
        out.append((s, ww, sill, head, "window"))
    if lux_cap and wall.name == "front":
        out.append((6.0 if frame.outer == "right" else 2.0, 3.4, sill, head, "wide"))
    if entrance:
        out.append((6.0, 3.2 if variant == "Regular" else 5.0, 0.0, head, "door"))
    return out


def entrance_front(bm, wall, variant, st, lod):
    """The main entrance on the 12 m front of both entrance modules (identical, so it reads the same in both
    shapes): Regular a flat canopy on two posts over double glass doors and a luggage trolley; Luxurious a
    porte-cochere on stone columns over a revolving door flanked by glass, and a doorman's desk with a lectern
    lamp. Both: a name board with a lit strip, two lanterns with light pools, canopy lamps with light pools, a
    ski rack, a bench, a door mat and a step (design D4, D8)."""
    head = st["ground_window"][2]
    if lod > 0:
        plate(bm, wall, 3.0, 9.0, 3.45, 3.75, 0.0, 6.5 if variant == "Luxurious" else 2.8, st["band"], top=bp.DARK_TOP)
        for a in (2.4, 9.6):
            dk.lantern(bm, wall.side, wall.pos, wall.A(a), z=2.5, lod=1)
        return
    out = wall.n3
    # Step and door mat.
    plate(bm, wall, 3.8, 8.2, 0.0, 0.15, 0.0, 1.2, ("stone", "plain"), top=("stone", "plain", True))
    props.door_mat(bm, loc=wall.p(6.0, 0.15, 0.5), rot=math.pi)
    if variant == "Luxurious":
        # Glass front with a revolving door drum in the middle.
        glazing(bm, wall, 6.0, 0.0, head, 5.0, st, sill=False, mullion=False, transom=2.6)
        for s in (4.5, 7.5):
            poly(bm, [wall.p(s - 0.03, 0.0, -0.08), wall.p(s + 0.03, 0.0, -0.08), wall.p(s + 0.03, head, -0.08),
                      wall.p(s - 0.03, head, -0.08)], st["frame"], out)
        drum = wall.p(6.0, 0.0, 0.25)
        dk.tube(bm, [drum + Vector((0, 0, 0.15)), drum + Vector((0, 0, 2.6))], 1.0, GLASS, sides=8, caps=False)
        dk.tube(bm, [drum + Vector((0, 0, 2.6)), drum + Vector((0, 0, 2.85))], 1.06, ("copper", "metal"), sides=8)
        # Porte-cochere: a deep roof on stone columns, copper trim.
        plate(bm, wall, 2.0, 10.0, 3.9, 4.3, 0.0, 6.6, ("timber-dark", "planks_h"), top=bp.DARK_TOP)
        plate(bm, wall, 1.9, 10.1, 3.75, 4.45, 6.6, 6.72, ("copper", "metal"))
        for e in (1.9, 9.98):
            plate(bm, wall, e, e + 0.12, 3.75, 4.45, 0.0, 6.6, ("copper", "metal"))
        for cs in (2.5, 9.5):
            for cd in (3.0, 6.0):
                plate(bm, wall, cs - 0.28, cs + 0.28, 0.0, 3.9, cd - 0.28, cd + 0.28, bp.CUT_STONE, back=True)
                plate(bm, wall, cs - 0.34, cs + 0.34, 0.0, 0.3, cd - 0.34, cd + 0.34, ("rock", "plain"), back=True)
        board = (4.0, 8.0, 4.45, 5.05, 6.2, 6.32)
        lamps = [(4.0, 3.6), (8.0, 3.6), (6.0, 5.4)]
        lamp_z = 3.9
        # Doorman's desk with a lectern lamp, under the porte-cochere.
        dk.cbox(bm, wall.p(8.9, 0.0, 1.4), wall.p(9.5, 1.05, 1.9), ("timber-dark", "planks_v"), c=0.01)
        dk.cbox(bm, wall.p(8.85, 1.05, 1.35), wall.p(9.55, 1.12, 1.95), ("brass", "metal"), c=0.0, skip=("-z",))
        n0 = len(bm.faces)
        dk.cbox(bm, wall.p(9.12, 1.12, 1.55), wall.p(9.28, 1.3, 1.71), LIT, c=0.0)
        seed = dk.night(bm, dk._since(bm, n0), mb.NIGHT_ENTRANCE, mb.part_seed(wall.p(9.2, 1.2, 1.6)))
        dk.light_pool(bm, wall.p(9.2, 0.15, 2.3), bp.POOL_R, seed)
    else:
        # Double glass doors under a flat canopy on two posts.
        glazing(bm, wall, 6.0, 0.0, head, 3.2, st, sill=False, mullion=True, transom=2.5)
        plate(bm, wall, 3.0, 9.0, 3.45, 3.75, 0.0, 2.8, bp.DARK, top=bp.DARK_TOP)
        for cs in (3.25, 8.75):
            dk.cbox(bm, wall.p(cs - 0.1, 0.0, 2.45), wall.p(cs + 0.1, 3.45, 2.65), bp.DARK, c=0.015)
        board = (4.0, 8.0, 3.85, 4.15, 0.0, 0.08)
        lamps = [(4.6, 1.5), (7.4, 1.5)]
        lamp_z = 3.45
        # Luggage trolley: base, two uprights, a rail on top.
        base = wall.p(9.6, 0.0, 1.2)
        dk.cbox(bm, base + Vector((-0.45, -0.3, 0.12)), base + Vector((0.45, 0.3, 0.17)), ("brass", "metal"), c=0.0)
        for dx in (-0.42, 0.42):
            dk.beam(bm, base + Vector((dx, 0, 0.17)), base + Vector((dx, 0, 1.8)), 0.04, 0.04, ("brass", "metal"))
        dk.beam(bm, base + Vector((-0.44, 0, 1.8)), base + Vector((0.44, 0, 1.8)), 0.04, 0.04, ("brass", "metal"))
        dk.cbox(bm, base + Vector((-0.3, -0.2, 0.17)), base + Vector((0.1, 0.15, 0.75)), ("navy", "fabric"), c=0.02)
        dk.cbox(bm, base + Vector((0.12, -0.15, 0.17)), base + Vector((0.38, 0.15, 0.55)), ("parasol-red", "fabric"), c=0.02)
    # Name board with a lit strip under it (an entrance light) and brass letters (design D4, D8).
    s0, s1, z0, z1, d0, d1 = board
    plate(bm, wall, s0, s1, z0, z1, d0, d1, bp.NAME_BOARD, back=d0 > 0)
    for k in range(5 if variant == "Regular" else 11):
        x = s0 + 0.45 + k * (s1 - s0 - 0.9) / (4 if variant == "Regular" else 10)
        plate(bm, wall, x - 0.1, x + 0.1, z0 + 0.08, z1 - 0.08, d1, d1 + 0.02, bp.PLAQUE, caps=False)
    n0 = len(bm.faces)
    plate(bm, wall, s0 + 0.1, s1 - 0.1, z0 - 0.06, z0, d1 - 0.04, d1, LIT, back=False)
    seed = dk.night(bm, dk._since(bm, n0), mb.NIGHT_ENTRANCE, mb.part_seed(wall.p((s0 + s1) / 2, z0, d1)))
    # Canopy lamps with their pools (2 m) on the ground.
    for s, d in lamps:
        n0 = len(bm.faces)
        dk.cbox(bm, wall.p(s - 0.15, lamp_z - 0.06, d - 0.15), wall.p(s + 0.15, lamp_z, d + 0.15), LIT, c=0.0, skip=("+z",))
        seed = dk.night(bm, dk._since(bm, n0), mb.NIGHT_ENTRANCE, mb.part_seed(wall.p(s, lamp_z, d)))
        dk.light_pool(bm, wall.p(s, 0.0, d), 2.0, seed)
    # Wall lanterns either side, with pools.
    for a in (2.4, 9.6):
        seed = dk.lantern(bm, wall.side, wall.pos, wall.A(a), z=2.5)
        dk.light_pool(bm, wall.p(a, 0.0, 1.1), bp.POOL_R, seed)
    # Ski rack and bench against the wall, clear of the windows' lower edge.
    props.ski_rack(bm, loc=wall.p(1.9, 0.003, 0.0), rot=math.pi, seed=frame_seed(wall))   # 3 mm up: the leaning skis dip below 0
    props.bench(bm, loc=wall.p(10.6, 0.003, 0.0), rot=math.pi, length=1.4)


def frame_seed(wall):
    return int(abs(wall.pos) * 13 + wall.length * 7)


def ground_piece(frame, variant, lod):
    st = STYLE[variant]
    bm = dk.new_bmesh()
    ww, sill, head = st["ground_window"]
    for wall in (Wall(*w) for w in frame.walls()):
        entrance = frame.entrance and wall.name == "front"
        if lod == 0:
            ops = ground_openings(frame, wall, variant, st)
            hwall(bm, wall, 0.0, GROUND_H, [(s, w, b, t) for s, w, b, t, _ in ops], st["ground"], zcuts=(sill, head),
                  reveal_tag=st["sill"])
            ext = 0.0 if wall.name != "side" else 0.1
            door = [(s - w / 2, s + w / 2) for s, w, b, t, k in ops if k == "door"]
            spans = [(-ext, door[0][0]), (door[0][1], wall.length + ext)] if door else [(-ext, wall.length + ext)]
            for a0, a1 in spans:
                plate(bm, wall, a0, a1, 0.0, 0.6, 0.0, 0.08, st["plinth"], top=st["sill_top"], mitre=True)
            plate(bm, wall, -ext, wall.length + ext, GROUND_H - 0.3, GROUND_H, 0.0, 0.12, st["cornice"], mitre=True)
            for s, w, b, t, kind in ops:
                if kind == "door":
                    continue
                glazing(bm, wall, s, b, t, w, st, ring=True, mullion=kind == "window", transom=b + 1.75)
                if kind == "wide":
                    for k in range(1, int(w / 1.05) + 1):
                        x = s - w / 2 + k * w / (int(w / 1.05) + 1)
                        poly(bm, [wall.p(x - 0.03, b, -0.08), wall.p(x + 0.03, b, -0.08), wall.p(x + 0.03, t, -0.08),
                                  wall.p(x - 0.03, t, -0.08)], st["frame"], wall.n3)
                # Head trim.
                plate(bm, wall, s - w / 2 - 0.1, s + w / 2 + 0.1, t, t + 0.14, 0.0, 0.05, st["frame"], top=st["sill_top"])
            corner_boards(bm, frame, wall, 0.6, GROUND_H - 0.3, st, caps=True)
            downpipes(bm, frame, wall, 0.0, GROUND_H, st)
        else:
            ops = ground_openings(frame, wall, variant, st)
            lod1_wall(bm, wall, 0.0, GROUND_H, [(s, w, b, t) for s, w, b, t, _ in ops], sill, head, st["ground"],
                      st["sill"])
        if entrance:
            entrance_front(bm, wall, variant, st, lod)
    return bm


# --- roof and Heavy cap ----------------------------------------------------------------------------------------


def h_bottom(d):
    """Roof underside height above the wall top at d metres along a joint face (ridge at d = 8)."""
    return d * T if d <= DEPTH / 2 else (DEPTH - d) * T


def slopes(frame, k):
    """The roof slopes as polygons of (2D point, d) where d gives the height through h_bottom, with the eaves
    k metres out from the walls (measured along the joint faces). Returns [(points, eave edges)], each eave edge
    a pair of indices into points."""
    L = lambda d: (frame.at("L", d), d)
    R = lambda d: (frame.at("R", d), d)
    ridge = DEPTH / 2
    if frame.outer is None:
        return [([L(-k), R(-k), R(ridge), L(ridge)], [(0, 1)]),
                ([L(ridge), R(ridge), R(DEPTH + k), L(DEPTH + k)], [(2, 3)])]
    # Hipped end: the ridge stops at the joint; the outer slope has the same pitch.
    if frame.outer == "right":
        J = L
        cf = (v2(frame.width + k, k), -k)
        cb = (v2(frame.width + k, -DEPTH - k), -k)
    else:
        J = R
        cf = (v2(-k, k), -k)
        cb = (v2(-k, -DEPTH - k), -k)
    return [([J(-k), cf, J(ridge)], [(0, 1)]),
            ([cf, cb, J(ridge)], [(0, 1)]),
            ([cb, J(DEPTH + k), J(ridge)], [(0, 1)])]


def _p3(pt, z):
    return Vector((pt.x, pt.y, z))


def eave_lines(frame, k):
    """The eave lines k metres out as Walls (front, back and the hipped side), mitred to the joint faces at joints."""
    jl, jr = frame.outer != "left", frame.outer != "right"
    out = []
    if frame.outer is None:
        out.append(Wall("eave", frame.at("L", -k), frame.at("R", -k), v2(0, 1), -frame.bL, -frame.bR))
        out.append(Wall("eave", frame.at("L", DEPTH + k), frame.at("R", DEPTH + k), v2(0, -1), frame.bL, frame.bR))
        return out
    W = frame.width
    if frame.outer == "right":
        out.append(Wall("eave", frame.at("L", -k), v2(W + k, k), v2(0, 1), -frame.bL, None))
        out.append(Wall("eave", frame.at("L", DEPTH + k), v2(W + k, -DEPTH - k), v2(0, -1), frame.bL, None))
        out.append(Wall("eave", v2(W + k, k), v2(W + k, -DEPTH - k), v2(1, 0), None, None))
    else:
        out.append(Wall("eave", v2(-k, k), frame.at("R", -k), v2(0, 1), None, -frame.bR))
        out.append(Wall("eave", v2(-k, -DEPTH - k), frame.at("R", DEPTH + k), v2(0, -1), None, frame.bR))
        out.append(Wall("eave", v2(-k, -DEPTH - k), v2(-k, k), v2(-1, 0), None, None))
    return out


def rafter_ends(bm, frame, st):
    """Rafter ends under the eaves every metre, from 0.5 m off the joints; along the hip side on end caps."""
    tag = st["frame"]
    k = EAVE - 0.06
    zb = -0.09
    for wall in (Wall(*w) for w in frame.walls()):
        n = int(round(wall.length))
        for i in range(n):
            s = (i + 0.5) * wall.length / n
            p0 = wall.p(s, zb, -0.02)
            p1 = wall.p(s, zb - k * T, k)
            dk.beam(bm, p0, p1, 0.1, 0.14, tag)


def chimney(bm, frame):
    """A plastered chimney with a stone cap near the ridge of an end cap (design D4)."""
    x = 1.6 if frame.outer == "right" else frame.width - 1.6
    ztop = h_bottom(DEPTH / 2) + ROOF_DZ + 0.9
    dk.cbox(bm, (x - 0.4, -8.9, 1.8), (x + 0.4, -8.1, ztop), bp.CHIMNEY, c=0.0, skip=("-z",))
    dk.cbox(bm, (x - 0.5, -9.0, ztop), (x + 0.5, -8.0, ztop + 0.12), bp.STONE_TOP, c=0.0)


def dormer(bm, c, back, frame):
    """A Luxurious gable dormer over the top floor at x = c on the front (or back) slope (design D4)."""
    yb = -frame.cos * DEPTH

    def P(x, y, z):
        return Vector((x, y if not back else yb - y, z))

    def W(x, y, z):
        return Vector((x, y if not back else -y, z))

    top = lambda y: -y * T + ROOF_DZ          # roof top height above the wall top at y in front-slope terms
    yf = -0.4
    zb, ze, zr, hw = top(yf) - 0.05, 1.6, 2.05, 0.8
    ye = -(ze - ROOF_DZ) / T
    poly(bm, [P(c - hw, yf, zb), P(c + hw, yf, zb), P(c + hw, yf, ze), P(c, yf, zr), P(c - hw, yf, ze)], bp.PLASTER,
         W(0, 1, 0))
    poly(bm, [P(c - 0.45, yf + 0.02, 0.6), P(c + 0.45, yf + 0.02, 0.6), P(c + 0.45, yf + 0.02, 1.45),
              P(c - 0.45, yf + 0.02, 1.45)], GLASS, W(0, 1, 0))
    for sx in (-1, 1):
        poly(bm, [P(c + sx * hw, yf, zb), P(c + sx * hw, yf, ze), P(c + sx * hw, ye, ze)], bp.PLASTER, W(sx, 0, 0))
    ro, zo, zro = 0.95, ze - 0.05, zr + 0.08
    yo = yf + 0.2
    for sx in (-1, 1):
        poly(bm, [P(c + sx * ro, yo, zo), P(c, yo, zro), P(c, -(zro - ROOF_DZ) / T, zro),
                  P(c + sx * ro, -(zo - ROOF_DZ) / T, zo)], bp.SHINGLE, W(sx * 0.4, 0, 1))
    poly(bm, [P(c - ro, yo, zo), P(c + ro, yo, zo), P(c, yo, zro)], ("copper", "metal"), W(0, 1, 0))


def roof_piece(frame, variant, lod):
    st = STYLE[variant]
    bm = dk.new_bmesh()
    for pts, eaves in slopes(frame, EAVE):
        top = [_p3(p, h_bottom(d) + ROOF_DZ) for p, d in pts]
        poly(bm, top, bp.SHINGLE, UP)
        if lod > 0:
            continue
        poly(bm, [_p3(p, h_bottom(d)) for p, d in pts], bp.SOFFIT, DOWN)
        for i, j in eaves:
            (pi, di), (pj, dj) = pts[i], pts[j]
            out = (pi + pj) / 2 - sum((p for p, _ in pts), Vector((0, 0))) / len(pts)
            poly(bm, [_p3(pi, h_bottom(di)), _p3(pj, h_bottom(dj)), _p3(pj, h_bottom(dj) + ROOF_DZ),
                      _p3(pi, h_bottom(di) + ROOF_DZ)], st["fascia"], (out.x, out.y, 0))
    if lod > 0:
        return bm
    if frame.outer is not None:
        # Close the end of the neighbouring module's ridge cap where it meets the hip.
        side = "L" if frame.outer == "right" else "R"
        zr = h_bottom(DEPTH / 2) + ROOF_DZ
        a = frame.at(side, DEPTH / 2)
        a0, a1 = frame.at(side, DEPTH / 2 - 0.2), frame.at(side, DEPTH / 2 + 0.2)
        inward = -1.0 if frame.outer == "right" else 1.0
        poly(bm, [_p3(a0, zr - 0.2 * T + 0.02), _p3(a1, zr - 0.2 * T + 0.02), _p3(a, zr + 0.12)], st["ridge"],
             (inward, 0.0, 0.0))
        chimney(bm, frame)
    else:
        # Ridge cap from joint to joint (bends at the Angled entrance's joints with the wings).
        a, b = frame.at("L", DEPTH / 2), frame.at("R", DEPTH / 2)
        zr = h_bottom(DEPTH / 2) + ROOF_DZ
        for side in (-1, 1):
            off = 0.2 * side
            a1, b1 = frame.at("L", DEPTH / 2 + off), frame.at("R", DEPTH / 2 + off)
            want = (frame.bL + frame.bR) * side
            poly(bm, [_p3(a, zr + 0.12), _p3(b, zr + 0.12), _p3(b1, zr - 0.2 * T + 0.02), _p3(a1, zr - 0.2 * T + 0.02)],
                 st["ridge"], (want.x, want.y, 1))
    # Gutters along every eave, mitred to the joint faces; goosenecks to the downpipes on end caps.
    zf = -EAVE * T
    for line in eave_lines(frame, EAVE):
        plate(bm, line, 0.0, line.length, zf - 0.13, zf - 0.01, 0.0, 0.13, st["gutter"], mitre=True, back=True)
    rafter_ends(bm, frame, st)
    if variant == "Luxurious" and not frame.entrance:
        spots = [2.0, 6.0] if frame.outer is None else [2.0 if frame.outer == "right" else frame.width - 2.0]
        for c in spots:
            for back in (False, True):
                dormer(bm, c, back, frame)
    return bm


def icicle_row(bm, p0, p1, seed, spacing=0.7):
    """Icicles from p0 to p1 (3D, along an eave): one per `spacing` slot centred between the ends, so neighbours
    never double up at a joint, 70 % of the slots filled; 4-sided cones 12-50 cm long."""
    rng = random.Random(seed)
    d = p1 - p0
    length = d.length
    if length < 0.3:
        return
    u = d / length
    side = Vector((-u.y, u.x, 0.0))
    n = max(1, int(length / spacing))
    for i in range(n):
        if rng.random() > 0.7:
            continue
        c = p0 + u * ((i + 0.5) * length / n + rng.uniform(-0.12, 0.12) * length / n)
        r = rng.uniform(0.03, 0.05)
        ln = rng.uniform(0.12, 0.45) * (1.6 if rng.random() < 0.2 else 1.0)
        ring = [bm.verts.new(c + (u * math.cos(a) + side * math.sin(a)) * r) for a in (0.0, 1.5708, 3.1416, 4.7124)]
        tip = bm.verts.new(c - Vector((0, 0, ln)))
        for k in range(4):
            mid = (ring[k].co + ring[(k + 1) % 4].co) / 2
            dk._face(bm, [ring[k], ring[(k + 1) % 4], tip], ICE, mid - c)


def cap_piece(frame, variant, lod):
    """The Heavy snow cap: the roof top raised by CAP_DZ, reaching CAP_OVER past the eaves with a drooping lip,
    a slight bulge between eave and ridge, and icicles along every eave (design D5)."""
    bm = dk.new_bmesh()
    base = ROOF_DZ
    k0, k1 = EAVE, EAVE + CAP_OVER
    roof = slopes(frame, k0)
    cap = slopes(frame, k1)
    nose = slopes(frame, k1 + 0.06)
    for (rpts, eaves), (cpts, _), (npts, _) in zip(roof, cap, nose):
        ztop = [h_bottom(d) + base + CAP_DZ for _, d in cpts]
        if lod == 0 and len(cpts) == 4:
            mid = [((cpts[0][0] + cpts[3][0]) / 2, (cpts[0][1] + cpts[3][1]) / 2),
                   ((cpts[1][0] + cpts[2][0]) / 2, (cpts[1][1] + cpts[2][1]) / 2)]
            zm = [h_bottom(d) + base + CAP_DZ + 0.06 for _, d in mid]
            poly(bm, [_p3(cpts[0][0], ztop[0]), _p3(cpts[1][0], ztop[1]), _p3(mid[1][0], zm[1]), _p3(mid[0][0], zm[0])],
                 SNOW, UP)
            poly(bm, [_p3(mid[0][0], zm[0]), _p3(mid[1][0], zm[1]), _p3(cpts[2][0], ztop[2]), _p3(cpts[3][0], ztop[3])],
                 SNOW, UP)
        elif lod == 0:
            (pa, da), (pb, db), (pc, dc) = cpts
            m1, m2 = (pa + pc) / 2, (pb + pc) / 2
            z1 = h_bottom((da + dc) / 2) + base + CAP_DZ + 0.06
            z2 = h_bottom((db + dc) / 2) + base + CAP_DZ + 0.06
            poly(bm, [_p3(pa, ztop[0]), _p3(pb, ztop[1]), _p3(m2, z2), _p3(m1, z1)], SNOW, UP)
            poly(bm, [_p3(m1, z1), _p3(m2, z2), _p3(pc, ztop[2])], SNOW, UP)
        else:
            poly(bm, [_p3(p, z) for (p, _), z in zip(cpts, ztop)], SNOW, UP)
        centre = sum((p for p, _ in cpts), Vector((0, 0))) / len(cpts)
        for i, j in eaves:
            (ci, di), (cj, dj) = cpts[i], cpts[j]
            (ri, rdi), (rj, rdj) = rpts[i], rpts[j]
            out = (ci + cj) / 2 - centre
            top_i, top_j = h_bottom(di) + base + CAP_DZ, h_bottom(dj) + base + CAP_DZ
            low_i, low_j = h_bottom(rdi) + base, h_bottom(rdj) + base
            if lod == 0:
                (ni, _), (nj, _) = npts[i], npts[j]
                mi, mj = (top_i + low_i) / 2 - 0.08, (top_j + low_j) / 2 - 0.08
                poly(bm, [_p3(ci, top_i), _p3(cj, top_j), _p3(nj, mj), _p3(ni, mi)], SNOW, (out.x, out.y, 0.6))
                poly(bm, [_p3(ni, mi), _p3(nj, mj), _p3(rj, low_j - 0.04), _p3(ri, low_i - 0.04)], SNOW, (out.x, out.y, -0.6))
            else:
                poly(bm, [_p3(ci, top_i), _p3(cj, top_j), _p3(rj, low_j), _p3(ri, low_i)], SNOW, (out.x, out.y, 0.0))
    if lod == 0:
        zi = -EAVE * T - 0.13
        for n, line in enumerate(eave_lines(frame, EAVE + 0.07)):
            icicle_row(bm, line.p(0.0, zi), line.p(line.length, zi), frame.seed + n)
    return bm


# --- snow banks (design D5) -----------------------------------------------------------------------------------


BANK_PROFILE = ((0.02, 0.45), (0.6, 0.38), (1.15, 0.17), (1.75, -0.03))
BANK_PROFILE_LOD1 = ((0.02, 0.4), (1.75, -0.03))


def _bank_strip(bm, rings):
    """Quads between consecutive rings of points (an open profile lofted along a wall)."""
    for r0, r1 in zip(rings, rings[1:]):
        for k in range(len(r0) - 1):
            poly(bm, [r0[k], r0[k + 1], r1[k + 1], r1[k]], SNOW, UP)


def _bank_rings(at_ring, spans, stations, rng, profile, tapered):
    """Rings along fractions: at_ring(f, t) gives the 2D point at fraction f, t metres out. `tapered` (f -> bool)
    marks ends that taper to the ground (gaps, closed corners); joint ends keep the full profile."""
    out = []
    for f0, f1 in spans:
        n = max(1, round(stations * (f1 - f0)))
        rings = []
        for i in range(n + 1):
            f = f0 + (f1 - f0) * i / n
            end = i in (0, n)
            hk = (0.15 if tapered(f) else 1.0) if end else rng.uniform(0.8, 1.15)
            rings.append([_p3(at_ring(f, t), max(z * hk, -0.03) if z > 0 else z) for t, z in profile])
        out.append(rings)
    return out


def bank_piece(frame, variant, lod):
    """The Heavy snow banks along the front and back (and an end cap's outer side), with a gap at the entrance,
    built from joint-face stations; plus snow rolls on the ground-floor sills (LOD0)."""
    st = STYLE[variant]
    bm = dk.new_bmesh()
    rng = random.Random(frame.seed + (7 if variant == "Luxurious" else 0))
    profile = BANK_PROFILE if lod == 0 else BANK_PROFILE_LOD1
    W = frame.width
    outer_f = 1.0 if frame.outer == "right" else 0.0 if frame.outer == "left" else None

    def closed(f):
        return outer_f is not None and abs(f - outer_f) < 1e-6

    gap = None
    if frame.entrance:
        gap = (2.9 / W, 9.1 / W) if variant == "Regular" else (1.6 / W, 10.4 / W)
    front_spans = [(0.0, gap[0]), (gap[1], 1.0)] if gap else [(0.0, 1.0)]
    stations = W / 2.0 if lod == 0 else 1.0
    for spans, at_ring, gaps in (
            (front_spans, lambda f, t: frame.lerp(-t, f), gap is not None),
            ([(0.0, 1.0)], lambda f, t: frame.lerp(DEPTH + t, f), False)):
        def tapered(f, gaps=gaps):
            return closed(f) or (gaps and (abs(f - gap[0]) < 1e-6 or abs(f - gap[1]) < 1e-6))
        for rings in _bank_rings(at_ring, spans, stations, rng, profile, tapered):
            _bank_strip(bm, rings)
    if frame.outer is not None:
        sx = 1.0 if frame.outer == "right" else -1.0
        x0 = W if frame.outer == "right" else 0.0
        at_side = lambda f, t: v2(x0 + sx * t, -DEPTH * f)
        for rings in _bank_rings(at_side, [(0.0, 1.0)], DEPTH / 2.4 if lod == 0 else 1.0, rng, profile, lambda f: True):
            _bank_strip(bm, rings)
    if lod == 0:
        # Snow rolls on the ground-floor sills: a low prism along each sill top.
        for wall in (Wall(*w) for w in frame.walls()):
            for s, w, b, t, kind in ground_openings(frame, wall, variant, st):
                if kind == "door":
                    continue
                l, r = s - w / 2 - 0.06, s + w / 2 + 0.06
                ring = lambda a: [wall.p(a, b, -0.10), wall.p(a, b + 0.11, -0.01), wall.p(a, b, 0.07)]
                r0, r1 = ring(l), ring(r)
                poly(bm, [r0[0], r0[1], r1[1], r1[0]], SNOW, -wall.n3 + UP)
                poly(bm, [r0[1], r0[2], r1[2], r1[1]], SNOW, wall.n3 + UP)
                along = Vector((wall.u.x, wall.u.y, 0.0))
                poly(bm, r0, SNOW, -along)
                poly(bm, r1, SNOW, along)
    return bm


BUILDERS = {"Ground": ground_piece, "Roof": roof_piece, "SnowCap": cap_piece, "SnowBank": bank_piece}


def build_bmesh(module, variant, piece, lod):
    frame = Frame(module)
    if piece in GUESTS:
        return guest_piece(frame, variant, lod, piece)
    return BUILDERS[piece](frame, variant, lod)


# --- objects --------------------------------------------------------------------------------------------------


def piece_name(variant, module, piece, lod):
    return f"Hotel_{variant}_{module}_{piece}_{lod}"


def build_piece(variant, module, piece, lod, collection, parent=None):
    """Builds and finishes one piece (palette UV, Detail UV, AO colour, detail materials); replaces an older one."""
    name = piece_name(variant, module, piece, lod)
    old = bpy.data.objects.get(name)
    if old is not None:
        me_old = old.data
        bpy.data.objects.remove(old)
        if me_old is not None and me_old.users == 0:
            bpy.data.meshes.remove(me_old)
    bm = build_bmesh(module, variant, piece, lod)
    untagged = len(dk.untagged_faces(bm))
    if untagged:
        print(f"[hotels] {name}: {untagged} untagged faces")
    obj = dk.to_object(bm, name, parent, collection)
    mb.finish(obj)
    return obj


# --- module layout (a port of HotelGeometry.Build, for review assemblies) ----------------------------------------


def layout(left, right, angled):
    """[(module kind, (x, y) pivot, yaw degrees)], left to right, in the hotel frame (Blender X/Y = Unity X/Z)."""
    def rot(yaw, p):
        s, c = math.sin(math.radians(yaw)), math.cos(math.radians(yaw))
        return v2(p.x * c + p.y * s, -p.x * s + p.y * c)

    out = []
    ly, ry = (TURN, -TURN) if angled else (0.0, 0.0)
    outward = -rot(ly, v2(1, 0))
    for k in range(left, -1, -1):
        cap = k == left
        right_corner = v2(-6, 0) + outward * (8.0 * k)
        out.append(("EndCapLeft" if cap else "Section", right_corner + outward * 8.0, ly))
    out.append(("EntranceAngled" if angled else "EntranceStraight", v2(-6, 0), 0.0))
    along = rot(ry, v2(1, 0))
    for k in range(right + 1):
        out.append(("EndCapRight" if k == right else "Section", v2(6, 0) + along * (8.0 * k), ry))
    return out


def _variant_hash(seed, module_index, floor):
    h = ((seed * 73856093) ^ (module_index * 19349663) ^ (floor * 83492791)) & 0xFFFFFFFF
    h ^= h >> 13
    h = (h * 0x5BD1E995) & 0xFFFFFFFF
    h ^= h >> 15
    return h


def guest_variants(seed, module_index, floors):
    """The Guest piece per floor of one module of a hotel with `seed` (design D3): A about half the time, B and C
    a quarter each, never the same on two neighbouring floors. Mirrors HotelAssembler.GuestVariants."""
    out = []
    for n in range(floors):
        r = _variant_hash(seed, module_index, n) % 4
        v = 0 if r < 2 else 1 if r == 2 else 2
        if out and v == out[-1]:
            v = (v + 1 + _variant_hash(seed, module_index, n + 1000) % 2) % 3
        out.append(v)
    return [GUESTS[v] for v in out]
