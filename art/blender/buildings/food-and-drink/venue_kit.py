"""Shared parts for the food and drink venues (assets-restaurants-and-bars design §4): footprint frame, prisms,
signs, decks, railings, terrace furniture, parasols and string lights, plus the scene, report, review renders and
FBX export used by build_food_and_drink.py. Builds on the apartment kit (art/blender/buildings/apartments).

Frame (Blender), as the apartments and service buildings: X = width, Y = depth with the FRONT (terrace) at -Y, Z up;
the pivot is the FULL footprint centre (building + terrace) at floor level. Catalogue local z (Unity, front +Z) is
Blender -y; the export turns the meshes 180 degrees about Z so the terrace faces Unity +Z.

Each design is an empty "Venue_<Name>" with four children:
    Venue_<Name>_LOD0 / _LOD1                 body + terrace (palette + MogulBuildingRoof, remapped to BuildingRoof_*)
    Venue_<Name>_SnowCap_LOD0 / _LOD1         Heavy snow cap (palette "snow")
Terrace decks and furniture use the palette only, so they never take roof snow (design §4, §6).
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(os.path.dirname(HERE))
for p in (ART, os.path.join(ART, "buildings", "apartments")):
    if p not in sys.path:
        sys.path.insert(0, p)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import apartment_kit as k  # noqa: E402
import mogul_blender as mb  # noqa: E402

# Venues use the shared building roof slot (like hotels and service buildings).
k.ROOF_MATERIAL = "MogulBuildingRoof"
ROOF, SNOW = k.ROOF, k.SNOW
box, hexa, wall_slab, window, door = k.box, k.hexa, k.wall_slab, k.window, k.door
gable_roof, gable_wall, chimney, balcony = k.gable_roof, k.gable_wall, k.chimney, k.balcony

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
    """Railing along axis-aligned segments ((x0, y0), (x1, y1)) on the deck (z = 0), 1.05 m high."""
    for (ax, ay), (bx, by) in segments:
        along_x = abs(by - ay) < 1e-6
        a0, a1 = (min(ax, bx), max(ax, bx)) if along_x else (min(ay, by), max(ay, by))
        c = ay if along_x else ax

        def rail(z0, z1, half, swatch, lo=a0, hi=a1):
            if along_x:
                box(bm, tags, (lo, c - half, z0), (hi, c + half, z1), swatch)
            else:
                box(bm, tags, (c - half, lo, z0), (c + half, hi, z1), swatch)

        if glass:
            rail(0.05, 0.98, 0.03, "glass")
            rail(0.98, 1.06, 0.06, "steel")
            if detail:
                n = max(1, int(round((a1 - a0) / 2.0)))
                for i in range(n + 1):
                    a = a0 + i * (a1 - a0) / n
                    rail(0.0, 1.0, 0.05, "steel", max(a0, a - 0.05), min(a1, a + 0.05))
            continue
        rail(0.95, 1.05, 0.06, "timber-dark")
        if detail:
            rail(0.5, 0.58, 0.04, "timber")
            n = max(1, int(round((a1 - a0) / 1.6)))
            for i in range(n + 1):
                a = a0 + i * (a1 - a0) / n
                rail(0.0, 0.95, 0.06, "timber-dark", max(a0, a - 0.06), min(a1, a + 0.06))
        else:
            rail(0.1, 0.95, 0.03, "timber")


def table_set(bm, tags, x, y, length, detail, chairs=False):
    """A table along X with benches on both long sides (or four chairs round a square table)."""
    if not detail:
        box(bm, tags, (x - length / 2, y - 1.0, 0.0), (x + length / 2, y + 1.0, 0.75), "timber")
        return
    hl = length / 2
    box(bm, tags, (x - hl, y - 0.4, 0.7), (x + hl, y + 0.4, 0.76), "timber-light")
    for s in ((-1, 1) if length > 1.5 else (0,)):
        lx = x + s * (hl - 0.3)
        box(bm, tags, (lx - 0.06, y - 0.3, 0.0), (lx + 0.06, y + 0.3, 0.7), "timber-dark")
    if chairs:
        for dx, dy in ((0, -0.75), (0, 0.75), (-0.75, 0), (0.75, 0)):
            cx, cy = x + dx, y + dy
            box(bm, tags, (cx - 0.22, cy - 0.22, 0.0), (cx + 0.22, cy + 0.22, 0.45), "timber-dark")
            ox, oy = (0.0, 0.2 if dy > 0 else -0.2) if dy else (0.2 if dx > 0 else -0.2, 0.0)
            bx, by = (0.22, 0.04) if dy else (0.04, 0.22)
            box(bm, tags, (cx + ox - bx, cy + oy - by, 0.45), (cx + ox + bx, cy + oy + by, 0.9), "timber-dark")
        return
    for s in (-1, 1):
        box(bm, tags, (x - hl, y + s * 0.75 - 0.15, 0.0), (x + hl, y + s * 0.75 + 0.15, 0.45), "timber-dark")


def parasol(bm, tags, x, y, r, detail, swatch="parasol-red"):
    box(bm, tags, (x - 0.04, y - 0.04, 0.0), (x + 0.04, y + 0.04, 2.5), "steel")
    cone(bm, tags, x, y, 2.05, r, 0.55, 8 if detail else 4, swatch, rot=0.0 if detail else math.pi / 4)


def deck_chair(bm, tags, x, y, detail):
    if not detail:
        box(bm, tags, (x - 0.3, y - 0.8, 0.0), (x + 0.3, y + 0.6, 0.45), "parasol-red")
        return
    bar(bm, tags, (x, y - 0.8, 0.3), (x, y + 0.1, 0.35), 0.6, "parasol-red", h=0.08)
    bar(bm, tags, (x, y + 0.1, 0.35), (x, y + 0.6, 0.85), 0.6, "parasol-red", h=0.08)
    for s in (-1, 1):
        box(bm, tags, (x + s * 0.28 - 0.03, y - 0.7, 0.0), (x + s * 0.28 + 0.03, y + 0.5, 0.3), "timber-dark")


def string_lights(bm, tags, p0, p1, sag, detail, colours=("lit-warm",), spacing=0.9):
    """A sagging string of bulbs (emissive palette swatches, no light sources)."""
    p0, p1 = Vector(p0), Vector(p1)

    def at(t):
        return p0 + (p1 - p0) * t - Vector((0, 0, 4 * sag * t * (1 - t)))

    if not detail:
        bar(bm, tags, at(0.0), at(0.5), 0.12, colours[0])
        bar(bm, tags, at(0.5), at(1.0), 0.12, colours[0])
        return
    n = max(2, int((p1 - p0).length / spacing))
    pts = [at(i / n) for i in range(n + 1)]
    for a, b in zip(pts, pts[1:]):
        bar(bm, tags, a, b, 0.03, "rubber")
    for i, p in enumerate(pts[1:-1]):
        c = p - Vector((0, 0, 0.1))
        box(bm, tags, c - Vector((0.07, 0.07, 0.07)), c + Vector((0.07, 0.07, 0.07)), colours[i % len(colours)])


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
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for c in list(bpy.data.collections):
        bpy.data.collections.remove(c)
    for m in list(bpy.data.meshes):
        if m.users == 0:
            bpy.data.meshes.remove(m)


def measure(bm, tags, f):
    """Bounds of the non-roof parts (walls, trims, furniture), of the building zone and of the deck."""
    walls, zone, deck = [], [], []
    for face in bm.faces:
        s = tags.get(face)
        if s in (ROOF, SNOW):
            continue
        pts = [v.co.copy() for v in face.verts]
        walls += pts
        cm = face.calc_center_median()
        if getattr(f, "wrap", False):
            if abs(cm.x) < f.bw / 2 - 0.05 and abs(cm.y) < f.bd / 2 - 0.05 and s != "deck-timber":
                zone += pts
        elif cm.y > f.by0 + 0.05:  # faces on the building/terrace boundary belong to the deck
            zone += pts
        if s == "deck-timber":
            deck += pts

    def bounds(pts):
        if not pts:
            return None
        return [min(p[i] for p in pts) for i in range(3)], [max(p[i] for p in pts) for i in range(3)]

    return bounds(walls), bounds(zone), bounds(deck)


def build(designs):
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
                bm, tags, cap, cap_tags = d.maker(lod)
                if lod == 0:
                    d.stats["measure"] = measure(bm, tags, d.frame)
                k.finish(f"{d.name}_LOD{lod}", bm, tags, root, col)
                k.finish(f"{d.name}_SnowCap_LOD{lod}", cap, cap_tags, root, col)
            root.location = (x + d.frame.W / 2, row * 45.0, 0.0)
            x += d.frame.W + gap
    show(0, heavy=False)


def show(lod=0, heavy=False):
    for o in collection().objects:
        if o.type == "MESH":
            visible = o.name.endswith(f"_LOD{lod}") and (heavy or "_SnowCap_" not in o.name)
            o.hide_set(not visible)
            o.hide_render = not visible


def report(designs):
    eps = 1e-3
    lines, ok = [], True
    for d in designs:
        f = d.frame
        t0 = mb.triangles(bpy.data.objects[f"{d.name}_LOD0"]) + mb.triangles(bpy.data.objects[f"{d.name}_SnowCap_LOD0"])
        t1 = mb.triangles(bpy.data.objects[f"{d.name}_LOD1"]) + mb.triangles(bpy.data.objects[f"{d.name}_SnowCap_LOD1"])
        (wlo, whi), (zlo, zhi), deck = d.stats["measure"]
        fits = wlo[0] >= -f.W / 2 - eps and whi[0] <= f.W / 2 + eps and wlo[1] >= -f.F / 2 - eps and whi[1] <= f.F / 2 + eps
        zone_ok = zlo[0] >= -f.bw / 2 - eps and zhi[0] <= f.bw / 2 + eps
        text = (f"{d.name:28s} footprint {f.W:.0f}x{f.F:.0f} (building {f.bw:.0f}x{f.bd:.0f}"
                f"{f', terrace {f.tw:.0f}x{f.td:.0f}' if f.td else ''})"
                f"  walls x {wlo[0]:+.2f}..{whi[0]:+.2f} y(front -) {wlo[1]:+.2f}..{whi[1]:+.2f}"
                f" {'fit' if fits else 'OUTSIDE'}  building zone x {zlo[0]:+.2f}..{zhi[0]:+.2f} {'fit' if zone_ok else 'OUTSIDE'}")
        deck_ok = True
        if f.td:
            dlo, dhi = deck
            deck_ok = (dlo[0] >= -f.tw / 2 - eps and dhi[0] <= f.tw / 2 + eps and dlo[1] >= f.ty0 - eps
                       and dhi[1] <= f.ty1 + eps and abs(dhi[2]) < eps)
            text += (f"  deck x {dlo[0]:+.2f}..{dhi[0]:+.2f} y {dlo[1]:+.2f}..{dhi[1]:+.2f} top {dhi[2]:+.2f}"
                     f" {'within terrace' if deck_ok else 'OUTSIDE TERRACE'}")
        # As the service buildings and ski school: LOD1 within 25% of the detailed level's budget.
        lod_ok = t1 <= 0.25 * d.budget and t1 < t0
        good = fits and zone_ok and deck_ok and t0 <= d.budget and lod_ok and abs(wlo[2] - (-0.6 if f.td else 0.0)) < 0.7
        ok &= good
        text += (f"  top {whi[2]:.2f} m  tris LOD0 {t0} / {d.budget}  LOD1 {t1} / {int(0.25 * d.budget)}"
                 f" ({t1 / t0:.0%} of LOD0)"
                 f"  {'ok' if good else 'FAIL'}")
        d.stats["tris"] = (t0, t1)
        lines.append(text)
    lines.append("ALL OK" if ok else "SOME FAIL")
    return "\n".join(lines)


def export_all(designs):
    turn = Matrix.Rotation(math.pi, 4, "Z")
    for o in collection().objects:
        o.hide_set(False)
        o.hide_render = False
    paths = []
    for d in designs:
        root = bpy.data.objects[d.name]
        saved = root.location.copy()
        root.location = (0.0, 0.0, 0.0)
        meshes = [c.data for c in root.children]
        for me in meshes:
            me.transform(turn)
        bpy.context.view_layer.update()
        try:
            paths.append(mb.export_fbx(d.name, SUBFOLDER))
        finally:
            for me in meshes:
                me.transform(turn)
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
    eye = c + Vector((side * dist, -dist, height))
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
    eye = (c.x, c.y - distance * math.cos(pitch), c.z + distance * math.sin(pitch))
    out = k.render_review(path, eye, tuple(c), lens=lens, resolution=(1920, 1080))
    k.roof_material()
    return out
