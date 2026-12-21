"""Gondola kit at the look-and-feel detail level (game-art-detail-gondolas design D1-D8; look-and-feel §7.2): base,
top and mid-stations, bullwheels, tower heads and cabins with sliding doors for the Gondola 8 ("Eight") and Gondola 10
("Ten"), on the foundation's detail kit (`dk`), the shared lift-station kit (`lsk`: railings, maze, ramps, lift sign,
number plate), the shared lift-line kit (`llk`: grip, sheave wheels, work platform, sleeve) and the detachable kit
(`dtk`: the curved roof profile and its Heavy cap, the glazed operator cabin, the machine room, the sheave train).

Run inside Blender with art/blender, art/blender/lifts, art/blender/lifts/chair, art/blender/lifts/detachable and
art/blender/lifts/gondola on sys.path. Every part function returns detail-kit bmeshes (stations: (body, sign)); each
face carries a (swatch, kind[, roof]) tag. Two extra int face layers pick the faces of the two gondola-only slots:
WINDOW_LAYER (hall and cabin glazing: the shared tinted see-through MogulCabinGlass) and BODY_LAYER (the cabin body
below the windows: MogulCabinBody, its UV0 on the first cabin colour swatch, remapped to the palette detail material in
Unity, its own submesh so the view can point it at any of the six cabin colours without another mesh or material).
`build_gondola.py` finishes, bakes and exports them.

Frame (Blender, exported as is): 1 unit = 1 m, +Y up the line (Unity +Z), +X towards the up cable (Unity +X), Z up.
- Stations: pivot on the station ground (z = 0) under the bullwheel axis (the hall centre for the mid-station). The
  bullwheel is horizontal with its cable groove at CABLE_HEIGHT (4.6 m) and a diameter equal to the gauge. The cabin
  rail runs level along the cable line from the detach/attach point TERMINAL (26 m) out to the wheel tangent and round
  the turnaround at gauge/2, so a cabin's grip follows the cable line exactly and its floor (3.6 m under the grip)
  passes level with the platforms (1.0 m). Base: the line leaves towards +Y; top: the line arrives from -Y; the
  mid-station rails run straight through on both sides from y = -26 to +26 (GondolaTrackLayout.MidHalfLength).
- Towers: the fixed-grip kit's Tower_Foundation, the detachable kit's Tower_MastSegment_L (stacked, never scaled) and
  TowerHead_{Support|Compression} per type whose pivot is the cable point, mast socket 2 m below.
- Cabins: pivot at the grip on the cable, hanging along -Z, facing +Y; doors on +X. Floor at z = -3.6. Sitting points
  SitPoint_1..n on the benches.
"""
import math

from mathutils import Vector

import detach_kit as dtk
import detail_kit as dk
import lift_line_kit as llk
import lift_station_kit as lsk

CABLE_HEIGHT = 4.6            # GondolaLiftCatalogue.StationCableHeight
GRIP_TO_FLOOR = 3.6           # GondolaLiftCatalogue.GripToFloor
PLATFORM = CABLE_HEIGHT - GRIP_TO_FLOOR   # 1.0, GondolaLiftCatalogue.PlatformHeight
HEAD_OFFSET = 2
SLOW = 8.0                    # GondolaTrackLayout.SlowZone
TERMINAL = 26.0               # GondolaTrackLayout.TerminalLength
MID_HALF = 26.0               # GondolaTrackLayout.MidHalfLength
RAIL_Z = CABLE_HEIGHT + 0.45  # the station rail the grip's running wheels follow
TYRE_PITCH = 1.2
EAVE = 7.8                    # hall eave height
GAP = 0.08                    # platform edge to the cabin wall
BAY = 4.0                     # portal frame spacing (design D2)
GIRDER_Z = EAVE - 0.5
ROOF_OVER = 0.45              # the curved roof's overhang (detach_kit.roof_snow_cap uses the same)

WINDOW_LAYER = "mogul_window"
BODY_LAYER = "mogul_body"
WINDOW_MATERIAL = "MogulCabinGlass"
BODY_MATERIAL = "MogulCabinBody"

RAIL = ("detachable-steel", "metal")     # the cabin rail (and only the rail) in the stations
FRAME = ("graphite", "metal")            # portal frame, mullions and transoms, fascia, girders
GALV = lsk.GALV
STEEL = lsk.STEEL
RUBBER = lsk.RUBBER
CONCRETE = lsk.CONCRETE
TYRE = ("tyre", "plain")
CLADDING = ("cladding", "metal")
PLINTH = ("concrete", "plaster")         # the hall's roughcast plinth
PLATFORM_TOP = ("stone", "concrete")     # only the platform tops use the stone swatch (the report finds them by it)
GLASS_TAG = ("cab-glass", "plain")       # replaced by MogulCabinGlass; never the glazing swatch (nothing lit at night)
BODY_TAG = ("signal-red", "metal")       # the first cabin colour (GondolaCabinColours order)
ROOF = ("slate", "metal", True)          # dark standing-seam steel, so snow reads on it
ROOF_SLAB = ("slate", "metal")
MOTOR = ("motor-green", "metal")
CARRIAGE = ("lift-yellow", "metal")
ARM = ("lift-yellow", "metal")
SAFETY = ("lift-yellow", "plain")
PADDING = ("seat-padding", "fabric")
READER = ("navy", "metal")
WFRAME = ("graphite", "metal")
SKIS = (("rental-blue", "plain"), ("lime", "plain"), ("rescue-orange", "plain"))
ENTRANCE = "rental-blue"
EXIT = "lime"

# Six cabin colours in GondolaCabinColours order (Red, Blue, Green, Yellow, White, Graphite); BODY faces sit on the first.
CABIN_COLOURS = ("signal-red", "rental-blue", "cabin-green", "lift-yellow", "snow", "graphite")

TYPES = {
    # name: gauge (= bullwheel diameter), seats, cabin width across the line (spec 1.9-2.2 / 2.2-2.5 m), depth
    "Eight": {"gauge": 6.4, "seats": 8, "width": 2.05, "depth": 2.0},
    "Ten": {"gauge": 7.0, "seats": 10, "width": 2.4, "depth": 2.0},
}

# Parts each station function built at LOD0 (the report checks them by name).
LAST_PARTS = []


def _part(name):
    if name not in LAST_PARTS:
        LAST_PARTS.append(name)


def hall_half_width(spec):
    return spec["gauge"] / 2 + spec["width"] / 2 + GAP + 3.2


def new_bm():
    bm = dk.new_bmesh()
    for n in (WINDOW_LAYER, BODY_LAYER):           # before any face: a new layer invalidates face references
        bm.faces.layers.int.get(n) or bm.faces.layers.int.new(n)
    return bm


def flag(bm, n0, layer):
    lay = bm.faces.layers.int[layer]
    for f in dk._since(bm, n0):
        f[lay] = 1


def glass(bm, pts, out):
    n0 = len(bm.faces)
    dk._poly(bm, pts, GLASS_TAG, Vector(out))
    flag(bm, n0, WINDOW_LAYER)


# --- rails ----------------------------------------------------------------------------------------------------------


def terminal_path(r, direction, step):
    """(x, y, inboard) along the U rail: the up straight from the detach point in to the wheel tangent, the turnaround
    behind the wheel, the down straight back out. direction = +1 base (line towards +Y), -1 top."""
    pts = []
    n = max(2, int(round(TERMINAL / step)))
    for i in range(n + 1):
        pts.append((r, direction * TERMINAL * (1 - i / n), (-1.0, 0.0)))
    seg = max(6, int(math.pi * r / step))
    for i in range(1, seg):
        a = math.pi * i / seg
        pts.append((r * math.cos(a), -direction * r * math.sin(a), (-math.cos(a), direction * math.sin(a))))
    for i in range(n + 1):
        pts.append((-r, direction * TERMINAL * i / n, (1.0, 0.0)))
    return pts


def straight_path(x, y0, y1, step):
    n = max(2, int(round(abs(y1 - y0) / step)))
    inboard = (-1.0, 0.0) if x > 0 else (1.0, 0.0)
    return [(x, y0 + (y1 - y0) * i / n, inboard) for i in range(n + 1)]


def resample(pts, pitch):
    """Points every `pitch` metres along a polyline of (x, y, inboard)."""
    out, carry = [], 0.0
    for (x0, y0, i0), (x1, y1, _) in zip(pts, pts[1:]):
        seg = math.hypot(x1 - x0, y1 - y0)
        s = carry
        while s < seg:
            t = s / seg
            out.append((x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, i0))
            s += pitch
        carry = s - seg
    return out


def rail(bm, path, lod, tyre_limit=None, hanger_every=4.0):
    """The cabin rail along a path at RAIL_Z, with conveyor tyres every 1.2 m just inboard under it and hangers up to
    the roof girders (LOD0)."""
    for (x0, y0, _), (x1, y1, _) in zip(path, path[1:]):
        dk.beam(bm, (x0, y0, RAIL_Z), (x1, y1, RAIL_Z), 0.16, 0.22, RAIL)
    if lod > 0:
        return
    for x, y, (ix, iy) in resample(path, TYRE_PITCH)[1:]:
        if tyre_limit is not None and abs(y) > tyre_limit:
            continue
        a = Vector((ix, iy, 0.0)).normalized()
        c = Vector((x + ix * 0.3, y + iy * 0.3, RAIL_Z - 0.26))
        dk.tube(bm, [c - a * 0.06, c + a * 0.06], 0.2, TYRE, sides=6)
    for x, y, (ix, iy) in resample(path, hanger_every):
        p = Vector((x + ix * 0.05, y + iy * 0.05, RAIL_Z + 0.11))
        dk.beam(bm, p, (p.x, p.y, GIRDER_Z), 0.1, 0.1, GALV)


# --- hall -----------------------------------------------------------------------------------------------------------


def _cut(y0, y1, doors):
    """Splits [y0, y1] into ('wall', a, b) and ('door', a, b, swatch) pieces."""
    pieces, at = [], y0
    for a, b, sign in sorted(doors):
        if a > at:
            pieces.append(("wall", at, a))
        pieces.append(("door", a, b, sign))
        at = b
    if at < y1:
        pieces.append(("wall", at, y1))
    return pieces


def glazing(bm, side, pos, a0, a1, z0, z1, lod, every=2.0, transom=3.6, out_glass=None):
    """Glazing recessed 11 cm in mullion and transom frames (design D2): the see-through pane (WINDOW_LAYER) 11 cm
    behind the frame face, a sill and a head, mullions about every 2 m and a transom. LOD1: pane and sill."""
    p = lambda a, z, d: dk.wall_point(side, pos, a, z, d)
    glass(bm, [p(a0, z0, -0.11), p(a1, z0, -0.11), p(a1, z1, -0.11), p(a0, z1, -0.11)], out_glass or dk.OUT[side])
    dk.wbox(bm, side, pos, a0, a1, z0, z0 + 0.1, -0.13, 0.03, FRAME, lod=lod)
    if lod:
        return
    dk.wbox(bm, side, pos, a0, a1, z1 - 0.1, z1, -0.13, 0.0, FRAME)
    if transom and z0 + 0.3 < transom < z1 - 0.3:
        dk.wbox(bm, side, pos, a0, a1, transom - 0.05, transom + 0.05, -0.13, 0.0, FRAME)
    n = max(1, round((a1 - a0) / every))
    for i in range(n + 1):
        m = a0 + (a1 - a0) * i / n
        dk.wbox(bm, side, pos, max(a0, m - 0.04), min(a1, m + 0.04), z0 + 0.1, z1 - 0.1, -0.13, 0.0, FRAME)


def _outside_door(bm, side, pos, a, b, exit_door, lod):
    """Outside a door at platform height: a concrete landing, then steps down (entrances) or a ramp (exits), both with
    railings."""
    s = 1 if side == "right" else -1
    ym = (a + b) / 2
    x0 = pos + s * 0.12
    x1 = x0 + s * 1.2
    n0 = len(bm.faces)
    if exit_door:
        lsk.concrete_base(bm, (min(x0, x1), a, 0.0), (max(x0, x1), b, PLATFORM), plinth=0.0, lod=lod)
        lsk.snow_tops(bm, n0, min_z=0.2)
        lsk.ramp(bm, (x1, ym), (x1 + s * 5.5, ym), b - a - 0.3, PLATFORM, 0.0, rails=("left", "right"), lod=lod)
        _part("ramps")
        return
    lsk.concrete_base(bm, (min(x0, x1), a, 0.0), (max(x0, x1), b, PLATFORM), plinth=0.0,
                      steps=[(side, ym, b - a)], lod=lod)
    lsk.snow_tops(bm, n0, min_z=0.2)
    run = PLATFORM / lsk.STEP_RISE * lsk.STEP_TREAD
    for y in (a + 0.06, b - 0.06):
        lsk.railing(bm, (x0, y, PLATFORM), (x1, y, PLATFORM), lod=lod)
        if lod == 0:
            lsk.railing(bm, (x1, y, PLATFORM), (x1 + s * run, y, 0.15), lod=lod)
    _part("steps")


def _columns(bm, side, pos, y0, y1, avoid, lod, top=EAVE):
    """Portal frame columns (chamfered steel) every BAY metres outside the wall line, none in a doorway."""
    ys = []
    n = max(1, round((y1 - y0) / BAY))
    for i in range(n + 1):
        y = y0 + (y1 - y0) * i / n
        if any(a - 0.3 < y < b + 0.3 for a, b in avoid):
            continue
        ys.append(y)
    if lod:
        ys = [ys[0], ys[-1]] if ys else []
    for y in ys:
        dk.wbox(bm, side, pos, y - 0.15, y + 0.15, 0.0, top, 0.16, 0.44, FRAME, c=0.02, lod=lod)
    return ys


def side_wall(bm, side, pos, y0, y1, doors, lod, open_sides=False):
    """A hall side wall at x = pos (side "right" +X or "left" -X): roughcast plinth to 1.2 m, glazing to the cladding
    fascia under the eave (or, open, a waist-high clad panel and nothing above), doors at platform height with a frame,
    a sign panel above in its swatch and steps or a ramp outside, and the portal frame columns."""
    top = EAVE - 1.4
    for piece in _cut(y0, y1, doors):
        a, b = piece[1], piece[2]
        if piece[0] == "wall":
            dk.wbox(bm, side, pos, a, b, 0.0, 1.2, -0.12, 0.12, PLINTH, lod=lod)
            if open_sides:
                dk.wbox(bm, side, pos, a, b, 1.2, PLATFORM + 1.1, -0.06, 0.04, CLADDING, lod=lod)
                dk.wbox(bm, side, pos, a, b, PLATFORM + 1.1, PLATFORM + 1.16, -0.1, 0.08, FRAME, lod=lod)
            else:
                glazing(bm, side, pos, a, b, 1.2, top, lod)
            continue
        swatch = piece[3]
        dk.wbox(bm, side, pos, a, b, 0.0, PLATFORM - 0.02, -0.12, 0.12, PLINTH, lod=lod)
        dk.wbox(bm, side, pos, a, b, 3.3, 3.5, -0.14, 0.14, FRAME, lod=lod)
        if not open_sides:
            glazing(bm, side, pos, a, b, 3.5, top, lod, transom=None)
        dk.wbox(bm, side, pos, a + 0.3, b - 0.3, 3.6, 4.2, 0.14, 0.24, (swatch, "metal"), lod=lod)
        if lod == 0:
            for c0, c1 in ((a, a + 0.16), (b - 0.16, b)):
                dk.wbox(bm, side, pos, c0, c1, PLATFORM - 0.02, 3.3, -0.14, 0.14, FRAME, c=0.01)
        _outside_door(bm, side, pos, a, b, swatch == EXIT, lod)
    dk.wbox(bm, side, pos, y0, y1, top, EAVE, -0.16, 0.16, CLADDING, lod=lod)
    if lod == 0:                                  # raised seams on the fascia every 1.2 m
        n = max(1, round((y1 - y0) / 1.2))
        for i in range(1, n):
            m = y0 + (y1 - y0) * i / n
            dk.wbox(bm, side, pos, m - 0.015, m + 0.015, top + 0.02, EAVE - 0.02, 0.16, 0.172, CLADDING)
    return _columns(bm, side, pos, y0, y1, [(d[0], d[1]) for d in doors], lod)


def end_wall(bm, side, pos, x0, x1, open_end, lod, glazed_gable=False):
    """A hall end ("front" -Y or "back" +Y): open (a deep clad header over the cabin opening) or closed like the side
    walls (plinth and glazing)."""
    top = EAVE - 1.4
    if open_end:
        dk.wbox(bm, side, pos, x0, x1, 6.2, EAVE, -0.25, 0.25, CLADDING, lod=lod)
        if lod == 0:
            dk.wbox(bm, side, pos, x0, x1, 6.08, 6.22, -0.3, 0.3, FRAME)
        return
    dk.wbox(bm, side, pos, x0, x1, 0.0, 1.2, -0.12, 0.12, PLINTH, lod=lod)
    glazing(bm, side, pos, x0, x1, 1.2, top, lod)
    dk.wbox(bm, side, pos, x0, x1, top, EAVE, -0.16, 0.16, CLADDING, lod=lod)


def hall_roof(bm, c, y0, y1, seed, lod, glazed_gables=False):
    """The barrel roof over the hall (design D2): one segmental arc lofted along the hall (rise 16 % of its width,
    25 cm thick) whose top is the snow-collecting roof slot, standing seams every 1.5 m, a fascia along both eaves,
    roof girders on the portal frames, the curved gable ends (clad, or glazed on the mid-station), the Heavy cap with
    the drooping lip (look-and-feel §8.5) and icicles under both eaves. Returns the ridge height."""
    over = ROOF_OVER
    half = c + 0.16 + over
    rise = 0.16 * 2 * half
    n = 8 if lod == 0 else 3
    arc = dtk.roof_profile(half, rise, n)
    t = 0.25
    ring = [(s, EAVE + z + t) for s, z in arc] + [(s, EAVE + z) for s, z in reversed(arc)]
    span = y1 - y0 + 2 * over
    m = max(2, round(span / 1.5))  # standing seams at i * span / m, 0 < i < m
    # The loft's inner rings sit midway between two seams, one every third gap (about 4.5 m), so every ring vertex
    # is equally far from the seam tubes: the vertex AO bake then stays even along the roof instead of beating
    # between rings under a seam and rings between seams (the dark creases of the design review).
    inner = [(i + 0.5) / m for i in range(1, m - 1, 3)] if lod == 0 else []
    ys = [y0 - over + span * u for u in [0.0, *inner, 1.0]]
    for f in dtk.profile_loft(bm, [ring] * len(ys), ys, ROOF_SLAB):
        f.normal_update()
        if f.normal.z > 0.3 and f.calc_center_median().z > EAVE + 0.2:
            dk.set_tag(bm, f, ROOF)
            f.smooth = True  # one smooth barrel; the eave edges and fascia stay sharp against the flat faces
    if lod == 0:
        for i in range(1, m):
            y = y0 - over + (y1 - y0 + 2 * over) * i / m
            dk.tube(bm, [(s, y, EAVE + z + t + 0.015) for s, z in arc], 0.03, ROOF, sides=3, caps=False)
        for sx in (-1, 1):
            dk.beam(bm, (sx * (half + 0.03), y0 - over, EAVE + 0.08), (sx * (half + 0.03), y1 + over, EAVE + 0.08),
                    0.06, 0.4, FRAME, c=0.01)
    # the curved gable ends between the eave line and the roof's underside
    rad = (half * half + rise * rise) / (2 * rise)
    w = c + 0.16
    arch = [(w - 2 * w * i / n) for i in range(n + 1)]
    for y, out in ((y0, -1), (y1, 1)):
        pts = [(s, y, EAVE + rise - rad + math.sqrt(rad * rad - s * s)) for s in arch] + [(-w, y, EAVE), (w, y, EAVE)]
        if glazed_gables:
            n0 = len(bm.faces)
            dk._poly(bm, [(x, y + out * -0.11, z) for x, _, z in pts], GLASS_TAG, Vector((0, out, 0)))
            flag(bm, n0, WINDOW_LAYER)
            if lod == 0:
                for s in arch[1:-1:2]:
                    zt = EAVE + rise - rad + math.sqrt(rad * rad - s * s)
                    dk.cbox(bm, (s - 0.04, y - 0.13 if out > 0 else y, EAVE), (s + 0.04, y if out > 0 else y + 0.13, zt), FRAME, c=0.0)
        else:
            dk._poly(bm, pts, CLADDING, Vector((0, out, 0)))
    dtk.roof_snow_cap(bm, y0, y1, half, rise, EAVE + t, seed, lod)
    for i, sx in enumerate((-1, 1)):
        # under the Heavy cap's drooping lip (its nose bottoms out 0.16-0.27 m past the eave, 0.12 m above it), clear
        # of the fascia and the glazing's mullions behind
        x = sx * (half + 0.2)
        dk.icicles(bm, (x, y0 - over + 0.3, EAVE + 0.15), (x, y1 + over - 0.3, EAVE + 0.15), seed=seed + i, lod=lod)
    _part("roof")
    return EAVE + rise + t


def girders(bm, c, ys, lod):
    if lod:
        return
    for y in ys:
        dk.beam(bm, (-c, y, GIRDER_Z), (c, y, GIRDER_Z), 0.25, 0.4, FRAME, c=0.01)


def banks(bm, c, y0, y1, doors, seed, lod):
    """Heavy snow banks along both long walls, open at the doors (steps and ramps)."""
    for i, (side, x) in enumerate((("right", c + 0.16 + ROOF_OVER + 0.45), ("left", -(c + 0.16 + ROOF_OVER + 0.45)))):
        gaps = [(a - y0 - 0.5, b - y0 + 0.5) for a, b, _ in doors.get(side, [])]
        dk.bank(bm, (x, y0, 0.0), (x, y1, 0.0), gaps=gaps, seed=seed + i, lod=lod)


def hall(bm, c, y0, y1, open_y0, open_y1, doors, seed, lod, open_sides=False):
    """The hall: side walls at x = +-c with their doors {"right": [...], "left": [...]}, ends, roof, girders, banks."""
    ys = side_wall(bm, "right", c, y0, y1, doors.get("right", []), lod, open_sides)
    side_wall(bm, "left", -c, y0, y1, doors.get("left", []), lod, open_sides)
    end_wall(bm, "front", y0, -c, c, open_y0, lod)
    end_wall(bm, "back", y1, -c, c, open_y1, lod)
    girders(bm, c, [min(max(y, y0 + 0.3), y1 - 0.3) for y in ys], lod)
    ridge = hall_roof(bm, c, y0, y1, seed, lod, glazed_gables=open_sides)
    banks(bm, c, y0, y1, doors, seed + 7, lod)
    _part("hall glazing" if not open_sides else "open sides")
    _part("portal frame")
    _part("plinth")
    return ridge


# --- station furniture ----------------------------------------------------------------------------------------------


def platform(bm, x0, x1, y0, y1, lod, edge_x=None):
    """A level platform, its stone walking surface at PLATFORM (1.0 m), with a yellow safety line along the cabin edge."""
    dk.gbox(bm, (x0, y0, -0.4), (x1, y1, PLATFORM - 0.05), CONCRETE, step=None, skip=("-z", "+z"))
    dk.gbox(bm, (x0, y0, PLATFORM - 0.05), (x1, y1, PLATFORM), PLATFORM_TOP, step=None if lod else 2.0, skip=("-z",))
    if lod == 0 and edge_x is not None:
        inner = 0.25 if edge_x == x0 else -0.25
        xa, xb = sorted((edge_x + inner, edge_x + inner * 1.6))
        dk.cbox(bm, (xa, y0, PLATFORM), (xb, y1, PLATFORM + 0.004), SAFETY, c=0.0, skip=("-z",))
    _part("platform")


def turnstiles(bm, x0, x1, y, gates, lod):
    """A turnstile line across a platform at y (design D6): posts with reader boxes between `gates` gates, each with a
    three-arm rotor. LOD1: one bar along the line."""
    z = PLATFORM
    if lod:
        dk.cbox(bm, (x0, y - 0.15, z), (x1, y + 0.15, z + 0.95), STEEL, c=0.0)
        return
    pitch = (x1 - x0) / gates
    for i in range(gates + 1):
        x = x0 + pitch * i
        dk.cbox(bm, (x - 0.07, y - 0.3, z), (x + 0.07, y + 0.3, z + 0.92), STEEL, c=0.015)
        dk.cbox(bm, (x - 0.06, y - 0.28, z + 0.92), (x + 0.06, y - 0.08, z + 1.04), READER, c=0.01)
    arm = pitch - 0.25
    for i in range(gates):
        hub = Vector((x0 + pitch * i + 0.1, y, z + 0.82))
        for k in range(3):                       # three arms 120 degrees apart in the gate's plane, one across it
            a = math.radians(120 * k)
            dk.beam(bm, hub, hub + Vector((math.cos(a) * arm, 0.0, math.sin(a) * min(arm, 0.5))), 0.035, 0.035, GALV)
    _part("turnstiles")


def control_room(bm, x0, x1, y0, y1, z0, lod):
    """A glazed control room on a slab or platform inside the hall: clad lower walls, dark cab glass (never lit)
    all round, corner posts, a flat roof and a desk."""
    dk.cbox(bm, (x0, y0, z0), (x1, y1, z0 + 1.0), CLADDING, c=0.02, lod=lod)
    dk.cbox(bm, (x0 + 0.04, y0 + 0.04, z0 + 1.0), (x1 - 0.04, y1 - 0.04, z0 + 2.1), lsk.HUT_GLASS, c=0.0)
    if lod == 0:
        for x in (x0, x1):
            for y in (y0, y1):
                dk.cbox(bm, (x - 0.05, y - 0.05, z0 + 1.0), (x + 0.05, y + 0.05, z0 + 2.1), FRAME, c=0.01)
        dk.cbox(bm, (x0 - 0.03, y0 - 0.03, z0 + 0.98), (x1 + 0.03, y1 + 0.03, z0 + 1.04), FRAME, c=0.0)
    dk.cbox(bm, (x0 - 0.15, y0 - 0.15, z0 + 2.1), (x1 + 0.15, y1 + 0.15, z0 + 2.35), FRAME, c=0.02, lod=lod)


def bullwheel(gauge, lod=0):
    """The turning bullwheel (a separate part the view spins): a bevelled rim with the cable groove at radius gauge/2
    and CABLE_HEIGHT (rim 5 cm beyond), spokes and a hub; the rim is the only galvanised part."""
    bm = new_bm()
    r = gauge / 2
    h = CABLE_HEIGHT
    if lod == 0:
        rim = [(r - 0.18, -0.12), (r + 0.03, -0.12), (r + 0.05, -0.10), (r + 0.05, -0.05), (r, 0.0),
               (r + 0.05, 0.05), (r + 0.05, 0.10), (r + 0.03, 0.12), (r - 0.18, 0.12)]
        lsk.lathe(bm, (0, 0, h), "z", rim, 32, GALV)
        lsk.lathe(bm, (0, 0, h), "z", [(0.0, -0.12), (0.46, -0.12), (0.5, -0.08), (0.5, 0.3), (0.46, 0.34),
                                       (0.0, 0.34)], 12, STEEL)
        for i in range(8):
            a = 2 * math.pi * i / 8
            d = Vector((math.cos(a), math.sin(a), 0))
            lsk.frame_member(bm, Vector((0, 0, h + 0.04)) + d * 0.48, Vector((0, 0, h + 0.04)) + d * (r - 0.17),
                             0.12, 0.18, RAIL, seams=None)
    else:
        lsk.lathe(bm, (0, 0, h), "z", [(r - 0.18, -0.12), (r + 0.05, -0.12), (r + 0.05, 0.12), (r - 0.18, 0.12)], 10, GALV)
        for a in (0.0, math.pi / 2):
            d = Vector((math.cos(a), math.sin(a), 0)) * (r - 0.17)
            dk.beam(bm, Vector((0, 0, h)) - d, Vector((0, 0, h)) + d, 0.14, 0.18, RAIL)
    return bm


def _line_sheaves(bm, x, y, lod):
    """Where the cable leaves the rail line in a mid-station: a four-sheave battery under the cable on a bracket
    (steel wheel bodies: the mid-station has no galvanised part near the cable height, which is how the report tells
    it has no bullwheel)."""
    z = CABLE_HEIGHT - 0.5
    dk.beam(bm, (x, y - 1.4, z), (x, y + 1.4, z), 0.16, 0.2, FRAME)
    inboard = -1 if x > 0 else 1
    dk.beam(bm, (x, y, z), (x + inboard * 0.6, y, z), 0.14, 0.14, FRAME)
    dk.beam(bm, (x + inboard * 0.6, y, z), (x + inboard * 0.6, y, GIRDER_Z), 0.14, 0.14, FRAME)
    if lod == 0:
        for i in range(4):
            llk.wheel(bm, (x, y - 1.05 + 0.7 * i, CABLE_HEIGHT - 0.22), 0.22, 0.12, 8, body=STEEL)
    _part("line sheaves")


def _drive(bm, r, lod):
    """Wheel shaft, the bed under the roof girders, the gearbox housing and the ribbed motor lying along the line."""
    lsk.lathe(bm, (0, 0, 0), "z", [(0.0, CABLE_HEIGHT + 0.34), (0.22, CABLE_HEIGHT + 0.34), (0.22, 5.75), (0.0, 5.75)],
              8 if lod == 0 else 4, STEEL)
    dk.cbox(bm, (-1.4, -(r + 1.2), 5.75), (1.4, 0.8, 5.95), FRAME, c=0.0)
    lsk.housing(bm, (-0.8, -0.7, 5.95), (0.8, 0.7, 6.75), MOTOR, seams_along="x", every=0.8, lod=lod)
    m0, m1 = -(r + 1.0), -0.7
    prof = [(0.0, m0), (0.45, m0)]
    if lod == 0:
        for k in range(6):
            yc = m0 + (m1 - m0) * (0.12 + 0.15 * k)
            prof += [(0.45, yc - 0.04), (0.5, yc - 0.04), (0.5, yc + 0.04), (0.45, yc + 0.04)]
    prof += [(0.45, m1), (0.0, m1)]
    lsk.lathe(bm, (0, 0, 6.35), "y", prof, 12 if lod == 0 else 4, MOTOR)
    _part("drive motor")


def _tensioner(bm, r, c, lod):
    """Tensioning carriage (top station, design D2): two rails behind the wheel, the yellow carriage over the shaft,
    the ram in a clad housing to its concrete anchor at the back wall, and a gallery over the back with a railing."""
    lsk.lathe(bm, (0, 0, 0), "z", [(0.0, CABLE_HEIGHT + 0.34), (0.22, CABLE_HEIGHT + 0.34), (0.22, 6.0), (0.0, 6.0)],
              8 if lod == 0 else 4, STEEL)
    for x in (-1.0, 1.0):
        lsk.frame_member(bm, (x, -1.4, 5.85), (x, r + 4.6, 5.85), 0.24, 0.28, FRAME, seams=None, lod=lod)
    lsk.housing(bm, (-1.3, -1.0, 6.0), (1.3, 1.0, 6.6), CARRIAGE, seams_along="x", every=0.65, lod=lod)
    lsk.housing(bm, (-0.6, 1.1, 6.0), (0.6, r + 4.6, 6.7), CLADDING, seams_along="y", every=0.9, lod=lod)
    dk.cbox(bm, (-1.0, r + 4.6, 0.0), (1.0, r + 6.0, 6.9), CONCRETE, c=0.03, lod=lod)
    if lod == 0:
        for x in (-1.0, 1.0):
            for y in (-0.7, 0.7):
                dk.tube(bm, [(x - 0.07, y, 5.98), (x + 0.07, y, 5.98)], 0.13, RUBBER, sides=6)
        dk.cbox(bm, (-0.7, r + 4.54, 4.0), (0.7, r + 4.6, 4.4), SAFETY, c=0.0)
    # the gallery behind the turnaround, on posts, reached from the back wall
    g0, g1, gz = r + 1.2, r + 4.5, 5.4
    llk.work_platform(bm, -(c - 0.3), c - 0.3, g0, g1, gz, rail=FRAME, rails=("-y",), lod=lod)
    if lod == 0:
        for x in (-(c - 0.5), -2.0, 2.0, c - 0.5):
            dk.cbox(bm, (x - 0.1, g0 + 0.1, 0.0), (x + 0.1, g0 + 0.3, gz - 0.06), FRAME, c=0.01)
    _part("tensioning carriage")
    _part("mezzanine")


def mezzanine(bm, x_wall, x_edge, y0, y1, lod):
    """The base station's mezzanine (design D2) over the exit platform on the drive side: a concrete slab on steel
    columns, a railing along its edge and the glazed control room on it."""
    xa, xb = sorted((x_wall, x_edge))
    z = 4.0
    dk.gbox(bm, (xa, y0, z), (xb, y1, z + 0.25), CONCRETE, step=None, skip=())
    for y in (y0 + 0.2, y1 - 0.2) if lod == 0 else (y0 + 0.2,):
        dk.cbox(bm, (x_edge - 0.1, y - 0.1, PLATFORM), (x_edge + 0.1, y + 0.1, z), FRAME, c=0.015, lod=lod)
    lsk.railing(bm, (x_edge, y0 + 0.1, z + 0.25), (x_edge, y1 - 0.1, z + 0.25), snow=False, lod=lod)
    s = 1 if x_wall > x_edge else -1
    control_room(bm, min(x_wall - s * 0.4, x_edge + s * 0.8), max(x_wall - s * 0.4, x_edge + s * 0.8),
                 y0 + 1.0, y1 - 1.5, z + 0.25, lod)
    _part("mezzanine")
    _part("control room")


def _sign(bm, sign, x, y, lod):
    if lod == 0:
        lsk.lift_sign(bm, sign, x, y, lod=lod)
    else:
        dk.cbox(bm, (x - 0.5, y, 1.6), (x + 0.5, y + 0.05, 2.3), lsk.SIGN_BOARD, c=0.0)
    _part("lift sign")


# --- stations -------------------------------------------------------------------------------------------------------


def base_station(spec, lod=0):
    """Drive station (design D2, D6): the glazed hall over the whole cabin rail with an open front where the line
    leaves, the rail with conveyor tyres, a parking rail branching off behind the turnaround, the drive over the
    bullwheel, the mezzanine with the control room over the exit platform, the machine room beside the hall, level
    platforms on both sides (entrance with a turnstile line on the up side, exit on the down side), steps and the maze
    outside the entrance, a ramp outside the exit, the glazed operator cabin and the lift sign. Returns (body, sign)."""
    LAST_PARTS.clear()
    bm, sign = new_bm(), new_bm()
    r, w = spec["gauge"] / 2, spec["width"]
    c = hall_half_width(spec)
    y0, y1 = -(r + 16.5), TERMINAL + 1.0
    edge = r + w / 2 + GAP
    doors = {"right": [(3.0, 6.0, ENTRANCE)], "left": [(3.0, 6.0, EXIT)]}
    hall(bm, c, y0, y1, False, True, doors, 101, lod)
    rail(bm, terminal_path(r, 1, 2.0 if lod == 0 else 4.0), lod, tyre_limit=TERMINAL - 0.4)
    _part("rail")
    if lod == 0:
        _part("conveyor tyres")
    # parking rail: off the back of the turnaround, splitting into two sidings under the hall's rear
    py = -r
    rail(bm, [(0.0, py, (1.0, 0.0)), (0.0, py - 2.0, (1.0, 0.0))], lod, tyre_limit=0.0)
    for side in (-1, 1):
        rail(bm, [(0.0, py - 2.0, (1, 0)), (side * 2.0, py - 5.0, (1, 0)), (side * 2.0, py - 15.0, (1, 0))], lod,
             tyre_limit=0.0, hanger_every=5.0)
    if lod == 0:
        dk.cbox(bm, (-2.6, py - 15.3, 0.0), (2.6, py - 15.0, 1.2), SAFETY, c=0.02)    # buffer stop wall
    _part("parking rail")
    platform(bm, edge, c - 0.12, 0.0, 13.0, lod, edge_x=edge)
    platform(bm, -(c - 0.12), -edge, 0.0, 13.0, lod, edge_x=-edge)
    platform(bm, -(r - 1.6), r - 1.6, 0.5, 12.0, lod)
    turnstiles(bm, edge + 0.45, c - 0.3, 6.5, 4, lod)
    mezzanine(bm, -(c - 0.12), -(edge + 0.45), 1.5, 11.5, lod)
    _drive(bm, r, lod)
    dtk._machine_room(bm, -c - 6.5, -c - 0.7, -(r + 13.0), -(r + 3.0), "left", 67, lod)
    _part("machine room")
    # outside the entrance: the maze up to the steps, the glazed operator cabin and the lift sign
    lsk.maze(bm, c + 3.4, c + 9.4, 3.0, 3, lane_w=0.95, open_end="x0", lod=lod)
    _part("maze")
    dtk._cabin(bm, c + 3.6, c + 6.4, 6.6, 9.4, "back", ("front", "left", "right"), 103, lod)
    _part("operator cabin")
    _sign(bm, sign, c + 8.0, 2.2, lod)
    lsk.unlit(bm)
    return bm, sign


def top_station(spec, lod=0):
    """Return station (design D2, D6): the same hall, rail and tyres, the housed tensioning carriage with the gallery
    over the back, the exit (unloading, up side, ramp outside) and the entrance for riders going down (boarding, down
    side, a shorter turnstile line, steps and maze outside), the glazed operator cabin and the lift sign. Returns
    (body, sign)."""
    LAST_PARTS.clear()
    bm, sign = new_bm(), new_bm()
    r, w = spec["gauge"] / 2, spec["width"]
    c = hall_half_width(spec)
    y0, y1 = -(TERMINAL + 1.0), r + 6.5
    edge = r + w / 2 + GAP
    doors = {"right": [(-6.0, -3.0, EXIT)], "left": [(-6.0, -3.0, ENTRANCE)]}
    hall(bm, c, y0, y1, True, False, doors, 111, lod)
    rail(bm, terminal_path(r, -1, 2.0 if lod == 0 else 4.0), lod, tyre_limit=TERMINAL - 0.4)
    _part("rail")
    if lod == 0:
        _part("conveyor tyres")
    platform(bm, edge, c - 0.12, -13.0, 0.0, lod, edge_x=edge)
    platform(bm, -(c - 0.12), -edge, -13.0, 0.0, lod, edge_x=-edge)
    platform(bm, -(r - 1.6), r - 1.6, -12.0, -0.5, lod)
    turnstiles(bm, -(c - 0.3), -(edge + 0.45), -6.6, 3, lod)
    _tensioner(bm, r, c, lod)
    lsk.maze(bm, -(c + 9.4), -(c + 3.4), -6.0, 2, lane_w=0.95, open_end="x1", lod=lod)
    _part("maze")
    dtk._cabin(bm, -(c + 6.4), -(c + 3.6), -10.6, -7.6, "front", ("back", "left", "right"), 113, lod)
    _part("operator cabin")
    _sign(bm, sign, -(c + 8.0), -11.4, lod)
    lsk.unlit(bm)
    return bm, sign


def mid_station(spec, lod=0):
    """Mid-station (design D2, D6): the same frame, plinth and roof in an open form (a waist-high clad panel on the
    long sides, glazing only in the curved gable ends), open at both ends where both cables leave the line, run
    straight through on rails with conveyor tyres past platforms on both outer sides, and rejoin it; no bullwheel.
    Sheave batteries where the cable leaves and rejoins the rail, a turnstile line at each platform's entrance, the
    control room between the rails and the lift sign. Returns (body, sign)."""
    LAST_PARTS.clear()
    bm, sign = new_bm(), new_bm()
    r, w = spec["gauge"] / 2, spec["width"]
    c = hall_half_width(spec)
    edge = r + w / 2 + GAP
    y0, y1 = -(MID_HALF + 1.0), MID_HALF + 1.0
    doors = {s: [(-6.0, -3.0, ENTRANCE), (3.0, 6.0, EXIT)] for s in ("right", "left")}
    hall(bm, c, y0, y1, True, True, doors, 121, lod, open_sides=True)
    for x in (r, -r):
        rail(bm, straight_path(x, -MID_HALF, MID_HALF, 2.0 if lod == 0 else 6.5), lod, tyre_limit=MID_HALF - 0.4)
        for y in (-(MID_HALF - 1.6), MID_HALF - 1.6):
            _line_sheaves(bm, x, y, lod)
    _part("rails")
    if lod == 0:
        _part("conveyor tyres")
    platform(bm, edge, c - 0.12, -10.0, 10.0, lod, edge_x=edge)
    platform(bm, -(c - 0.12), -edge, -10.0, 10.0, lod, edge_x=-edge)
    inner = r - w / 2 - GAP
    platform(bm, -inner, inner, -10.0, 10.0, lod)
    if lod == 0:
        for x in (-inner, inner):
            ex = x - 0.25 if x > 0 else x + 0.25
            xa, xb = sorted((x, ex))
            dk.cbox(bm, (xa, -10.0, PLATFORM), (xb, 10.0, PLATFORM + 0.004), SAFETY, c=0.0, skip=("-z",))
    turnstiles(bm, edge + 0.45, c - 0.3, -2.6, 4, lod)
    turnstiles(bm, -(c - 0.3), -(edge + 0.45), -2.6, 4, lod)
    half = min(1.3, inner - 0.3)
    control_room(bm, -half, half, -1.6, 1.6, PLATFORM, lod)
    _part("control room")
    _sign(bm, sign, c + 3.4, -8.0, lod)
    lsk.unlit(bm)
    return bm, sign


def parking_slots(spec):
    """Where spare cabins stand on the base station's parking sidings (grip points, station frame)."""
    r = spec["gauge"] / 2
    return [(side * 2.0, -r - 6.5 - 2.6 * k, CABLE_HEIGHT) for side in (-1, 1) for k in range(4)]


# --- towers ---------------------------------------------------------------------------------------------------------

TOWER_MIN = 8                 # GondolaLiftCatalogue tower heights, ground to cable, 1 m steps
TOWER_MAX = 40
SHEAVES = 8                   # sheaves per train (LOD0)
ARM_Z = 1.3                   # crossarm above the cable point on both variants


def tower_head(gauge, compression, lod=0):
    """A gondola tower head (design D7), pivot = cable point, mast socket HEAD_OFFSET below: the sleeve over the wide
    mast, a bevelled box-girder crossarm above the cable on both variants (so the cabins' hangers pass under it on the
    outboard side) with a grated walkway and railing along it, an inboard hanger down to an eight-sheave train (the
    detachable kit's, individual wheels) under (support) or over (compression) each cable at x = +-gauge/2, rope
    catchers outboard of every train, a maintenance gantry and the tower number plate. The cable passes the sheaves of
    both variants at the pivot height."""
    bm = new_bm()
    r = gauge / 2
    llk.sleeve(bm, -HEAD_OFFSET - 0.25, ARM_Z + 0.25, dtk.MAST_RADIUS + 0.04, 0.4, FRAME, lod=lod)
    dk.beam(bm, (-(r + 0.7), 0, ARM_Z), (r + 0.7, 0, ARM_Z), 0.42, 0.5, ARM, c=0.04, lod=lod)
    for side in (-1, 1):
        x = side * r
        inboard = x - side * 0.45
        rocker = dtk._train(bm, x, compression, SHEAVES, lod=lod)
        dk.beam(bm, (inboard, 0, ARM_Z), (inboard, 0, rocker), 0.2, 0.2, FRAME, lod=lod)
        dk.beam(bm, (inboard, 0, rocker), (x, 0, rocker), 0.16, 0.16, FRAME, lod=lod)
        if lod == 0:                     # rope catchers: a post outboard of the train at both ends, past the cable line,
            half = (SHEAVES - 1) * 0.46 / 2 + 0.2      # with its horn bent outwards (never over or under the cable)
            s = 1 if compression else -1
            for y in (-half, half):
                xo = x + side * 0.2
                dk.beam(bm, (xo, y, rocker), (xo, y, -s * 0.12), 0.05, 0.05, GALV)
                dk.beam(bm, (xo, y, -s * 0.12), (xo + side * 0.12, y, -s * 0.2), 0.05, 0.05, GALV)
    if lod == 0:
        llk.work_platform(bm, -(r + 0.6), r + 0.6, -0.95, -0.25, ARM_Z - 0.25, rail=GALV, rails=("-y",), lod=lod)
        dk.beam(bm, (0, 0, ARM_Z + 0.25), (0, 0, ARM_Z + 1.6), 0.14, 0.14, FRAME)
        dk.beam(bm, (-1.2, 0, ARM_Z + 1.6), (1.2, 0, ARM_Z + 1.6), 0.12, 0.12, FRAME)
        lsk.number_plate(bm, bm, 0.0, -0.45, -1.4, height=0.2, lod=lod)
    return bm


# --- cabins ---------------------------------------------------------------------------------------------------------

CABIN_DEPTH = 2.0             # along the line
CORNER = 0.25                 # the cabin's rounded corners (radius)
CHAMFER = CORNER
INSIDE_HEIGHT = 2.3           # floor to ceiling at the door (spec 2.2-2.5)
SILL = 1.0                    # body up to the window sill, above the floor
DOOR_HALF = 0.5               # the door opening runs from y = -0.5 to +0.5: 1.0 m clear
SEAT_HEIGHT = 0.45
BENCH_DEPTH = 0.42


def _rounded(hw, hd, c, nseg):
    """The cabin's plan: a rectangle with rounded corners (nseg segments per corner), counter-clockwise from the +X
    side's -Y end; the +X straight side (the door side) runs from point nseg to nseg + 1."""
    pts = []
    for cx, cy, a0 in ((hw - c, -hd + c, -90), (hw - c, hd - c, 0), (-hw + c, hd - c, 90), (-hw + c, -hd + c, 180)):
        for i in range(nseg + 1):
            a = math.radians(a0 + 90.0 * i / nseg)
            pts.append((cx + c * math.cos(a), cy + c * math.sin(a)))
    return pts


def _band(bm, ring, z0, z1, tag, skip=None):
    n = len(ring)
    for i in range(n):
        if skip is not None and i == skip:
            continue
        (xa, ya), (xb, yb) = ring[i], ring[(i + 1) % n]
        dk._poly(bm, [(xa, ya, z0), (xb, yb, z0), (xb, yb, z1), (xa, ya, z1)], tag,
                 Vector(((xa + xb) / 2, (ya + yb) / 2, 0.0)))


def sitting_points(spec):
    """Middle of each place on the two benches, in the cabin frame (grip at the origin): the back bench (facing +Y)
    first, then the front bench (facing -Y), seats/2 on each across the cabin's width."""
    per = spec["seats"] // 2
    w = spec["width"] - 0.2
    z = -GRIP_TO_FLOOR + SEAT_HEIGHT + 0.02
    yb = -CABIN_DEPTH / 2 + 0.08 + BENCH_DEPTH / 2
    pts = []
    for y in (yb, -yb):
        for i in range(per):
            pts.append((-w / 2 + w / per * (i + 0.5), y, z))
    return pts


def cabin(spec, doors_open, lod=0):
    """A gondola cabin (design D5): the detachable grip with its running wheels, the hanger arm down to a yoke on the
    roof cap, the body (BODY_LAYER, the colour slot) up to the window sill with rounded corners, windows all round
    (WINDOW_LAYER) in a frame ring with posts, a body band under the roof and the rounded roof cap (snow-collecting
    roof slot), two padded benches facing each other, ski racks with skis on both end walls, and two sliding door
    leaves in the middle of the +X side, each with its glass, a rubber edge at the seam and a handle recess: closed in
    the opening, or open, slid aside along the outside of the wall on their rail. LOD1: the same shape with one
    segment per corner, body and window band, roof, hanger, the leaves when open and the rack holders."""
    bm = new_bm()
    hw, hd = spec["width"] / 2, CABIN_DEPTH / 2
    f = -GRIP_TO_FLOOR
    sill, top = f + SILL, f + INSIDE_HEIGHT
    nseg = 3 if lod == 0 else 1
    ring = _rounded(hw, hd, CORNER, nseg)
    door = nseg if lod == 0 else None

    roof_top = top + (0.27 if lod == 0 else 0.22)

    # Faces are added in submesh order (Unity orders a mesh's submeshes by the first face of each material): a palette
    # face first (the grip or the hanger), then the roof, the windows and the body, so every cabin imports as palette 0,
    # roof 1, windows 2, body 3 in both poses and LODs.
    if lod > 0:
        dk.beam(bm, (0, 0, 0.1), (0, 0, roof_top), 0.12, 0.12, STEEL)
    else:
        # grip on the cable with two running wheels on a carriage, the hanger arm and its yoke on the roof cap
        llk.grip(bm, length=0.5)
        dk.cbox(bm, (-0.06, -0.3, 0.1), (0.06, 0.3, 0.17), GALV, c=0.0)
        for y in (-0.22, 0.22):
            dk.tube(bm, [(-0.06, y, 0.25), (0.06, y, 0.25)], 0.12, TYRE, sides=6)
        # design D5: one bent arm from the grip, out over the -X side of the roof cap and back in to the roof centre
        llk.hanger(bm, [(0, 0, -0.2), (0, 0, -0.36), (-0.36, 0, -0.5), (-0.5, 0, roof_top + 0.2),
                        (-0.26, 0, roof_top + 0.08), (0, 0, roof_top + 0.05)], r=0.06, tag=STEEL)
        # the yoke where the arm meets the roof cap
        dk.cbox(bm, (-0.16, -0.12, roof_top - 0.02), (0.16, 0.12, roof_top + 0.06), STEEL, c=0.0)

    # roof cap: a rounded shell over the body that collects snow
    rr = _rounded(hw + 0.04, hd + 0.04, CORNER + 0.04, nseg)
    if lod == 0:
        rings = [[(x, y, top) for x, y in rr], [(x, y, top + 0.1) for x, y in rr],
                 [(x * 0.9, y * 0.9, top + 0.2) for x, y in rr], [(x * 0.62, y * 0.62, roof_top) for x, y in rr]]
    else:
        rings = [[(x, y, top) for x, y in rr], [(x * 0.8, y * 0.8, roof_top) for x, y in rr]]
    dk.loft(bm, rings, ("slate", "metal", True), caps=True)

    # windows
    n0 = len(bm.faces)
    _band(bm, ring, sill, top - 0.12, GLASS_TAG, skip=door)
    if door is not None:
        for s in (-1, 1):
            y0, y1 = sorted((s * DOOR_HALF, s * (hd - CORNER)))
            dk._poly(bm, [(hw, y0, sill), (hw, y1, sill), (hw, y1, top - 0.12), (hw, y0, top - 0.12)], GLASS_TAG, Vector((1, 0, 0)))
    flag(bm, n0, WINDOW_LAYER)

    # body: the band up to the sill, the band under the roof, the door side's panels beside the opening, the floor
    n0 = len(bm.faces)
    _band(bm, ring, f - 0.12, sill, BODY_TAG, skip=door)
    _band(bm, ring, top - 0.12, top, BODY_TAG)
    if door is not None:
        for s in (-1, 1):
            y0, y1 = sorted((s * DOOR_HALF, s * (hd - CORNER)))
            dk._poly(bm, [(hw, y0, f - 0.12), (hw, y1, f - 0.12), (hw, y1, sill), (hw, y0, sill)], BODY_TAG, Vector((1, 0, 0)))
    dk._poly(bm, [(x, y, f - 0.12) for x, y in ring], BODY_TAG, Vector((0, 0, -1)))
    flag(bm, n0, BODY_LAYER)

    if lod > 0:
        if doors_open:
            for s in (-1, 1):
                n0 = len(bm.faces)
                y0, y1 = sorted((s * DOOR_HALF, s * 2 * DOOR_HALF))
                dk.cbox(bm, (hw + 0.035, y0, f), (hw + 0.085, y1, top - 0.1), BODY_TAG, c=0.0)
                flag(bm, n0, BODY_LAYER)
        for s in (-1, 1):
            dk.cbox(bm, (-hw * 0.6, s * (hd + 0.06), f + 0.3), (hw * 0.6, s * (hd + 0.12), f + 1.4), GALV, c=0.0)
        return bm

    # window frames: a ring at the sill (open over the doorway) and at the head, posts at the straight sides' ends
    head = top - 0.12
    loop = ring[door + 1:] + ring[:door + 1]
    dk.tube(bm, [(hw, DOOR_HALF, sill)] + [(x, y, sill) for x, y in loop] + [(hw, -DOOR_HALF, sill)], 0.03, WFRAME,
            sides=4, caps=False)
    dk.tube(bm, [(x, y, head) for x, y in ring + ring[:1]], 0.03, WFRAME, sides=4, caps=False)
    posts = [ring[k * (nseg + 1)] for k in range(4)] + [ring[k * (nseg + 1) + nseg] for k in range(4)]
    posts += [(hw, -DOOR_HALF), (hw, DOOR_HALF)]
    for x, y in posts:
        dk.beam(bm, (x, y, sill), (x, y, head), 0.05, 0.05, WFRAME)


    # benches across the cabin at both ends, facing each other, with backrests against the end walls
    for s in (-1, 1):
        y_wall = s * (hd - 0.08)
        y_edge = s * (hd - 0.08 - BENCH_DEPTH)
        dk.cbox(bm, (-hw + 0.14, min(y_wall, y_edge), f), (hw - 0.14, max(y_wall, y_edge), f + SEAT_HEIGHT), PADDING, c=0.025)
        dk.cbox(bm, (-hw + 0.14, min(y_wall, y_wall - s * 0.1), f + SEAT_HEIGHT), (hw - 0.14, max(y_wall, y_wall - s * 0.1), f + SEAT_HEIGHT + 0.5),
                PADDING, c=0.02)

    # ski racks on both end walls: two rails on brackets and three pairs of skis
    for s in (-1, 1):
        yb = s * (hd + 0.1)
        for z in (f + 0.3, f + 1.3):
            dk.beam(bm, (-hw * 0.65, yb, z), (hw * 0.65, yb, z), 0.05, 0.1, GALV)
            for x in (-hw * 0.65, hw * 0.65):
                dk.beam(bm, (x, s * hd, z), (x, yb, z), 0.04, 0.04, GALV)
        for i, (sx, tag) in enumerate(zip((-0.45, 0.0, 0.45), SKIS)):
            x = sx * hw * 1.1
            for dx in (-0.05, 0.05):
                dk.cbox(bm, (x + dx - 0.035, yb + s * 0.04, f + 0.12), (x + dx + 0.035, yb + s * 0.06, f + 1.78), tag, c=0.0)

    # sliding doors: two leaves, body below the sill, glass above, a rubber edge at the seam and a handle recess
    for s in (-1, 1):
        if doors_open:
            x, ya, yb2 = hw + 0.06, s * DOOR_HALF, s * (2 * DOOR_HALF)
        else:
            x, ya, yb2 = hw + 0.01, s * 0.006, s * DOOR_HALF
        y0, y1 = sorted((ya, yb2))
        n0 = len(bm.faces)
        dk.cbox(bm, (x - 0.025, y0, f - 0.05), (x + 0.025, y1, sill), BODY_TAG, c=0.0)
        flag(bm, n0, BODY_LAYER)
        n0 = len(bm.faces)
        dk._poly(bm, [(x + 0.026, y0, sill), (x + 0.026, y1, sill), (x + 0.026, y1, top - 0.14), (x + 0.026, y0, top - 0.14)],
                 GLASS_TAG, Vector((1, 0, 0)))
        flag(bm, n0, WINDOW_LAYER)
        dk.beam(bm, (x, y0, top - 0.14), (x, y1, top - 0.14), 0.05, 0.05, WFRAME)
        ye = ya + s * 0.012                       # the leading edge at the seam
        dk.cbox(bm, (x - 0.03, min(ya, ye), f - 0.05), (x + 0.03, max(ya, ye), top - 0.14), RUBBER, c=0.0)
        yh = ya + s * 0.08
        dk.cbox(bm, (x + 0.02, min(yh, yh + s * 0.1), f + 0.9), (x + 0.03, max(yh, yh + s * 0.1), f + 1.0), WFRAME, c=0.0)
    dk.beam(bm, (hw + 0.06, -2 * DOOR_HALF, top - 0.06), (hw + 0.06, 2 * DOOR_HALF, top - 0.06), 0.05, 0.05, WFRAME)
    return bm


CABIN_PARTS = ("Cabin_DoorsClosed", "Cabin_DoorsOpen")
