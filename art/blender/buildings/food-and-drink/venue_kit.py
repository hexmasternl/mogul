"""Venue parts for the food and drink venues, as a layer over the shared detail kit (game-art-detail-food-and-drink
design 1; look-and-feel §7.6, §8): footprint frames, the venue-only parts (name boards, terrace decks with railings,
furniture sets, parasols, heaters, string lights, menu stands, neon strips, rope barriers, barrels and crates, DJ
booths, trusses and speakers), the conversion of the design makers' palette tags into detail tags and night tags,
plus the scene, build report, review renders and FBX export used by build_food_and_drink.py.

The per-design makers (build_valley.py, build_mountain.py, build_expansion.py) still draw their shells with the old
helpers (box, prism, cylinder ...) and a palette tag per face; `detail_tag` maps every palette swatch to a detail kind
(§8.3), roof faces to `MogulDetailRoof`, and lit swatches to night-look facade lights (kind 2) or neon (kind 4, only
on the night venues). Everything new is drawn with `detail_kit` (dk): bevelled frames, recessed glazing, sills with
snow rolls, gutters and fascias, icicles, banks, lanterns with their light pools and the furniture below. While a
maker runs, `REC` records its doors, windows, eaves and roll lines; `dress()` then adds the group's parts
(design 2) and `snow()` the Heavy details.

Frame (Blender, while building): X = width, Y = depth with the FRONT (terrace) at -Y, Z up; the pivot is the FULL
footprint centre (building + terrace) at floor level. The finished bmesh is turned 180 degrees about Z BEFORE
`mogul_blender.finish`, so the Detail UV is written in the exported frame (front at +Y in Blender, Unity +Z).

Each design is an empty "Venue_<Name>" with these children:
    Venue_<Name>_LOD0 / _LOD1                 body + terrace (MogulDetail_* merged to one slot + MogulDetailRoof)
    Venue_<Name>_SnowCap_LOD0 / _LOD1         Heavy snow cap (detail kind snow / ice)
    PartyAnchor_DJ, PartyAnchor_Lamp_<n>, PartyArea_<n>   empties on the party venues (design 6)
Terrace decks and furniture never use the roof slot, so they never take roof snow (design §4, §6).
"""
import math
import os
import sys
import types

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(os.path.dirname(HERE))
for p in (ART, os.path.join(ART, "buildings"), os.path.join(ART, "buildings", "apartments")):
    if p not in sys.path:
        sys.path.insert(0, p)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import apartment_kit as k  # noqa: E402
import detail_kit as dk  # noqa: E402
import mogul_blender as mb  # noqa: E402

k.ROOF_MATERIAL = "MogulBuildingRoof"
ROOF, SNOW = k.ROOF, k.SNOW
box, hexa, wall_slab = k.box, k.hexa, k.wall_slab
gable_wall, chimney, balcony = k.gable_wall, k.chimney, k.balcony

# The makers' `bmesh.new()` comes from here, so their bmeshes carry the detail and night tag layers from the start.
BMESH = types.SimpleNamespace(new=dk.new_bmesh, ops=bmesh.ops, types=bmesh.types)

# Detail tags of the new parts (look-and-feel §8.3).
TRIM = ("timber-dark", "plain")
GLASS = ("glass", "glass")
SHUTTER = ("timber-light", "planks_v")
DECK = ("deck-timber", "planks_h")
RAIL = ("timber-dark", "plain")
STEEL = ("steel", "metal")
BRASS = ("brass", "metal")
FABRIC = ("parasol-red", "fabric")
LIT = ("lit-warm", "plain")
NEON_SWATCHES = ("lit-magenta", "lit-cyan")


class Record:
    """What a maker drew that the venue layer builds on: doors, front windows, eaves and snow-roll lines."""

    def __init__(self, lod=0):
        self.lod = lod
        self.doors = []      # (side, pos, a, z0, w, h)
        self.walls = {}      # side -> wall plane coordinates seen on windows and doors
        self.eaves = []      # (p0, p1)
        self.rolls = []      # (p0, p1, width, height)
        self.props = []      # identifying props added at LOD0 (report: three or more)
        self.board = False   # a name board was added
        self.anchors = []    # (name, location) in the building frame
        self.areas = []      # (name, x0, y0, x1, y1)
        self.strings = []    # (p0, p1, sag) string-light runs on the slopeside venues (party-driven)
        self.name = ""
        self.seed = None     # the building's facade-light seed (the main lantern's)
        self.roofline = []   # fascia and gutter faces: they overhang with the roof (left out of the footprint check)


REC = Record()


def _wall(side, pos):
    REC.walls.setdefault(side, []).append(pos)


def window(bm, tags, side, wall_pos, along_c, z_c, w=1.1, h=1.3, shutters=True, detail=True):
    """A window on a solid wall: a bevelled frame standing 12 cm out of the wall, the glass recessed 9 cm behind the
    frame face (the reveal), a mullion on wide windows, a sill whose snow roll goes into the Heavy cap, and shutters.
    LOD1 keeps the old flat glass slab. The glass is a night window (kind 1) with its own seed."""
    _wall(side, wall_pos)
    if not detail:
        n0 = len(bm.faces)
        k.window(bm, tags, side, wall_pos, along_c, z_c, w, h, shutters, detail)
        dk.night(bm, dk._since(bm, n0), mb.NIGHT_WINDOW, mb.part_seed(dk.wall_point(side, wall_pos, along_c, z_c)))
        return
    a0, a1, zb, zt = along_c - w / 2, along_c + w / 2, z_c - h / 2, z_c + h / 2
    t, fd = 0.08, 0.12
    for lo, hi, z0, z1 in ((a0 - t, a0, zb - t, zt + t), (a1, a1 + t, zb - t, zt + t), (a0, a1, zt, zt + t),
                           (a0, a1, zb - t, zb)):
        dk.wbox(bm, side, wall_pos, lo, hi, z0, z1, 0.0, fd, TRIM, c=0.01)
    n0 = len(bm.faces)
    dk.wbox(bm, side, wall_pos, a0, a1, zb, zt, 0.0, 0.03, GLASS)
    dk.night(bm, dk._since(bm, n0), mb.NIGHT_WINDOW, mb.part_seed(dk.wall_point(side, wall_pos, along_c, z_c, 0.03)))
    if w > 1.0:
        dk.wbox(bm, side, wall_pos, along_c - 0.03, along_c + 0.03, zb, zt, 0.03, 0.08, TRIM)
    if h > 1.5:
        zm = zb + 0.7 * h
        dk.wbox(bm, side, wall_pos, a0, a1, zm - 0.03, zm + 0.03, 0.03, 0.08, TRIM)
    sill = zb - t
    dk.wbox(bm, side, wall_pos, a0 - 0.12, a1 + 0.12, sill - 0.06, sill, 0.0, 0.2, TRIM, c=0.01)
    REC.rolls.append((dk.wall_point(side, wall_pos, a0 - 0.1, sill, 0.1), dk.wall_point(side, wall_pos, a1 + 0.1, sill, 0.1),
                      0.16, 0.09))
    if shutters:
        for lo in (a0 - t - w / 2, a1 + t):
            dk.wbox(bm, side, wall_pos, lo + 0.02, lo + w / 2 - 0.02, zb, zt, 0.02, 0.06, SHUTTER, c=0.005)


def door(bm, tags, side, wall_pos, along_c, z0, w=1.1, h=2.2, canopy=True, detail=True):
    """The maker's door (frame, leaf, canopy), recorded so the venue layer can add the lantern, its light pool, the
    menu stand and the bank gaps."""
    _wall(side, wall_pos)
    REC.doors.append((side, wall_pos, along_c, z0, w, h))
    k.door(bm, tags, side, wall_pos, along_c, z0, w, h, canopy, detail)
    if detail:  # a brass handle bar on the leaf
        dk.wbox(bm, side, wall_pos, along_c + w / 2 - 0.2, along_c + w / 2 - 0.16, z0 + 0.9, z0 + 1.3, 0.1, 0.16, BRASS)


def gable_roof(bm, tags, cx, cy, length, span, eave_z, along, pitch=k.PITCH, over_side=k.OVERHANG,
               over_gable=k.OVERHANG, thick=k.ROOF_T, ridge_cap=True, back_only=False, front_extra=0.0):
    """The maker's gable roof plus, at LOD0, a fascia board and a half-round gutter along each eave; the eaves are
    recorded for the icicles of the Heavy cap."""
    ridge = k.gable_roof(bm, tags, cx, cy, length, span, eave_z, along, pitch, over_side, over_gable, thick, ridge_cap,
                         back_only, front_extra)
    t = math.tan(math.radians(pitch))
    half = span / 2 + over_side
    low = eave_z + (span / 2) * t - half * t
    a0, a1 = -length / 2 - over_gable - front_extra, length / 2 + over_gable

    def p(a, s, z):
        return Vector((cx + a, cy + s, z)) if along == "x" else Vector((cx + s, cy + a, z))

    for s in ((1,) if back_only else (-1, 1)):
        REC.eaves.append((p(a0 + 0.1, s * half, low), p(a1 - 0.1, s * half, low)))
        if REC.lod == 0:
            n0 = len(bm.faces)
            dk.beam(bm, p(a0, s * (half + 0.02), low - 0.1), p(a1, s * (half + 0.02), low - 0.1), 0.04, 0.24, TRIM)
            dk.tube(bm, [p(a0, s * (half + 0.12), low - 0.1), p(a1, s * (half + 0.12), low - 0.1)], 0.065, STEEL, sides=6)
            REC.roofline.extend(dk._since(bm, n0))
    return ridge

COLLECTION = "FoodAndDrink"
BLEND = os.path.join(HERE, "food-and-drink.blend")
SUBFOLDER = os.path.join("Buildings", "FoodAndDrink")


class Frame:
    """Footprint of one design (VenueCatalogue): building bw x bd behind a terrace tw x td at the front (-Y)."""

    def __init__(self, bw, bd, tw=0.0, td=0.0, inset=0.3):
        self.bw, self.bd, self.tw, self.td = bw, bd, tw, td
        self.W, self.F = max(bw, tw), bd + td
        self.by0, self.by1 = -self.F / 2 + td, self.F / 2      # building zone along Y
        self.ty0, self.ty1 = -self.F / 2, self.by0              # terrace zone along Y
        self.x0, self.x1 = -bw / 2 + inset, bw / 2 - inset      # default wall planes
        self.y0, self.y1 = self.by0 + inset, self.by1 - inset


class WrapFrame(Frame):
    """A slopeside footprint (game-play-food-drink-catalogue-expansion design §1): building bw x bd in the middle of a
    terrace ring `ring` wide on every side, so the full footprint is (bw + 2 ring) x (bd + 2 ring)."""

    def __init__(self, bw, bd, ring, inset=0.3):
        super().__init__(bw, bd, bw + 2 * ring, bd + 2 * ring, inset)
        self.ring, self.wrap = ring, True
        self.W, self.F = bw + 2 * ring, bd + 2 * ring
        self.by0, self.by1 = -bd / 2, bd / 2
        self.ty0, self.ty1 = -self.F / 2, self.F / 2
        self.y0, self.y1 = self.by0 + inset, self.by1 - inset


# --- solids ----------------------------------------------------------------------------------------------------


def prism(bm, tags, base, offset, swatch, top=None):
    """A convex polygon `base` (3D points) extruded by `offset`; `top` tags the far cap."""
    off = Vector(offset)
    b = [bm.verts.new(Vector(p)) for p in base]
    t = [bm.verts.new(Vector(p) + off) for p in base]
    n = len(base)
    faces = [bm.faces.new(b), bm.faces.new(t)]
    for i in range(n):
        j = (i + 1) % n
        faces.append(bm.faces.new((b[i], b[j], t[j], t[i])))
    bmesh.ops.recalc_face_normals(bm, faces=faces)
    for i, f in enumerate(faces):
        tags[f] = top if (top is not None and i == 1) else swatch
    return faces


def ellipse(rx, ry, n, cx=0.0, cy=0.0):
    return [(cx + rx * math.cos(2 * math.pi * i / n), cy + ry * math.sin(2 * math.pi * i / n)) for i in range(n)]


def plate(bm, tags, centre, outline, u, v, depth, swatch):
    """A flat shape (2D outline in the u/v plane at `centre`) extruded by the vector `depth`."""
    c, u, v = Vector(centre), Vector(u), Vector(v)
    return prism(bm, tags, [c + a * u + b * v for a, b in outline], depth, swatch)


def cylinder(bm, tags, x, y, z0, z1, r, n, swatch, top=None):
    return prism(bm, tags, [(px, py, z0) for px, py in ellipse(r, r, n, x, y)], (0, 0, z1 - z0), swatch, top)


def cone(bm, tags, x, y, z, r, h, n, swatch, rot=0.0):
    ring = [bm.verts.new((x + r * math.cos(rot + 2 * math.pi * i / n), y + r * math.sin(rot + 2 * math.pi * i / n), z))
            for i in range(n)]
    apex = bm.verts.new((x, y, z + h))
    faces = [bm.faces.new(list(reversed(ring)))]
    faces += [bm.faces.new((ring[i], ring[(i + 1) % n], apex)) for i in range(n)]
    bmesh.ops.recalc_face_normals(bm, faces=faces)
    for f in faces:
        tags[f] = swatch
    return faces


def bar(bm, tags, p0, p1, w, swatch, h=None):
    """A square-section beam from p0 to p1 (string-light wires, braces, sloped deck chairs)."""
    p0, p1 = Vector(p0), Vector(p1)
    d = (p1 - p0).normalized()
    up = Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0))
    a = d.cross(up).normalized() * (w / 2)
    b = a.cross(d).normalized() * ((h or w) / 2)

    def ring(p):
        return [p - a - b, p + a - b, p + a + b, p - a + b]

    return hexa(bm, tags, ring(p0) + ring(p1), swatch)


def sphere(bm, tags, centre, r, swatch, subdivisions=1):
    """A low-poly ball (icosphere)."""
    made = bmesh.ops.create_icosphere(bm, subdivisions=subdivisions, radius=r, matrix=Matrix.Translation(Vector(centre)))
    faces = {f for vert in made["verts"] for f in vert.link_faces}
    for f in faces:
        tags[f] = swatch
    return list(faces)


def dome(bm, tags, cx, cy, z, rx, ry, h, rings, segs, swatch, band=None):
    """A half ellipsoid on z (base ring open on the ground); `band` tags every other ring (ice-block courses)."""
    grid = []
    for i in range(rings):
        a = (math.pi / 2) * i / rings
        grid.append([bm.verts.new((cx + rx * math.cos(a) * math.cos(2 * math.pi * j / segs),
                                   cy + ry * math.cos(a) * math.sin(2 * math.pi * j / segs), z + h * math.sin(a)))
                     for j in range(segs)])
    apex = bm.verts.new((cx, cy, z + h))
    faces = []
    for i in range(rings - 1):
        for j in range(segs):
            q = bm.faces.new((grid[i][j], grid[i][(j + 1) % segs], grid[i + 1][(j + 1) % segs], grid[i + 1][j]))
            tags[q] = band if (band and i % 2) else swatch
            faces.append(q)
    for j in range(segs):
        q = bm.faces.new((grid[-1][j], grid[-1][(j + 1) % segs], apex))
        tags[q] = swatch
        faces.append(q)
    bmesh.ops.recalc_face_normals(bm, faces=faces)
    return faces


def disc(bm, tags, centre, r, n, thickness, swatch, facing=(0, -1, 0), ry=None):
    """A round (or oval) plate facing `facing` (front -Y by default), `thickness` thick out of `centre`."""
    fv = Vector(facing).normalized()
    u = Vector((1, 0, 0)) if abs(fv.x) < 0.9 else Vector((0, 1, 0))
    vv = fv.cross(u).normalized()
    u = vv.cross(fv).normalized()
    return plate(bm, tags, centre, ellipse(r, ry or r, n), u, vv, fv * thickness, swatch)


def lying_barrel(bm, tags, x0, x1, y, z, r, n, swatch, hoops=None, detail=True):
    """A barrel lying along X from x0 to x1 (axis at y, z), with brass hoops on the detailed level."""
    prop("barrels")
    prism(bm, tags, [(x0, y + r * math.cos(2 * math.pi * i / n), z + r * math.sin(2 * math.pi * i / n)) for i in range(n)],
          (x1 - x0, 0, 0), swatch)
    if detail and hoops:
        for t in (0.15, 0.85):
            xa = x0 + (x1 - x0) * t
            prism(bm, tags, [(xa - 0.04, y + (r + 0.03) * math.cos(2 * math.pi * i / n),
                              z + (r + 0.03) * math.sin(2 * math.pi * i / n)) for i in range(n)], (0.08, 0, 0), hoops)


def ring_bars(bm, tags, centre, r, n, w, swatch, plane="xz", start=0.0, end=2 * math.pi):
    """An arc of square bars of radius r in the x-z (front-facing) or x-y plane (a hoop, a horn's bell ring)."""
    c = Vector(centre)
    pts = []
    for i in range(n + 1):
        a = start + (end - start) * i / n
        off = Vector((r * math.cos(a), 0, r * math.sin(a))) if plane == "xz" else Vector((r * math.cos(a), r * math.sin(a), 0))
        pts.append(c + off)
    for a, b in zip(pts, pts[1:]):
        bar(bm, tags, a, b, w, swatch)


def posthorn(bm, tags, centre, size, detail, swatch="brass"):
    """The post horn: a coiled tube (a ring) ending in a flaring bell, on a front-facing sign."""
    c = Vector(centre)
    ring_bars(bm, tags, c, 0.42 * size, 10 if detail else 5, 0.12 * size, swatch)
    bell = c + Vector((0.42 * size, -0.02, 0.0))
    bar(bm, tags, bell, bell + Vector((0.45 * size, 0, 0.18 * size)), 0.1 * size, swatch)
    tip = bell + Vector((0.45 * size, 0, 0.18 * size))
    prism(bm, tags, [tip + Vector((0, 0.18 * size * math.cos(2 * math.pi * i / 6), 0.18 * size * math.sin(2 * math.pi * i / 6)))
                     for i in range(6)], (0.12 * size, 0, 0.05 * size), swatch)
    if detail:
        bar(bm, tags, c + Vector((-0.42 * size, 0, 0)), c + Vector((-0.7 * size, 0, -0.1 * size)), 0.08 * size, swatch)


# --- terrace ---------------------------------------------------------------------------------------------------


def substructure(bm, tags, f, detail):
    """Timber beam frame under the building and the deck: the frame the poles meet (design §3)."""
    box(bm, tags, (f.x0, f.y0, -0.6), (f.x1, f.y1, 0.0), "timber-dark")
    if f.td <= 0:
        return
    x0, x1, y0, y1 = -f.tw / 2 + 0.05, f.tw / 2 - 0.05, f.ty0 + 0.05, f.ty1
    box(bm, tags, (x0, y0, -0.22), (x1, y1, 0.0), "deck-timber")
    box(bm, tags, (x0, y0, -0.6), (x1, y0 + 0.3, -0.22), "timber-dark")
    for x in (x0, x1 - 0.3):
        box(bm, tags, (x, y0, -0.6), (x + 0.3, y1, -0.22), "timber-dark")
    if detail:
        n = max(1, int((x1 - x0) / 4.0))
        for i in range(1, n):
            x = x0 + i * (x1 - x0) / n
            box(bm, tags, (x - 0.12, y0, -0.55), (x + 0.12, y1, -0.22), "timber-dark")


def railing(bm, tags, segments, detail, glass=False):
    """Railing along axis-aligned segments ((x0, y0), (x1, y1)) on the deck (z = 0), 1.05 m high: bevelled posts
    every 1.6 m, a capping rail and boards 15 cm apart (or a glass panel between steel posts). LOD1: one slab."""
    for (ax, ay), (bx, by) in segments:
        along_x = abs(by - ay) < 1e-6
        a0, a1 = (min(ax, bx), max(ax, bx)) if along_x else (min(ay, by), max(ay, by))
        c = ay if along_x else ax

        def rail(z0, z1, half, tag, lo=a0, hi=a1, ch=0.0):
            if along_x:
                dk.cbox(bm, (lo, c - half, z0), (hi, c + half, z1), tag, c=ch, lod=0 if detail else 1)
            else:
                dk.cbox(bm, (c - half, lo, z0), (c + half, hi, z1), tag, c=ch, lod=0 if detail else 1)

        if not detail:
            rail(0.0, 1.05, 0.04, ("glass", "glass") if glass else RAIL)
            continue
        if glass:
            rail(0.05, 0.98, 0.02, GLASS)
            rail(0.98, 1.06, 0.05, STEEL, ch=0.01)
            n = max(1, int(round((a1 - a0) / 2.0)))
            for i in range(n + 1):
                a = a0 + i * (a1 - a0) / n
                rail(0.0, 1.0, 0.04, STEEL, max(a0, a - 0.04), min(a1, a + 0.04))
            continue
        rail(0.95, 1.05, 0.06, RAIL, ch=0.012)
        rail(0.12, 0.2, 0.04, RAIL)
        n = max(1, int(round((a1 - a0) / 1.6)))
        for i in range(n + 1):
            a = a0 + i * (a1 - a0) / n
            rail(0.0, 0.95, 0.06, RAIL, max(a0, a - 0.06), min(a1, a + 0.06), ch=0.01)
        m = max(1, int((a1 - a0) / 0.3))
        for i in range(m):
            a = a0 + (i + 0.5) * (a1 - a0) / m
            rail(0.2, 0.95, 0.015, ("timber", "planks_v"), a - 0.05, a + 0.05)


def table_set(bm, tags, x, y, length, detail, chairs=False):
    """A table along X with benches on both long sides (or four chairs round a square table). Furniture: LOD0 only."""
    if not detail:
        return
    prop("tables")
    hl = length / 2
    dk.cbox(bm, (x - hl, y - 0.4, 0.71), (x + hl, y + 0.4, 0.76), ("timber-light", "planks_h"), c=0.01)
    for s in ((-1, 1) if length > 1.5 else (0,)):
        lx = x + s * (hl - 0.3)
        dk.cbox(bm, (lx - 0.05, y - 0.3, 0.0), (lx + 0.05, y + 0.3, 0.71), TRIM, c=0.008)
    if chairs:
        for dx, dy in ((0, -0.7), (0, 0.7), (-0.7, 0), (0.7, 0)):
            chair(bm, x + dx, y + dy, math.atan2(-dx, dy) if (dx or dy) else 0.0)
        return
    for s in (-1, 1):
        dk.cbox(bm, (x - hl, y + s * 0.75 - 0.15, 0.42), (x + hl, y + s * 0.75 + 0.15, 0.46), ("timber", "planks_h"), c=0.008)
        for e in (-1, 1):
            bx = x + e * (hl - 0.25)
            dk.cbox(bm, (bx - 0.04, y + s * 0.75 - 0.12, 0.0), (bx + 0.04, y + s * 0.75 + 0.12, 0.42), TRIM)


def chair(bm, x, y, rot=0.0):
    """A bistro chair whose back faces `rot` (0: the back towards +Y)."""
    c, s = math.cos(rot), math.sin(rot)

    def at(px, py, z):
        return Vector((x + px * c - py * s, y + px * s + py * c, z))

    dk.beam(bm, at(-0.21, 0.0, 0.45), at(0.21, 0.0, 0.45), 0.42, 0.04, TRIM)
    for px, py in ((-0.18, -0.18), (0.18, -0.18), (-0.18, 0.18), (0.18, 0.18)):
        dk.beam(bm, at(px, py, 0.0), at(px, py, 0.43), 0.035, 0.035, TRIM)
    dk.beam(bm, at(-0.2, 0.19, 0.6), at(0.2, 0.19, 0.6), 0.03, 0.3, ("timber", "planks_h"))


def parasol(bm, tags, x, y, r, detail, swatch="parasol-red"):
    """A parasol: steel pole on a foot, an eight-panel fabric canopy with a valance (four panels on LOD1)."""
    prop("parasols")
    n = 8 if detail else 4
    dk.tube(bm, [(x, y, 0.0), (x, y, 2.6)], 0.035, STEEL, sides=6 if detail else 4)
    if detail:
        dk.cbox(bm, (x - 0.25, y - 0.25, 0.0), (x + 0.25, y + 0.25, 0.08), ("graphite", "metal"), c=0.01)
    rot = 0.0 if detail else math.pi / 4
    rim = [(x + r * math.cos(rot + 2 * math.pi * i / n), y + r * math.sin(rot + 2 * math.pi * i / n), 2.05) for i in range(n)]
    top = [(x + 0.05 * math.cos(rot + 2 * math.pi * i / n), y + 0.05 * math.sin(rot + 2 * math.pi * i / n), 2.6)
           for i in range(n)]
    dk.loft(bm, [rim, top], (swatch, "fabric"))
    if detail:
        low = [(px, py, 1.9) for px, py, _ in rim]
        dk.loft(bm, [low, rim], (swatch, "fabric"), caps=False)


def deck_chair(bm, tags, x, y, detail):
    """A wooden deck chair facing -Y (the sun side): frame, striped fabric sling and arm rests. LOD0 only."""
    prop("deck chairs")
    if not detail:
        return
    for s in (-1, 1):
        dk.beam(bm, (x + s * 0.3, y - 0.75, 0.0), (x + s * 0.3, y + 0.55, 0.9), 0.04, 0.06, TRIM)
        dk.beam(bm, (x + s * 0.3, y - 0.2, 0.0), (x + s * 0.3, y - 0.2, 0.45), 0.04, 0.04, TRIM)
    dk.beam(bm, (x, y - 0.7, 0.32), (x, y + 0.05, 0.38), 0.56, 0.02, FABRIC)
    dk.beam(bm, (x, y + 0.05, 0.38), (x, y + 0.5, 0.86), 0.56, 0.02, FABRIC)


def string_lights(bm, tags, p0, p1, sag, detail, colours=("lit-warm",), spacing=0.9):
    """A sagging string of bulbs. The bulbs are night facade lights (the conversion tags their lit swatch with the
    building's seed); the slopeside strings also follow the party. LOD0 only."""
    if not detail:
        return
    p0, p1 = Vector(p0), Vector(p1)

    def at(t):
        return p0 + (p1 - p0) * t - Vector((0, 0, 4 * sag * t * (1 - t)))

    if REC.lod == 0 and getattr(REC, "name", "") in GROUPS["slopeside"]:
        REC.strings.append((p0.copy(), p1.copy(), sag))  # the party rig lights these runs during a party
    n = max(2, int((p1 - p0).length / spacing))
    pts = [at(i / n) for i in range(n + 1)]
    dk.tube(bm, pts, 0.012, ("rubber", "plain"), sides=3, caps=False)
    for i, p in enumerate(pts[1:-1]):
        c = p - Vector((0, 0, 0.08))
        dk.cbox(bm, c - Vector((0.05, 0.05, 0.06)), c + Vector((0.05, 0.05, 0.06)), (colours[i % len(colours)], "plain"),
                c=0.015)


# --- venue parts (design 1) -------------------------------------------------------------------------------------


def prop(name):
    """Records an identifying prop on the design being built (LOD0)."""
    if REC.lod == 0:
        REC.props.append(name)


def hanging_sign(bm, side, pos, a, z=2.9, out=1.0, swatch="timber-dark", lod=0, post=False):
    """The name board: a wrought bracket out of the wall with a board hanging under it, its lettering a lit strip
    (a facade light with the building's seed)."""
    REC.board = True
    if post:  # free-standing: a timber post instead of a wall
        p0 = dk.wall_point(side, pos, a, 0.0, 0.0)
        dk.cbox(bm, p0 - Vector((0.07, 0.07, 0)), p0 + Vector((0.07, 0.07, z + 0.12)), TRIM, c=0.01, lod=lod)
    dk.beam(bm, dk.wall_point(side, pos, a, z + 0.05, 0.0), dk.wall_point(side, pos, a, z + 0.05, out), 0.04, 0.05,
            ("graphite", "metal"))
    if lod == 0:
        dk.beam(bm, dk.wall_point(side, pos, a, z - 0.4, 0.0), dk.wall_point(side, pos, a, z, out * 0.6), 0.03, 0.03,
                ("graphite", "metal"))
    along = dk.along_vec(side)
    c = dk.wall_point(side, pos, a, z - 0.35, out * 0.6)
    n = dk.OUT[side]
    dk.cbox(bm, c - n * 0.3 - along * 0.03 - Vector((0, 0, 0.25)), c + n * 0.3 + along * 0.03 + Vector((0, 0, 0.25)),
            (swatch, "planks_h"), c=0.01, lod=lod)
    for sgn in (-1, 1):
        n0 = len(bm.faces)
        q = c + along * (sgn * 0.035)
        dk.cbox(bm, q - n * 0.22 - along * 0.01 - Vector((0, 0, 0.08)), q + n * 0.22 + along * 0.01 + Vector((0, 0, 0.08)),
                LIT, lod=1)
        dk.night(bm, dk._since(bm, n0), mb.NIGHT_ENTRANCE, REC.seed or 0.5)


def menu_stand(bm, x, y, rot=0.0, lod=0):
    """A chalk menu board on an A-frame with a small lit lamp over it (a facade light)."""
    if lod:
        return
    prop("menu stand")
    c, s = math.cos(rot), math.sin(rot)

    def at(px, py, z):
        return Vector((x + px * c - py * s, y + px * s + py * c, z))

    for py in (-0.22, 0.22):
        dk.beam(bm, at(0, py, 0.0), at(0, py * 0.2, 1.2), 0.6, 0.04, TRIM)
        dk.beam(bm, at(0, py * 1.02, 0.35), at(0, py * 0.3, 1.05), 0.5, 0.02, ("graphite", "plain"))
    n0 = len(bm.faces)
    p = at(0, 0, 1.28)
    dk.cbox(bm, p - Vector((0.12, 0.06, 0.05)), p + Vector((0.12, 0.06, 0.05)), LIT, lod=1)
    dk.night(bm, dk._since(bm, n0), mb.NIGHT_ENTRANCE, REC.seed or 0.5)


def heater(bm, x, y, lod=0):
    """A terrace mushroom heater: foot, pole, reflector hood and a glowing head (a facade light)."""
    if lod:
        return
    prop("heater")
    dk.tube(bm, [(x, y, 0.0), (x, y, 0.08)], 0.25, STEEL, sides=8)
    dk.tube(bm, [(x, y, 0.08), (x, y, 2.05)], 0.04, STEEL, sides=6)
    n0 = len(bm.faces)
    dk.tube(bm, [(x, y, 2.05), (x, y, 2.3)], 0.1, LIT, sides=6)
    dk.night(bm, dk._since(bm, n0), mb.NIGHT_ENTRANCE, REC.seed or 0.5)
    dk.loft(bm, [[(x + 0.45 * math.cos(i * math.pi / 4), y + 0.45 * math.sin(i * math.pi / 4), 2.3) for i in range(8)],
                 [(x + 0.08 * math.cos(i * math.pi / 4), y + 0.08 * math.sin(i * math.pi / 4), 2.45) for i in range(8)]],
            STEEL)


def barrel(bm, x, y, lying=False, lod=0):
    """A standing beer or wine barrel with two hoops."""
    if lod:
        return
    pts = [(x, y, 0.0), (x, y, 0.45), (x, y, 0.9)]
    dk.loft(bm, [[(x + r * math.cos(i * math.pi / 4), y + r * math.sin(i * math.pi / 4), z) for i in range(8)]
                 for r, z in ((0.27, 0.0), (0.32, 0.45), (0.27, 0.9))], ("timber", "planks_v"))
    for z in (0.15, 0.75):
        dk.tube(bm, [(x, y, z), (x, y, z + 0.05)], 0.31, ("graphite", "metal"), sides=8)
    del pts


def crates(bm, x, y, count=3, lod=0):
    """A stack of drinks crates."""
    if lod:
        return
    for i in range(count):
        dx, z = (i % 2) * 0.45, (i // 2) * 0.3
        dk.cbox(bm, (x + dx - 0.2, y - 0.15, z), (x + dx + 0.2, y + 0.15, z + 0.29), ("cabin-green", "plain"), c=0.01)


def rope_barrier(bm, p0, p1, posts=3, lod=0):
    """Brass posts with ball tops and a red rope sagging between them."""
    if lod:
        return
    prop("rope barrier")
    p0, p1 = Vector(p0), Vector(p1)
    pts = [p0 + (p1 - p0) * (i / (posts - 1)) for i in range(posts)]
    for p in pts:
        dk.tube(bm, [p, p + Vector((0, 0, 0.05))], 0.16, BRASS, sides=8)
        dk.tube(bm, [p, p + Vector((0, 0, 0.95))], 0.025, BRASS, sides=6)
        dk.cbox(bm, p + Vector((-0.04, -0.04, 0.95)), p + Vector((0.04, 0.04, 1.03)), BRASS, c=0.015)
    for a, b in zip(pts, pts[1:]):
        rope = [a + (b - a) * (t / 4) + Vector((0, 0, 0.88 - 0.6 * 0.25 * (t / 4) * (1 - t / 4) * 4)) for t in range(5)]
        dk.tube(bm, rope, 0.022, ("signal-red", "fabric"), sides=4, caps=False)


def neon_strip(bm, side, pos, a0, a1, z, colour="lit-magenta", d=0.06, lod=0):
    """A neon strip on a wall (night kind 4: glows in its own swatch colour). Night venues only."""
    n0 = len(bm.faces)
    dk.wbox(bm, side, pos, a0, a1, z - 0.04, z + 0.04, d, d + 0.05, (colour, "plain"))
    dk.night(bm, dk._since(bm, n0), mb.NIGHT_NEON, REC.seed or 0.5)
    prop("neon strip")


def marquee(bm, side, pos, a, z, w, lod=0, out=1.3):
    """A flat marquee canopy over the door with a lit underside (a facade light)."""
    dk.wbox(bm, side, pos, a - w / 2, a + w / 2, z, z + 0.25, 0.0, out, ("graphite", "metal"), c=0.01, lod=lod)
    n0 = len(bm.faces)
    dk.wbox(bm, side, pos, a - w / 2 + 0.15, a + w / 2 - 0.15, z - 0.03, z, 0.15, out - 0.15, LIT)
    dk.night(bm, dk._since(bm, n0), mb.NIGHT_ENTRANCE, REC.seed or 0.5)
    prop("marquee")


def standing_table(bm, x, y, lod=0):
    """A round standing table: cross foot, pole and top at 1.1 m."""
    if lod:
        return
    dk.tube(bm, [(x, y, 0.0), (x, y, 1.08)], 0.04, STEEL, sides=6)
    dk.cbox(bm, (x - 0.3, y - 0.04, 0.0), (x + 0.3, y + 0.04, 0.05), STEEL)
    dk.cbox(bm, (x - 0.04, y - 0.3, 0.0), (x + 0.04, y + 0.3, 0.05), STEEL)
    dk.tube(bm, [(x, y, 1.08), (x, y, 1.12)], 0.35, ("timber-light", "plain"), sides=10)


def truss(bm, x0, x1, y0, y1, z, lod=0):
    """A box truss on two masts: chords and diagonals in galvanised steel."""
    for x in (x0, x1):
        for y in (y0, y1):
            dk.tube(bm, [(x, y, 0.0), (x, y, z)], 0.06, ("galvanised", "metal"), sides=4 if lod else 6)
    for y in (y0, y1):
        for dz in ((0.0, -0.4) if lod == 0 else (0.0,)):
            dk.tube(bm, [(x0, y, z + dz), (x1, y, z + dz)], 0.05, ("galvanised", "metal"), sides=4)
    if lod == 0:
        n = max(2, int((x1 - x0) / 0.8))
        for i in range(n):
            xa, xb = x0 + i * (x1 - x0) / n, x0 + (i + 1) * (x1 - x0) / n
            for y in (y0, y1):
                dk.tube(bm, [(xa, y, z), (xb, y, z - 0.4)], 0.02, ("galvanised", "metal"), sides=3, caps=False)


def dj_booth(bm, x, y, lod=0):
    """A DJ desk with two decks and a mixer, its front facing -Y."""
    prop("DJ booth")
    dk.cbox(bm, (x - 1.2, y - 0.4, 0.0), (x + 1.2, y + 0.4, 1.05), ("graphite", "plain"), c=0.02, lod=lod)
    if lod == 0:
        for dx in (-0.6, 0.6):
            dk.tube(bm, [(x + dx, y, 1.05), (x + dx, y, 1.1)], 0.22, ("steel", "metal"), sides=10)
        dk.cbox(bm, (x - 0.2, y - 0.2, 1.05), (x + 0.2, y + 0.2, 1.12), ("rubber", "plain"))


def speaker_stack(bm, x, y, h=1.8, lod=0):
    """A speaker stack: cabinets with two cones each, facing -Y."""
    if lod:
        dk.cbox(bm, (x - 0.4, y - 0.35, 0.0), (x + 0.4, y + 0.35, h), ("rubber", "plain"), lod=1)
        return
    prop("speakers")
    n = max(1, int(h / 0.9))
    for i in range(n):
        z = i * h / n
        dk.cbox(bm, (x - 0.4, y - 0.35, z), (x + 0.4, y + 0.35, z + h / n - 0.02), ("rubber", "plain"), c=0.02)
        dk.tube(bm, [(x, y - 0.35, z + h / n / 2), (x, y - 0.38, z + h / n / 2)], 0.22, ("graphite", "metal"), sides=10)


def ski_rack(bm, x, y, rot=0.0, lod=0):
    if lod:
        return
    prop("ski rack")
    dk.props.ski_rack(bm, (x, y, 0.0), rot, seed=int(abs(x * 7 + y * 13)), lod=lod)


def firewood(bm, x, y, rot=0.0, lod=0):
    if lod:
        return
    prop("firewood")
    dk.props.firewood(bm, (x, y, 0.0), rot, lod=lod)


def anchor(name, location):
    """A party anchor (PartyAnchor_<name>) at `location` in the building frame."""
    if REC.lod == 0:
        REC.anchors.append((f"PartyAnchor_{name}", Vector(location)))


def area(n, x0, y0, x1, y1):
    """An open dance area (PartyArea_<n>), a rectangle on the deck in the building frame."""
    if REC.lod == 0:
        REC.areas.append((f"PartyArea_{n}", min(x0, x1), min(y0, y1), max(x0, x1), max(y0, y1)))


def light_post(bm, tags, x, y, h, detail):
    box(bm, tags, (x - 0.08, y - 0.08, 0.0), (x + 0.08, y + 0.08, h), "timber-dark")


def flat_roof(bm, tags, cap, cap_tags, x0, y0, x1, y1, z, parapet=0.0, swatch="slate"):
    """A flat roof slab whose top collects snow (roof slot), an optional parapet, and its Heavy cap."""
    box(bm, tags, (x0, y0, z), (x1, y1, z + 0.25), swatch, top=ROOF)
    t = z + 0.25
    if parapet > 0:
        w = 0.25
        for lo, hi in (((x0, y0, t), (x1, y0 + w, t + parapet)), ((x0, y1 - w, t), (x1, y1, t + parapet)),
                       ((x0, y0 + w, t), (x0 + w, y1 - w, t + parapet)), ((x1 - w, y0 + w, t), (x1, y1 - w, t + parapet))):
            box(bm, tags, lo, hi, swatch, top=ROOF)
        box(cap, cap_tags, (x0 + w, y0 + w, t), (x1 - w, y1 - w, t + 0.45), SNOW)
    else:
        box(cap, cap_tags, (x0 - 0.15, y0 - 0.15, t), (x1 + 0.15, y1 + 0.15, t + 0.4), SNOW)


def roof_cap(cap, cap_tags, lod, roof):
    k.roof_snow_cap(cap, cap_tags, lod=lod, **roof)


# --- scene -----------------------------------------------------------------------------------------------------


class Design:
    def __init__(self, name, frame, budget, maker, row):
        self.name, self.frame, self.budget, self.maker, self.row = name, frame, budget, maker, row
        self.stats = {}


def collection(name=COLLECTION):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(col)
    return col


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)  # a clean view layer (the AO bake walks its objects)
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for c in list(bpy.data.collections):
        bpy.data.collections.remove(c)
    for m in list(bpy.data.meshes):
        if m.users == 0:
            bpy.data.meshes.remove(m)


# --- groups, budgets and the conversion (design 2, 4, 7) ---------------------------------------------------------

GROUPS = {
    "restaurant": ("Venue_SchnitzelParadise", "Venue_RegularRestaurant", "Venue_Pizzeria", "Venue_Bierstube",
                   "Venue_Kaesestube", "Venue_BurgerShack", "Venue_SteakhouseGrill", "Venue_NoodleBar",
                   "Venue_GourmetEdelweiss", "Venue_Creperie"),
    "bar": ("Venue_VillagePub", "Venue_LoungeBar", "Venue_ApresSkiBar", "Venue_SchnappsHuette", "Venue_Vinothek",
            "Venue_IrishPub", "Venue_IglooBar"),
    "night": ("Venue_Disco", "Venue_Nightclub", "Venue_KaraokeBar"),
    "mountain": ("Venue_AlpineHut", "Venue_PanoramaRestaurant", "Venue_MountainLodge", "Venue_ApresSkiDancing"),
    "slopeside": ("Venue_PartyAlm", "Venue_SnowLounge"),
}
GROUP_OF = {name: g for g, names in GROUPS.items() for name in names}
# The identifying features each maker draws itself (assets-restaurants-and-bars §4, catalogue expansion §7); the
# dressing adds the group's props on top, and the report wants three or more in all.
SIGNATURE = {
    "Venue_SchnitzelParadise": ("schnitzel sign",), "Venue_RegularRestaurant": ("post horn sign", "entrance porch"),
    "Venue_Pizzeria": ("pizza oven", "pizza sign"), "Venue_Bierstube": ("beer-barrel sign",),
    "Venue_Kaesestube": ("cheese sign",), "Venue_BurgerShack": ("burger sign",),
    "Venue_SteakhouseGrill": ("grill smoke stack",), "Venue_NoodleBar": ("red lanterns",),
    "Venue_GourmetEdelweiss": ("edelweiss sign", "entrance canopy"), "Venue_Creperie": ("striped awning",),
    "Venue_VillagePub": ("porch",), "Venue_LoungeBar": ("lit glass front",), "Venue_ApresSkiBar": ("open bar door",),
    "Venue_SchnappsHuette": ("outdoor counter",), "Venue_Vinothek": ("wine-barrel front",),
    "Venue_IrishPub": ("harp sign",), "Venue_IglooBar": ("ice bar", "snow-block dome"),
    "Venue_Disco": ("mirror ball",), "Venue_Nightclub": ("roof searchlights",),
    "Venue_KaraokeBar": ("microphone sign",), "Venue_AlpineHut": ("chimney",),
    "Venue_PanoramaRestaurant": ("glazed front",), "Venue_MountainLodge": ("bell tower",),
    "Venue_ApresSkiDancing": ("DJ booth", "lighting truss", "speakers"),
    "Venue_PartyAlm": ("DJ stage", "lighting truss", "speakers", "dance floor"),
    "Venue_SnowLounge": ("DJ booth", "speakers", "dance floor", "lounge sofas"),
}
# Design decision 7: bar 20,000 (the Karaoke Bar too), valley restaurant or dancing 32,000, mountain 45,000,
# slopeside 55,000 (mogul_blender.BUDGETS keys); LOD1 within 25 % of the LOD0 budget.
ELEMENTS = {"bar": "bar", "restaurant": "valley-restaurant", "mountain": "mountain-restaurant",
            "slopeside": "slopeside-venue"}
LOD1_SHARE = 0.25
NEON_DESIGNS = set(GROUPS["night"])                                   # neon strips and signs
PARTY_DESIGNS = set(GROUPS["slopeside"]) | {"Venue_ApresSkiDancing"}  # party lights may use the neon colours


def element_of(name):
    g = GROUP_OF.get(name, "restaurant")
    if name == "Venue_KaraokeBar":
        return "bar"
    if g == "night":
        return "valley-restaurant"
    return ELEMENTS[g]


def budget_of(name):
    return mb.lod_budget(element_of(name), 0)


KIND_OF = {
    "timber": "planks_h", "deck-timber": "planks_h", "timber-light": "planks_v", "plaster": "plaster",
    "sand": "plaster", "pink": "plaster", "concrete": "plaster", "stone": "shingle", "glass": "glass",
    "window": "glass", "cab-glass": "glass", "steel": "metal", "galvanised": "metal", "brass": "metal",
    "copper": "metal", "detachable-steel": "metal", "chair-steel": "metal", "cladding": "metal",
    "parasol-red": "fabric", "snow": "plain",
}


def detail_tag(swatch, name, area=0.0):
    """The (swatch, kind[, roof]) detail tag of a maker's palette tag on design `name`."""
    if swatch == ROOF:  # roof slabs read as slate shingles; small snow-collecting tops (sills, canopies) as dark trim
        return ("slate", "shingle", True) if area > 3.0 else ("timber-dark", "plain", True)
    if swatch in NEON_SWATCHES and name not in NEON_DESIGNS | PARTY_DESIGNS:
        if name == "Venue_IglooBar":
            return ("snow-shade", "glass")  # the ice bar and its glow read as ice, not neon
        swatch = "lit-warm"
    if name == "Venue_IglooBar" and swatch == "snow":
        return ("snow", "shingle")  # the dome's snow blocks: coursed rows of blocks
    return (swatch, KIND_OF.get(swatch, "plain"))


def convert(bm, tags, name, cap=False, remap=True):
    """Detail tags for every face the maker tagged with a palette swatch (faces the detail kit drew keep theirs) and
    night tags for its lit faces: lit-warm is a facade light with the building's seed (kind 2); the neon colours are
    neon (kind 4) on the night venues and facade lights (party lights) on the party venues."""
    ls, lk, _ = dk.layers(bm)
    nk, ns = dk.night_layers(bm)
    seed = REC.seed or 0.5
    for f in bm.faces:
        if f[ls] == 0 or f[lk] == 0:
            dk.set_tag(bm, f, dk.SNOW if cap else detail_tag(tags.get(f, "timber"), name, f.calc_area()))
        elif remap and mb.SWATCHES[f[ls] - 1] in NEON_SWATCHES and name not in NEON_DESIGNS | PARTY_DESIGNS:
            old = dk.get_tag(bm, f)  # party-coloured bulbs on a string that is not at a night or party venue
            dk.set_tag(bm, f, ("lit-warm", old[1], old[2]))
        if cap or f[nk]:
            continue
        swatch = mb.SWATCHES[f[ls] - 1]
        if swatch == "lit-warm":
            f[nk], f[ns] = mb.NIGHT_ENTRANCE, seed
        elif swatch in NEON_SWATCHES:
            f[nk], f[ns] = (mb.NIGHT_NEON if name in NEON_DESIGNS else mb.NIGHT_ENTRANCE), seed


# --- dressing (design 2): the group's parts on top of the maker's building -------------------------------------


def free(bm, x, y, r=0.45, z0=0.12, z1=1.3, keep_out=(), ry=None):
    """True when no vertex of `bm` lies within r of (x, y) between z0 and z1, and (x, y) is outside every rectangle
    in `keep_out`."""
    for x0, y0, x1, y1 in keep_out:
        if x0 - r < x < x1 + r and y0 - r < y < y1 + r:
            return False
    for vert in bm.verts:
        c = vert.co
        if z0 < c.z < z1 and abs(c.x - x) < r and abs(c.y - y) < (ry or r):
            return False
    return True


def _main_door(f):
    fronts = [dr for dr in REC.doors if dr[0] == "front"]
    if fronts:
        return fronts[0]
    if REC.doors:
        return REC.doors[0]
    return ("front", min(REC.walls.get("front", [f.y0])), 0.0, 0.0, 1.2, 2.2)


# Front wall planes of the makers that draw no window or door on their front (the rest are recorded).
FRONT_WALL = {"Venue_Disco": -5.5, "Venue_Nightclub": -5.2, "Venue_KaraokeBar": -3.9}


def room(f, side, pos):
    """Distance from a wall plane to the footprint edge on its side."""
    return {"front": pos + f.F / 2, "back": f.F / 2 - pos, "left": pos + f.W / 2, "right": f.W / 2 - pos}[side]


def door_light(bm, side, pos, a, z):
    """A flush light box over a door whose wall stands too close to the plot edge for a lantern; returns its seed."""
    n0 = len(bm.faces)
    dk.wbox(bm, side, pos, a - 0.2, a + 0.2, z, z + 0.08, 0.0, 0.1, ("lit-warm", "lit"))
    return dk.night(bm, dk._since(bm, n0), mb.NIGHT_ENTRANCE, mb.part_seed(dk.wall_point(side, pos, a, z, 0.1)))


def dress(d, lod, bm):
    """Adds the group look's parts: lanterns with light pools at the doors, a hanging name board, and per group the
    terrace (restaurants), barrels, crates and string lights (bars), neon, a marquee and a rope barrier (night
    venues), deck chairs and a ski rack (mountain), standing tables (slopeside). Everything stays within the
    catalogue footprint: a door too close to the plot edge gets a flush light instead of a lantern."""
    f, name = d.frame, d.name
    group = GROUP_OF[name]
    if REC.lod == 0:
        for p in SIGNATURE.get(name, ()):
            prop(p)
    main = _main_door(f)
    for i, (side, pos, a, z0, w, h) in enumerate([main] + [dr for dr in REC.doors if dr is not main][:2]):
        if room(f, side, pos) >= 0.45:
            la = a + w / 2 + 0.45
            seed = dk.lantern(bm, side, pos, la, z=z0 + 2.15, lod=lod)
        else:
            la = a
            seed = door_light(bm, side, pos, a, z0 + h + 0.15)
        if i == 0:
            REC.seed = seed
        if room(f, side, pos) >= 1.0:  # a pool needs ground of the plot in front of the door
            dk.light_pool(bm, dk.wall_point(side, pos, la, z0, 1.1), 1.25, seed, lod=lod)
    yF = -f.F / 2
    wrap = getattr(f, "wrap", False)
    if group in ("restaurant", "bar", "night"):
        yw = FRONT_WALL.get(name, min(REC.walls.get("front", [f.y0])))
        fa = main[2] if main[0] == "front" else 0.0
        sign_a = fa - (main[4] / 2 if main[0] == "front" else 1.0) - 0.55
        if name == "Venue_IglooBar":
            yw, sign_a = yF + 0.9, -2.6
        hanging_sign(bm, "front", yw, sign_a, z=2.9, out=max(0.0, min(0.9, yw - yF - 0.35)), lod=lod,
                     post=name == "Venue_IglooBar")
        if group == "restaurant":
            _restaurant(bm, f, yw, fa, lod)
        elif group == "bar":
            _bar(bm, f, yw, fa, lod, name)
        else:
            _night(bm, f, yw, fa, lod, name)
        return
    side, pos, a, z0, w, h = main
    hanging_sign(bm, side, pos, a - w / 2 - 0.55, z=z0 + 2.9, out=max(0.0, min(0.9, room(f, side, pos) - 0.35)), lod=lod)
    if group == "mountain":
        n = 0
        for i in range(10):
            x = -f.W / 2 + 1.0 + i * 0.8
            if n < 3 and free(bm, x, yF + 1.4, r=0.5):
                deck_chair(bm, None, x, yF + 1.4, lod == 0)
                n += 1
        prop("deck chairs") if n else None
        for x in (f.x1 - 1.2, f.x0 + 1.2, 0.0):
            if free(bm, x, f.by0 - 0.7, r=0.8):
                ski_rack(bm, x, f.by0 - 0.7, 0.0, lod)
                break
        heater(bm, f.W / 2 - 0.8, yF + 0.8, lod) if free(bm, f.W / 2 - 0.8, yF + 0.8) else None
        return
    # slopeside: standing tables on the ring, clear of the dance areas
    areas = [(x0, y0, x1, y1) for _, x0, y0, x1, y1 in REC.areas]
    building = (-f.bw / 2, -f.bd / 2, f.bw / 2, f.bd / 2)
    n = 0
    ring = f.ring
    for x, y in ((-f.bw / 2 - ring / 2, f.bd / 2 + ring / 2), (f.bw / 2 + ring / 2, f.bd / 2 + ring / 2),
                 (0.0, f.bd / 2 + ring / 2), (-f.bw / 4, f.bd / 2 + ring / 2), (f.bw / 4, f.bd / 2 + ring / 2),
                 (-f.bw / 2 - ring / 2, -f.bd / 4), (f.bw / 2 + ring / 2, -f.bd / 4),
                 (-f.bw / 2 - ring / 2, f.bd / 4), (f.bw / 2 + ring / 2, f.bd / 4)):
        if n < 6 and free(bm, x, y, r=0.6, keep_out=areas + [building]):
            standing_table(bm, x, y, lod)
            n += 1
    prop("standing tables") if n else None
    del wrap


def _restaurant(bm, f, yw, fa, lod):
    yF = -f.F / 2
    depth = yw - yF
    if depth < 0.9:
        return
    dk.gbox(bm, (-f.W / 2 + 0.2, yF + 0.1, 0.0), (f.W / 2 - 0.2, yw - 0.02, 0.1), DECK, step=None if lod else 1.5)
    railing(bm, None, [((-f.W / 2 + 0.2, yF + 0.15), (fa - 0.9, yF + 0.15)),
                       ((fa + 0.9, yF + 0.15), (f.W / 2 - 0.2, yF + 0.15))], lod == 0)
    ym = (yF + 0.25 + yw) / 2
    xs, x = [], -f.W / 2 + 1.3
    while x < f.W / 2 - 1.2 and len(xs) < 4:
        if abs(x - fa) > 1.4 and free(bm, x, ym, r=0.95, ry=0.35):
            xs.append(x)
            x += 2.4
        else:
            x += 0.4
    for x in xs:
        if lod == 0:
            dk.tube(bm, [(x, ym, 0.1), (x, ym, 0.72)], 0.035, STEEL)
            dk.tube(bm, [(x, ym, 0.72), (x, ym, 0.76)], 0.36, ("timber-light", "plain"), sides=10)
            for s in (-1, 1):
                chair(bm, x + s * 0.55, ym, rot=s * math.pi / 2)
    prop("terrace tables") if xs else None
    if depth >= 2.4:
        for x in xs:
            parasol(bm, None, x, ym, 1.1, lod == 0)
        prop("parasols") if xs else None
    else:
        for x in (xs[0] - 1.2, xs[-1] + 1.2) if xs else ():
            if -f.W / 2 + 0.55 < x < f.W / 2 - 0.55 and free(bm, x, ym, r=0.3):
                heater(bm, x, ym, lod)
    mx = fa + 1.3
    menu_stand(bm, mx, yw - 0.45, 0.0, lod)


def _bar(bm, f, yw, fa, lod, name):
    yF = -f.F / 2
    if name == "Venue_IglooBar":
        spots = [(-4.6, yF + 0.6), (-3.9, yF + 0.45)]
        crate_at = (3.9, yF + 0.5)
    else:
        y = max(yF + 0.4, yw - 0.45)
        spots = [(fa - 1.6, y), (fa - 2.3, y)]
        crate_at = (fa + 1.6, max(yF + 0.3, yw - 0.32))
    for x, y in spots:
        barrel(bm, x, y, lod=lod)
    prop("barrels")
    crates(bm, crate_at[0] - 0.2, crate_at[1], 3, lod)
    prop("crates")
    if name == "Venue_IglooBar":
        heater(bm, 4.6, yF + 1.4, lod)
        return
    z = 2.75
    ys = max(yF + 0.3, yw - 0.5)
    string_lights(bm, None, (-f.W / 2 + 0.5, ys, z), (f.W / 2 - 0.5, ys, z), 0.25, lod == 0)
    prop("string lights")


def _night(bm, f, yw, fa, lod, name):
    yF = -f.F / 2
    y = max(yF + 0.35, yw - 1.0)
    rope_barrier(bm, (fa - 2.6, y, 0.0), (fa - 0.8, y, 0.0), 3, lod)
    rope_barrier(bm, (fa + 0.8, y, 0.0), (fa + 2.6, y, 0.0), 3, lod)
    marquee(bm, "front", yw, fa, 3.1, 3.2, lod, out=min(1.3, yw - yF - 0.1))
    neon_strip(bm, "front", yw, fa - 1.6, fa + 1.6, 3.55, "lit-magenta" if name != "Venue_Nightclub" else "lit-cyan",
               d=0.0, lod=lod)


# --- Heavy snow details (look-and-feel §8.5) ---------------------------------------------------------------------


def snow(d, lod, cap):
    """Snow rolls on the sills, icicles under the eaves and (valley designs) banks against the back and side walls
    with gaps at the doors; nothing on a terrace or deck side."""
    for p0, p1, width, height in REC.rolls:
        if lod == 0:
            dk.snow_roll(cap, p0, p1, width, height, lod=lod)
    for i, (p0, p1) in enumerate(REC.eaves):
        dk.icicles(cap, p0, p1, seed=i + 7, lod=lod)
    f = d.frame
    if GROUP_OF[d.name] not in ("restaurant", "bar", "night") or d.name == "Venue_IglooBar":
        return
    lines = {"back": ((f.x0, f.y1 + 0.45, 0.0), (f.x1, f.y1 + 0.45, 0.0), f.x0),
             "left": ((f.x0 - 0.45, f.y1, 0.0), (f.x0 - 0.45, f.y0 + 0.4, 0.0), None),
             "right": ((f.x1 + 0.45, f.y0 + 0.4, 0.0), (f.x1 + 0.45, f.y1, 0.0), f.y0 + 0.4)}
    for side, (p0, p1, start) in lines.items():
        gaps = []
        for s, pos, a, z0, w, h in REC.doors:
            if s != side:
                continue
            dist = (a - start) if start is not None else (f.y1 - a)
            gaps.append((dist - w / 2 - 0.4, dist + w / 2 + 0.4))
        dk.bank(cap, p0, p1, width=1.0, height=0.35, gaps=gaps, seed=len(side), lod=lod)


# --- scene, build, report, export --------------------------------------------------------------------------------

TURN = Matrix.Rotation(math.pi, 3, "Z")


def make(d, lod):
    """Runs the design's maker with the recording layer, dresses it and adds its Heavy details; returns the body
    and cap bmeshes in the BUILDING frame (front at -Y) with the record."""
    global REC
    REC = Record(lod)
    REC.name = d.name
    bm, tags, cap, cap_tags = d.maker(lod)
    if getattr(d, "dressed", True):  # the report self-test builds an undressed design
        dress(d, lod, bm)
    snow(d, lod, cap)
    convert(bm, tags, d.name, remap=getattr(d, "dressed", True))
    convert(cap, cap_tags, d.name, cap=True)
    return bm, cap, REC


OUTSIDE = []


def measure(bm, f, skip=()):
    """Bounds of every non-snow, non-roof face at LOD0, of the building zone and of the deck."""
    nk, _ = dk.night_layers(bm)
    skip = set(skip)
    walls, deck, outside = [], [], []
    for face in bm.faces:
        # roof trim (fascias, gutters) overhangs like the roof; light pools lie on the ground snow
        tag = dk.get_tag(bm, face)
        if tag is None or tag[1] in mb.SNOW_KINDS or face in skip or face[nk] == mb.NIGHT_POOL:
            continue
        pts = [v.co.copy() for v in face.verts]
        if not tag[2]:
            walls += pts
        c = face.calc_center_median()
        if not tag[2] and (abs(c.x) > f.W / 2 or abs(c.y) > f.F / 2) and len(outside) < 3:
            outside.append(f"{tag[0]} at ({c.x:+.2f}, {c.y:+.2f}, {c.z:.2f})")
        if tag[0] == "deck-timber":
            deck += pts

    def bounds(pts):
        if not pts:
            return None
        return [min(p[i] for p in pts) for i in range(3)], [max(p[i] for p in pts) for i in range(3)]

    OUTSIDE[:] = outside
    return bounds(walls), bounds(deck)


def swatches_of(bm):
    ls, _, _ = dk.layers(bm)
    return {mb.SWATCHES[f[ls] - 1] for f in bm.faces if f[ls]}


def _turn(bm):
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=TURN)
    for f in bm.faces:
        f.normal_update()


def build(designs, bake=True):
    col = collection()
    rows = {}
    for d in designs:
        rows.setdefault(d.row, []).append(d)
    for row, items in rows.items():
        gap = 10.0
        total = sum(d.frame.W for d in items) + gap * (len(items) - 1)
        x = -total / 2
        for d in items:
            root = k.empty(d.name, col)
            for lod in (0, 1):
                bm, cap, rec = make(d, lod)
                if lod == 0:
                    d.stats["measure"] = measure(bm, d.frame, rec.roofline)
                    d.stats["outside"] = list(OUTSIDE)
                    d.stats["swatches"] = swatches_of(bm)
                    d.stats["record"] = rec
                    d.stats["untagged"] = len(dk.untagged_faces(bm))
                _turn(bm)
                _turn(cap)
                body = dk.to_object(bm, f"{d.name}_LOD{lod}", root, col)
                mb.finish(body)
                roof_first(body)
                capo = dk.to_object(cap, f"{d.name}_SnowCap_LOD{lod}", root, col)
                mb.finish(capo)
                if bake:
                    mb.bake_ao(body, capo, samples=32)
            rec = d.stats["record"]  # the LOD0 record holds the anchors
            for nm, loc in rec.anchors:
                _empty(nm, root, col, TURN @ loc, (0.3, 0.3, 0.3))
            for n, (p0, p1, sag) in enumerate(rec.strings):  # party string lights (design 5): start, end, sag in X
                _empty(f"PartyString_{n}", root, col, TURN @ p0, (max(sag, 0.01), 1.0, 1.0))
                _empty(f"PartyString_{n}_End", root, col, TURN @ p1, (1.0, 1.0, 1.0))
            for nm, x0, y0, x1, y1 in rec.areas:
                c = TURN @ Vector(((x0 + x1) / 2, (y0 + y1) / 2, 0.05))
                _empty(nm, root, col, c, ((x1 - x0) / 2, (y1 - y0) / 2, 1.0))
            root.location = (x + d.frame.W / 2, row * 45.0, 0.0)
            x += d.frame.W + gap
    show(0, heavy=False)


def _empty(name, parent, col, loc, scale):
    o = bpy.data.objects.new(f"{name}.{parent.name}", None)
    o.empty_display_type = "CUBE"
    o.location = loc
    o.scale = scale
    col.objects.link(o)
    o.parent = parent
    o["mogul_name"] = name
    return o


def roof_first(obj):
    """Moves the MogulDetailRoof slot to index 0, so LOD0 and LOD1 share the roof slot the game swaps."""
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


def show(lod=0, heavy=False):
    for o in collection().objects:
        if o.type == "MESH":
            visible = o.name.endswith(f"_LOD{lod}") and (heavy or "_SnowCap_" not in o.name)
            o.hide_set(not visible)
            o.hide_render = not visible


def check(d):
    """The build report's checks of one design (task 1.3): (ok, text)."""
    eps = 1e-3
    f = d.frame
    o = bpy.data.objects
    t0 = mb.triangles(o[f"{d.name}_LOD0"]) + mb.triangles(o[f"{d.name}_SnowCap_LOD0"])
    t1 = mb.triangles(o[f"{d.name}_LOD1"]) + mb.triangles(o[f"{d.name}_SnowCap_LOD1"])
    budget = budget_of(d.name)
    (wlo, whi), deck = d.stats["measure"]
    rec = d.stats["record"]
    fails = []
    fits = wlo[0] >= -f.W / 2 - eps and whi[0] <= f.W / 2 + eps and wlo[1] >= -f.F / 2 - eps and whi[1] <= f.F / 2 + eps
    if not fits:
        fails.append("outside footprint: " + ", ".join(d.stats.get("outside", [])))
    if deck and getattr(f, "td", 0) and abs(deck[1][2]) > 0.15:
        fails.append("deck not level with the floor")
    if t0 > budget:
        fails.append("LOD0 over budget")
    if t1 > LOD1_SHARE * budget or t1 >= t0:
        fails.append("LOD1 over 25 %")
    if not rec.board:
        fails.append("no name board")
    props = sorted(set(rec.props))
    if len(props) < 3:
        fails.append(f"only {len(props)} identifying props")
    neon = d.stats["swatches"] & set(NEON_SWATCHES)
    if neon and d.name not in NEON_DESIGNS | PARTY_DESIGNS:
        fails.append("neon on a non-night venue")
    if d.stats["untagged"]:
        fails.append(f"{d.stats['untagged']} untagged faces")
    text = (f"{d.name:28s} {element_of(d.name):19s} footprint {f.W:.0f}x{f.F:.0f}"
            f"  parts x {wlo[0]:+.2f}..{whi[0]:+.2f} y {wlo[1]:+.2f}..{whi[1]:+.2f} z {wlo[2]:+.2f}..{whi[2]:.2f}"
            f"  tris LOD0 {t0} / {budget}  LOD1 {t1} / {int(LOD1_SHARE * budget)} ({t1 / t0:.0%})"
            f"  board {'yes' if rec.board else 'NO'}  props {len(props)} ({', '.join(props)})"
            f"  neon {'yes' if neon else 'no'}  {'ok' if not fails else 'FAIL: ' + '; '.join(fails)}")
    d.stats["tris"] = (t0, t1)
    return not fails, text


def report(designs):
    lines, ok = [], True
    for d in designs:
        good, text = check(d)
        ok &= good
        lines.append(text)
    lines.append("ALL OK" if ok else "SOME FAIL")
    return "\n".join(lines)


def export_all(designs):
    """FBX per design (root at the origin; the meshes are already in the exported frame)."""
    import build_apartments as ba
    for o in collection().objects:
        o.hide_set(False)
        o.hide_render = False
    paths = []
    for d in designs:
        root = bpy.data.objects[d.name]
        saved = root.location.copy()
        root.location = (0.0, 0.0, 0.0)
        names = {}
        for c in root.children:
            if c.type == "EMPTY":
                names[c] = c.name
                c.name = c["mogul_name"]
        bpy.context.view_layer.update()
        meshes = [c for c in root.children if c.type == "MESH"]
        saved_slots = [ba.merge_detail_slots(m) for m in meshes]
        try:
            paths.append(mb.export_fbx(d.name, SUBFOLDER, night_lean=mb.NIGHT_LEAN["warm"]))
        finally:
            for m, s in zip(meshes, saved_slots):
                ba.restore_slots(m, s)
            for c, nm in names.items():
                c.name = nm
            root.location = saved
    show(0, heavy=False)
    return paths


# --- review ----------------------------------------------------------------------------------------------------


def stage():
    k.review_stage(size=600.0)
    bpy.context.scene.eevee.taa_render_samples = 16


def group_centre(designs):
    lo = min(bpy.data.objects[d.name].location.x - d.frame.W / 2 for d in designs)
    hi = max(bpy.data.objects[d.name].location.x + d.frame.W / 2 for d in designs)
    ys = [bpy.data.objects[d.name].location.y for d in designs]
    return Vector(((lo + hi) / 2, (min(ys) + max(ys)) / 2, 0.0))


def render_group(designs, path, heavy, dist, height, side=-0.35, lens=32, resolution=(2000, 1000)):
    """Front three-quarter of a group of designs, Moderate roofs (white) with or without the Heavy caps."""
    show(0, heavy=heavy)
    k.set_roof_look(True)
    c = group_centre(designs) + Vector((0, 0, 3.0))
    eye = c + Vector((side * dist, dist, height))  # the models face +Y once turned for the export
    out = k.render_review(path, tuple(eye), tuple(c), lens=lens, resolution=resolution)
    k.roof_material()
    show(0, heavy=False)
    return out


def render_game_camera(designs, path, distance=150.0):
    """Default game camera (pitch 42 degrees, vertical FOV 60 degrees), Moderate look, LOD0, no caps."""
    show(0, heavy=False)
    k.set_roof_look(True)
    pitch = math.radians(42)
    lens = 18 / math.tan(math.radians(30))
    c = group_centre(designs) + Vector((0, 0, 2.0))
    eye = (c.x, c.y + distance * math.cos(pitch), c.z + distance * math.sin(pitch))
    out = k.render_review(path, eye, tuple(c), lens=lens, resolution=(1920, 1080))
    k.roof_material()
    return out
