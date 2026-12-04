"""The three service vehicles (game-play-build-service-buildings design §10): piste groomer, snowmobile and the
snowmobile towing an akja rescue sled, each with LOD0 and LOD1.

Run inside Blender with art/blender on sys.path (art/blender/vehicles/build_vehicles.py does this headless):
    import vehicles as v; v.build_all(); print(v.report()); v.export_all()

Frame (Blender): 1 unit = 1 m, X = width, Y = length with the FRONT (nose) at -Y, Z up. The pivot is on the ground
under the centre of the vehicle's length (for the sled combination: under the centre of snowmobile + bar + sled).
The export turns the mesh data 180° about Z, like the apartments, so the nose faces Unity +Z.
Only the shared palette is used (no roof slot, no unique textures). Vehicles carry no snow.

Each vehicle is an empty "Vehicle_<Kind>" with the children "Vehicle_<Kind>_LOD0" and "_LOD1"; Unity builds the
LODGroup from the suffixes and the prefab builder (task 4.1) adds the cull distance.
"""
import math

import bmesh
import bpy

import mogul_blender as mb

COLLECTION = "Vehicles"
GROOMER = "Vehicle_PisteGroomer"
SNOWMOBILE = "Vehicle_Snowmobile"
SLED = "Vehicle_SnowmobileRescueSled"
NAMES = (GROOMER, SNOWMOBILE, SLED)
BUDGET = {GROOMER: 3000, SNOWMOBILE: 1000, SLED: 1500}   # LOD0 triangles; LOD1 within 30% of the budget
SIZE = {  # (length min, max), (width min, max), (height min, max) from service-vehicle-models
    GROOMER: ((8.0, 9.5), (0.0, 5.5), (2.6, 3.2)),
    SNOWMOBILE: ((2.8, 3.4), (1.1, 1.3), (0.0, 99.0)),
}
SLED_LENGTH = (2.2, 2.8)

BODY = "signal-red"


# --- solids ------------------------------------------------------------------------------------------------------


def _tag(bm, tags, faces, swatch):
    bmesh.ops.recalc_face_normals(bm, faces=faces)
    for f in faces:
        tags[f] = swatch
    return faces


def hexa(bm, tags, corners, swatch, top=None):
    """Six-sided solid from 8 corners: bottom 4 then top 4, same winding. `top` paints the top face."""
    v = [bm.verts.new(c) for c in corners]
    quads = [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    faces = _tag(bm, tags, [bm.faces.new([v[i] for i in q]) for q in quads], swatch)
    if top is not None:
        tags[faces[1]] = top
    return faces


def box(bm, tags, lo, hi, swatch, top=None):
    x0, x1 = sorted((lo[0], hi[0]))
    y0, y1 = sorted((lo[1], hi[1]))
    z0, z1 = sorted((lo[2], hi[2]))
    return hexa(bm, tags, [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
                           (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], swatch, top)


def loft(bm, tags, stations, axis, swatch):
    """Closed profiles [(a, [(u, w), ...]), ...] along `axis`: 'x' -> profile in (y, z), 'y' -> profile in (x, z)."""
    rings = []
    for a, profile in stations:
        rings.append([bm.verts.new((a, u, w) if axis == "x" else (u, a, w)) for u, w in profile])
    faces = []
    n = len(rings[0])
    for r0, r1 in zip(rings, rings[1:]):
        for i in range(n):
            j = (i + 1) % n
            faces.append(bm.faces.new((r0[i], r0[j], r1[j], r1[i])))
    faces.append(bm.faces.new(list(reversed(rings[0]))))
    faces.append(bm.faces.new(rings[-1]))
    return _tag(bm, tags, faces, swatch)


def prism(bm, tags, profile, a0, a1, axis, swatch):
    return loft(bm, tags, [(a0, profile), (a1, profile)], axis, swatch)


def rounded_rect(u0, u1, w0, w1, r, seg):
    """Closed (u, w) outline of a rectangle with rounded corners (seg points per corner)."""
    pts = []
    corners = [(u1 - r, w0 + r, -90), (u1 - r, w1 - r, 0), (u0 + r, w1 - r, 90), (u0 + r, w0 + r, 180)]
    for cu, cw, start in corners:
        for k in range(seg):
            ang = math.radians(start + 90 * k / max(seg - 1, 1))
            pts.append((cu + r * math.cos(ang), cw + r * math.sin(ang)))
    return pts


def disc(bm, tags, x0, x1, cy, cz, r, segments, swatch):
    """A short cylinder along X (a road wheel seen from the side)."""
    ring = [(cy + r * math.cos(2 * math.pi * k / segments), cz + r * math.sin(2 * math.pi * k / segments))
            for k in range(segments)]
    return prism(bm, tags, ring, x0, x1, "x", swatch)


def skew_bar(bm, tags, p0, p1, half_w, half_h, swatch):
    """A bar of rectangular section from p0 to p1 (both (x, y, z)), the section kept in X/Z."""
    (x0, y0, z0), (x1, y1, z1) = p0, p1
    return hexa(bm, tags, [(x0 - half_w, y0, z0 - half_h), (x0 + half_w, y0, z0 - half_h),
                           (x1 + half_w, y1, z1 - half_h), (x1 - half_w, y1, z1 - half_h),
                           (x0 - half_w, y0, z0 + half_h), (x0 + half_w, y0, z0 + half_h),
                           (x1 + half_w, y1, z1 + half_h), (x1 - half_w, y1, z1 + half_h)], swatch)


# --- piste groomer -------------------------------------------------------------------------------------------------


def piste_groomer(bm, tags, lod):
    """8.9 m long with blade and tiller, 5.0 m wide at the blade, 3.0 m tall to the beacon.
    Two wide rubber tracks, red body, cab with dark glass at the front, engine housing behind it, a curved front
    blade on push arms and a rear tiller with its rubber finisher flap."""
    detail = lod == 0
    # Tracks: 1.3 m wide, 4.8 m long, 1.1 m tall, at x = +-1.55 (4.4 m over both tracks).
    track = rounded_rect(-2.4, 2.4, 0.0, 1.1, 0.5 if detail else 0.45, 4 if detail else 2)
    for s in (-1, 1):
        prism(bm, tags, track, s * 0.9, s * 2.2, "x", "rubber")
        if detail:
            for y in (-1.5, -0.75, 0.0, 0.75, 1.5):
                disc(bm, tags, s * 2.2, s * 2.24, y, 0.45, 0.36, 10, "galvanised")
            for y in (-1.9, 1.9):  # sprocket and idler hubs
                disc(bm, tags, s * 2.2, s * 2.26, y, 0.6, 0.22, 8, "steel")
    # Chassis between the tracks and the deck with fenders over them.
    box(bm, tags, (-0.9, -2.3, 0.35), (0.9, 2.3, 1.15), "rock-dark")
    box(bm, tags, (-2.25, -2.55, 1.12), (2.25, 2.55, 1.42), BODY)
    # Cab: red lower part, dark glass all round with a raked windscreen, red roof with lights and a beacon.
    box(bm, tags, (-1.05, -2.3, 1.42), (1.05, -0.45, 1.95), BODY)
    hexa(bm, tags, [(-1.0, -2.25, 1.95), (1.0, -2.25, 1.95), (1.0, -0.5, 1.95), (-1.0, -0.5, 1.95),
                    (-0.95, -1.9, 2.72), (0.95, -1.9, 2.72), (0.95, -0.5, 2.72), (-0.95, -0.5, 2.72)], "cab-glass")
    box(bm, tags, (-1.08, -2.05, 2.72), (1.08, -0.4, 2.86), BODY)
    box(bm, tags, (-0.12, -1.3, 2.86), (0.12, -1.06, 3.02), "rescue-orange")  # beacon
    if detail:
        for s in (-1, 1):  # pillars between the glass panes
            skew_bar(bm, tags, (s * 1.0, -2.25, 1.95), (s * 0.95, -1.9, 2.72), 0.05, 0.05, BODY)
            box(bm, tags, (s * 1.02 - 0.05, -0.55, 1.95), (s * 1.02 + 0.05, -0.45, 2.72), BODY)
            box(bm, tags, (s * 0.7 - 0.13, -2.12, 2.74), (s * 0.7 + 0.13, -2.0, 2.84), "window")   # roof lights
            box(bm, tags, (s * 1.7 - 0.18, -2.62, 1.2), (s * 1.7 + 0.18, -2.55, 1.36), "window")   # head lights
        box(bm, tags, (-0.9, -0.3, 2.86), (0.9, -0.28, 2.9), "rock-dark")  # roof rail
    # Engine housing behind the cab with a sloped back and a dark grille, exhaust stack.
    hexa(bm, tags, [(-1.55, -0.45, 1.42), (1.55, -0.45, 1.42), (1.55, 2.45, 1.42), (-1.55, 2.45, 1.42),
                    (-1.45, -0.45, 2.3), (1.45, -0.45, 2.3), (1.45, 1.9, 2.3), (-1.45, 1.9, 2.3)], BODY)
    if detail:
        box(bm, tags, (-1.1, 2.3, 1.55), (1.1, 2.47, 2.0), "rock-dark")
        box(bm, tags, (1.0, 0.3, 2.3), (1.18, 0.48, 2.75), "steel")
        for s in (-1, 1):
            box(bm, tags, (s * 1.3 - 0.12, 2.55, 1.2), (s * 1.3 + 0.12, 2.6, 1.32), "cushion")  # tail lights
    # Front blade: curved plate 5.0 m wide on two push arms, steel cutting edge, with end plates.
    face = ([(-4.38, 0.06), (-4.22, 0.4), (-4.16, 0.75), (-4.24, 1.08), (-4.4, 1.3)] if detail
            else [(-4.38, 0.06), (-4.16, 0.7), (-4.4, 1.3)])
    profile = face + [(y + 0.14, z) for y, z in reversed(face)]
    prism(bm, tags, profile, -2.5, 2.5, "x", BODY)
    box(bm, tags, (-2.5, -4.45, 0.0), (2.5, -4.24, 0.12), "steel")
    for s in (-1, 1):
        skew_bar(bm, tags, (s * 1.25, -4.1, 0.55), (s * 1.25, -2.3, 0.7), 0.11, 0.11, "steel")
        if detail:
            skew_bar(bm, tags, (s * 0.6, -4.05, 0.95), (s * 0.6, -2.4, 1.35), 0.07, 0.07, "galvanised")  # rams
            box(bm, tags, (s * 2.5 - 0.04, -4.45, 0.05), (s * 2.5 + 0.04, -4.0, 1.25), "rock-dark")  # end plates
    # Rear tiller: arms, a rounded tiller housing 4.2 m wide and the rubber finisher flap behind it.
    for s in (-1, 1):
        skew_bar(bm, tags, (s * 1.2, 2.3, 0.75), (s * 1.2, 3.4, 0.6), 0.1, 0.1, "steel")
    n = 7 if detail else 3
    hood = [(3.75 + 0.48 * math.cos(math.pi * k / (n - 1)), 0.4 + 0.48 * math.sin(math.pi * k / (n - 1)))
            for k in range(n)]
    hood = [(4.23, 0.15)] + hood[1:-1] + [(3.27, 0.15)]
    prism(bm, tags, list(reversed(hood)), -2.1, 2.1, "x", "rock-dark")
    box(bm, tags, (-2.1, 3.3, 0.78), (2.1, 4.15, 0.9), "galvanised")  # cover over the tiller
    hexa(bm, tags, [(-2.1, 4.12, 0.3), (2.1, 4.12, 0.3), (2.1, 4.47, 0.02), (-2.1, 4.47, 0.02),
                    (-2.1, 4.12, 0.34), (2.1, 4.12, 0.34), (2.1, 4.47, 0.06), (-2.1, 4.47, 0.06)], "rubber")
    if detail:
        for s in (-1, 1):
            box(bm, tags, (s * 2.1 - 0.04, 3.25, 0.1), (s * 2.1 + 0.04, 4.2, 0.85), "rock-dark")


# --- snowmobile and akja -------------------------------------------------------------------------------------------


def snowmobile(bm, tags, lod, dy=0.0):
    """3.1 m long (ski tips to snow flap), 1.21 m wide over the skis, 1.25 m tall to the windshield.
    Front ski pair, red cowl, dark windshield, black seat and rear track under a dark grey tunnel."""
    detail = lod == 0

    def y(v):
        return v + dy

    # Skis with upturned tips, at x = +-0.54.
    ski = ([(-1.55, 0.27), (-1.46, 0.1), (-1.28, 0.0), (-0.2, 0.0), (-0.2, 0.05), (-1.26, 0.05), (-1.42, 0.13),
            (-1.5, 0.28)] if detail else [(-1.55, 0.25), (-1.3, 0.0), (-0.2, 0.0), (-0.2, 0.05), (-1.3, 0.05)])
    for s in (-1, 1):
        prism(bm, tags, [(y(a), b) for a, b in ski], s * 0.54 - 0.065, s * 0.54 + 0.065, "x", "rubber")
        box(bm, tags, (s * 0.54 - 0.03, y(-0.78), 0.05), (s * 0.54 + 0.03, y(-0.66), 0.36), "steel")  # spindle
        if detail:
            skew_bar(bm, tags, (s * 0.52, y(-0.72), 0.3), (s * 0.22, y(-0.6), 0.36), 0.02, 0.025, "steel")
            skew_bar(bm, tags, (s * 0.52, y(-0.72), 0.2), (s * 0.22, y(-0.45), 0.28), 0.02, 0.025, "steel")
    # Cowl: lofted nose to dash.
    def ring(w, zb, zt):
        zm = zb + 0.65 * (zt - zb)
        return [(-w / 2, zb), (w / 2, zb), (w / 2, zm), (w * 0.33, zt), (-w * 0.33, zt), (-w / 2, zm)]

    stations = ([(y(-1.38), ring(0.34, 0.24, 0.4)), (y(-1.12), ring(0.68, 0.2, 0.58)), (y(-0.75), ring(0.86, 0.22, 0.78)),
                 (y(-0.32), ring(0.8, 0.28, 0.86))] if detail
                else [(y(-1.38), ring(0.4, 0.24, 0.42)), (y(-0.32), ring(0.84, 0.24, 0.84))])
    loft(bm, tags, stations, "y", BODY)
    # Windshield and handlebar.
    hexa(bm, tags, [(-0.38, y(-0.46), 0.84), (0.38, y(-0.46), 0.84), (0.38, y(-0.43), 0.84), (-0.38, y(-0.43), 0.84),
                    (-0.33, y(-0.22), 1.25), (0.33, y(-0.22), 1.25), (0.33, y(-0.19), 1.25), (-0.33, y(-0.19), 1.25)],
         "cab-glass")
    box(bm, tags, (-0.42, y(-0.2), 0.97), (0.42, y(-0.15), 1.01), "steel")
    if detail:
        box(bm, tags, (-0.04, y(-0.28), 0.84), (0.04, y(-0.18), 0.98), "rock-dark")
        box(bm, tags, (-0.1, y(-1.32), 0.33), (0.1, y(-1.37), 0.4), "window")  # headlight
        for s in (-1, 1):
            box(bm, tags, (s * 0.42 - 0.05, y(-0.21), 0.95), (s * 0.42 + 0.05, y(-0.14), 1.03), "rubber")  # grips
    # Tunnel, running boards, seat, track, snow flap.
    box(bm, tags, (-0.3, y(-0.35), 0.3), (0.3, y(1.5), 0.56), "rock-dark")
    box(bm, tags, (-0.5, y(-0.3), 0.26), (0.5, y(0.85), 0.31), "rock-dark")
    if detail:
        hexa(bm, tags, [(-0.25, y(-0.2), 0.56), (0.25, y(-0.2), 0.56), (0.25, y(1.05), 0.56), (-0.25, y(1.05), 0.56),
                        (-0.22, y(-0.05), 0.8), (0.22, y(-0.05), 0.8), (0.22, y(1.0), 0.76), (-0.22, y(1.0), 0.76)],
             "rubber")
        box(bm, tags, (-0.12, y(1.45), 0.5), (0.12, y(1.5), 0.58), "cushion")  # tail light
    else:
        box(bm, tags, (-0.24, y(-0.15), 0.56), (0.24, y(1.0), 0.78), "rubber")
    track = rounded_rect(-0.3, 1.45, 0.0, 0.4, 0.17, 3 if detail else 2)
    prism(bm, tags, [(y(a), b) for a, b in track], -0.24, 0.24, "x", "rubber")
    box(bm, tags, (-0.26, y(1.5), 0.06), (0.26, y(1.55), 0.34), "rubber")


def rescue_sled(bm, tags, lod, dy=0.0):
    """The akja: a boat-shaped tub 2.5 m long in rescue orange with a dark stretcher cover, on a rigid tow bar
    from the snowmobile's hitch (y = 1.5 + dy). The tub spans y = 2.35 ... 4.85 (+dy)."""
    detail = lod == 0

    def y(v):
        return v + dy

    # Rigid bar: two arms from the hitch to the bow, a cross piece at the bow.
    for s in (-1, 1):
        skew_bar(bm, tags, (s * 0.06, y(1.48), 0.3), (s * 0.28, y(2.5), 0.36), 0.025, 0.025, "steel")
    box(bm, tags, (-0.3, y(2.45), 0.33), (0.3, y(2.52), 0.4), "steel")

    def tub(w, zb, zt):
        if not detail:
            return [(-w / 2, zt), (-w * 0.3, zb), (w * 0.3, zb), (w / 2, zt)]
        return [(-w / 2, zt), (-w * 0.46, zb + 0.12), (-w * 0.28, zb), (w * 0.28, zb), (w * 0.46, zb + 0.12), (w / 2, zt)]

    stations = ([(y(2.35), tub(0.36, 0.3, 0.46)), (y(2.6), tub(0.66, 0.08, 0.47)), (y(3.0), tub(0.78, 0.02, 0.46)),
                 (y(4.4), tub(0.78, 0.0, 0.44)), (y(4.85), tub(0.56, 0.1, 0.44))] if detail
                else [(y(2.35), tub(0.4, 0.28, 0.46)), (y(2.7), tub(0.76, 0.03, 0.46)), (y(4.85), tub(0.6, 0.06, 0.44))])
    loft(bm, tags, [(a, list(reversed(p))) for a, p in stations], "y", "rescue-orange")
    # Stretcher cover, a little proud of the rim.
    box(bm, tags, (-0.25, y(2.95), 0.44), (0.25, y(4.45), 0.52), "slate")
    if detail:
        box(bm, tags, (-0.16, y(2.8), 0.44), (0.16, y(2.95), 0.5), "slate")  # head end
        for yy in (3.3, 4.1):  # straps
            box(bm, tags, (-0.27, y(yy), 0.44), (0.27, y(yy + 0.06), 0.535), "rock-dark")
        for s in (-1, 1):  # rear handles
            box(bm, tags, (s * 0.24 - 0.03, y(4.8), 0.42), (s * 0.24 + 0.03, y(5.05), 0.46), "steel")
        box(bm, tags, (-0.27, y(5.0), 0.42), (0.27, y(5.05), 0.46), "steel")


# --- objects ---------------------------------------------------------------------------------------------------


def finish(name, bm, tags, parent, collection):
    swatches = [tags.get(f, "steel") for f in bm.faces]
    me = bpy.data.meshes.new(name)
    bm.normal_update()
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    collection.objects.link(obj)
    obj.parent = parent
    me.materials.append(mb.palette_material())
    for swatch in set(swatches):
        mb.paint(obj, swatch, faces={i for i, s in enumerate(swatches) if s == swatch})
    return obj


SLED_SHIFT = -1.75  # centres snowmobile (-1.55 ... 1.55), bar and sled (... 5.05) on the pivot


def make(name, lod):
    bm, tags = bmesh.new(), {}
    if name == GROOMER:
        piste_groomer(bm, tags, lod)
    elif name == SNOWMOBILE:
        snowmobile(bm, tags, lod)
    else:
        snowmobile(bm, tags, lod, dy=SLED_SHIFT)
        rescue_sled(bm, tags, lod, dy=SLED_SHIFT)
    return bm, tags


def collection():
    col = bpy.data.collections.get(COLLECTION)
    if col is None:
        col = bpy.data.collections.new(COLLECTION)
        bpy.context.scene.collection.children.link(col)
    return col


def build(name, col=None, location=(0.0, 0.0, 0.0), suffix=""):
    """Builds one vehicle (root empty + LOD0 + LOD1). `suffix` makes review copies with other names."""
    col = col or collection()
    root = bpy.data.objects.new(name + suffix, None)
    col.objects.link(root)
    for lod in (0, 1):
        bm, tags = make(name, lod)
        finish(f"{name}{suffix}_LOD{lod}", bm, tags, root, col)
    root.location = location
    return root


def clear(col):
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes):
        if m.users == 0:
            bpy.data.meshes.remove(m)


def build_all():
    col = collection()
    clear(col)
    for i, name in enumerate(NAMES):
        build(name, col, (i * 8.0, 0.0, 0.0))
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
        t0, t1 = mb.triangles(o0), mb.triangles(o1)
        budget = BUDGET[name]
        lo, hi = _extent(o0)
        length, width, height = hi[1] - lo[1], hi[0] - lo[0], hi[2] - lo[2]
        good = t0 <= budget and t1 <= 0.3 * budget and abs(lo[2]) < 1e-4
        extra = ""
        if name in SIZE:
            (l0, l1), (w0, w1), (h0, h1) = SIZE[name]
            good &= l0 <= length <= l1 and w0 <= width <= w1 and h0 <= height <= h1
        else:
            # The sled: the tub (rescue orange) from its bow to the rear handles.
            slo, shi = _extent(o0, ymin=2.35 + SLED_SHIFT - 1e-4)
            sled = shi[1] - slo[1]
            good &= SLED_LENGTH[0] <= sled <= SLED_LENGTH[1]
            extra = f"  sled {sled:.2f} m"
        ok &= good
        lines.append(f"{name:30s} L {length:.2f} W {width:.2f} H {height:.2f} m  centre y {(lo[1] + hi[1]) / 2:+.2f}{extra}"
                     f"  tris LOD0 {t0} / {budget}  LOD1 {t1} / {int(0.3 * budget)} ({t1 / budget:.0%})"
                     f"  {'ok' if good else 'OVER'}")
    lines.append("ALL OK" if ok else "SOME OVER")
    return "\n".join(lines)


def export_all(folder="Vehicles"):
    """One FBX per vehicle into Content/Models/Vehicles, root at the origin, mesh turned 180° so the nose is +Z."""
    from mathutils import Matrix
    turn = Matrix.Rotation(math.pi, 4, "Z")
    for o in collection().objects:
        o.hide_set(False)
        o.hide_render = False
    paths = []
    for name in NAMES:
        root = bpy.data.objects[name]
        saved = root.location.copy()
        root.location = (0.0, 0.0, 0.0)
        meshes = [c.data for c in root.children]
        for me in meshes:
            me.transform(turn)
        bpy.context.view_layer.update()
        try:
            paths.append(mb.export_fbx(name, folder))
        finally:
            for me in meshes:
                me.transform(turn)
            root.location = saved
    show(0)
    return paths
