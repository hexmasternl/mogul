"""Lodging kit (game-play-chalets-guesthouses-hostels design §7, lodging-models spec): the parts the nine chalet,
guesthouse and hostel designs add to the apartment kit (art/blender/buildings/apartments/apartment_kit.py).

Same conventions as the apartment kit: every part adds faces to a shared bmesh and records each face's look in
`tags` (a palette swatch, k.ROOF for the snow-collecting roof slot, or k.SNOW). Frame: X = width, Y = depth with
the FRONT at -Y (exports to Unity +Z), Z up, pivot at the footprint centre on the floor.

Parts
- painted-shutter window (guesthouse), plain small window (hostel), tall chalet window     -> shutter_window(), ...
- flower box with flowers                                                                    -> flower_box()
- guesthouse sign board over the door and a hanging blade sign                               -> guesthouse_sign()
- hostel sign band over the wide entrance                                                    -> hostel_sign()
- ski rack with skis and snowboards, bikes                                                   -> ski_rack(), bike()
- deck with rail, steps and furniture (chalet)                                               -> deck()
- floor slab under the footprint, front zone on top collects snow                            -> floor_slab()
"""
import math

import apartment_kit as k

SKI_COLOURS = ("lemon", "signal-red", "turquoise", "rental-blue", "lime", "snow", "pink", "navy", "lift-orange")
BOARD_COLOURS = ("rubber", "turquoise", "lemon", "pink")
FLOWERS = ("signal-red", "pink", "signal-red", "lemon")
SLAB_T = 0.3


def floor_slab(bm, tags, W, D, y_front, swatch, front_swatch, detail):
    """Slab from z -0.3 to 0 under the whole footprint W x D; the part in front of the front wall (y < y_front) is
    the entrance zone or deck and its top collects snow (roof slot)."""
    k.box(bm, tags, (-W / 2, y_front, -SLAB_T), (W / 2, D / 2, 0.0), swatch)
    if y_front > -D / 2 + 1e-3:
        k.box(bm, tags, (-W / 2, -D / 2, -SLAB_T), (W / 2, y_front, 0.0), front_swatch, top=k.ROOF)
        if detail:  # a thin edge board along the front of the zone
            k.box(bm, tags, (-W / 2, -D / 2, -SLAB_T), (W / 2, -D / 2 + 0.08, 0.02), "timber-dark")


def shutter_window(bm, tags, side, wall_pos, along_c, z_c, w, h, shutter, detail, lod1_shutters=True):
    """Window with a frame, glass, a mullion, a snow-collecting sill and two painted shutters (louvred up close)."""
    if not detail:
        k.wall_slab(bm, tags, side, wall_pos, along_c, w / 2, z_c - h / 2, z_c + h / 2, 0.0, 0.03, "glass")
        if lod1_shutters:
            for s in (-1, 1):
                k.wall_slab(bm, tags, side, wall_pos, along_c + s * (w / 2 + w / 4 + 0.04), w / 4, z_c - h / 2,
                            z_c + h / 2, 0.0, 0.05, shutter)
        return
    k.wall_slab(bm, tags, side, wall_pos, along_c, w / 2 + 0.07, z_c - h / 2 - 0.07, z_c + h / 2 + 0.07, 0.0, 0.04, "snow")
    k.wall_slab(bm, tags, side, wall_pos, along_c, w / 2, z_c - h / 2, z_c + h / 2, 0.04, 0.06, "glass")
    k.wall_slab(bm, tags, side, wall_pos, along_c, 0.03, z_c - h / 2, z_c + h / 2, 0.06, 0.08, "snow")
    k.wall_slab(bm, tags, side, wall_pos, along_c, w / 2 + 0.12, z_c - h / 2 - 0.15, z_c - h / 2 - 0.07, 0.0, 0.18,
                "stone", top=k.ROOF)
    for s in (-1, 1):
        a = along_c + s * (w / 2 + 0.07 + w / 4)
        k.wall_slab(bm, tags, side, wall_pos, a, w / 4, z_c - h / 2, z_c + h / 2, 0.02, 0.06, shutter)


def small_window(bm, tags, side, wall_pos, along_c, z_c, w, h, detail):
    """The hostel's identical small window: dark frame, glass and a sill; no shutters."""
    if not detail:
        k.wall_slab(bm, tags, side, wall_pos, along_c, w / 2 + 0.06, z_c - h / 2 - 0.06, z_c + h / 2 + 0.06, 0.0, 0.03,
                    "glass")
        return
    k.wall_slab(bm, tags, side, wall_pos, along_c, w / 2 + 0.07, z_c - h / 2 - 0.07, z_c + h / 2 + 0.07, 0.0, 0.04,
                "detachable-steel")
    k.wall_slab(bm, tags, side, wall_pos, along_c, w / 2, z_c - h / 2, z_c + h / 2, 0.04, 0.06, "glass")
    k.wall_slab(bm, tags, side, wall_pos, along_c, w / 2 + 0.1, z_c - h / 2 - 0.13, z_c - h / 2 - 0.07, 0.0, 0.16,
                "concrete", top=k.ROOF)


def chalet_window(bm, tags, side, wall_pos, along_c, z_c, w, h, detail):
    """A tall chalet window or balcony door: heavy dark timber frame, glass with a cross bar, sill."""
    if not detail:
        k.wall_slab(bm, tags, side, wall_pos, along_c, w / 2 + 0.1, z_c - h / 2 - 0.1, z_c + h / 2 + 0.1, 0.0, 0.03,
                    "glass")
        return
    k.wall_slab(bm, tags, side, wall_pos, along_c, w / 2 + 0.12, z_c - h / 2 - 0.12, z_c + h / 2 + 0.12, 0.0, 0.06,
                "timber-dark")
    k.wall_slab(bm, tags, side, wall_pos, along_c, w / 2, z_c - h / 2, z_c + h / 2, 0.06, 0.08, "glass")
    k.wall_slab(bm, tags, side, wall_pos, along_c, 0.035, z_c - h / 2, z_c + h / 2, 0.08, 0.1, "timber-dark")
    k.wall_slab(bm, tags, side, wall_pos, along_c, w / 2, z_c + h / 6 - 0.035, z_c + h / 6 + 0.035, 0.08, 0.1, "timber-dark")


def flower_box(bm, tags, side, wall_pos, along_c, z_top, w, detail, seed=0, depth=0.3):
    """Timber box under a window, full of red, pink and yellow flowers on green leaves."""
    k.wall_slab(bm, tags, side, wall_pos, along_c, w / 2, z_top - 0.25, z_top, 0.0, depth, "timber-dark")
    if not detail:
        k.wall_slab(bm, tags, side, wall_pos, along_c, w / 2 - 0.02, z_top, z_top + 0.22, 0.02, depth - 0.02, "signal-red")
        return
    k.wall_slab(bm, tags, side, wall_pos, along_c, w / 2 - 0.03, z_top, z_top + 0.12, 0.03, depth - 0.03, "pine-light")
    n = max(2, int(w / 0.5))
    step = (w - 0.1) / n
    for i in range(n):
        a = along_c - (w - 0.1) / 2 + (i + 0.5) * step
        k.wall_slab(bm, tags, side, wall_pos, a, step * 0.42, z_top + 0.08, z_top + 0.26 + 0.04 * (i % 2), 0.05,
                    depth - 0.04, FLOWERS[(i + seed) % len(FLOWERS)])


def guesthouse_sign(bm, tags, y_wall, ca, cz, half_w, half_h, detail, blade_x=None):
    """The guesthouse sign over the door: a green board in a brass rim with brass "lettering" bands, and a hanging
    blade sign on a wrought bracket beside it so the sign also reads from the side."""
    k.wall_slab(bm, tags, "front", y_wall, ca, half_w + 0.08, cz - half_h - 0.08, cz + half_h + 0.08, 0.0, 0.06, "brass")
    k.wall_slab(bm, tags, "front", y_wall, ca, half_w, cz - half_h, cz + half_h, 0.06, 0.1, "motor-green")
    if detail:
        n = max(3, int(half_w * 2 / 0.45))
        for i in range(n):
            a = ca - half_w + 0.18 + i * (2 * half_w - 0.36) / max(1, n - 1)
            k.wall_slab(bm, tags, "front", y_wall, a, 0.12, cz - half_h * 0.45, cz + half_h * 0.45, 0.1, 0.12, "brass")
    else:
        k.wall_slab(bm, tags, "front", y_wall, ca, half_w * 0.8, cz - half_h * 0.4, cz + half_h * 0.4, 0.1, 0.12, "brass")
    if blade_x is not None:
        top = cz + half_h
        k.box(bm, tags, (blade_x - 0.03, y_wall - 1.0, top - 0.06), (blade_x + 0.03, y_wall, top), "rubber")
        k.box(bm, tags, (blade_x - 0.05, y_wall - 0.95, top - 0.95), (blade_x + 0.05, y_wall - 0.25, top - 0.12), "brass")
        k.box(bm, tags, (blade_x - 0.06, y_wall - 0.88, top - 0.88), (blade_x + 0.06, y_wall - 0.32, top - 0.19), "motor-green")


def hostel_sign(bm, tags, y_wall, ca, cz, half_w, half_h, detail):
    """A long navy band over the wide entrance with white "lettering" blocks and an orange stripe."""
    k.wall_slab(bm, tags, "front", y_wall, ca, half_w, cz - half_h, cz + half_h, 0.0, 0.1, "navy")
    k.wall_slab(bm, tags, "front", y_wall, ca, half_w, cz - half_h - 0.12, cz - half_h, 0.0, 0.1, "lift-orange")
    if detail:
        n = 6
        for i in range(n):
            a = ca - half_w * 0.6 + i * (1.2 * half_w) / (n - 1)
            k.wall_slab(bm, tags, "front", y_wall, a, 0.16, cz - half_h * 0.55, cz + half_h * 0.55, 0.1, 0.12, "snow")
    else:
        k.wall_slab(bm, tags, "front", y_wall, ca, half_w * 0.6, cz - half_h * 0.5, cz + half_h * 0.5, 0.1, 0.12, "snow")


def _leaning(bm, tags, x, w, y_foot, y_top, z_top, swatch, t=0.04):
    k.hexa(bm, tags, [(x - w / 2, y_foot - t, 0.02), (x + w / 2, y_foot - t, 0.02), (x + w / 2, y_foot, 0.02),
                      (x - w / 2, y_foot, 0.02), (x - w / 2, y_top - t, z_top), (x + w / 2, y_top - t, z_top),
                      (x + w / 2, y_top, z_top), (x - w / 2, y_top, z_top)], swatch)


def ski_rack(bm, tags, x0, x1, y_wall, detail, seed=0):
    """Rack standing in front of the front wall (y_wall) from x0 to x1: posts, a rail, skis and boards leaning on it."""
    rail_y, rail_z = y_wall - 0.35, 1.45
    for x in (x0, x1):
        k.box(bm, tags, (x - 0.06, rail_y - 0.06, 0.0), (x + 0.06, rail_y + 0.06, rail_z + 0.1), "detachable-steel")
    k.box(bm, tags, (x0, rail_y - 0.05, rail_z - 0.04), (x1, rail_y + 0.05, rail_z + 0.06), "detachable-steel")
    if not detail:
        n = max(2, int((x1 - x0) / 1.2))
        step = (x1 - x0) / n
        for i in range(n):
            c = x0 + (i + 0.5) * step
            _leaning(bm, tags, c, step * 0.8, y_wall - 0.95, rail_y - 0.06, 1.7, SKI_COLOURS[(i + seed) % len(SKI_COLOURS)],
                     t=0.05)
        return
    x, i = x0 + 0.22, seed
    while x < x1 - 0.15:
        if i % 4 == 3:
            w = 0.28
            x += 0.08
            _leaning(bm, tags, x + w / 2, w, y_wall - 0.85, rail_y - 0.06, 1.5, BOARD_COLOURS[(i // 4) % 4], t=0.03)
            x += w + 0.16
        else:
            colour = SKI_COLOURS[i % len(SKI_COLOURS)]
            for dx in (0.0, 0.11):
                _leaning(bm, tags, x + dx + 0.04, 0.08, y_wall - 0.95, rail_y - 0.06, 1.75, colour, t=0.025)
            x += 0.36
        i += 1


def _disc(bm, tags, cx, cy, cz, r, t, swatch, sides=8):
    """A flat wheel: an n-gon prism in the XZ plane (axis along Y)."""
    ring0, ring1 = [], []
    for i in range(sides):
        a = 2 * math.pi * (i + 0.5) / sides
        x, z = cx + r * math.cos(a), cz + r * math.sin(a)
        ring0.append(bm.verts.new((x, cy - t / 2, z)))
        ring1.append(bm.verts.new((x, cy + t / 2, z)))
    faces = [bm.faces.new(list(reversed(ring0))), bm.faces.new(ring1)]
    for i in range(sides):
        j = (i + 1) % sides
        faces.append(bm.faces.new((ring0[i], ring0[j], ring1[j], ring1[i])))
    k._fix_normals(bm, faces)
    for f in faces:
        tags[f] = swatch


def bike(bm, tags, x, y, colour, detail):
    """A bike standing side-on (along X) in the rack: two wheels, a frame, a saddle and bars."""
    r = 0.34
    if not detail:
        k.box(bm, tags, (x - 0.85, y - 0.04, 0.0), (x + 0.85, y + 0.04, 0.95), "rubber")
        return
    for dx in (-0.55, 0.55):
        _disc(bm, tags, x + dx, y, r, r, 0.05, "tyre")
    k.hexa(bm, tags, [(x - 0.55, y - 0.03, r), (x + 0.1, y - 0.03, r), (x + 0.1, y + 0.03, r), (x - 0.55, y + 0.03, r),
                      (x - 0.3, y - 0.03, r + 0.45), (x + 0.45, y - 0.03, r + 0.45), (x + 0.45, y + 0.03, r + 0.45),
                      (x - 0.3, y + 0.03, r + 0.45)], colour)
    k.box(bm, tags, (x + 0.42, y - 0.03, r), (x + 0.55, y + 0.03, r + 0.62), colour)  # fork
    k.box(bm, tags, (x + 0.45, y - 0.25, r + 0.6), (x + 0.53, y + 0.25, r + 0.66), "rubber")  # bars
    k.box(bm, tags, (x - 0.42, y - 0.07, r + 0.5), (x - 0.18, y + 0.07, r + 0.57), "rubber")  # saddle


def deck(bm, tags, W, y0, y1, detail, steps_w=1.4, table=True):
    """The chalet's outdoor deck from y0 (front edge) to y1 (front wall) over the whole width: rails on the front
    and sides with an opening for the steps, rail posts, and a table with two benches. The deck boards are the
    floor slab's snow-collecting front zone. Returns the rail-top segments for the Heavy snow rolls."""
    rails = []
    rail_z = 1.0
    xl, xr = -W / 2 + 0.1, W / 2 - 0.1
    gaps = (-steps_w / 2, steps_w / 2)
    # front rail in two runs either side of the steps, side rails back to the wall
    runs = [("front", y0 + 0.06, (xl, gaps[0])), ("front", y0 + 0.06, (gaps[1], xr))]
    for _, y, (a0, a1) in runs:
        k.box(bm, tags, (a0, y - 0.05, rail_z - 0.08), (a1, y + 0.05, rail_z), "timber-dark")
        rails.append(("front", y, a0, a1, rail_z, 0.0))
        if detail:
            n = max(2, int((a1 - a0) / 0.3))
            for i in range(n + 1):
                a = a0 + i * (a1 - a0) / n
                k.box(bm, tags, (a - 0.035, y - 0.03, 0.0), (a + 0.035, y + 0.03, rail_z - 0.08), "timber")
        else:
            k.box(bm, tags, (a0, y - 0.02, 0.0), (a1, y + 0.02, rail_z - 0.08), "timber")
    for x in (xl, xr):
        k.box(bm, tags, (x - 0.05, y0 + 0.06, rail_z - 0.08), (x + 0.05, y1, rail_z), "timber-dark")
        rails.append(("left" if x < 0 else "right", x, y0 + 0.06, y1, rail_z, 0.0))
        if detail:
            n = max(2, int((y1 - y0) / 0.3))
            for i in range(n + 1):
                y = y0 + 0.06 + i * (y1 - y0 - 0.06) / n
                k.box(bm, tags, (x - 0.03, y - 0.035, 0.0), (x + 0.03, y + 0.035, rail_z - 0.08), "timber")
        else:
            k.box(bm, tags, (x - 0.02, y0 + 0.06, 0.0), (x + 0.02, y1, rail_z - 0.08), "timber")
    for x in (xl, gaps[0], gaps[1], xr):  # posts
        k.box(bm, tags, (x - 0.08, y0, -0.3), (x + 0.08, y0 + 0.16, rail_z + 0.08), "timber-dark")
    if table:
        tx = W / 4 + 0.2
        ty = (y0 + y1) / 2
        if detail:
            k.box(bm, tags, (tx - 0.8, ty - 0.4, 0.72), (tx + 0.8, ty + 0.4, 0.78), "timber-light", top=k.ROOF)
            for sx in (-1, 1):
                k.box(bm, tags, (tx + sx * 0.6 - 0.05, ty - 0.3, 0.0), (tx + sx * 0.6 + 0.05, ty + 0.3, 0.72), "timber-dark")
            for sy in (-1, 1):
                k.box(bm, tags, (tx - 0.8, ty + sy * 0.75 - 0.15, 0.42), (tx + 0.8, ty + sy * 0.75 + 0.15, 0.47),
                      "timber-light", top=k.ROOF)
                k.box(bm, tags, (tx - 0.7, ty + sy * 0.75 - 0.04, 0.0), (tx + 0.7, ty + sy * 0.75 + 0.04, 0.42), "timber-dark")
        else:
            k.box(bm, tags, (tx - 0.8, ty - 0.9, 0.0), (tx + 0.8, ty + 0.9, 0.75), "timber-light", top=k.ROOF)
    return rails
