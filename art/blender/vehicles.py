"""The four service vehicles at the look-and-feel level (look-and-feel §7.11, game-art-detail-service-vehicles): piste
groomer, winch groomer, snowmobile and the snowmobile towing an akja rescue sled, each with LOD0 and LOD1, a lamp
object per level and (snowmobiles) the Seat, Hitch and Load marker empties.

Run inside Blender with art/blender on sys.path (art/blender/vehicles/build_vehicles.py does this headless):
    import vehicles as v; v.build_all(); print(v.report()); v.export_all()

Frame (Blender): 1 unit = 1 m, X = width, Y = length with the FRONT (nose) at -Y, Z up. The pivot is on the ground
under the centre of the vehicle's length (for the sled combination: under the centre of snowmobile + bar + sled).
The export turns the mesh data (and the marker empties) 180° about Z, so the nose faces Unity +Z.

Every part is built on the shared detail kit (detail_kit: cbox, tube, loft, beam) with a (swatch, kind) tag per face,
then finished (palette UV, Detail UV in metres, the AO colour) and AO-baked over a ground plane. Vehicles carry no
snow cap and no snow levels. Each vehicle is an empty "Vehicle_<Kind>" with the children:

    Vehicle_<Kind>_LOD0 / _LOD1              the body (Unity builds the LODGroup from the suffixes)
    Vehicle_<Kind>_Lamps_LOD0 / _LOD1        the lamp lenses: unlit by default, Unity swaps them to the lit
                                             VehicleLamp material (white lit-warm heads and work lights, red
                                             cushion tails, amber window beacon)
    Vehicle_<Kind>_Seat / _Hitch / _Load     marker empties (snowmobile and sled combination only)

The part builders (`piste_groomer`, `winch`, `snowmobile`, `rescue_sled`) and their lamp builders are plain functions
of (bm, lod, dy) so other scripts (the rescue station prop of game-art-detail-amenities-services) can reuse them.
"""
import math

import bpy
from mathutils import Matrix, Vector

import detail_kit as dk
import mogul_blender as mb

COLLECTION = "Vehicles"
GROOMER = "Vehicle_PisteGroomer"
WINCH = "Vehicle_WinchGroomer"
SNOWMOBILE = "Vehicle_Snowmobile"
SLED = "Vehicle_SnowmobileRescueSled"
NAMES = (GROOMER, WINCH, SNOWMOBILE, SLED)
ELEMENT = {GROOMER: "groomer", WINCH: "groomer-winch", SNOWMOBILE: "snowmobile", SLED: "rescue-sled"}  # mb.BUDGETS
BUDGET = {n: mb.lod_budget(e, 0) for n, e in ELEMENT.items()}   # LOD0 incl. lamps: 8,000 / 9,000 / 2,500 / 3,500
SIZE = {  # (length min, max), (width min, max), (height min, max) from service-vehicle-models
    GROOMER: ((8.0, 9.5), (0.0, 5.5), (2.6, 3.2)),
    WINCH: ((8.0, 9.5), (0.0, 5.5), (2.6, 3.2)),
    SNOWMOBILE: ((2.8, 3.4), (1.1, 1.3), (0.0, 99.0)),
}
SLED_LENGTH = (2.2, 2.8)

# Tags (swatch, detail kind), design decision 3.
PAINT = ("signal-red", "metal")
GLASS = ("cab-glass", "glass")
RUBBER = ("rubber", "plain")
STEEL = ("steel", "metal")
GALV = ("galvanised", "metal")
FRAME = ("rock-dark", "metal")
BLACK = ("graphite", "plain")
GRILLE = ("graphite", "louvre")
CHROME = ("snow-shade", "metal")    # hydraulic piston rods
SPRING = ("lift-yellow", "metal")   # snowmobile shock springs
SEAT = ("graphite", "fabric")
TREAD = ("galvanised", "louvre")    # running boards
CABLE = ("galvanised", "louvre")    # wound winch cable
FINISHER = ("rubber", "louvre")     # the tiller's ribbed rubber finisher
TUB = ("rescue-orange", "metal")
COVER = ("slate", "fabric")
STRAP = ("rock-dark", "fabric")
# Lamp lenses: no free palette cell, so existing swatches carry the lens colours (lit by the VehicleLamp material).
LENS_WHITE = ("lit-warm", "plain")
LENS_RED = ("cushion", "plain")
LENS_AMBER = ("window", "plain")

SLED_SHIFT = -1.75  # centres snowmobile (-1.55 ... 1.66), bar and sled (... 5.07) on the pivot
SEAT_POINT = (0.0, 0.15, 0.80)      # top centre of the front seat (decision 7); the Rest_Sit bench goes here
HITCH_POINT = (0.0, 1.64, 0.385)    # the snowmobile's rear hitch pin
LOAD_POINT = (0.0, 3.25, 0.07)      # just above the sled tub's inner floor at its open head end (before SLED_SHIFT)


# --- helpers ---------------------------------------------------------------------------------------------------


def rounded_rect(u0, u1, w0, w1, r, seg):
    """Closed (u, w) outline of a rectangle with rounded corners (seg points per corner), counter-clockwise."""
    pts = []
    corners = [(u1 - r, w0 + r, -90), (u1 - r, w1 - r, 0), (u0 + r, w1 - r, 90), (u0 + r, w0 + r, 180)]
    for cu, cw, start in corners:
        for k in range(seg):
            ang = math.radians(start + 90 * k / max(seg - 1, 1))
            pts.append((cu + r * math.cos(ang), cw + r * math.sin(ang)))
    return pts


def extrude_x(bm, profile, x0, x1, tag):
    """A prism of a closed (y, z) profile from x0 to x1."""
    return dk.loft(bm, [[(x0, y, z) for y, z in profile], [(x1, y, z) for y, z in profile]], tag)


def disc(bm, x0, x1, y, z, r, tag, sides):
    """A wheel: a short cylinder along X."""
    return dk.tube(bm, [(x0, y, z), (x1, y, z)], r, tag, sides=sides)


def shell(bm, stations, t, tag):
    """An open shell (the akja tub) lofted along Y: stations [(y, [(x, z) open U from rim to rim], rim z)]; the
    inner skin is the U moved `t` inwards and up, joined to the outer one along the rims, so the tub is hollow
    and its ends are closed by quad strips (no concave n-gons)."""
    rings = []
    for at, u, rim in stations:
        half = max(abs(x) for x, _ in u)
        k = max(0.0, 1.0 - t / half)
        inner = [(x * k, min(z + t, rim)) for x, z in reversed(u)]
        rings.append([bm.verts.new((x, at, z)) for x, z in u + inner])
    n_out, faces = len(stations[0][1]), []
    for i in range(len(rings) - 1):
        r0, r1 = rings[i], rings[i + 1]
        (y0, _, rim0), (y1, _, rim1) = stations[i], stations[i + 1]
        rim_centre = Vector((0.0, (y0 + y1) / 2, (rim0 + rim1) / 2))
        for k in range(2 * n_out):
            j = (k + 1) % (2 * n_out)
            q = [r0[k], r0[j], r1[j], r1[k]]
            centre = sum((v.co for v in q), Vector()) / 4
            if k in (n_out - 1, 2 * n_out - 1):
                out = Vector((0, 0, 1))                                  # rim strip
            elif k < n_out:
                out = centre - rim_centre + Vector((0, 0, -0.2))         # outer skin: away from the inside
            else:
                out = rim_centre - centre                                # inner skin: towards the inside
            faces.append(dk._face(bm, q, tag, out))
    for ring, out in ((rings[0], Vector((0, -1, 0))), (rings[-1], Vector((0, 1, 0)))):
        for k in range(n_out - 1):
            a, b = k, k + 1
            faces.append(dk._face(bm, [ring[a], ring[b], ring[2 * n_out - 1 - b], ring[2 * n_out - 1 - a]], tag, out))
    return faces


def perimeter(profile, step):
    """Points every `step` m along a closed (u, w) outline with their outward normals."""
    n = len(profile)
    cu = sum(p[0] for p in profile) / n
    cw = sum(p[1] for p in profile) / n
    out, carry = [], 0.0
    for i in range(n):
        a, b = Vector(profile[i]), Vector(profile[(i + 1) % n])
        seg = (b - a).length
        if seg < 1e-6:
            continue
        d = (b - a) / seg
        normal = Vector((d.y, -d.x))
        if normal.dot(Vector(((a.x + b.x) / 2 - cu, (a.y + b.y) / 2 - cw))) < 0:
            normal = -normal
        t = carry
        while t < seg:
            out.append((a + d * t, normal))
            t += step
        carry = t - seg
    return out


# --- piste groomer ---------------------------------------------------------------------------------------------


def groomer_tracks(bm, lod):
    """Two rubber tracks 1.3 m wide and 4.8 m long, track bars every 25 cm, 5 road wheels, a front idler and a
    toothed rear drive sprocket on the outer face of each (decision 2)."""
    d = lod == 0
    track = rounded_rect(-2.4, 2.4, 0.04 if d else 0.0, 1.1, 0.5, 5 if d else 3)  # bars reach the ground
    for s in (-1, 1):
        x0, x1 = s * 0.9, s * 2.2
        extrude_x(bm, track, x0, x1, RUBBER)
        if not d:
            continue
        for p, nrm in perimeter(track, 0.25):
            c = (p.x + nrm.x * 0.02, p.y + nrm.y * 0.02)
            dk.beam(bm, (x0 + s * 0.04, c[0], c[1]), (x1 - s * 0.04, c[0], c[1]), 0.07, 0.04, STEEL,
                    up=(0, nrm.x, nrm.y))
        xo = x1 + s * 0.06
        for y in (-1.5, -0.75, 0.0, 0.75, 1.5):
            disc(bm, x1, xo, y, 0.42, 0.34, GALV, 12)
            disc(bm, xo, xo + s * 0.03, y, 0.42, 0.12, BLACK, 8)
        disc(bm, x1, xo, -1.9, 0.6, 0.4, GALV, 12)  # idler
        star = [(1.9 + (0.46 if k % 2 == 0 else 0.38) * math.cos(math.pi * k / 10),
                 0.6 + (0.46 if k % 2 == 0 else 0.38) * math.sin(math.pi * k / 10)) for k in range(20)]
        extrude_x(bm, star, x1, xo + s * 0.01, STEEL)  # drive sprocket, 10 teeth
        disc(bm, xo, xo + s * 0.04, 1.9, 0.6, 0.16, BLACK, 8)


def groomer_body(bm, lod, winch=False):
    """Chassis, deck, cab with glass band, roof, light bar, engine hood with grille and exhaust."""
    d = lod == 0
    dk.cbox(bm, (-0.9, -2.3, 0.35), (0.9, 2.3, 1.15), FRAME, c=0, lod=lod)
    dk.cbox(bm, (-2.25, -2.55, 1.12), (2.25, 2.55, 1.42), PAINT, c=0.03, lod=lod)
    # Cab: red lower part, a tall glass band raked at the front, pillars, red roof.
    dk.cbox(bm, (-1.05, -2.3, 1.42), (1.05, -0.45, 1.95), PAINT, c=0.03, lod=lod)
    bottom = [(-1.0, -2.25, 1.95), (1.0, -2.25, 1.95), (1.0, -0.5, 1.95), (-1.0, -0.5, 1.95)]
    top = [(-0.95, -1.9, 2.68), (0.95, -1.9, 2.68), (0.95, -0.5, 2.68), (-0.95, -0.5, 2.68)]
    dk.loft(bm, [bottom, top], GLASS, caps=False)
    dk.cbox(bm, (-1.08, -2.05, 2.68), (1.08, -0.4, 2.84), PAINT, c=0.03, lod=lod)
    if d:
        for s in (-1, 1):
            dk.beam(bm, (s * 1.01, -2.26, 1.95), (s * 0.96, -1.91, 2.68), 0.08, 0.08, PAINT)   # A pillars
            dk.cbox(bm, (s * 1.01 - 0.04, -0.55, 1.95), (s * 1.01 + 0.04, -0.45, 2.68), PAINT, c=0)
            dk.cbox(bm, (s * 1.0 - 0.035, -1.25, 1.95), (s * 0.97 + 0.035, -1.17, 2.68), PAINT, c=0)
            # Mirrors on arms at the front corners.
            dk.beam(bm, (s * 1.02, -2.1, 2.3), (s * 1.3, -2.2, 2.4), 0.03, 0.03, BLACK)
            dk.cbox(bm, (s * 1.3 - 0.05, -2.24, 2.22), (s * 1.3 + 0.05, -2.18, 2.48), BLACK, c=0)
    # Light bar on the roof front with 4 work-light housings and the beacon base.
    dk.cbox(bm, (-0.85, -2.0, 2.84), (0.85, -1.88, 2.9), BLACK, c=0)
    if d:
        for x in (-0.7, -0.3, 0.3, 0.7):
            dk.cbox(bm, (x - 0.09, -2.06, 2.86), (x + 0.09, -1.96, 2.96), BLACK, c=0.01)
    dk.tube(bm, [(0, -1.2, 2.84), (0, -1.2, 2.9)], 0.11, BLACK, sides=10 if d else 6)
    # Head and tail light housings on the deck.
    if d:
        for s in (-1, 1):
            dk.cbox(bm, (s * 1.7 - 0.2, -2.6, 1.17), (s * 1.7 + 0.2, -2.55, 1.39), BLACK, c=0)
            dk.cbox(bm, (s * 1.3 - 0.15, 2.55, 1.18), (s * 1.3 + 0.15, 2.6, 1.34), BLACK, c=0)
    # Engine hood behind the cab, the back sloping down, louvred grilles on the sides and back, the exhaust stack.
    def hood(y, zt):
        return [(-1.55, y, 1.42), (1.55, y, 1.42), (1.55, y, zt - 0.3), (1.3, y, zt), (-1.3, y, zt), (-1.55, y, zt - 0.3)]
    dk.loft(bm, [hood(-0.45, 2.3), hood(1.9, 2.3), hood(2.45, 1.98)] if d else [hood(-0.45, 2.3), hood(2.45, 2.05)],
            PAINT)
    if d:
        for s in (-1, 1):
            dk.cbox(bm, (s * 1.55 - 0.02, 0.3, 1.55), (s * 1.55 + 0.02, 1.6, 1.92), GRILLE, c=0)
        dk.cbox(bm, (-1.05, 2.43, 1.5), (1.05, 2.48, 1.6 + 0.25), GRILLE, c=0)
        if not winch:
            dk.tube(bm, [(1.05, 0.25, 2.25), (1.05, 0.25, 2.62), (1.05, 0.38, 2.74)], 0.07, STEEL, sides=8)
            # Grab rail along the hood top.
            for s in (-1, 1):
                dk.tube(bm, [(s * 1.2, 0.0, 2.3), (s * 1.2, 0.0, 2.4), (s * 1.2, 1.6, 2.4), (s * 1.2, 1.6, 2.3)], 0.02,
                        BLACK, sides=6)


def groomer_blade(bm, lod):
    """The front blade: a curved plate 5.0 m wide on two push arms, steel cutting edge, end plates and (LOD0) the lift
    and tilt cylinders with chrome rods."""
    d = lod == 0
    face = ([(-4.38, 0.06), (-4.24, 0.32), (-4.17, 0.6), (-4.19, 0.88), (-4.28, 1.12), (-4.42, 1.3)] if d
            else [(-4.38, 0.06), (-4.16, 0.7), (-4.4, 1.3)])
    profile = face + [(y + 0.12, z) for y, z in reversed(face)]
    extrude_x(bm, profile, -2.5, 2.5, PAINT)
    dk.cbox(bm, (-2.5, -4.45, 0.0), (2.5, -4.25, 0.1), STEEL, c=0)
    for s in (-1, 1):
        dk.beam(bm, (s * 1.25, -4.1, 0.55), (s * 1.25, -2.3, 0.7), 0.18, 0.18, STEEL, c=0.02, lod=lod)
        if d:
            dk.cbox(bm, (s * 2.5 - 0.04, -4.45, 0.05), (s * 2.5 + 0.04, -4.0, 1.28), FRAME, c=0)
            # Lift cylinder (centre) and tilt cylinder (outer): barrel, then the chrome rod to the blade.
            for x0, x1, z0, zm, z1 in ((0.6, 0.6, 1.35, 1.12, 0.92), (1.85, 2.0, 1.2, 1.05, 0.95)):
                dk.tube(bm, [(s * x0, -2.45, z0), (s * x1, -3.35, zm)], 0.075, FRAME, sides=8)
                dk.tube(bm, [(s * x1, -3.35, zm), (s * x1, -4.08, z1)], 0.035, CHROME, sides=6)
                dk.cbox(bm, (s * x1 - 0.06, -4.12, z1 - 0.06), (s * x1 + 0.06, -4.04, z1 + 0.06), STEEL, c=0)


def groomer_tiller(bm, lod):
    """The rear tiller on two arms: a rounded housing 4.2 m wide, its cover, side plates and the ribbed rubber
    finisher sloping down behind it."""
    d = lod == 0
    for s in (-1, 1):
        dk.beam(bm, (s * 1.2, 2.3, 0.75), (s * 1.2, 3.4, 0.6), 0.2, 0.2, STEEL, c=0.02, lod=lod)
    n = 9 if d else 4
    arc = [(3.75 + 0.48 * math.cos(math.pi * k / (n - 1)), 0.4 + 0.48 * math.sin(math.pi * k / (n - 1)))
           for k in range(n)]
    housing = [(4.23, 0.15)] + arc[1:-1] + [(3.27, 0.15)]
    extrude_x(bm, housing, -2.1, 2.1, FRAME)
    dk.cbox(bm, (-2.1, 3.3, 0.86), (2.1, 4.15, 0.93), GALV, c=0)
    dk.beam(bm, (-2.1, 4.3, 0.19), (2.1, 4.3, 0.19), 0.42, 0.04, FINISHER, up=(0, 0.7, 0.7))
    if d:
        for s in (-1, 1):
            dk.cbox(bm, (s * 2.1 - 0.04, 3.25, 0.1), (s * 2.1 + 0.04, 4.2, 0.9), FRAME, c=0)


def groomer_lamps(bm, lod):
    """Lenses: 2 headlights, 4 work lights on the roof bar, 2 tail lights, the beacon lens (decision 5)."""
    for s in (-1, 1):
        dk.cbox(bm, (s * 1.7 - 0.16, -2.615, 1.2), (s * 1.7 + 0.16, -2.6, 1.36), LENS_WHITE, c=0)
        dk.cbox(bm, (s * 1.3 - 0.12, 2.6, 1.21), (s * 1.3 + 0.12, 2.615, 1.31), LENS_RED, c=0)
    for x in (-0.7, -0.3, 0.3, 0.7):
        dk.cbox(bm, (x - 0.07, -2.075, 2.875), (x + 0.07, -2.06, 2.945), LENS_WHITE, c=0)
    dk.tube(bm, [(0, -1.2, 2.9), (0, -1.2, 3.02)], 0.085, LENS_AMBER, sides=10 if lod == 0 else 6)


def piste_groomer(bm, lod):
    groomer_tracks(bm, lod)
    groomer_body(bm, lod)
    groomer_blade(bm, lod)
    groomer_tiller(bm, lod)


def winch(bm, lod):
    """The winch on the rear deck (decision 4): a cable drum 0.8 m across on two frames over the engine hood, a boom
    from a turret behind the cab back to a fairlead pulley over the tiller, the cable from drum to fairlead and a
    short cable end with its hook hanging from the fairlead. Stays under the 3.2 m height limit."""
    d = lod == 0
    sides = 16 if d else 8
    dk.tube(bm, [(-0.5, 1.0, 2.68), (0.5, 1.0, 2.68)], 0.4, CABLE, sides=sides)
    for s in (-1, 1):
        dk.tube(bm, [(s * 0.5, 1.0, 2.68), (s * 0.56, 1.0, 2.68)], 0.46, STEEL, sides=sides)
        dk.cbox(bm, (s * 0.6, 0.7, 2.2), (s * 0.7, 1.3, 2.72), FRAME, c=0.01, lod=lod)
    dk.tube(bm, [(0, 0.05, 2.25), (0, 0.05, 2.62)], 0.2, PAINT, sides=12 if d else 6)   # turret
    dk.beam(bm, (0, 0.05, 2.6), (0, 2.85, 2.98), 0.22, 0.2, PAINT, c=0.02, lod=lod)    # boom
    dk.tube(bm, [(-0.09, 2.95, 2.98), (0.09, 2.95, 2.98)], 0.15, STEEL, sides=12 if d else 6)  # fairlead pulley
    if d:
        for s in (-1, 1):  # pulley cheeks
            dk.cbox(bm, (s * 0.1, 2.75, 2.84), (s * 0.13, 3.1, 3.12), PAINT, c=0)
        dk.tube(bm, [(0, 1.38, 2.84), (0, 2.85, 3.12)], 0.02, GALV, sides=4)
        dk.tube(bm, [(0, 3.09, 2.95), (0, 3.12, 2.45)], 0.02, GALV, sides=4)
        dk.cbox(bm, (-0.05, 3.07, 2.33), (0.05, 3.17, 2.47), STEEL, c=0)


def winch_groomer(bm, lod):
    groomer_tracks(bm, lod)
    groomer_body(bm, lod, winch=True)
    groomer_blade(bm, lod)
    groomer_tiller(bm, lod)
    winch(bm, lod)


# --- snowmobile and akja ---------------------------------------------------------------------------------------


def snowmobile(bm, lod, dy=0.0):
    """3.2 m long (ski tips to hitch), 1.21 m wide over the skis, 1.25 m tall to the windscreen. Skis on suspension
    arms with shocks, a red cowling with vents and windscreen, handlebars with hand guards, a two-person seat with a
    grab handle, the lugged track under the tunnel, running boards, snow flap and hitch."""
    d = lod == 0

    def y(v):
        return v + dy

    # Skis with upturned tips at x = +-0.54.
    path = ([(-1.55, 0.3), (-1.5, 0.18), (-1.42, 0.09), (-1.3, 0.03), (-0.2, 0.02)] if d
            else [(-1.55, 0.28), (-1.3, 0.03), (-0.2, 0.02)])
    for s in (-1, 1):
        x = s * 0.54
        dk.loft(bm, [[(x - 0.065, y(a), b), (x + 0.065, y(a), b), (x + 0.065, y(a), b + 0.04),
                      (x - 0.065, y(a), b + 0.04)] for a, b in path], BLACK)
        dk.tube(bm, [(x, y(-0.72), 0.06), (x, y(-0.72), 0.38)], 0.025, STEEL, sides=6 if d else 4)
        if d:
            dk.beam(bm, (x, y(-0.72), 0.34), (s * 0.22, y(-0.6), 0.4), 0.04, 0.03, STEEL)
            dk.beam(bm, (x, y(-0.72), 0.2), (s * 0.22, y(-0.48), 0.3), 0.04, 0.03, STEEL)
            dk.tube(bm, [(s * 0.5, y(-0.7), 0.2), (s * 0.36, y(-0.66), 0.4)], 0.04, SPRING, sides=6)
            dk.tube(bm, [(s * 0.36, y(-0.66), 0.4), (s * 0.24, y(-0.62), 0.56)], 0.018, CHROME, sides=6)

    # Cowling: lofted from the nose to the dash.
    def ring(at, w, zb, zt):
        h = zt - zb
        return [(-w / 2, y(at), zb), (w / 2, y(at), zb), (w / 2, y(at), zb + 0.5 * h), (0.42 * w, y(at), zb + 0.84 * h),
                (0.24 * w, y(at), zt), (-0.24 * w, y(at), zt), (-0.42 * w, y(at), zb + 0.84 * h),
                (-w / 2, y(at), zb + 0.5 * h)]
    stations = ([(-1.38, 0.34, 0.24, 0.42), (-1.2, 0.62, 0.2, 0.56), (-0.95, 0.8, 0.2, 0.7), (-0.65, 0.86, 0.22, 0.8),
                 (-0.32, 0.8, 0.28, 0.86)] if d else [(-1.38, 0.4, 0.24, 0.44), (-0.32, 0.84, 0.24, 0.84)])
    dk.loft(bm, [ring(*st) for st in stations], PAINT)
    if d:
        for s in (-1, 1):  # hood vents
            dk.cbox(bm, (s * 0.19 - 0.05, y(-0.9), 0.7), (s * 0.19 + 0.05, y(-0.72), 0.765), GRILLE, c=0)
        dk.beam(bm, (-0.15, y(-1.32), 0.47), (0.15, y(-1.32), 0.47), 0.13, 0.03, BLACK, up=(0, -0.7, 0.7))  # bezel
    # Windscreen: a raked plate, a little wider at the base.
    dk.loft(bm, [[(-0.38, y(-0.47), 0.84), (0.38, y(-0.47), 0.84), (0.38, y(-0.44), 0.84), (-0.38, y(-0.44), 0.84)],
                 [(-0.31, y(-0.22), 1.25), (0.31, y(-0.22), 1.25), (0.31, y(-0.19), 1.25), (-0.31, y(-0.19), 1.25)]],
            GLASS)
    # Handlebars on a riser, grips and hand guards (decision 8: about 0.35 m in front of and 0.2 m above the seat).
    sides = 6 if d else 4
    dk.tube(bm, [(0, y(-0.3), 0.84), (0, y(-0.22), 0.99)], 0.03, BLACK, sides=sides)
    dk.tube(bm, [(-0.4, y(-0.17), 1.02), (-0.2, y(-0.21), 0.99), (0.2, y(-0.21), 0.99), (0.4, y(-0.17), 1.02)], 0.016,
            STEEL, sides=sides)
    if d:
        for s in (-1, 1):
            dk.tube(bm, [(s * 0.3, y(-0.19), 1.0), (s * 0.42, y(-0.17), 1.02)], 0.022, RUBBER, sides=6)
            dk.beam(bm, (s * 0.3, y(-0.27), 0.99), (s * 0.45, y(-0.23), 1.05), 0.1, 0.02, BLACK, up=(0, -0.3, 1))
    # Tunnel, running boards, seat, grab handle.
    dk.cbox(bm, (-0.3, y(-0.35), 0.3), (0.3, y(1.5), 0.56), BLACK, c=0.015, lod=lod)
    dk.cbox(bm, (-0.5, y(-0.3), 0.26), (0.5, y(0.85), 0.3), TREAD, c=0, lod=lod)

    def seat(at, zt, w=0.46):
        h = zt - 0.56
        return [(-w / 2, y(at), 0.56), (w / 2, y(at), 0.56), (w / 2 + 0.02, y(at), 0.56 + 0.65 * h),
                (w / 2 - 0.05, y(at), zt), (-w / 2 + 0.05, y(at), zt), (-w / 2 - 0.02, y(at), 0.56 + 0.65 * h)]
    seats = ([(-0.08, 0.74), (0.05, 0.8), (0.55, 0.8), (0.7, 0.84), (1.02, 0.84), (1.08, 0.78)] if d
             else [(-0.08, 0.76), (1.06, 0.82)])
    dk.loft(bm, [seat(a, z) for a, z in seats], SEAT)
    if d:
        dk.tube(bm, [(-0.25, y(0.92), 0.76), (-0.27, y(1.14), 0.86), (0.27, y(1.14), 0.86), (0.25, y(0.92), 0.76)],
                0.018, BLACK, sides=6)
        dk.cbox(bm, (-0.14, y(1.48), 0.47), (0.14, y(1.5), 0.58), BLACK, c=0)  # tail light housing
    # Track with lugs (LOD0) under the tunnel, snow flap and hitch.
    track = rounded_rect(-0.3, 1.45, 0.03 if d else 0.0, 0.4, 0.17, 4 if d else 2)  # lugs reach the ground
    extrude_x(bm, [(y(a), b) for a, b in track], -0.24, 0.24, RUBBER)
    if d:
        for p, nrm in perimeter(track, 0.14):
            if p.y > 0.3:   # the lugs only show under and behind the tunnel
                continue
            c = (y(p.x + nrm.x * 0.015), p.y + nrm.y * 0.015)
            dk.beam(bm, (-0.22, c[0], c[1]), (0.22, c[0], c[1]), 0.05, 0.03, RUBBER, up=(0, nrm.x, nrm.y))
    dk.cbox(bm, (-0.26, y(1.52), 0.06), (0.26, y(1.55), 0.34), RUBBER, c=0)
    dk.cbox(bm, (-0.04, y(1.5), 0.36), (0.04, y(1.66), 0.41), STEEL, c=0)


def snowmobile_lamps(bm, lod, dy=0.0):
    """Lenses: the headlight on the nose (white) and the tail light on the tunnel's back (red)."""
    dk.beam(bm, (-0.12, -1.325 + dy, 0.48), (0.12, -1.325 + dy, 0.48), 0.09, 0.02, LENS_WHITE, up=(0, -0.7, 0.7))
    dk.cbox(bm, (-0.12, 1.5 + dy, 0.49), (0.12, 1.515 + dy, 0.56), LENS_RED, c=0)


def rescue_sled(bm, lod, dy=0.0):
    """The akja (decision 9): a boat-shaped tub 2.5 m long in rescue orange with side rails on posts, a slate foot
    cover with two straps over its rear 40 %, rear handles, and a rigid A-frame tow bar from the snowmobile's hitch.
    The tub spans y = 2.35 ... 4.85 (+dy), the handles reach 5.07."""
    d = lod == 0

    def y(v):
        return v + dy

    hx, hy, hz = HITCH_POINT
    dk.tube(bm, [(-0.03, y(hy), hz), (-0.3, y(2.48), 0.38)], 0.022, STEEL, sides=6 if d else 4)
    dk.tube(bm, [(0.03, y(hy), hz), (0.3, y(2.48), 0.38)], 0.022, STEEL, sides=6 if d else 4)
    dk.tube(bm, [(-0.32, y(2.48), 0.38), (0.32, y(2.48), 0.38)], 0.025, STEEL, sides=6 if d else 4)

    def tub(at, w, zb, zt):
        if not d:
            return [(-w / 2, zt), (-w * 0.3, zb), (w * 0.3, zb), (w / 2, zt)]
        return [(-w / 2, zt), (-w * 0.48, zb + 0.2 * (zt - zb)), (-w * 0.4, zb + 0.06), (-w * 0.25, zb), (w * 0.25, zb),
                (w * 0.4, zb + 0.06), (w * 0.48, zb + 0.2 * (zt - zb)), (w / 2, zt)]
    stations = ([(2.35, 0.36, 0.3, 0.46), (2.55, 0.62, 0.1, 0.47), (2.85, 0.76, 0.03, 0.46), (4.4, 0.78, 0.0, 0.45),
                 (4.7, 0.66, 0.05, 0.45), (4.85, 0.5, 0.13, 0.44)] if d
                else [(2.35, 0.4, 0.28, 0.46), (2.7, 0.76, 0.03, 0.46), (4.85, 0.6, 0.06, 0.44)])
    shell(bm, [(y(st[0]), tub(*st), st[3]) for st in stations], 0.035, TUB)
    # Side rails on posts along the rim.
    for s in (-1, 1):
        dk.tube(bm, [(s * 0.41, y(2.75), 0.56), (s * 0.42, y(4.6), 0.56)], 0.018, STEEL, sides=6 if d else 4)
        if d:
            for yy in (2.8, 3.7, 4.55):
                dk.tube(bm, [(s * 0.41, y(yy), 0.44), (s * 0.41, y(yy), 0.56)], 0.014, STEEL, sides=4)
    # Foot cover over the rear 40 % (y 3.85 ... 4.8) with two straps.
    def cover(at, w):
        return [(-w / 2, y(at), 0.44), (w / 2, y(at), 0.44), (w * 0.4, y(at), 0.56), (0, y(at), 0.6),
                (-w * 0.4, y(at), 0.56)]
    dk.loft(bm, [cover(3.85, 0.76), cover(4.6, 0.76), cover(4.8, 0.6)] if d else [cover(3.85, 0.76), cover(4.8, 0.6)],
            COVER)
    if d:
        for yy in (4.1, 4.45):
            dk.cbox(bm, (-0.39, y(yy), 0.43), (0.39, y(yy + 0.05), 0.615), STRAP, c=0)
        dk.tube(bm, [(-0.24, y(4.75), 0.44), (-0.24, y(5.05), 0.47), (0.24, y(5.05), 0.47), (0.24, y(4.75), 0.44)],
                0.018, STEEL, sides=6)


# --- objects ---------------------------------------------------------------------------------------------------


def make(name, lod):
    """(body bmesh, lamps bmesh) of one vehicle level."""
    body, lamps = dk.new_bmesh(), dk.new_bmesh()
    if name == GROOMER:
        piste_groomer(body, lod)
        groomer_lamps(lamps, lod)
    elif name == WINCH:
        winch_groomer(body, lod)
        groomer_lamps(lamps, lod)
    elif name == SNOWMOBILE:
        snowmobile(body, lod)
        snowmobile_lamps(lamps, lod)
    else:
        snowmobile(body, lod, dy=SLED_SHIFT)
        rescue_sled(body, lod, dy=SLED_SHIFT)
        snowmobile_lamps(lamps, lod, dy=SLED_SHIFT)
    for vert in body.verts:  # track bars and lugs on the curved belt ends dip a few mm below the ground: flatten them
        if vert.co.z < 0.0:
            vert.co.z = 0.0
    return body, lamps


def markers(name):
    """{marker: point} of a vehicle (Blender frame, before the export turn)."""
    if name == SNOWMOBILE:
        return {"Seat": SEAT_POINT, "Hitch": HITCH_POINT}
    if name == SLED:
        shift = Vector((0, SLED_SHIFT, 0))
        return {"Seat": tuple(Vector(SEAT_POINT) + shift), "Hitch": tuple(Vector(HITCH_POINT) + shift),
                "Load": tuple(Vector(LOAD_POINT) + shift)}
    return {}


def collection():
    col = bpy.data.collections.get(COLLECTION)
    if col is None:
        col = bpy.data.collections.new(COLLECTION)
        bpy.context.scene.collection.children.link(col)
    return col


def build(name, col=None, location=(0.0, 0.0, 0.0), suffix="", bake=True):
    """Builds one vehicle: root empty, body and lamps per level, marker empties; finished and (with `bake`) AO-baked.
    `suffix` makes copies with other names."""
    col = col or collection()
    root = bpy.data.objects.new(name + suffix, None)
    col.objects.link(root)
    for lod in (0, 1):
        body, lamps = make(name, lod)
        for bm, obj_name in ((body, f"{name}{suffix}_LOD{lod}"), (lamps, f"{name}{suffix}_Lamps_LOD{lod}")):
            untagged = dk.untagged_faces(bm)
            if untagged:
                print(f"[vehicles] WARNING {obj_name}: {len(untagged)} untagged faces")
            obj = dk.to_object(bm, obj_name, root, col)
            mb.finish(obj)
    for marker, point in markers(name).items():
        e = bpy.data.objects.new(f"{name}{suffix}_{marker}", None)
        e.empty_display_size = 0.15
        e.location = point
        col.objects.link(e)
        e.parent = root
    root.location = location
    bpy.context.view_layer.update()
    if bake:
        for lod in (0, 1):
            mb.bake_ao(bpy.data.objects[f"{name}{suffix}_LOD{lod}"], ground=True)
    return root


def clear(col):
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes):
        if m.users == 0:
            bpy.data.meshes.remove(m)


def build_all(bake=True):
    col = collection()
    clear(col)
    for i, name in enumerate(NAMES):
        build(name, col, (i * 8.0, 0.0, 0.0), bake=bake)
    show(0)
    return report()


def show(lod):
    for o in collection().objects:
        if o.type == "MESH":
            visible = o.name.endswith(f"_LOD{lod}")
            o.hide_set(not visible)
            o.hide_render = not visible


def _extent(obj, ymin=None):
    vs = [v.co for v in obj.data.vertices if ymin is None or v.co.y >= ymin]
    lo = [min(v[i] for v in vs) for i in range(3)]
    hi = [max(v[i] for v in vs) for i in range(3)]
    return lo, hi


def report():
    lines, ok = [], True
    for name in NAMES:
        o0, o1 = bpy.data.objects[f"{name}_LOD0"], bpy.data.objects[f"{name}_LOD1"]
        l0, l1 = bpy.data.objects[f"{name}_Lamps_LOD0"], bpy.data.objects[f"{name}_Lamps_LOD1"]
        t0, t1 = mb.triangles(o0) + mb.triangles(l0), mb.triangles(o1) + mb.triangles(l1)
        budget = BUDGET[name]
        lo, hi = _extent(o0)
        length, width, height = hi[1] - lo[1], hi[0] - lo[0], hi[2] - lo[2]
        good = t0 <= budget and t1 <= 0.3 * budget and abs(lo[2]) < 1e-4
        extra = ""
        if name in SIZE:
            (a0, a1), (w0, w1), (h0, h1) = SIZE[name]
            good &= a0 <= length <= a1 and w0 <= width <= w1 and h0 <= height <= h1
        else:
            slo, shi = _extent(o0, ymin=2.35 + SLED_SHIFT - 1e-4)
            sled = shi[1] - slo[1]
            good &= SLED_LENGTH[0] <= sled <= SLED_LENGTH[1]
            extra = f"  sled {sled:.2f} m"
        for marker, p in markers(name).items():
            extra += f"  {marker} ({p[0]:+.2f}, {p[1]:+.2f}, {p[2]:.2f})"
        ok &= good
        lines.append(f"{name:30s} L {length:.2f} W {width:.2f} H {height:.2f} m  centre y {(lo[1] + hi[1]) / 2:+.2f} z0 {lo[2]:+.3f}{extra}"
                     f"  tris LOD0 {t0} / {budget}  LOD1 {t1} / {int(0.3 * budget)} ({t1 / budget:.0%})"
                     f"  lamps {mb.triangles(l0)}  {'ok' if good else 'OVER'}")
    lines.append("ALL OK" if ok else "SOME OVER")
    return "\n".join(lines)


def export_all(folder="Vehicles"):
    """One FBX per vehicle into Content/Models/Vehicles, root at the origin, mesh and markers turned 180° so the nose
    is +Z. No face lights at night (dark): vehicles glow only through their lamp objects."""
    turn = Matrix.Rotation(math.pi, 4, "Z")
    for o in collection().objects:
        o.hide_set(False)
        o.hide_render = False
    paths = []
    for name in NAMES:
        root = bpy.data.objects[name]
        saved = root.location.copy()
        root.location = (0.0, 0.0, 0.0)
        meshes = [c.data for c in root.children if c.type == "MESH"]
        empties = [c for c in root.children if c.type == "EMPTY"]
        for me in meshes:
            me.transform(turn)
        for e in empties:
            e.location = (-e.location.x, -e.location.y, e.location.z)
        bpy.context.view_layer.update()
        try:
            paths.append(mb.export_fbx(name, folder, dark=True))
        finally:
            for me in meshes:
                me.transform(turn)
            for e in empties:
                e.location = (-e.location.x, -e.location.y, e.location.z)
            root.location = saved
    show(0)
    return paths
