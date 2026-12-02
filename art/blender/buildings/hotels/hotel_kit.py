"""Hotel kit (assets-hotel-assets design §3): the modular pieces every hotel is assembled from.

Run inside Blender with art/blender and art/blender/buildings/hotels on sys.path.

Frame (Blender, exported as is, like the tow kit): 1 unit = 1 m, Blender +X = Unity +X along the building to
the right, Blender +Y = Unity +Z = the FRONT, Z up. Each piece's pivot is its module's front-left joint corner at
the bottom of the piece; the module's depth (16 m) runs to -Y. The Unity assembler places pieces from
HotelGeometry (Mogul.Simulation.Accommodation.Hotels) with module position, yaw and story offset only.

Modules (all 16 m deep)
- Section            8 m, joints both sides
- EndCapLeft/Right   8 m, a joint on the inner side, a closed outer side wall and a hipped roof end
- EntranceStraight   12 m, joints both sides, main entrance in the ground floor
- EntranceAngled     a wedge: 12 m front, joint faces square to wings turned 15 deg (30 deg between them)

Pieces per module: Ground (4.5 m), Guest (3.2 m, one story), Roof (22 deg, ridge along the wing, 0.8 m eaves),
SnowCap (the Heavy cap that matches Roof). LOD 0 and 1 of each.

Seamless joints: every piece is built from the module's joint faces. A joint face is the plane through the
joint's front corner O along its back direction b (unit, in the XY plane). Wall lines, story bands, eaves,
ridge and snow-cap points at a joint are all O + d * b at fixed d and heights, so two neighbouring modules
produce identical points there, also at the 15 deg joints of the Angled entrance.
"""
import math

import bmesh
import bpy
from mathutils import Vector

import mogul_blender as mb

ROOF = "ROOF"
SNOW = "snow"
ROOF_MATERIAL = "MogulBuildingRoof"   # Unity remaps the slot to BuildingRoof_{level}.mat
ROOF_HEX = "3d4a57"

DEPTH = 16.0
GROUND_H = 4.5
GUEST_H = 3.2
PITCH = 22.0
EAVE = 0.8              # eave overhang, measured along the joint faces
ROOF_DZ = 0.25          # roof slab thickness (vertical)
CAP_DZ = 0.4            # Heavy cap thickness (vertical; design 0.3-0.5 m)
CAP_OVER = 0.25         # the cap reaches this far past the roof eave
TURN = 15.0             # each wing of an Angled hotel turns this far toward the front
MODULES = ("EndCapLeft", "Section", "EntranceStraight", "EntranceAngled", "EndCapRight")
PIECES = ("Ground", "Guest", "Roof", "SnowCap")
VARIANTS = ("Regular", "Luxurious")

T = math.tan(math.radians(PITCH))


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
        else:
            self.width = 12.0 if kind == "EntranceStraight" else 8.0
            self.bL = self.bR = straight
        self.OL, self.OR = v2(0, 0), v2(self.width, 0)
        # Which ends are joints; end caps have a closed outer end.
        self.outer = "left" if kind == "EndCapLeft" else "right" if kind == "EndCapRight" else None
        self.entrance = kind.startswith("Entrance")

    def at(self, side, d):
        """The point d metres along the joint face on one side (negative d is in front of the front wall)."""
        return (self.OL + self.bL * d) if side == "L" else (self.OR + self.bR * d)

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


def _orient(face, want):
    face.normal_update()
    if face.normal.dot(want) < 0:
        face.normal_flip()


def poly(bm, tags, pts, swatch, want):
    """One face through 3D points, turned to face `want`."""
    f = bm.faces.new([bm.verts.new(p) for p in pts])
    _orient(f, Vector(want))
    tags[f] = swatch
    return f


class Wall:
    def __init__(self, name, a, b, n, ea, eb):
        self.name, self.a, self.b, self.n = name, a, b, n
        self.length = (b - a).length
        self.u = (b - a) / self.length
        self.ea, self.eb = ea, eb

    def point(self, s, d, mitre):
        base = self.a + self.u * s
        end = self.ea if s <= 1e-6 else self.eb if s >= self.length - 1e-6 else None
        if mitre and end is not None and d != 0.0:
            # On the joint face at d along it: the very point the neighbouring module's band ends at.
            return base + end * d
        return base + self.n * d


def plate(bm, tags, wall, s0, s1, z0, z1, d0, d1, swatch, top=None, mitre=False, back=None):
    """A box on the outside of a wall: s along the wall, z up, d out from the wall plane. Mitred ends follow the
    joint faces (story bands). The face against the wall is left out unless the plate floats (d0 > 0)."""
    with_back = back if back is not None else d0 > 1e-6
    p = {}
    for i, s in enumerate((s0, s1)):
        for j, d in enumerate((d0, d1)):
            q = wall.point(s, d, mitre)
            for k, z in enumerate((z0, z1)):
                p[i, j, k] = Vector((q.x, q.y, z))
    centre = sum(p.values(), Vector()) / 8
    quads = [
        ([p[0, 1, 0], p[1, 1, 0], p[1, 1, 1], p[0, 1, 1]], swatch),            # front
        ([p[0, 0, 1], p[1, 0, 1], p[1, 1, 1], p[0, 1, 1]], top or swatch),     # top
        ([p[0, 0, 0], p[1, 0, 0], p[1, 1, 0], p[0, 1, 0]], swatch),            # bottom
        ([p[0, 0, 0], p[0, 1, 0], p[0, 1, 1], p[0, 0, 1]], swatch),            # end at s0
        ([p[1, 0, 0], p[1, 1, 0], p[1, 1, 1], p[1, 0, 1]], swatch),            # end at s1
    ]
    if with_back:
        quads.append(([p[0, 0, 0], p[1, 0, 0], p[1, 0, 1], p[0, 0, 1]], swatch))
    for pts, sw in quads:
        mid = sum(pts, Vector()) / 4
        poly(bm, tags, pts, sw, mid - centre)


def flat(bm, tags, wall, s0, s1, z0, z1, d, swatch):
    """A single quad parallel to the wall (LOD1 window strips)."""
    a, b = wall.point(s0, d, False), wall.point(s1, d, False)
    n3 = Vector((wall.n.x, wall.n.y, 0))
    poly(bm, tags, [(a.x, a.y, z0), (b.x, b.y, z0), (b.x, b.y, z1), (a.x, a.y, z1)], swatch, n3)


def wall_face(bm, tags, wall, z0, z1, swatch):
    flat(bm, tags, wall, 0.0, wall.length, z0, z1, 0.0, swatch)


def window_spots(frame, wall):
    """Window centres along a wall: the 2 m grid from 1 m off the joints; evenly spread on the Angled entrance's
    longer back wall; four on an end cap's side wall."""
    if wall.name == "side":
        return [3.0, 7.0, 9.0, 13.0]
    if wall.name == "back" and frame.kind == "EntranceAngled":
        n = 10
        return [(i + 0.5) * wall.length / n for i in range(n)]
    return [1.0 + 2.0 * i for i in range(int(round(wall.length / 2.0)))]


# --- facade pieces ----------------------------------------------------------------------------------------------


STYLE = {
    "Regular": dict(ground="plaster", plinth="stone", guest="timber-light", band="timber-dark", frame="timber-dark",
                    cornice="timber-dark", balcony_depth=1.1, fascia="timber-dark", rail="timber"),
    "Luxurious": dict(ground="stone", plinth="rock-dark", guest="plaster", band="timber-dark", frame="timber-dark",
                      cornice="rock", balcony_depth=1.6, fascia="copper", rail="timber-dark"),
}


def framed_window(bm, tags, wall, s, zc, w, h, style, detail=True):
    if detail:
        plate(bm, tags, wall, s - w / 2 - 0.1, s + w / 2 + 0.1, zc - h / 2 - 0.1, zc + h / 2 + 0.1, 0.0, 0.05, style["frame"])
        plate(bm, tags, wall, s - w / 2, s + w / 2, zc - h / 2, zc + h / 2, 0.05, 0.08, "glass", back=False)
    else:
        plate(bm, tags, wall, s - w / 2, s + w / 2, zc - h / 2, zc + h / 2, 0.0, 0.04, "glass")


def balcony(bm, tags, wall, s, half, variant, style):
    depth = style["balcony_depth"]
    plate(bm, tags, wall, s - half, s + half, -0.15, 0.05, 0.0, depth, style["band"], top=ROOF)
    if variant == "Luxurious":
        plate(bm, tags, wall, s - half + 0.05, s + half - 0.05, 0.05, 0.95, depth - 0.1, depth - 0.06, "glass", back=False)
        plate(bm, tags, wall, s - half, s + half, 0.95, 1.05, depth - 0.14, depth - 0.02, style["rail"], top=ROOF)
        for e in (s - half, s + half - 0.08):
            plate(bm, tags, wall, e, e + 0.08, 0.05, 1.05, 0.0, depth - 0.14, "glass")
    else:
        plate(bm, tags, wall, s - half, s + half, 0.05, 1.0, depth - 0.08, depth, style["rail"], top=ROOF)
        for e in (s - half, s + half - 0.08):
            plate(bm, tags, wall, e, e + 0.08, 0.75, 1.0, 0.0, depth - 0.08, style["rail"])


def balcony_spots(frame, wall):
    """Balconies on the front only: one per front room (two bays), one wide one in the middle of an entrance."""
    if wall.name != "front":
        return []
    if frame.entrance:
        return [(6.0, 2.4)]
    if frame.outer is not None:
        return [(4.0 if frame.outer == "right" else 4.0, 1.6)]
    return [(2.0, 1.6), (6.0, 1.6)]


def guest_piece(frame, variant, lod):
    st = STYLE[variant]
    bm, tags = bmesh.new(), {}
    for wall in (Wall(*w) for w in frame.walls()):
        wall_face(bm, tags, wall, 0.0, GUEST_H, st["guest"])
        spots = window_spots(frame, wall)
        if lod == 0:
            ext = 0.0 if wall.name != "side" else 0.08
            plate(bm, tags, wall, -ext, wall.length + ext, 0.0, 0.22, 0.0, 0.08, st["band"], mitre=True)
            balconies = balcony_spots(frame, wall)
            for s in spots:
                behind = any(abs(s - c) < h for c, h in balconies)
                framed_window(bm, tags, wall, s, 1.6 if not behind else 1.4, 1.2, 1.5 if not behind else 2.2, st,
                              detail=wall.name != "back")
            for c, h in balconies:
                balcony(bm, tags, wall, c, h, variant, st)
        else:
            flat(bm, tags, wall, 0.3, wall.length - 0.3, 0.8, 2.4, 0.04, "glass")
            for c, h in balcony_spots(frame, wall):
                plate(bm, tags, wall, c - h, c + h, -0.15, 1.0, 0.0, st["balcony_depth"], st["band"], top=ROOF)
    return bm, tags


def entrance_front(bm, tags, wall, variant, st, lod):
    """The main entrance on the 12 m front of both entrance modules (identical, so it reads the same in both shapes)."""
    if lod > 0:
        plate(bm, tags, wall, 3.0, 9.0, 3.2, 3.5, 0.0, 6.5 if variant == "Luxurious" else 2.6, st["band"], top=ROOF)
        return
    plate(bm, tags, wall, 4.3, 7.7, 0.0, 3.0, 0.0, 0.06, st["frame"])
    plate(bm, tags, wall, 4.45, 7.55, 0.15, 2.85, 0.06, 0.09, "glass", back=False)
    plate(bm, tags, wall, 5.98, 6.02, 0.15, 2.85, 0.09, 0.1, st["frame"], back=False)
    if variant == "Luxurious":
        # Porte-cochere: a deep roof on stone columns, copper trim, a lit name board.
        plate(bm, tags, wall, 3.0, 9.0, 0.0, 0.18, 0.0, 6.5, "stone")
        plate(bm, tags, wall, 2.0, 10.0, 3.9, 4.3, 0.0, 6.6, "timber-dark", top=ROOF)
        plate(bm, tags, wall, 1.9, 10.1, 3.75, 4.45, 6.6, 6.72, "copper")
        for e in (1.9, 9.98):
            plate(bm, tags, wall, e, e + 0.12, 3.75, 4.45, 0.0, 6.6, "copper")
        for cs in (2.5, 9.5):
            for cd in (3.0, 6.0):
                plate(bm, tags, wall, cs - 0.28, cs + 0.28, 0.0, 3.9, cd - 0.28, cd + 0.28, "stone", back=True)
        plate(bm, tags, wall, 4.0, 8.0, 4.45, 5.05, 6.2, 6.32, "brass")
        plate(bm, tags, wall, 4.3, 7.7, 4.58, 4.92, 6.32, 6.36, "window", back=False)
    else:
        plate(bm, tags, wall, 3.0, 9.0, 0.0, 0.15, 0.0, 2.0, "stone")
        plate(bm, tags, wall, 3.0, 9.0, 3.2, 3.45, 0.0, 2.6, st["band"], top=ROOF)
        plate(bm, tags, wall, 4.0, 8.0, 3.6, 4.1, 0.0, 0.08, "timber-dark")
        plate(bm, tags, wall, 4.3, 7.7, 3.72, 3.98, 0.08, 0.1, "window", back=False)


def ground_piece(frame, variant, lod):
    st = STYLE[variant]
    bm, tags = bmesh.new(), {}
    for wall in (Wall(*w) for w in frame.walls()):
        wall_face(bm, tags, wall, 0.0, GROUND_H, st["ground"])
        entrance = frame.entrance and wall.name == "front"
        if lod == 0:
            ext = 0.0 if wall.name != "side" else 0.12
            plate(bm, tags, wall, -ext, wall.length + ext, 0.0, 0.6, 0.0, 0.1, st["plinth"], mitre=True)
            plate(bm, tags, wall, -ext, wall.length + ext, 4.2, 4.5, 0.0, 0.12, st["cornice"], mitre=True)
            for s in window_spots(frame, wall):
                if entrance and 3.5 < s < 8.5:
                    continue
                framed_window(bm, tags, wall, s, 2.3, 1.4, 2.4, st, detail=wall.name != "back")
        else:
            flat(bm, tags, wall, 0.3, wall.length - 0.3, 1.1, 3.5, 0.04, "glass")
        if entrance:
            entrance_front(bm, tags, wall, variant, st, lod)
    return bm, tags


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


def roof_piece(frame, variant, lod):
    st = STYLE[variant]
    bm, tags = bmesh.new(), {}
    up, down = Vector((0, 0, 1)), Vector((0, 0, -1))
    for pts, eaves in slopes(frame, EAVE):
        top = [_p3(p, h_bottom(d) + ROOF_DZ) for p, d in pts]
        poly(bm, tags, top, ROOF, up)
        if lod > 0:
            continue
        poly(bm, tags, [_p3(p, h_bottom(d)) for p, d in pts], ROOF, down)
        for i, j in eaves:
            (pi, di), (pj, dj) = pts[i], pts[j]
            out = (pi + pj) / 2 - sum((p for p, _ in pts), Vector((0, 0))) / len(pts)
            poly(bm, tags, [_p3(pi, h_bottom(di)), _p3(pj, h_bottom(dj)), _p3(pj, h_bottom(dj) + ROOF_DZ),
                            _p3(pi, h_bottom(di) + ROOF_DZ)], st["fascia"], (out.x, out.y, 0))
    if lod == 0 and frame.outer is not None:
        # Close the end of the neighbouring module's ridge cap where it meets the hip.
        side = "L" if frame.outer == "right" else "R"
        b = frame.bL if side == "L" else frame.bR
        zr = h_bottom(DEPTH / 2) + ROOF_DZ
        a = frame.at(side, DEPTH / 2)
        a0, a1 = frame.at(side, DEPTH / 2 - 0.2), frame.at(side, DEPTH / 2 + 0.2)
        inward = -1.0 if frame.outer == "right" else 1.0
        poly(bm, tags, [_p3(a0, zr - 0.2 * T + 0.02), _p3(a1, zr - 0.2 * T + 0.02), _p3(a, zr + 0.12)], ROOF,
             (inward, 0.0, 0.0))
    if lod == 0 and frame.outer is None:
        # Ridge cap from joint to joint (bends at the Angled entrance's joints with the wings).
        a, b = frame.at("L", DEPTH / 2), frame.at("R", DEPTH / 2)
        zr = h_bottom(DEPTH / 2) + ROOF_DZ
        for side in (-1, 1):
            off = 0.2 * side
            a1, b1 = frame.at("L", DEPTH / 2 + off), frame.at("R", DEPTH / 2 + off)
            want = (frame.bL + frame.bR) * side
            poly(bm, tags, [_p3(a, zr + 0.12), _p3(b, zr + 0.12), _p3(b1, zr - 0.2 * T + 0.02), _p3(a1, zr - 0.2 * T + 0.02)],
                 ROOF, (want.x, want.y, 1))
    return bm, tags


def cap_piece(frame, variant, lod):
    """The Heavy snow cap: the roof top raised by CAP_DZ, reaching CAP_OVER past the eaves with a rounded nose,
    a slight bulge between eave and ridge."""
    bm, tags = bmesh.new(), {}
    up = Vector((0, 0, 1))
    base = ROOF_DZ
    k0, k1 = EAVE, EAVE + CAP_OVER
    roof = slopes(frame, k0)
    cap = slopes(frame, k1)
    nose = slopes(frame, k1 + 0.06)
    for (rpts, eaves), (cpts, _), (npts, _) in zip(roof, cap, nose):
        ztop = [h_bottom(d) + base + CAP_DZ for _, d in cpts]
        if lod == 0 and len(cpts) == 4:
            # Split each quad slope at its middle line and lift it a little: a soft bulge.
            mid = [((cpts[0][0] + cpts[3][0]) / 2, (cpts[0][1] + cpts[3][1]) / 2),
                   ((cpts[1][0] + cpts[2][0]) / 2, (cpts[1][1] + cpts[2][1]) / 2)]
            zm = [h_bottom(d) + base + CAP_DZ + 0.06 for _, d in mid]
            poly(bm, tags, [_p3(cpts[0][0], ztop[0]), _p3(cpts[1][0], ztop[1]), _p3(mid[1][0], zm[1]), _p3(mid[0][0], zm[0])],
                 SNOW, up)
            poly(bm, tags, [_p3(mid[0][0], zm[0]), _p3(mid[1][0], zm[1]), _p3(cpts[2][0], ztop[2]), _p3(cpts[3][0], ztop[3])],
                 SNOW, up)
        elif lod == 0:
            # Hipped end: the same bulge, half way between each eave corner and the ridge point.
            (pa, da), (pb, db), (pc, dc) = cpts
            m1, m2 = (pa + pc) / 2, (pb + pc) / 2
            z1 = h_bottom((da + dc) / 2) + base + CAP_DZ + 0.06
            z2 = h_bottom((db + dc) / 2) + base + CAP_DZ + 0.06
            poly(bm, tags, [_p3(pa, ztop[0]), _p3(pb, ztop[1]), _p3(m2, z2), _p3(m1, z1)], SNOW, up)
            poly(bm, tags, [_p3(m1, z1), _p3(m2, z2), _p3(pc, ztop[2])], SNOW, up)
        else:
            poly(bm, tags, [_p3(p, z) for (p, _), z in zip(cpts, ztop)], SNOW, up)
        centre = sum((p for p, _ in cpts), Vector((0, 0))) / len(cpts)
        for i, j in eaves:
            (ci, di), (cj, dj) = cpts[i], cpts[j]
            (ri, rdi), (rj, rdj) = rpts[i], rpts[j]
            out = (ci + cj) / 2 - centre
            want = (out.x, out.y, 0.0)
            top_i, top_j = h_bottom(di) + base + CAP_DZ, h_bottom(dj) + base + CAP_DZ
            low_i, low_j = h_bottom(rdi) + base, h_bottom(rdj) + base
            if lod == 0:
                (ni, _), (nj, _) = npts[i], npts[j]
                mi, mj = (top_i + low_i) / 2 - 0.05, (top_j + low_j) / 2 - 0.05
                poly(bm, tags, [_p3(ci, top_i), _p3(cj, top_j), _p3(nj, mj), _p3(ni, mi)], SNOW, (out.x, out.y, 0.6))
                poly(bm, tags, [_p3(ni, mi), _p3(nj, mj), _p3(rj, low_j), _p3(ri, low_i)], SNOW, (out.x, out.y, -0.6))
    return bm, tags


BUILDERS = {"Ground": ground_piece, "Guest": guest_piece, "Roof": roof_piece, "SnowCap": cap_piece}


# --- objects --------------------------------------------------------------------------------------------------


def roof_material():
    mat = bpy.data.materials.get(ROOF_MATERIAL) or bpy.data.materials.new(ROOF_MATERIAL)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    srgb = [int(ROOF_HEX[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    bsdf.inputs["Base Color"].default_value = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in srgb] + [1.0]
    return mat


def finish(name, bm, tags, collection):
    """Turns the bmesh into a mesh object: palette UVs per face, roof faces in slot 1 (MogulBuildingRoof)."""
    swatches = [tags.get(f, "plaster") for f in bm.faces]
    old = bpy.data.objects.get(name)
    if old is not None:
        me_old = old.data
        bpy.data.objects.remove(old)
        if me_old is not None and me_old.users == 0:
            bpy.data.meshes.remove(me_old)
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    collection.objects.link(obj)
    me.materials.append(mb.palette_material())
    for swatch in set(swatches) - {ROOF}:
        mb.paint(obj, swatch, faces={i for i, s in enumerate(swatches) if s == swatch})
    if ROOF in swatches:
        me.materials.append(roof_material())
        for p, s in zip(me.polygons, swatches):
            if s == ROOF:
                p.material_index = 1
    return obj


def piece_name(variant, module, piece, lod):
    return f"Hotel_{variant}_{module}_{piece}_{lod}"


def build_piece(variant, module, piece, lod, collection):
    bm, tags = BUILDERS[piece](Frame(module), variant, lod)
    return finish(piece_name(variant, module, piece, lod), bm, tags, collection)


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
