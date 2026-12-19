"""The shared lift-station kit (game-art-detail-tow-lifts design D1; look-and-feel §7.2, §8.2).

The parts every lift station shares, on top of the foundation's `detail_kit` (dk): a concrete base with plinth and
steps, bevelled steel frame members and housings with panel seams, the operator hut, ramps with railings, maze
barriers, the lift sign with its number quads, a number plate and a lathe for wheels. The tow lifts use it first;
the chair lifts (#164) and later lift types reuse it as it is, so nothing here is tow-specific.

Every function adds tagged faces to a detail-kit bmesh (`dk.new_bmesh()`) and takes `lod` (> 0 drops bevels, seams,
grids and small parts). Frame: 1 unit = 1 m, Z up; walls are addressed by their outward side as in the detail kit
("front" -Y, "back" +Y, "left" -X, "right" +X).

Heavy snow (rolls on rails, the hut's roof cap, icicles) is added with the `snow` and `ice` kinds into the same bmesh;
`mb.split_snow` moves it into the `_SnowCap_LODn` object after `mb.finish`.

Night (design D7): lift stations stay dark. Hut windows use the dark `cab-glass` swatch with the `glass` kind and the
lamp a frosted `snow` glass, neither on the `glass` swatch nor night-tagged, so `mb.export_fbx` lights nothing
(window seed 0); `unlit(bm)` clears any night tag a detail-kit part added.

Numbers (design D4): number quads point their UV0 at a glyph of the palette's sign cell (mb.glyph_uv): the tens digit
at glyph 0, the ones digit at glyph 1, so the model shows "01" until the game re-points them
(Mogul.Presentation.Lifts.LiftSignGlyphs). The quads face -Y and read left to right along +X.
"""
import math

from mathutils import Vector

import detail_kit as dk
import mogul_blender as mb

CONCRETE = ("concrete", "concrete")
STEEL = ("steel", "metal")
GALV = ("galvanised", "metal")
DARK_STEEL = ("graphite", "metal")
PLANKS = ("timber", "planks_h")
TRIM = ("timber-dark", "plain")
DECK = ("deck-timber", "planks_h")
ROOF = ("slate", "shingle", True)
HUT_GLASS = ("cab-glass", "glass")      # dark glass, never lit (see the module notes)
LAMP_GLASS = ("snow", "glass")
SIGN_BOARD = ("steel", "metal")       # mid grey: a white board vanishes against snow (§8.9)
SIGN_PLATE = ("navy", "metal")
RUBBER = ("rubber", "plain")

STEP_RISE = 0.17
STEP_TREAD = 0.30
PLINTH = 0.10
SEAM = 0.006                            # seam bands stand 6 mm proud of a member or housing
MAZE_POST_EVERY = 2.0
MAZE_HEIGHT = 1.0
RAIL_HEIGHT = 1.0


# --- concrete ---------------------------------------------------------------------------------------------------


def concrete_base(bm, lo, hi, plinth=PLINTH, plinth_h=0.25, steps=(), lod=0):
    """A concrete block from `lo` to `hi` on a plinth `plinth` m proud and `plinth_h` high, its top gridded for the
    vertex AO. `steps` lists (side, a, width) flights of 17 cm risers and 30 cm treads from the ground up to the
    block's top, against that side ("front", "back", "left", "right") centred at `a` along it. Returns the top z."""
    x0, y0, z0 = lo
    x1, y1, z1 = hi
    if lod == 0 and plinth > 0:
        dk.cbox(bm, (x0 - plinth, y0 - plinth, z0), (x1 + plinth, y1 + plinth, z0 + plinth_h), CONCRETE, c=0.02)
        dk.gbox(bm, (x0, y0, z0 + plinth_h), (x1, y1, z1), CONCRETE, skip=("-z",))
    else:
        dk.gbox(bm, (x0, y0, z0), (x1, y1, z1), CONCRETE, step=None if lod else dk.GRID_STEP, skip=("-z",))
    for side, a, width in steps:
        flight(bm, side, (x0, y0, x1, y1), a, width, z0, z1, lod=lod)
    return z1


def flight(bm, side, rect, a, width, z0, z1, lod=0):
    """Concrete steps against one side of the rectangle (x0, y0, x1, y1) from z0 up to z1."""
    x0, y0, x1, y1 = rect
    n = max(1, round((z1 - z0) / STEP_RISE))
    rise = (z1 - z0) / n
    pos = {"front": y0, "back": y1, "left": x0, "right": x1}[side]
    out = dk.OUT[side]
    for i in range(n - 1 if n > 1 else 1):
        d = (n - 1 - i) * STEP_TREAD if n > 1 else STEP_TREAD
        top = z0 + rise * (i + 1)
        p0 = dk.wall_point(side, pos, a - width / 2, z0, 0.0)
        p1 = dk.wall_point(side, pos, a + width / 2, top, d)
        dk.cbox(bm, p0, p1, CONCRETE, c=0.01, lod=lod)
    return out


# --- steel ------------------------------------------------------------------------------------------------------


def frame_member(bm, p0, p1, w, h, tag, up=(0, 0, 1), seams=1.2, lod=0):
    """A bevelled painted steel member from p0 to p1 (`w` wide, `h` high), with a bolted splice band every `seams`
    m on long members (LOD0)."""
    faces = dk.beam(bm, p0, p1, w, h, tag, up=up, c=min(0.02, 0.12 * min(w, h)), lod=lod)
    p0, p1 = Vector(p0), Vector(p1)
    length = (p1 - p0).length
    if lod == 0 and seams and length > 1.5 * seams:
        n = int(length // seams)
        d = (p1 - p0) / length
        for i in range(1, n):
            c = p0 + d * (length * i / n)
            faces += dk.beam(bm, c - d * 0.02, c + d * 0.02, w + 2 * SEAM, h + 2 * SEAM, tag, up=up)
    return faces


def housing(bm, lo, hi, tag, seams_along="x", every=0.6, lod=0):
    """A bevelled sheet-steel housing (gearbox, drive house) with vertical panel seams every `every` m along X or
    Y on its long sides (LOD0)."""
    faces = dk.cbox(bm, lo, hi, tag, c=0.02, lod=lod)
    if lod:
        return faces
    x0, y0, z0 = lo
    x1, y1, z1 = hi
    if seams_along == "x":
        n = max(1, round((x1 - x0) / every))
        for i in range(1, n):
            x = x0 + (x1 - x0) * i / n
            for y, d in ((y0, -SEAM), (y1, SEAM)):
                faces += dk.gbox(bm, (x - 0.012, min(y, y + d), z0 + 0.03), (x + 0.012, max(y, y + d), z1 - 0.03), tag,
                                 step=None, skip=("-z", "+z"))
    else:
        n = max(1, round((y1 - y0) / every))
        for i in range(1, n):
            y = y0 + (y1 - y0) * i / n
            for x, d in ((x0, -SEAM), (x1, SEAM)):
                faces += dk.gbox(bm, (min(x, x + d), y - 0.012, z0 + 0.03), (max(x, x + d), y + 0.012, z1 - 0.03), tag,
                                 step=None, skip=("-z", "+z"))
    return faces


def lathe(bm, centre, axis, profile, segments, tag, phase=0.0):
    """A closed surface of revolution: `profile` is a closed loop of (radius, height) points (counter-clockwise in
    the radius-height plane, so its outside faces out), turned about `axis` ("x", "y" or "z") through `centre`."""
    c = Vector(centre)
    if axis == "z":
        ea, eb, eh = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
    elif axis == "x":
        ea, eb, eh = Vector((0, 1, 0)), Vector((0, 0, 1)), Vector((1, 0, 0))
    else:
        ea, eb, eh = Vector((0, 0, 1)), Vector((1, 0, 0)), Vector((0, 1, 0))
    rings = []
    dirs = []
    for k in range(segments):
        ang = phase + 2 * math.pi * k / segments
        d = ea * math.cos(ang) + eb * math.sin(ang)
        dirs.append(d)
        rings.append([bm.verts.new(c + d * r + eh * h) for r, h in profile])
    faces = []
    n = len(profile)
    for k in range(segments):
        k2 = (k + 1) % segments
        dm = (dirs[k] + dirs[k2]).normalized()
        for i in range(n):
            j = (i + 1) % n
            (r0, h0), (r1, h1) = profile[i], profile[j]
            out = dm * (h1 - h0) - eh * (r1 - r0)          # outward normal of the profile edge (ccw loop)
            verts = [rings[k][i], rings[k][j], rings[k2][j], rings[k2][i]]
            if r0 < 1e-6 and r1 < 1e-6:
                continue
            if r0 < 1e-6:
                verts = [rings[k][i], rings[k][j], rings[k2][j]]
            elif r1 < 1e-6:
                verts = [rings[k][i], rings[k][j], rings[k2][i]]
            faces.append(dk._face(bm, verts, tag, out))
    return faces


# --- the operator hut -------------------------------------------------------------------------------------------


def operator_hut(bm, x0, x1, y0, y1, z0, wall_h=2.4, door_side="right", windows=("front",), pitch=30.0,
                 over=0.35, snow_seed=0, lod=0):
    """A timber operator hut on the floor `z0`: planks_h walls with real openings, recessed windows (dark glass),
    a door with a lamp above it, a pitched roof (ridge along X) with fascia boards and its snow-collecting top.
    The Heavy cap (roof cap with its drooping lip, icicles under both eaves) is added with the snow kinds. Returns
    the eave lines [(p0, p1), ...]."""
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    half = (y1 - y0) / 2
    zt = z0 + wall_h
    tn = math.tan(math.radians(pitch))

    def gable(a):
        return zt + tn * (half - abs(a - cy))

    door_w = 0.9
    walls = {"front": (y0, x0, x1), "back": (y1, x0, x1), "left": (x0, y0, y1), "right": (x1, y0, y1)}
    for side, (pos, a0, a1) in walls.items():
        openings = []
        mid = (a0 + a1) / 2
        span = a1 - a0
        if side == door_side:
            door_a = mid
            openings.append((door_a, door_w, z0, z0 + 2.0))
        if side in windows:
            w = min(1.3, span - 0.8) if side != door_side else 0.6
            wa = mid if side != door_side else a0 + 0.55
            if side == door_side:
                openings[0] = (a1 - 0.7, door_w, z0, z0 + 2.0)
            openings.append((wa, w, z0 + 1.0, z0 + 1.9))
        limit = gable if side in ("left", "right") else None
        dk.wall(bm, side, pos, a0, a1, z0, zt, openings, PLANKS, limit=limit, reveal=0.12, reveal_tag=TRIM, lod=lod)
        for c, w, b, t in openings:
            if b <= z0 + 1e-6:
                dk.door(bm, side, pos, c, z0, w=w, h=t - z0, glass=HUT_GLASS, lod=lod)
                lamp(bm, side, pos, c, t + 0.12, lod=lod)
            else:
                dk.window(bm, side, pos, c, b, w=w, h=t - b, glass=HUT_GLASS, shutters=False, lod=lod)
    # corner boards
    if lod == 0:
        for x in (x0, x1):
            for y in (y0, y1):
                dk.cbox(bm, (x - 0.06, y - 0.06, z0), (x + 0.06, y + 0.06, zt), TRIM, c=0.01)
    # roof: two slabs from the eaves to the ridge, fascia along the eaves, barge boards on the gables
    t = 0.14
    xa, xb = x0 - over, x1 + over
    ridge = zt + tn * half
    eaves = []
    for sgn in (-1, 1):
        ye = cy + sgn * (half + over)
        ze = zt - tn * over
        normal = Vector((0, sgn * math.sin(math.radians(pitch)), math.cos(math.radians(pitch))))
        p0 = Vector((cx, ye, ze)) + normal * (t / 2)
        p1 = Vector((cx, cy, ridge)) + normal * (t / 2)
        dk.beam(bm, p0, p1, xb - xa, t, ROOF, up=normal)
        dk.beam(bm, Vector((xa, ye, ze - 0.02)), Vector((xb, ye, ze - 0.02)), 0.04, 0.2, TRIM, c=0.008, lod=lod)
        eaves.append((Vector((xa + 0.1, ye, ze - 0.12)), Vector((xb - 0.1, ye, ze - 0.12))))
    if lod == 0:
        for x in (xa, xb):
            for sgn in (-1, 1):
                ye = cy + sgn * (half + over)
                dk.beam(bm, (x, ye, zt - tn * over + t), (x, cy, ridge + t), 0.04, 0.18, TRIM, up=(0, 0, 1))
    # Heavy snow: the cap with its lip, icicles under both eaves
    dk.roof_cap(bm, cx, cy, x1 - x0, y1 - y0, zt, along="x", pitch=pitch, over_side=over, over_gable=over, thick=t,
                stations=8, seed=snow_seed, lod=lod)
    for i, (p0, p1) in enumerate(eaves):
        dk.icicles(bm, p0, p1, seed=snow_seed + i, lod=lod)
    return eaves


def lamp(bm, side, pos, a, z, lod=0):
    """A small lamp on a bracket over a door: graphite body, frosted glass, never lit (design D7)."""
    p = lambda aa, zz, dd: dk.wall_point(side, pos, aa, zz, dd)
    dk.beam(bm, p(a, z + 0.08, 0.0), p(a, z + 0.08, 0.17), 0.03, 0.03, DARK_STEEL)
    dk.wbox(bm, side, pos, a - 0.07, a + 0.07, z - 0.08, z + 0.06, 0.1, 0.22, LAMP_GLASS)
    dk.wbox(bm, side, pos, a - 0.1, a + 0.1, z + 0.06, z + 0.11, 0.08, 0.24, DARK_STEEL, c=0.008, lod=lod)


def snow_tops(bm, n0, min_z=-1.0):
    """Puts the up-facing faces added since `bm` had `n0` faces (above `min_z`) on the snow-collecting roof slot,
    keeping their swatch and kind, so they whiten with the buildings' snow level (look-and-feel §4.4: steps and the
    tops of lift stations). Ramps and maze are never passed here: snow must not cover them."""
    for f in dk._since(bm, n0):
        f.normal_update()
        if f.normal.z > 0.95 and f.calc_center_median().z > min_z:
            tag = dk.get_tag(bm, f)
            if tag is not None:
                dk.set_tag(bm, f, (tag[0], tag[1], True))


def unlit(bm):
    """Clears every night tag in `bm`: lift stations stay dark (design D7)."""
    lk, ls = dk.night_layers(bm)
    for f in bm.faces:
        f[lk] = 0
        f[ls] = 0.0


# --- ramps, railings, maze --------------------------------------------------------------------------------------


def railing(bm, p0, p1, height=RAIL_HEIGHT, every=1.2, post=STEEL, rail=TRIM, snow=True, lod=0):
    """Posts every `every` m from p0 to p1 (their feet) with a top and a mid rail; Heavy snow rolls on the top
    rail. LOD1+: the posts at the ends and one rail bar."""
    p0, p1 = Vector(p0), Vector(p1)
    length = (p1 - p0).length
    n = max(1, round(length / every)) if lod == 0 else 1
    up = Vector((0, 0, 1))
    for i in range(n + 1):
        f = p0 + (p1 - p0) * (i / n)
        dk.beam(bm, f, f + up * height, 0.07, 0.07, post, c=0.008, lod=lod)
    top0, top1 = p0 + up * height, p1 + up * height
    dk.beam(bm, top0 + up * 0.03, top1 + up * 0.03, 0.09, 0.06, rail, c=0.01, lod=lod)
    if lod == 0:
        dk.beam(bm, p0 + up * (height * 0.5), p1 + up * (height * 0.5), 0.05, 0.08, rail)
    if snow:
        dk.snow_roll(bm, top0 + up * 0.06, top1 + up * 0.06, width=0.12, height=0.11, lod=lod)
    return top0, top1


def ramp(bm, p0, p1, width, z0, z1, rails=("right",), lod=0):
    """A timber ramp deck along Y or X from p0 to p1 (centre line, xy), its top rising from `z0` at p0 to `z1` at
    p1, `width` m wide, on stringers to the ground, with railings on the given sides ("left"/"right" of the
    direction of travel)."""
    p0, p1 = Vector((p0[0], p0[1], z0)), Vector((p1[0], p1[1], z1))
    d = (p1 - p0)
    d.z = 0
    d.normalize()
    side = Vector((d.y, -d.x, 0))                      # to the right of travel
    deck_t = 0.08
    up = Vector((0, 0, 1))
    slope_up = (p1 - p0).cross(side).normalized()
    if slope_up.z < 0:
        slope_up = -slope_up
    dk.beam(bm, p0 - slope_up * (deck_t / 2), p1 - slope_up * (deck_t / 2), width, deck_t, DECK, up=slope_up, c=0.01,
            lod=lod)
    # a skirt board each side from the deck down to the ground
    for sgn in (-1, 1):
        a = p0 + side * (sgn * width / 2) - up * deck_t
        b = p1 + side * (sgn * width / 2) - up * deck_t
        ga, gb = Vector((a.x, a.y, 0.0)), Vector((b.x, b.y, 0.0))
        dk._poly(bm, [ga, gb, b, a], TRIM, side * sgn)
    tops = []
    for r in rails:
        s = 1 if r == "right" else -1
        a = p0 + side * (s * (width / 2 - 0.05))
        b = p1 + side * (s * (width / 2 - 0.05))
        tops.append(railing(bm, a, b, lod=lod))
    return tops


def maze(bm, x0, x1, y0, lanes, lane_w=0.9, open_end="x0", lod=0):
    """Maze barriers: `lanes` lanes along X from x0 to x1, stacked from y0 towards +Y, 1.0 m steel posts every 2 m
    with two timber rails (one bar on LOD1+), each inner barrier open at alternate ends for the switchback. Heavy
    snow rolls on the top rails. Returns the y of the far side."""
    up = Vector((0, 0, 1))
    gap = 1.0
    for i in range(lanes + 1):
        y = y0 + i * lane_w
        a, b = x0, x1
        if 0 < i < lanes:
            if (i % 2 == 1) == (open_end == "x0"):
                a = x0 + gap
            else:
                b = x1 - gap
        n = max(1, math.ceil((b - a) / MAZE_POST_EVERY)) if lod == 0 else 1
        for k in range(n + 1):
            f = Vector((a + (b - a) * k / n, y, 0.0))
            dk.beam(bm, f, f + up * MAZE_HEIGHT, 0.06, 0.06, STEEL, c=0.008, lod=lod)
        dk.beam(bm, (a, y, MAZE_HEIGHT), (b, y, MAZE_HEIGHT), 0.05, 0.07, TRIM, c=0.008, lod=lod)
        if lod == 0:
            dk.beam(bm, (a, y, MAZE_HEIGHT * 0.55), (b, y, MAZE_HEIGHT * 0.55), 0.04, 0.06, TRIM)
        dk.snow_roll(bm, (a, y, MAZE_HEIGHT + 0.035), (b, y, MAZE_HEIGHT + 0.035), width=0.1, height=0.09, lod=lod)
    return y0 + lanes * lane_w


# --- signs and numbers ------------------------------------------------------------------------------------------


def glyph_quad(bm, x0, x1, z0, z1, y, glyph):
    """A quad facing -Y from (x0, z0) to (x1, z1) at `y` whose UV0 is glyph `glyph` of the palette's sign cell.
    The face is tagged (navy, plain) for the AO and kind; the glyph UV is written after mb.finish by
    `apply_glyphs` from the face attribute `mogul_glyph` (1 + glyph)."""
    bm.faces.layers.int.get(GLYPH_LAYER) or bm.faces.layers.int.new(GLYPH_LAYER)   # before the face: a new layer
    layer = bm.faces.layers.int.get(GLYPH_LAYER)                                        # invalidates face refs
    f = dk._poly(bm, [(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)], ("navy", "plain"), Vector((0, -1, 0)))
    f[layer] = glyph + 1
    return f


GLYPH_LAYER = "mogul_glyph"


def apply_glyphs(obj):
    """Points the UV0 of every face carrying a `mogul_glyph` at its glyph cell (after mb.finish)."""
    mesh = obj.data
    attr = mesh.attributes.get(GLYPH_LAYER)
    if attr is None:
        return 0
    uv = mesh.uv_layers[0].data
    n = 0
    for poly in mesh.polygons:
        g = attr.data[poly.index].value
        if not g:
            continue
        u0, v0, u1, v1 = mb.glyph_uv(g - 1)
        verts = mesh.vertices
        xs = [verts[mesh.loops[li].vertex_index].co.x for li in poly.loop_indices]
        zs = [verts[mesh.loops[li].vertex_index].co.z for li in poly.loop_indices]
        for li in poly.loop_indices:
            co = verts[mesh.loops[li].vertex_index].co
            fu = (co.x - min(xs)) / max(max(xs) - min(xs), 1e-6)
            fv = (co.z - min(zs)) / max(max(zs) - min(zs), 1e-6)
            uv[li].uv = (u0 + (u1 - u0) * fu, v0 + (v1 - v0) * fv)
        n += 1
    return n


def number_quads(bm, x, y, z, height):
    """Two digit quads side by side centred on x, bottom at z, facing -Y: the tens slot on the blank glyph (11) and
    the ones slot on glyph 1, so the model reads "1" until the game points them at a number (a number below 10
    keeps the tens blank: no leading zero). Glyph cells are 8 x 8 px with a 5 x 7 glyph, so a quad is as wide as it
    is high."""
    w = height
    xs = x - w
    glyph_quad(bm, xs, xs + w, z, z + height, y, mb.GLYPH_BLANK)
    glyph_quad(bm, xs + w, xs + 2 * w, z, z + height, y, 1)


def lift_sign(body, sign, x, y, width=1.0, height=0.7, post_h=1.6, lod=0):
    """The lift sign at a station entrance: a steel board on two posts facing -Y at (x, y) in `body`, and in the
    separate `sign` bmesh its number's two glyph quads on the navy plate colour (design
    D4: the game copies that small mesh once per lift and re-points the digits). Heavy snow: a roll on the board's
    top. Returns the board's centre."""
    zb = post_h
    zt = post_h + height
    for sx in (-1, 1):
        f = Vector((x + sx * (width / 2 - 0.1), y + 0.05, 0.0))
        dk.beam(body, f, f + Vector((0, 0, zt + 0.05)), 0.07, 0.07, STEEL, c=0.008, lod=lod)
    dk.cbox(body, (x - width / 2, y, zb), (x + width / 2, y + 0.05, zt), SIGN_BOARD, c=0.01, lod=lod)
    dk.snow_roll(body, (x - width / 2, y + 0.025, zt), (x + width / 2, y + 0.025, zt), width=0.08, height=0.08, lod=lod)
    qh = height * 0.62
    number_quads(sign, x, y - 0.004, zb + (height - qh) / 2, qh)
    return Vector((x, y, (zb + zt) / 2))


def number_plate(body, plate, x, y, z, height=0.16, lod=0):
    """A small number plate facing -Y at (x, y), bottom at z: a navy plate in `body` and its two digit quads in
    `plate` (which may be the same bmesh)."""
    w = 2.3 * height
    dk.cbox(body, (x - w / 2, y, z), (x + w / 2, y + 0.02, z + height), SIGN_PLATE, c=0.004, lod=lod)
    number_quads(plate, x + height * 0.85 / 2 * 0.0, y - 0.003, z + height * 0.1, height * 0.8)
