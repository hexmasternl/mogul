"""Lodging-only parts on the detail kit (game-art-detail-lodging design §1-§4): the parts the chalets, guesthouses
and hostels need that the shared building parts (`building_parts`, imported as `k`) do not have. Built from the kit
primitives (`dk.wbox`, `dk.cbox`, `dk.beam`, `dk.tube`, `dk.loft`), never as new shared helpers.

Frame as in building_parts: X = width, Y = depth with the FRONT at -Y, Z up, metres. Every part takes the
`k.Build` of one LOD; props are LOD0 only and are recorded in `b.props` as (name, x, y) for the report (spec "Props
say what the building is": within 1.5 m of the walls and inside the footprint).
"""
import math

from mathutils import Vector

import building_parts as k
import detail_kit as dk
import mogul_blender as mb

GLASS = ("glass", "glass")
FRAME = ("snow", "plain")              # white window frames, as dk.window
DARK = k.DARK
STEEL = k.STEEL
STEEL_TOP = ("steel", "metal", True)
STAVES = ("timber", "planks_v")
LID = ("timber-dark", "plain")
SURROUND = ("sand", "plain")           # guesthouse: painted window surrounds (design §2)
PANEL = ("rental-blue", "plaster")     # hostel: painted panels between the window columns (design §2)
SIGN_BOARD = ("timber-dark", "planks_h")
PAPER = (("snow", "plain"), ("lemon", "plain"), ("pink", "plain"), ("turquoise", "plain"))


def record(b, name, x, y):
    """A prop for the report (LOD0 only)."""
    if b.detail:
        if not hasattr(b, "props"):
            b.props = []
        b.props.append((name, x, y))


# --- glazing --------------------------------------------------------------------------------------------------------


def glazed_gable(b, side, pos, a, width, z0, z1, pane=1.1):
    """The chalet's big glazed gable front in an opening `gable` cut (centre `a`, `width`, z0..z1): glass 11 cm
    behind the wall face, one night window per pane (its own seed), a white frame round it, mullions about every
    `pane` m and a transom at 70 %; a sill below. LOD1 keeps the glass and the sill."""
    n = max(1, round(width / pane))
    l, r = a - width / 2, a + width / 2
    out = dk.OUT[side]
    for i in range(n):
        p0, p1 = l + width * i / n, l + width * (i + 1) / n
        pts = [dk.wall_point(side, pos, p0, z0, -0.11), dk.wall_point(side, pos, p1, z0, -0.11),
               dk.wall_point(side, pos, p1, z1, -0.11), dk.wall_point(side, pos, p0, z1, -0.11)]
        pane_face = dk._poly(b.bm, pts, GLASS, out)
        dk.night(b.bm, [pane_face], mb.NIGHT_WINDOW, mb.part_seed(dk.wall_point(side, pos, (p0 + p1) / 2, (z0 + z1) / 2)))
    dk.wbox(b.bm, side, pos, l - 0.12, r + 0.12, z0 - 0.07, z0, -0.11, 0.09, DARK, c=0.012, lod=b.lod)
    if not b.detail:
        return
    fw = 0.08
    dk.wbox(b.bm, side, pos, l, l + fw, z0, z1, -0.12, -0.04, FRAME)
    dk.wbox(b.bm, side, pos, r - fw, r, z0, z1, -0.12, -0.04, FRAME)
    dk.wbox(b.bm, side, pos, l + fw, r - fw, z1 - fw, z1, -0.12, -0.04, FRAME)
    dk.wbox(b.bm, side, pos, l + fw, r - fw, z0, z0 + fw, -0.12, -0.04, FRAME)
    for i in range(1, n):
        m = l + width * i / n
        dk.wbox(b.bm, side, pos, m - 0.035, m + 0.035, z0 + fw, z1 - fw, -0.11, -0.05, FRAME)
    zt = z0 + 0.7 * (z1 - z0)
    dk.wbox(b.bm, side, pos, l + fw, r - fw, zt - 0.03, zt + 0.03, -0.11, -0.05, FRAME)
    dk.wbox(b.bm, side, pos, l - 0.1, r + 0.1, z1, z1 + 0.14, 0.0, 0.04, DARK)
    b.roll(dk.wall_point(side, pos, l - 0.1, z0, 0.0), dk.wall_point(side, pos, r + 0.1, z0, 0.0), 0.16, 0.09)


def frame_ring(b, side, pos, l, r, z0, z1, fw=0.07, d_face=-0.04, d_back=-0.11, tag=FRAME):
    """A window frame as one ring: the front face (4 quads) and the inner faces down to the glass (4 quads), 16
    triangles instead of four 12-triangle boxes (design §5 cut, budget-tight windows)."""
    p = lambda aa, z, d: dk.wall_point(side, pos, aa, z, d)
    out, al = dk.OUT[side], dk.along_vec(side)
    o = [(l, z0), (r, z0), (r, z1), (l, z1)]
    i = [(l + fw, z0 + fw), (r - fw, z0 + fw), (r - fw, z1 - fw), (l + fw, z1 - fw)]
    inward = [k.UP, -al, -k.UP, al]
    for n in range(4):
        m = (n + 1) % 4
        dk._poly(b.bm, [p(*o[n], d_face), p(*o[m], d_face), p(*i[m], d_face), p(*i[n], d_face)], tag, out)
        dk._poly(b.bm, [p(*i[n], d_face), p(*i[m], d_face), p(*i[m], d_back), p(*i[n], d_back)], tag, inward[n])


def small_window(b, side, pos, a, sill, w=0.9, h=1.0, shutters=False, mullion=False):
    """A lean window in an opening `storey` cut (design §5 cuts: the hostel's identical small windows, and the back
    and side windows of the chalets and guesthouses): glass 11 cm behind the face (a night window with its own
    seed), a white frame ring, an optional mullion, a dark head trim, a sill 9 cm proud with its snow plate and
    roll, optional louvre shutters. LOD1 keeps glass and sill."""
    l, r, t = a - w / 2, a + w / 2, sill + h
    out = dk.OUT[side]
    p = lambda aa, z, d: dk.wall_point(side, pos, aa, z, d)
    pane = dk._poly(b.bm, [p(l, sill, -0.11), p(r, sill, -0.11), p(r, t, -0.11), p(l, t, -0.11)], GLASS, out)
    dk.night(b.bm, [pane], mb.NIGHT_WINDOW, mb.part_seed(p(a, (sill + t) / 2, 0.0)))
    dk.wbox(b.bm, side, pos, l - 0.08, r + 0.08, sill - 0.06, sill, -0.11, 0.09, DARK)
    dk._poly(b.bm, [p(l - 0.08, sill + 0.003, -0.04), p(r + 0.08, sill + 0.003, -0.04), p(r + 0.08, sill + 0.003, 0.09),
                    p(l - 0.08, sill + 0.003, 0.09)], k.DARK_TOP, k.UP)
    b.roll(p(l - 0.08, sill, 0.0), p(r + 0.08, sill, 0.0), 0.14, 0.08, profile=1)
    if not b.detail:
        return
    frame_ring(b, side, pos, l, r, sill, t)
    if mullion:
        dk.wbox(b.bm, side, pos, a - 0.03, a + 0.03, sill + 0.07, t - 0.07, -0.10, -0.05, FRAME)
    dk.wbox(b.bm, side, pos, l - 0.08, r + 0.08, t, t + 0.1, 0.0, 0.04, DARK)
    if shutters:
        for s0, s1 in ((l - 0.08 - w / 2, l - 0.08), (r + 0.08, r + 0.08 + w / 2)):
            dk.wbox(b.bm, side, pos, s0, s1, sill, t, 0.02, 0.05, ("motor-green", "louvre"))


def balcony_door(b, side, pos, a, z0, w=0.9, h=2.1):
    """A lean glazed balcony door in an opening `storey` cut (hostel balconies, look-and-feel §7.3 "a door to every
    balcony"): a dark leaf 10 cm in with a glazed upper part (a night window with its own seed), the frame as one
    ring and a head trim. LOD1 keeps the leaf and the glass."""
    l, r, t = a - w / 2, a + w / 2, z0 + h
    out = dk.OUT[side]
    p = lambda aa, z, d: dk.wall_point(side, pos, aa, z, d)
    zg = z0 + 0.9
    dk._poly(b.bm, [p(l, z0, -0.1), p(r, z0, -0.1), p(r, zg, -0.1), p(l, zg, -0.1)], ("timber-dark", "planks_v"), out)
    pane = dk._poly(b.bm, [p(l, zg, -0.11), p(r, zg, -0.11), p(r, t, -0.11), p(l, t, -0.11)], GLASS, out)
    dk.night(b.bm, [pane], mb.NIGHT_WINDOW, mb.part_seed(p(a, (zg + t) / 2, 0.0)))
    if not b.detail:
        return
    frame_ring(b, side, pos, l, r, z0, t, fw=0.07, d_back=-0.1)
    dk.wbox(b.bm, side, pos, l - 0.08, r + 0.08, t, t + 0.1, 0.0, 0.04, DARK)


def corner_boards(b, x0, x1, y0, y1, z0, z1, width=0.18, proud=0.04, tag=DARK):
    """Corner boards from z0 to z1 without bevels or caps (8 triangles a corner; the budget-tight hostel)."""
    if not b.detail:
        return
    for cx, sx in ((x0, -1), (x1, 1)):
        for cy, sy in ((y0, -1), (y1, 1)):
            lo = (min(cx - sx * width, cx + sx * proud), min(cy - sy * width, cy + sy * proud), z0)
            hi = (max(cx - sx * width, cx + sx * proud), max(cy - sy * width, cy + sy * proud), z1)
            dk.gbox(b.bm, lo, hi, tag, step=None, skip=("+z", "-z"))


def surround(b, side, pos, a, sill, w, h, tag=SURROUND):
    """A painted surround 12 cm wide round a window, 1.5 cm proud of the wall, just outside the window trim."""
    if not b.detail:
        return
    l, r, t = a - w / 2 - 0.10, a + w / 2 + 0.10, sill + h + 0.155
    for a0, a1, z0, z1 in ((l - 0.12, l, sill - 0.19, t + 0.12), (r, r + 0.12, sill - 0.19, t + 0.12),
                           (l, r, t, t + 0.12), (l, r, sill - 0.19, sill - 0.07)):
        dk.wbox(b.bm, side, pos, a0, a1, z0, z1, 0.0, 0.015, tag)


# --- signs and boards -----------------------------------------------------------------------------------------------


def hanging_sign(b, side, pos, a, z, out=0.9, board=(0.8, 0.5), colour=("motor-green", "plain")):
    """A board hanging from a wrought bracket by the entrance, with a small sign lamp above it (a night entrance
    light, all LODs; returns its seed). The board faces along the wall so it reads from the street."""
    al = dk.along_vec(side)
    p = lambda aa, zz, dd: dk.wall_point(side, pos, aa, zz, dd)
    bw, bh = board
    dk.beam(b.bm, p(a, z, 0.0), p(a, z, out), 0.05, 0.05, ("graphite", "metal"))
    if b.detail:
        dk.beam(b.bm, p(a, z - 0.45, 0.0), p(a, z - 0.02, out * 0.6), 0.03, 0.03, ("graphite", "metal"))
        for d in (out * 0.35, out * 0.85):
            dk.beam(b.bm, p(a, z - 0.12, d), p(a, z, d), 0.015, 0.015, ("graphite", "metal"))
    c = p(a, z - 0.12 - bh / 2, out * 0.6)
    e = dk.OUT[side]
    lo = c - e * (bw / 2) - al * 0.025 - Vector((0, 0, bh / 2))
    hi = c + e * (bw / 2) + al * 0.025 + Vector((0, 0, bh / 2))
    dk.cbox(b.bm, tuple(min(lo[i], hi[i]) for i in range(3)), tuple(max(lo[i], hi[i]) for i in range(3)), colour,
            c=0.015, lod=b.lod)
    if b.detail:   # a gilt plaque on both faces
        for s in (-1, 1):
            q = c + al * (s * 0.03)
            lo = q - e * (bw / 2 - 0.08) - Vector((0, 0, bh / 2 - 0.1))
            hi = q + e * (bw / 2 - 0.08) + Vector((0, 0, bh / 2 - 0.1)) + al * (s * 0.005)
            dk.gbox(b.bm, tuple(min(lo[i], hi[i]) for i in range(3)), tuple(max(lo[i], hi[i]) for i in range(3)),
                    ("brass", "metal"), step=None)
    n0 = len(b.bm.faces)
    dk.wbox(b.bm, side, pos, a - 0.06, a + 0.06, z + 0.06, z + 0.16, out - 0.06, out + 0.06, ("lit-warm", "lit"))
    seed = dk.night(b.bm, dk._since(b.bm, n0), mb.NIGHT_ENTRANCE, mb.part_seed(p(a, z + 0.11, out)))
    dk.wbox(b.bm, side, pos, a - 0.08, a + 0.08, z + 0.16, z + 0.2, out - 0.08, out + 0.08, ("graphite", "metal"))
    b.roll(p(a, z + 0.03, 0.05), p(a, z + 0.03, out), 0.08, 0.06)
    return seed


def noticeboard(b, side, pos, a, z=1.0, w=1.2, h=0.9):
    """A framed noticeboard on the wall by the hostel door with a few pinned sheets and a little roof (LOD0)."""
    if not b.detail:
        return
    l, r = a - w / 2, a + w / 2
    dk.wbox(b.bm, side, pos, l, r, z, z + h, 0.0, 0.05, ("cushion", "plain"), c=0.008)
    for a0, a1, z0, z1 in ((l - 0.05, l, z - 0.05, z + h + 0.05), (r, r + 0.05, z - 0.05, z + h + 0.05),
                           (l, r, z - 0.05, z), (l, r, z + h, z + h + 0.05)):
        dk.wbox(b.bm, side, pos, a0, a1, z0, z1, 0.0, 0.07, DARK)
    for i, (u, v, sw, sh) in enumerate(((0.1, 0.45, 0.3, 0.38), (0.45, 0.5, 0.25, 0.32), (0.75, 0.4, 0.3, 0.4),
                                        (0.2, 0.08, 0.35, 0.3), (0.62, 0.06, 0.3, 0.28))):
        dk.wbox(b.bm, side, pos, l + u * w, l + u * w + sw, z + v * h, z + v * h + sh * h, 0.05, 0.055,
                PAPER[i % len(PAPER)])
    dk.wbox(b.bm, side, pos, l - 0.12, r + 0.12, z + h + 0.05, z + h + 0.12, 0.0, 0.2, DARK, c=0.01,
            over={"+z": k.SLATE_TOP})
    c = dk.wall_point(side, pos, a, 0.0, 0.1)
    record(b, "noticeboard", c.x, c.y)


# --- balconies, terrace, hot tub -------------------------------------------------------------------------------------


def metal_balcony(b, side, pos, a0, a1, z, depth=0.9, height=1.0):
    """A simple hostel balcony: a 12 cm steel slab (top in the roof slot), a steel top rail and bottom rail on posts
    with square balusters every 0.45 m (LOD0); LOD1 the slab, the top rail and a flat rail panel."""
    dk.wbox(b.bm, side, pos, a0, a1, z - 0.12, z, 0.0, depth, STEEL, c=0.0, lod=b.lod, over={"+z": STEEL_TOP})
    p = lambda aa, zz, dd: dk.wall_point(side, pos, aa, zz, dd)
    e = depth - 0.04
    corners = [p(a0 + 0.03, z, 0.02), p(a0 + 0.03, z, e), p(a1 - 0.03, z, e), p(a1 - 0.03, z, 0.02)]
    up = Vector((0, 0, height))
    dk.tube(b.bm, [c + up for c in corners], 0.025, STEEL, sides=4 if not b.detail else 6)
    b.roll(corners[1] + up + Vector((0, 0, 0.02)), corners[2] + up + Vector((0, 0, 0.02)), 0.1, 0.1, lod1=True)
    if not b.detail:
        dk.wbox(b.bm, side, pos, a0 + 0.03, a1 - 0.03, z + 0.1, z + height - 0.05, e - 0.01, e, STEEL)
        return
    dk.tube(b.bm, [c + Vector((0, 0, 0.1)) for c in corners], 0.015, STEEL, sides=4)
    for c in corners[1:3]:
        dk.tube(b.bm, [c, c + up], 0.025, STEEL, sides=4)
    n = max(2, int((a1 - a0) / 0.45))
    for i in range(1, n):
        q = corners[1].lerp(corners[2], i / n)
        dk.beam(b.bm, q + Vector((0, 0, 0.1)), q + up, 0.02, 0.02, STEEL)


def terrace(b, x0, x1, y_out, y_wall, opening, carved=True):
    """The chalet's front terrace: a 30 cm deck (`deck-timber` boards, top in the roof slot) from the footprint
    edge to the front wall, carved-board railings along the front and the sides with an opening and a step for the
    entrance path."""
    zd = 0.3
    dk.gbox(b.bm, (x0, y_out, 0.0), (x1, y_wall, zd), k.DECK, step=1.0 if b.detail else None,
            over={"+z": k.DECK_TOP}, skip=("-z",))
    yp = y_out + 0.08
    a0, a1 = opening
    for s0, s1 in ((x0 + 0.08, a0), (a1, x1 - 0.08)):
        if s1 - s0 > 0.3:
            k.railing(b, (s0, yp, zd), (s1, yp, zd), 0.9, carved)
    for x in (x0 + 0.08, x1 - 0.08):
        k.railing(b, (x, yp, zd), (x, y_wall - 0.05, zd), 0.9, carved, posts=False)
    dk.cbox(b.bm, (a0, y_out - 0.0, 0.0), (a1, y_out + 0.4, 0.15), k.DECK, c=0.01, lod=b.lod,
            over={"+z": k.DECK_TOP})
    b.gap("front", a0 - 0.5, a1 + 0.5)
    return zd


def _circle(cx, cy, z, r, n):
    return [Vector((cx + r * math.cos(2 * math.pi * i / n), cy + r * math.sin(2 * math.pi * i / n), z)) for i in range(n)]


def hot_tub(b, x, y, z, r=1.0, h=0.9):
    """A round wood-fired hot tub (Large chalet, LOD0 prop): timber staves (vertical boards), two steel hoops, a dark
    lid slightly domed, a stove pipe at the side; the lid carries a snow roll in Heavy snow."""
    if not b.detail:
        return
    n = 16
    dk.loft(b.bm, [_circle(x, y, z, r, n), _circle(x, y, z + h, r, n)], STAVES)
    for hz in (z + 0.18, z + h - 0.2):
        dk.loft(b.bm, [_circle(x, y, hz, r + 0.015, n), _circle(x, y, hz + 0.05, r + 0.015, n)], STEEL, caps=False)
    dk.loft(b.bm, [_circle(x, y, z + h, r + 0.04, n), _circle(x, y, z + h + 0.08, r + 0.04, n),
                   _circle(x, y, z + h + 0.14, r * 0.6, n)], LID)
    px, py = x + r + 0.12, y
    dk.tube(b.bm, [(px, py, z), (px, py, z + h + 1.0)], 0.07, ("graphite", "metal"), sides=6)
    b.roll((x - r * 0.8, y, z + h + 0.12), (x + r * 0.8, y, z + h + 0.12), 1.4, 0.16)
    record(b, "hot tub", x, y)


# --- racks ----------------------------------------------------------------------------------------------------------


def bike(b, x, y, colour):
    """A bike side-on along X leaning in a rack: two wheels (tyre tubes), a frame and a saddle (LOD0)."""
    tyre = ("tyre", "plain")
    for wx in (x - 0.52, x + 0.52):
        pts = [(wx + 0.33 * math.cos(2 * math.pi * i / 8), y, 0.35 + 0.33 * math.sin(2 * math.pi * i / 8)) for i in range(9)]
        dk.tube(b.bm, pts, 0.025, tyre, sides=4, caps=False)
    fr = (colour, "metal")
    hub0, hub1 = Vector((x - 0.52, y, 0.35)), Vector((x + 0.52, y, 0.35))
    seat, head, crank = Vector((x - 0.15, y, 0.85)), Vector((x + 0.38, y, 0.88)), Vector((x - 0.02, y, 0.32))
    for p0, p1 in ((hub0, seat), (seat, crank), (crank, hub0), (seat, head), (crank, head), (head, hub1)):
        dk.beam(b.bm, p0, p1, 0.035, 0.035, fr)
    dk.cbox(b.bm, (seat.x - 0.12, y - 0.06, seat.z), (seat.x + 0.1, y + 0.06, seat.z + 0.05), ("rubber", "plain"), c=0.0)
    dk.beam(b.bm, head + Vector((0, -0.25, 0.1)), head + Vector((0, 0.25, 0.1)), 0.03, 0.03, ("graphite", "metal"))


def bike_rack(b, x0, x1, y, colours=("rental-blue", "signal-red", "lime")):
    """A galvanised rail on two posts with bikes leaning on it (LOD0 prop), along X at depth y."""
    if not b.detail:
        return
    for x in (x0, x1):
        dk.gbox(b.bm, (x - 0.04, y - 0.04, 0.0), (x + 0.04, y + 0.04, 0.62), ("galvanised", "metal"), step=None)
    dk.beam(b.bm, (x0, y, 0.6), (x1, y, 0.6), 0.06, 0.06, ("galvanised", "metal"))
    n = max(1, int((x1 - x0) / 1.25))
    for i in range(n):
        bike(b, x0 + (x1 - x0) * (i + 0.5) / n, y - 0.12, colours[i % len(colours)])
    record(b, "bike rack", (x0 + x1) / 2, y)
