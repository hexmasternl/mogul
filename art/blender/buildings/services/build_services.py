"""The three service buildings (game-play-build-service-buildings design §1, §10, task 3.3), built from the apartment
kit parts, with the report, review renders and the FBX export.

Headless (regenerates art/blender/buildings/services/services.blend):
    blender -b --factory-startup --python art/blender/buildings/services/build_services.py [-- --no-export --no-render]

Frame (Blender), as the apartments: X = width, Y = depth with the FRONT (forecourt) at -Y, Z up; the pivot is the
footprint centre at floor level. Catalogue local z (Unity, front +Z) is Blender -y; the export turns the meshes 180°
about Z so the forecourt faces Unity +Z.

Each building is an empty "Service_<Kind>" with four children:
    Service_<Kind>_LOD0 / _LOD1                 body (palette + MogulBuildingRoof, remapped to BuildingRoof_{level})
    Service_<Kind>_SnowCap_LOD0 / _LOD1         Heavy snow cap (palette "snow")
The impostor is baked in Unity through the apartment impostor path (task 4.1).

Layout per building (ServiceBuildingCatalogue.cs):
- Maintenance garage 16 x 26 m: timber hall 14.6 x 13.2 m on a 1.2 m concrete base (Blender y -0.8 ... 12.4), front
  gable, two 5.8 x 5.0 m sectional doors centred at x = +-4, 12 m concrete forecourt with two marked groomer bays.
- Rescue station 12 x 16 m: one-storey garage wing in front (one 4.0 x 3.0 m orange door, orange band, mountain-rescue
  emblem: a white cross with an edelweiss star on an orange field), two-storey block behind it with emblems on the
  gables and a radio mast; 6 m forecourt.
- Medical centre 20 x 16 m: white plastered two-storey clinic on a stone base, red cross on a white field over the
  entrance canopy and on both gables, no garage door; 4 m drop-off strip.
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
from mathutils import Matrix  # noqa: E402

import apartment_kit as k  # noqa: E402
import mogul_blender as mb  # noqa: E402
import vehicles as veh  # noqa: E402

# Service buildings use the shared building roof slot (like hotels), not the apartments' older name.
k.ROOF_MATERIAL = "MogulBuildingRoof"
ROOF = k.ROOF
SNOW = k.SNOW

COLLECTION = "Services"
BLEND = os.path.join(HERE, "services.blend")
GARAGE, RESCUE, MEDICAL = "Service_MaintenanceGarage", "Service_RescueStation", "Service_MedicalCentre"
NAMES = (GARAGE, RESCUE, MEDICAL)
FOOTPRINT = {GARAGE: (16.0, 26.0), RESCUE: (12.0, 16.0), MEDICAL: (20.0, 16.0)}  # width x depth, forecourt included
BUDGET = {GARAGE: 6000, RESCUE: 4000, MEDICAL: 6000}   # LOD0 incl. Heavy cap; LOD1 within 30%
DOORS = {GARAGE: [(-4.0, 5.8, 5.0), (4.0, 5.8, 5.0)], RESCUE: [(0.0, 4.0, 3.0)], MEDICAL: []}  # (x, width, height)
DOOR_MIN = {GARAGE: (5.5, 4.5), RESCUE: (3.5, 2.8)}
# Wall rectangles (x0, y0, x1, y1) for the overhang check.
WALLS = {GARAGE: [(-7.3, -0.8, 7.3, 12.4)], RESCUE: [(-5.4, -1.6, 5.4, 7.4)], MEDICAL: [(-9.3, -3.5, 9.3, 7.4)]}
REVIEW_X = {GARAGE: -22.0, RESCUE: 0.0, MEDICAL: 22.0}


# --- small parts -----------------------------------------------------------------------------------------------


def wall_bar(bm, tags, side, wall_pos, ca, cz, length, width, angle, d0, d1, swatch):
    """A flat bar on a wall, rotated by `angle` degrees in the wall plane (for crosses and the edelweiss star)."""
    c, s = math.cos(math.radians(angle)), math.sin(math.radians(angle))
    quad = [(-length / 2, -width / 2), (length / 2, -width / 2), (length / 2, width / 2), (-length / 2, width / 2)]
    pts = [(ca + u * c - w * s, cz + u * s + w * c) for u, w in quad]
    out = k.OUT[side]
    corners = []
    for d in (d0, d1):
        for a, z in pts:
            if side in ("front", "back"):
                corners.append((a, wall_pos + out.y * d, z))
            else:
                corners.append((wall_pos + out.x * d, a, z))
    return k.hexa(bm, tags, corners, swatch)


def red_cross(bm, tags, side, wall_pos, ca, cz, size, detail):
    """Red cross on a white field: field `size` square, arms 0.27 x size wide and 0.78 x size long."""
    k.wall_slab(bm, tags, side, wall_pos, ca, size / 2 + 0.08, cz - size / 2 - 0.08, cz + size / 2 + 0.08, 0.0, 0.04,
                "timber-dark" if detail else "snow")
    k.wall_slab(bm, tags, side, wall_pos, ca, size / 2, cz - size / 2, cz + size / 2, 0.04, 0.07, "snow")
    arm, length = 0.27 * size, 0.78 * size
    k.wall_slab(bm, tags, side, wall_pos, ca, length / 2, cz - arm / 2, cz + arm / 2, 0.07, 0.09, "signal-red")
    k.wall_slab(bm, tags, side, wall_pos, ca, arm / 2, cz - length / 2, cz + length / 2, 0.07, 0.09, "signal-red")


def rescue_emblem(bm, tags, side, wall_pos, ca, cz, size, detail):
    """Mountain-rescue emblem: orange field, white cross, a small edelweiss star at the centre (never red)."""
    k.wall_slab(bm, tags, side, wall_pos, ca, size / 2, cz - size / 2, cz + size / 2, 0.0, 0.05, "rescue-orange")
    arm, length = 0.22 * size, 0.8 * size
    k.wall_slab(bm, tags, side, wall_pos, ca, length / 2, cz - arm / 2, cz + arm / 2, 0.05, 0.07, "snow")
    k.wall_slab(bm, tags, side, wall_pos, ca, arm / 2, cz - length / 2, cz + length / 2, 0.05, 0.07, "snow")
    if detail:
        for ang in (0, 60, 120):  # six petals
            wall_bar(bm, tags, side, wall_pos, ca, cz, 0.42 * size, 0.07 * size, ang, 0.07, 0.085, "plaster")
        k.wall_slab(bm, tags, side, wall_pos, ca, 0.05 * size, cz - 0.05 * size, cz + 0.05 * size, 0.085, 0.1, "hay")


def sectional_door(bm, tags, x, wall_y, w, h, panel, detail, frame="concrete", windows=True):
    """Garage door on the front wall: frame, panel, horizontal section lines and a window strip."""
    k.wall_slab(bm, tags, "front", wall_y, x, w / 2 + 0.2, 0.0, h + 0.2, 0.0, 0.06, frame)
    k.wall_slab(bm, tags, "front", wall_y, x, w / 2, 0.0, h, 0.06, 0.1, panel)
    if detail:
        n = max(4, int(round(h / 0.6)))
        for i in range(1, n):
            z = i * h / n
            if windows and i == n - 2:
                for j in range(4):
                    a = x - w / 2 + (j + 0.5) * w / 4
                    k.wall_slab(bm, tags, "front", wall_y, a, w / 8 - 0.12, z + 0.08, z + h / n - 0.08, 0.1, 0.11, "glass")
            k.wall_slab(bm, tags, "front", wall_y, x, w / 2 - 0.02, z - 0.02, z + 0.02, 0.1, 0.12, "steel")
    elif windows:
        k.wall_slab(bm, tags, "front", wall_y, x, w / 2 - 0.2, h * 0.62, h * 0.74, 0.1, 0.11, "glass")


def forecourt(bm, tags, x0, x1, y0, y1):
    k.box(bm, tags, (x0, y0, -0.25), (x1, y1, 0.0), "concrete")


def battens(bm, tags, side, wall_pos, a0, a1, z0, z1, step):
    n = int((a1 - a0) / step)
    for i in range(1, n):
        k.wall_slab(bm, tags, side, wall_pos, a0 + i * (a1 - a0) / n, 0.05, z0, z1, 0.0, 0.04, "timber-dark")


# --- buildings -------------------------------------------------------------------------------------------------


def maintenance_garage(lod):
    detail = lod == 0
    bm, tags = bmesh.new(), {}
    x0, x1, y0, y1 = -7.3, 7.3, -0.8, 12.4
    W, D, eave, base = x1 - x0, y1 - y0, 5.4, 1.2
    cy = (y0 + y1) / 2
    forecourt(bm, tags, -8.0, 8.0, -13.0, y0)
    if detail:  # bay markings and a bollard at the centre pier
        for x in (-6.9, -1.1, 1.1, 6.9):
            k.box(bm, tags, (x - 0.06, -12.2, 0.0), (x + 0.06, y0 - 0.4, 0.01), "lift-yellow")
        k.box(bm, tags, (-0.15, y0 - 0.45, 0.0), (0.15, y0 - 0.15, 1.0), "lift-yellow")
    k.box(bm, tags, (x0 - 0.05, y0 - 0.05, 0.0), (x1 + 0.05, y1 + 0.05, base), "concrete", top="rock-dark")
    k.box(bm, tags, (x0, y0, base), (x1, y1, eave), "timber")
    roof = dict(cx=0.0, cy=cy, length=D, span=W, eave_z=eave, along="y", pitch=17.0, over_side=0.45, over_gable=0.5)
    ridge = k.gable_roof(bm, tags, **roof, ridge_cap=detail)
    for a in (y0 - cy, y1 - cy):
        k.gable_wall(bm, tags, 0.0, cy, a, W, eave, ridge, "y", swatch="timber")
    for x, w, h in DOORS[GARAGE]:
        sectional_door(bm, tags, x, y0, w, h, "galvanised", detail)
    # Name board on the front gable and a louvre above it.
    k.wall_slab(bm, tags, "front", y0 - 0.1, 0.0, 2.4, 5.55, 6.15, 0.0, 0.08, "slate")
    if detail:
        k.wall_slab(bm, tags, "front", y0 - 0.1, 0.0, 2.2, 5.7, 6.0, 0.08, 0.1, "lift-yellow")
        k.wall_slab(bm, tags, "front", y0 - 0.1, 0.0, 0.5, 6.4, 7.0, 0.0, 0.06, "timber-dark")
        battens(bm, tags, "left", x0, y0, y1, base, eave, 1.6)
        battens(bm, tags, "right", x1, y0, y1, base, eave, 1.6)
        battens(bm, tags, "back", y1, x0, x1, base, eave, 1.6)
    # High windows along both sides, a side door, two windows at the back.
    for side, pos in (("left", x0), ("right", x1)):
        for y in (1.8, 5.0, 8.2, 11.0):
            if side == "right" and y == 1.8:
                continue
            k.window(bm, tags, side, pos, y, 3.9, 1.4, 0.9, shutters=False, detail=detail)
    k.door(bm, tags, "right", x1, 1.8, 0.0, w=1.0, canopy=False, detail=detail)  # a canopy would leave the footprint
    for x in (-3.5, 3.5):
        k.window(bm, tags, "back", y1, x, 3.9, 1.4, 0.9, shutters=False, detail=detail)
    cap, cap_tags = bmesh.new(), {}
    k.roof_snow_cap(cap, cap_tags, lod=lod, **roof)
    return bm, tags, cap, cap_tags


def rescue_station(lod):
    detail = lod == 0
    bm, tags = bmesh.new(), {}
    x0, x1 = -5.4, 5.4
    W = x1 - x0
    fy0, fy1, beave = -1.6, 2.6, 3.9        # garage wing
    by0, by1, eave = 2.6, 7.4, 6.0          # two-storey block
    forecourt(bm, tags, -6.0, 6.0, -8.0, fy0)
    # Block: concrete base, plaster ground floor, timber upper floor.
    k.box(bm, tags, (x0 - 0.05, by0, 0.0), (x1 + 0.05, by1 + 0.05, 0.9), "concrete", top="rock-dark")
    k.box(bm, tags, (x0, by0, 0.9), (x1, by1, 3.0), "plaster")
    k.box(bm, tags, (x0, by0, 3.0), (x1, by1, eave), "timber")
    if detail:
        k.box(bm, tags, (x0 - 0.06, by0 - 0.06, 2.85), (x1 + 0.06, by1 + 0.06, 3.0), "timber-dark")
    bcy = (by0 + by1) / 2
    broof = dict(cx=0.0, cy=bcy, length=W, span=by1 - by0, eave_z=eave, along="x", over_side=0.5, over_gable=0.5)
    bridge = k.gable_roof(bm, tags, **broof, ridge_cap=detail)
    for a in (x0, x1):
        k.gable_wall(bm, tags, 0.0, bcy, a, by1 - by0, eave, bridge, "x", swatch="timber")
    # Garage wing: concrete base, white plaster, orange band under the eave.
    k.box(bm, tags, (x0 - 0.05, fy0 - 0.05, 0.0), (x1 + 0.05, fy1, 0.6), "concrete", top="rock-dark")
    k.box(bm, tags, (x0, fy0, 0.6), (x1, fy1, beave), "plaster")
    k.box(bm, tags, (x0 - 0.04, fy0 - 0.04, 3.3), (x1 + 0.04, fy1, 3.7), "rescue-orange")
    fcy = (fy0 + fy1) / 2
    froof = dict(cx=0.0, cy=fcy, length=W, span=fy1 - fy0, eave_z=beave, along="x", over_side=0.5, over_gable=0.5)
    fridge = k.gable_roof(bm, tags, **froof, ridge_cap=detail)
    for a in (x0, x1):
        k.gable_wall(bm, tags, 0.0, fcy, a, fy1 - fy0, beave, fridge, "x", swatch="plaster")
    x, w, h = DOORS[RESCUE][0]
    sectional_door(bm, tags, x, fy0, w, h, "rescue-orange", detail, windows=False)
    if detail:  # white stripes across the orange door
        for z in (0.9, 2.1):
            k.wall_slab(bm, tags, "front", fy0, x, w / 2 - 0.02, z, z + 0.18, 0.12, 0.13, "snow")
    # Emblems: front of the wing beside the door, and both gables of the block.
    rescue_emblem(bm, tags, "front", fy0, -3.8, 1.9, 1.5, detail)
    for side, pos in (("left", x0), ("right", x1)):
        rescue_emblem(bm, tags, side, pos, bcy, 4.5, 1.6, detail)
        k.window(bm, tags, side, pos, 0.5, 1.9, 1.0, 1.1, shutters=False, detail=detail)
        k.window(bm, tags, side, pos, bcy, 1.9, 1.0, 1.1, shutters=False, detail=detail)
    k.window(bm, tags, "front", fy0, 3.8, 1.9, 1.1, 1.1, shutters=False, detail=detail)
    for xx in (-3.2, 0.0, 3.2):
        k.window(bm, tags, "front", by0, xx, 4.6, 1.0, 1.0, shutters=False, detail=detail)
        k.window(bm, tags, "back", by1, xx, 4.5, 1.0, 1.1, shutters=True, detail=detail)
        k.window(bm, tags, "back", by1, xx, 1.9, 1.0, 1.1, shutters=False, detail=detail)
    # Radio mast on the block roof.
    k.box(bm, tags, (3.9, bcy + 0.6, bridge - 0.6), (4.0, bcy + 0.7, 9.4), "steel")
    if detail:
        k.box(bm, tags, (3.7, bcy + 0.55, 8.6), (4.2, bcy + 0.75, 8.65), "steel")
    cap, cap_tags = bmesh.new(), {}
    k.roof_snow_cap(cap, cap_tags, lod=lod, **broof)
    k.roof_snow_cap(cap, cap_tags, lod=lod, **froof)
    return bm, tags, cap, cap_tags


def medical_centre(lod):
    detail = lod == 0
    bm, tags = bmesh.new(), {}
    x0, x1, y0, y1 = -9.3, 9.3, -3.5, 7.4
    W, D, eave = x1 - x0, y1 - y0, 6.4
    cy = (y0 + y1) / 2
    forecourt(bm, tags, -10.0, 10.0, -8.0, y0)
    if detail:  # kerb along the drop-off strip
        k.box(bm, tags, (-10.0, -7.9, 0.0), (10.0, -7.7, 0.12), "stone")
    k.box(bm, tags, (x0 - 0.06, y0 - 0.06, 0.0), (x1 + 0.06, y1 + 0.06, 0.8), "stone", top="rock-dark")
    k.box(bm, tags, (x0, y0, 0.8), (x1, y1, eave), "plaster")
    if detail:
        k.box(bm, tags, (x0 - 0.06, y0 - 0.06, 3.3), (x1 + 0.06, y1 + 0.06, 3.45), "timber-dark")
    roof = dict(cx=0.0, cy=cy, length=W, span=D, eave_z=eave, along="x", over_side=0.45, over_gable=0.45)
    ridge = k.gable_roof(bm, tags, **roof, ridge_cap=detail)
    for a in (x0, x1):
        k.gable_wall(bm, tags, 0.0, cy, a, D, eave, ridge, "x", swatch="timber")
    if detail:
        k.rafter_ends(bm, tags, W, D, eave, "x", over_side=0.45, cx=0.0, cy=cy)
    # Entrance: glass doors under a flat canopy on posts (its top collects snow), no garage door.
    k.wall_slab(bm, tags, "front", y0, 0.0, 1.4, 0.0, 2.7, 0.0, 0.05, "timber-dark")
    k.wall_slab(bm, tags, "front", y0, 0.0, 1.25, 0.0, 2.55, 0.05, 0.08, "glass")
    if detail:
        k.wall_slab(bm, tags, "front", y0, 0.0, 0.03, 0.0, 2.55, 0.08, 0.1, "timber-dark")
    k.box(bm, tags, (-2.7, y0 - 2.8, 3.0), (2.7, y0, 3.25), "timber-dark", top=ROOF)
    for s in (-1, 1):
        k.box(bm, tags, (s * 2.45 - 0.12, y0 - 2.65, 0.0), (s * 2.45 + 0.12, y0 - 2.41, 3.0), "timber-dark")
    # Red cross on a white field over the canopy and on both gable ends.
    red_cross(bm, tags, "front", y0, 0.0, 4.85, 2.4, detail)
    for side, pos in (("left", x0), ("right", x1)):
        red_cross(bm, tags, side, pos, 2.0, 4.85, 2.0, detail)
    # Windows: two floors front and back, sides around the crosses.
    for xx in (-7.5, -5.0, 5.0, 7.5):
        k.window(bm, tags, "front", y0, xx, 1.95, 1.2, 1.3, shutters=False, detail=detail)
    for xx in (-7.5, -5.0, -2.9, 2.9, 5.0, 7.5):
        k.window(bm, tags, "front", y0, xx, 4.85, 1.1, 1.3, shutters=False, detail=detail)
    for xx in (-7.5, -5.0, -2.5, 0.0, 2.5, 5.0, 7.5):
        k.window(bm, tags, "back", y1, xx, 1.95, 1.1, 1.3, shutters=False, detail=detail)
        k.window(bm, tags, "back", y1, xx, 4.85, 1.1, 1.3, shutters=False, detail=detail)
    for side, pos in (("left", x0), ("right", x1)):
        for yy in (-0.5, 4.5):
            k.window(bm, tags, side, pos, yy, 1.95, 1.1, 1.3, shutters=False, detail=detail)
        for yy in (-1.5, 5.5):
            k.window(bm, tags, side, pos, yy, 4.85, 1.0, 1.3, shutters=False, detail=detail)
    cap, cap_tags = bmesh.new(), {}
    k.roof_snow_cap(cap, cap_tags, lod=lod, **roof)
    k.box(cap, cap_tags, (-2.65, y0 - 2.75, 3.25), (2.65, y0 - 0.05, 3.6), SNOW)   # canopy snow
    return bm, tags, cap, cap_tags


MAKERS = {GARAGE: maintenance_garage, RESCUE: rescue_station, MEDICAL: medical_centre}


# --- scene -----------------------------------------------------------------------------------------------------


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


def build_all():
    col = collection()
    for name in NAMES:
        root = k.empty(name, col)
        for lod in (0, 1):
            bm, tags, cap, cap_tags = MAKERS[name](lod)
            k.finish(f"{name}_LOD{lod}", bm, tags, root, col)
            k.finish(f"{name}_SnowCap_LOD{lod}", cap, cap_tags, root, col)
        root.location = (REVIEW_X[name], 0.0, 0.0)
    show(0, heavy=False)


def show(lod=0, heavy=False):
    for o in collection().objects:
        if o.type == "MESH":
            visible = o.name.endswith(f"_LOD{lod}") and (heavy or "_SnowCap_" not in o.name)
            o.hide_set(not visible)
            o.hide_render = not visible


def _bounds(obj, keep=None):
    me = obj.data
    pts = [me.vertices[i].co for p in me.polygons if keep is None or keep(p) for i in p.vertices]
    return [min(v[i] for v in pts) for i in range(3)], [max(v[i] for v in pts) for i in range(3)]


def report():
    lines, ok = [], True
    for name in NAMES:
        body0, body1 = bpy.data.objects[f"{name}_LOD0"], bpy.data.objects[f"{name}_LOD1"]
        cap0, cap1 = bpy.data.objects[f"{name}_SnowCap_LOD0"], bpy.data.objects[f"{name}_SnowCap_LOD1"]
        t0 = mb.triangles(body0) + mb.triangles(cap0)
        t1 = mb.triangles(body1) + mb.triangles(cap1)
        fw, fd = FOOTPRINT[name]
        budget = BUDGET[name]
        lo, hi = _bounds(body0)
        fits = lo[0] >= -fw / 2 - 1e-3 and hi[0] <= fw / 2 + 1e-3 and lo[1] >= -fd / 2 - 1e-3 and hi[1] <= fd / 2 + 1e-3
        # Pitched roof slabs only (the medical centre's flat entrance canopy is not a roof overhang).
        rlo, rhi = _bounds(body0, lambda p: p.material_index == 1 and 0.3 < p.normal.z < 0.98 and p.area > 4.0)
        walls = WALLS[name][0]
        overhang = max(walls[0] - rlo[0], rhi[0] - walls[2], walls[1] - rlo[1], rhi[1] - walls[3])
        clo, chi = _bounds(cap0)
        doors = ""
        door_ok = True
        for x, w, h in DOORS[name]:
            mw, mh = DOOR_MIN[name]
            door_ok &= w >= mw and h >= mh
            doors += f" door {w:.1f}x{h:.1f} m at x {x:+.1f}"
        if name == MEDICAL:
            doors = " no garage door"
        good = fits and overhang <= 1.2 + 1e-3 and door_ok and t0 <= budget and t1 <= 0.3 * budget and abs(lo[2] + 0.25) < 1e-3
        ok &= good
        lines.append(
            f"{name:26s} footprint {fw:.0f}x{fd:.0f}  body x {lo[0]:+.2f}..{hi[0]:+.2f} y(front -) {lo[1]:+.2f}..{hi[1]:+.2f}"
            f"  {'fits' if fits else 'OUTSIDE'}  roof overhang {overhang:.2f} m  top {hi[2]:.2f} m"
            f"  cap x {clo[0]:+.2f}..{chi[0]:+.2f}{doors}"
            f"  tris LOD0 {t0} (cap {mb.triangles(cap0)}) / {budget}  LOD1 {t1} / {int(0.3 * budget)} ({t1 / budget:.0%})"
            f"  {'ok' if good else 'OVER'}")
    lines.append("ALL OK" if ok else "SOME OVER")
    return "\n".join(lines)


def export_all():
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
            paths.append(mb.export_fbx(name, os.path.join("Buildings", "Services")))
        finally:
            for me in meshes:
                me.transform(turn)
            root.location = saved
    show(0, heavy=False)
    return paths


# --- review ----------------------------------------------------------------------------------------------------


SPOTS = {  # catalogue parking spots (Unity local x, z, yaw) -> Blender (x, -z), nose turned by yaw
    GARAGE: [(veh.GROOMER, -4.0, 7.0, 0.0), (veh.GROOMER, 4.0, 7.0, 0.0)],
    RESCUE: [(veh.SNOWMOBILE, 0.0, 3.6, 90.0), (veh.SLED, 0.0, 6.2, 90.0)],
}


def place_vehicles():
    col = collection("ServiceReviewVehicles")
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for building, spots in SPOTS.items():
        for i, (kind, x, z, yaw) in enumerate(spots):
            root = veh.build(kind, col, (REVIEW_X[building] + x, -z, 0.0), suffix=f"_review_{building[8:]}_{i}")
            root.rotation_euler = (0.0, 0.0, math.radians(yaw))
    for o in col.objects:
        if o.type == "MESH":
            o.hide_render = not o.name.endswith("_LOD0")
            o.hide_set(o.hide_render)
    return col


def render_reviews():
    k.review_stage(size=500.0)
    scene = bpy.context.scene
    scene.eevee.taa_render_samples = 16
    place_vehicles()
    out = []
    # Front three-quarter, Moderate look (white roofs) with the Heavy caps, vehicles at their spots.
    show(0, heavy=True)
    k.set_roof_look(True)
    out.append(k.render_review(os.path.join(HERE, "services_review.png"), (-30.0, -62.0, 26.0), (0.0, 0.0, 3.0),
                               lens=30, resolution=(2000, 1000)))
    # Bare roofs (None), straight on, to check the doors and the groomers in front of them.
    k.roof_material()  # resets the slate colour
    show(0, heavy=False)
    out.append(k.render_review(os.path.join(HERE, "services_front.png"), (0.0, -58.0, 6.0), (0.0, 0.0, 3.5),
                               lens=32, resolution=(2000, 800)))
    # Default game camera (pitch 42°, vertical FOV 60°) at 150 m, Moderate look, LOD0.
    k.set_roof_look(True)
    pitch = math.radians(42)
    lens = 18 / math.tan(math.radians(30))
    c = (0.0, -4.0, 2.0)
    eye = (c[0], c[1] - 150 * math.cos(pitch), c[2] + 150 * math.sin(pitch))
    out.append(k.render_review(os.path.join(HERE, "services_game_camera_150m.png"), eye, c, lens=lens,
                               resolution=(1920, 1080)))
    k.roof_material()
    # Remove the review objects so the .blend keeps the sources only (vehicles live in vehicles.blend).
    col = bpy.data.collections["ServiceReviewVehicles"]
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(col)
    show(0, heavy=False)
    return out


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    reset_scene()
    build_all()
    rep = report()
    with open(os.path.join(HERE, "report.txt"), "w", newline="\n") as f:
        f.write(rep + "\n")
    print("REPORT\n" + rep)
    if "--no-render" not in args:
        print("RENDERS", render_reviews())
    if "--no-export" not in args:
        print("EXPORTS", export_all())
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    print("SAVED", BLEND)


main()
