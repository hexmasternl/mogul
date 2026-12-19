"""Road, parking-lot and bus-stop props at the look-and-feel detail level (game-art-detail-infrastructure design D1,
D4-D7; look-and-feel §7.13, §7.14, recipe §8), built on the shared detail kit with the report, the review set and the
FBX export into Content/Models/Infrastructure.

Headless (regenerates infrastructure.blend, report.txt, the review set and the FBX files):
    blender -b --factory-startup --python art/blender/infrastructure/build_infrastructure.py
        [-- --no-export --no-bake --no-save --review --only <Name>]

Frame: 1 unit = 1 m, Z up, pivot on the ground (the platform's underside for the stops); the road side of a stop and
the face of the entrance sign are at -Y. Each model is an empty "Infra_<Name>" with "<root>_LOD0" / "_LOD1" and, for
the stops, "<root>_SnowCap_LOD0" / "_LOD1" (Heavy snow, mb.split_snow). Unity draws them instanced from
InfrastructureMeshSet (no GameObject per edge post).

Models (design D7 budgets, mb.BUDGETS):
- EdgePost: a 1.2 m rounded-triangle post 12 x 10 cm in `road-post` (palette `lift-orange`), a 10 cm `rubber` cap, a
  6 cm `galvanised` reflector band 15 cm below the cap (metal, never lit), 0.2 m foot below the ground and a 2 cm
  darker contact ring.
- LampPost: concrete footing, 6 m `steel` mast (8 sides), 0.8 m arm, graphite head with a lit lens (night kind 2) and
  a 7 m light pool (kind 3) under the head; the lamp class is set in Unity (design D9).
- PayMachine: 0.5 x 0.4 x 1.5 m graphite cabinet with a blue head, screen, slots and hood on a concrete plinth.
- EntranceSign: a 1.4 x 1.0 m `rental-blue` board with a white rim and a modelled white "P" (the sign atlas has no
  free cell) on two steel posts.
- BusStop_Timber / BusStop_Glass: a 12 x 4 m concrete platform 0.15 m high with a kerb on the road side, a 0.3 m
  skirt and a contact strip, the shelter (design D6) with a bench, a lit ceiling strip (kind 2) and its pool on the
  platform, a white timetable board on the side wall towards the road end and the 3 m line-sign post at the road end
  of the platform (the round plate with the line ids is drawn in Unity with the marker digit shader). Heavy snow:
  roof cap with a lip roll.
The slope marker pole and plate and the direction signs are code-built in Unity (SlopeMarkerMeshes), since their faces
carry the digit layout of the marker shader (design note in design.md D1).
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(HERE)
for p in (HERE, ART, os.path.join(ART, "buildings", "apartments")):
    if p not in sys.path:
        sys.path.insert(0, p)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import detail_kit as dk  # noqa: E402
import mogul_blender as mb  # noqa: E402

COLLECTION = "Infrastructure"
BLEND = os.path.join(HERE, "infrastructure.blend")
EXPORT_FOLDER = "Infrastructure"

POST = ("lift-orange", "plain")
RUBBER = ("rubber", "plain")
REFLECTOR = ("galvanised", "metal")
CONTACT = ("rock-dark", "plain")
STEEL = ("steel", "metal")
DARK = ("graphite", "metal")
CONCRETE = ("concrete", "concrete")
WHITE = ("snow", "plain")
BLUE = ("rental-blue", "plain")
LENS = ("lit-warm", "lit")
SCREEN = ("cab-glass", "plain")
TIMBER = ("timber", "planks_v")
TIMBER_DARK = ("timber-dark", "plain")
WALL = ("timber", "planks_h")
SHINGLE = ("slate", "shingle")
GLASS = ("cladding", "metal")      # never the `glass` swatch or kind: those light as a window at night
METAL_ROOF = ("steel", "metal")
SNOW = dk.SNOW

PLATFORM = (12.0, 4.0, 0.15)     # length (X), depth (Y), height
SIGN_POST_X = 5.4                # the line-sign post at the +X (road) end of the platform, near the kerb
SIGN_POST_TOP = 3.0


# --- helpers --------------------------------------------------------------------------------------------------------


def _ring(points, z):
    return [Vector((x, y, z)) for x, y in points]


def prism(bm, profile, zs, tags, cap=True):
    """A vertical prism with `profile` (x, y) points, split at heights `zs`, segment i tagged tags[i]; top capped."""
    faces = []
    for i, tag in enumerate(tags):
        faces += dk.loft(bm, [_ring(profile, zs[i]), _ring(profile, zs[i + 1])], tag, caps=False)
    if cap:
        verts = [bm.verts.new(v) for v in _ring(profile, zs[-1])]
        faces.append(dk._face(bm, verts, tags[-1], Vector((0, 0, 1))))
    return faces


def rounded_triangle(w, d, cut):
    """A triangle w wide and d deep (apex at +Y), its corners cut by `cut`: six points, or three when cut is 0."""
    a, b, c = Vector((-w / 2, -d / 3)), Vector((w / 2, -d / 3)), Vector((0, 2 * d / 3))
    if cut <= 0:
        return [tuple(a), tuple(b), tuple(c)]
    pts = []
    for p, q, r in ((a, c, b), (b, a, c), (c, b, a)):
        pts += [tuple(p + (q - p).normalized() * cut), tuple(p + (r - p).normalized() * cut)]
    return _order(pts)


def _order(pts):
    c = sum((Vector(p) for p in pts), Vector((0, 0))) / len(pts)
    return sorted(pts, key=lambda p: math.atan2(p[1] - c.y, p[0] - c.x))


def disc_tube(bm, p0, p1, r, tag, sides):
    return dk.tube(bm, [p0, p1], r, tag, sides=sides)


# --- models ---------------------------------------------------------------------------------------------------------


def edge_post(bm, lod):
    top = 1.2
    cap0 = top - 0.10
    band1 = cap0 - 0.15
    band0 = band1 - 0.06
    if lod == 0:
        prof = rounded_triangle(0.12, 0.10, 0.012)
        prism(bm, prof, [-0.2, 0.02, band0, band1, cap0, top], [CONTACT, POST, REFLECTOR, POST, RUBBER])
    else:
        prof = rounded_triangle(0.12, 0.10, 0.0)
        prism(bm, prof, [-0.2, cap0, top], [POST, RUBBER])


def lamp_post(bm, lod):
    sides = 8 if lod == 0 else 4
    dk.cbox(bm, (-0.2, -0.2, -0.3), (0.2, 0.2, 0.25), CONCRETE, c=0.02, lod=lod)
    dk.gbox(bm, (-0.25, -0.25, -0.05), (0.25, 0.25, 0.02), CONTACT, step=None)
    dk.snow_roll(bm, (0.64, 0.0, 6.12), (1.04, 0.0, 6.12), 0.2, 0.1, lod=lod)
    disc_tube(bm, (0, 0, 0.25), (0, 0, 6.0), 0.06, STEEL, sides)
    dk.tube(bm, [(0, 0, 5.85), (0.45, 0, 6.02), (0.8, 0, 6.05)], 0.03, STEEL, sides=6 if lod == 0 else 4)
    dk.cbox(bm, (0.6, -0.12, 5.98), (1.08, 0.12, 6.12), DARK, c=0.015, lod=lod)
    n0 = len(bm.faces)
    dk.cbox(bm, (0.64, -0.09, 5.96), (1.04, 0.09, 5.98), LENS, c=0.0)
    seed = dk.night(bm, dk._since(bm, n0), mb.NIGHT_ENTRANCE, mb.part_seed(Vector((0.84, 0, 5.97))))
    if lod == 0:
        dk.cbox(bm, (-0.075, -0.075, 0.25), (0.075, 0.075, 0.55), STEEL, c=0.01)        # base sleeve
        dk.cbox(bm, (-0.07, -0.07, 6.0), (0.07, 0.07, 6.06), DARK, c=0.01)              # mast cap
        dk.light_pool(bm, (0.84, 0, 0.0), 3.5, seed, segments=16)


def pay_machine(bm, lod):
    c = 0.015
    dk.cbox(bm, (-0.32, -0.27, -0.15), (0.32, 0.27, 0.1), CONCRETE, c=0.02, lod=lod)
    dk.gbox(bm, (-0.37, -0.32, -0.05), (0.37, 0.32, 0.02), CONTACT, step=None)
    dk.snow_roll(bm, (-0.27, -0.01, 1.6), (0.27, -0.01, 1.6), 0.42, 0.1, lod=lod)
    dk.cbox(bm, (-0.25, -0.2, 0.1), (0.25, 0.2, 1.3), DARK, c=c, lod=lod)
    dk.cbox(bm, (-0.25, -0.2, 1.3), (0.25, 0.2, 1.55), BLUE, c=c, lod=lod)
    dk.cbox(bm, (-0.29, -0.26, 1.55), (0.29, 0.24, 1.6), DARK, c=0.01, lod=lod)         # hood
    dk.cbox(bm, (-0.16, -0.215, 1.0), (0.16, -0.2, 1.22), SCREEN, c=0.0)               # screen
    if lod == 0:
        dk.cbox(bm, (-0.16, -0.23, 1.34), (0.16, -0.2, 1.5), WHITE, c=0.0)             # the white "P" panel
        dk.cbox(bm, (-0.05, -0.24, 1.37), (-0.02, -0.23, 1.47), BLUE, c=0.0)            # P stem
        dk.cbox(bm, (-0.02, -0.24, 1.44), (0.04, -0.23, 1.47), BLUE, c=0.0)             # P bowl
        dk.cbox(bm, (0.04, -0.24, 1.41), (0.06, -0.23, 1.47), BLUE, c=0.0)
        dk.cbox(bm, (-0.02, -0.24, 1.41), (0.04, -0.23, 1.43), BLUE, c=0.0)
        dk.cbox(bm, (-0.12, -0.22, 0.85), (0.12, -0.2, 0.9), STEEL, c=0.0)              # card slot
        dk.cbox(bm, (0.08, -0.23, 0.7), (0.18, -0.2, 0.78), STEEL, c=0.0)               # coin slot
        dk.cbox(bm, (-0.18, -0.25, 0.35), (0.18, -0.2, 0.45), STEEL, c=0.0)             # ticket tray


def entrance_sign(bm, lod):
    sides = 6 if lod == 0 else 3
    for x in (-0.55, 0.55):
        disc_tube(bm, (x, 0.05, -0.2), (x, 0.05, 2.35), 0.04, STEEL, sides)
    dk.cbox(bm, (-0.7, -0.03, 1.3), (0.7, 0.03, 2.3), BLUE, c=0.01, lod=lod)
    if lod == 0:
        dk.snow_roll(bm, (-0.68, 0.0, 2.3), (0.68, 0.0, 2.3), 0.08, 0.1, lod=lod)
    if lod == 0:
        for lo, hi in (((-0.7, -0.04, 1.3), (0.7, -0.03, 1.34)), ((-0.7, -0.04, 2.26), (0.7, -0.03, 2.3)),
                       ((-0.7, -0.04, 1.34), (-0.66, -0.03, 2.26)), ((0.66, -0.04, 1.34), (0.7, -0.03, 2.26))):
            dk.cbox(bm, lo, hi, WHITE, c=0.0)                                            # white rim
    # the "P": stem, bowl top, bowl bottom, bowl right (the bowl's right bar spans its full height)
    for lo, hi in [((-0.2, -0.05, 1.45), (-0.08, -0.03, 2.15)), ((-0.08, -0.05, 2.03), (0.12, -0.03, 2.15)),
                   ((-0.08, -0.05, 1.75), (0.12, -0.03, 1.87)), ((0.12, -0.05, 1.75), (0.22, -0.03, 2.15))]:
        dk.cbox(bm, lo, hi, WHITE, c=0.0, skip=("+y",))


def platform(bm, lod):
    L, D, H = PLATFORM
    dk.gbox(bm, (-L / 2, -D / 2, 0.0), (L / 2, D / 2, H), CONCRETE, step=2.0 if lod == 0 else None)
    dk.cbox(bm, (-L / 2, -D / 2 - 0.02, 0.0), (L / 2, -D / 2 + 0.18, H + 0.03), CONCRETE, c=0.02, lod=lod)  # kerb
    # skirt: 0.3 m into the ground all round, and the darker 2 cm contact strip just outside the slab
    dk.gbox(bm, (-L / 2 + 0.01, -D / 2 - 0.01, -0.3), (L / 2 - 0.01, D / 2 - 0.01, 0.0), CONCRETE, step=None)
    if lod == 0:
        dk.gbox(bm, (-L / 2 - 0.06, -D / 2 - 0.08, -0.05), (L / 2 + 0.06, D / 2 + 0.06, 0.02), CONTACT, step=None)


def sign_post(bm, lod):
    H = PLATFORM[2]
    disc_tube(bm, (SIGN_POST_X, -1.55, H), (SIGN_POST_X, -1.55, SIGN_POST_TOP), 0.04, STEEL, 8 if lod == 0 else 4)
    dk.cbox(bm, (SIGN_POST_X - 0.08, -1.63, H), (SIGN_POST_X + 0.08, -1.47, H + 0.06), DARK, c=0.0)


def timetable(bm, x, y, lod):
    H = PLATFORM[2]
    dk.cbox(bm, (x, y - 0.3, H + 1.0), (x + 0.04, y + 0.3, H + 1.8), DARK, c=0.008, lod=lod)
    dk.cbox(bm, (x + 0.04, y - 0.27, H + 1.03), (x + 0.05, y + 0.27, H + 1.77), WHITE, c=0.0)
    if lod == 0:
        for k in range(5):                                                               # printed rows
            z = H + 1.62 - k * 0.12
            dk.cbox(bm, (x + 0.05, y - 0.22, z), (x + 0.055, y + 0.22, z + 0.025), DARK, c=0.0)


def ceiling_light(bm, y, z, lod):
    H = PLATFORM[2]
    dk.cbox(bm, (-0.65, y - 0.06, z - 0.05), (0.65, y + 0.06, z), DARK, c=0.0)
    n0 = len(bm.faces)
    dk.cbox(bm, (-0.6, y - 0.04, z - 0.06), (0.6, y + 0.04, z - 0.05), LENS, c=0.0)
    seed = dk.night(bm, dk._since(bm, n0), mb.NIGHT_ENTRANCE, mb.part_seed(Vector((0, y, z))))
    dk.light_pool(bm, (0, y - 0.4, H), 2.2, seed, segments=12, lod=lod)


def tilted_slab(bm, x0, x1, y0, z0, y1, z1, t, tag):
    """A slab from the edge (y0, z0) to the edge (y1, z1), `t` thick, over x0..x1."""
    p0, p1 = Vector((x0, y0, z0)), Vector((x1, y0, z0))
    run = Vector((0, y1 - y0, z1 - z0))
    up = Vector((0, -run.z, run.y)).normalized()
    mid = run / 2
    return dk.beam(bm, p0 + mid + up * t / 2, p1 + mid + up * t / 2, run.length, t, tag, up=tuple(up))


def shelter_timber(bm, lod):
    H = PLATFORM[2]
    y0, y1, w = 0.2, 1.8, 2.0
    zf, zb = H + 2.5, H + 2.3                                                       # mono-pitch: high at the front
    for x in (-w + 0.06, w - 0.06):
        for y, z in ((y0 + 0.06, zf), (y1 - 0.06, zb)):
            dk.cbox(bm, (x - 0.06, y - 0.06, H), (x + 0.06, y + 0.06, z), TIMBER, c=0.01, lod=lod)
        if lod == 0:                                                               # knee braces under the eaves beam
            dk.beam(bm, (x, y0 + 0.12, zf - 0.55), (x, y0 + 0.5, zf - 0.12), 0.08, 0.08, TIMBER)
    for x in (-w, w):                                                              # side walls, open at the front
        dk.cbox(bm, (x - 0.025, y0 + 0.6, H + 0.3), (x + 0.025, y1 - 0.12, zb - 0.15),
                WALL, c=0.0)
    dk.cbox(bm, (-w + 0.12, y1 - 0.1, H + 0.3), (w - 0.12, y1 - 0.04, zb - 0.1), WALL, c=0.0)      # back wall
    dk.beam(bm, (-w - 0.05, y0 + 0.06, zf - 0.08), (w + 0.05, y0 + 0.06, zf - 0.08), 0.12, 0.16, TIMBER_DARK)
    dk.beam(bm, (-w - 0.05, y1 - 0.06, zb - 0.08), (w + 0.05, y1 - 0.06, zb - 0.08), 0.12, 0.16, TIMBER_DARK)
    tilted_slab(bm, -w - 0.2, w + 0.2, y0 - 0.25, zf + 0.02, y1 + 0.2, zb + 0.02, 0.06, SHINGLE)
    dk.beam(bm, (-w - 0.2, y0 - 0.27, zf + 0.02), (w + 0.2, y0 - 0.27, zf + 0.02), 0.04, 0.14, TIMBER_DARK)  # fascia
    return y0, y1, w, zf, zb


def shelter_glass(bm, lod):
    H = PLATFORM[2]
    y0, y1, w = 0.3, 1.8, 2.0
    z = H + 2.4
    for x in (-w, w):
        for y in (y0, y1):
            dk.cbox(bm, (x - 0.04, y - 0.04, H), (x + 0.04, y + 0.04, z), STEEL, c=0.0)
    dk.cbox(bm, (-w + 0.04, y1 - 0.02, H + 0.15), (w - 0.04, y1 + 0.02, z - 0.1), GLASS, c=0.0)      # back pane
    for x in (-w, w):
        dk.cbox(bm, (x - 0.02, y0 + 0.6, H + 0.15), (x + 0.02, y1 - 0.04, z - 0.1), GLASS, c=0.0)    # side panes
        dk.cbox(bm, (x - 0.03, y0 + 0.6, H + 0.95), (x + 0.03, y1 - 0.04, H + 1.05), DARK, c=0.0)    # dark band
        dk.cbox(bm, (x - 0.03, y0 + 0.56, H), (x + 0.03, y0 + 0.64, z), STEEL, c=0.0)               # pane post
    dk.cbox(bm, (-w + 0.04, y1 - 0.03, H + 0.95), (w - 0.04, y1 + 0.03, H + 1.05), DARK, c=0.0)
    dk.cbox(bm, (-w - 0.15, y0 - 0.35, z), (w + 0.15, y1 + 0.15, z + 0.08), METAL_ROOF, c=0.01, lod=lod)
    dk.cbox(bm, (-w - 0.17, y0 - 0.37, z + 0.06), (w + 0.17, y1 + 0.17, z + 0.12), DARK, c=0.0,
            skip=("-z",))                                                                             # edge trim
    return y0, y1, w, z + 0.12, z + 0.12


def bus_stop(design):
    def build(bm, lod):
        platform(bm, lod)
        sign_post(bm, lod)
        y0, y1, w, zf, zb = (shelter_timber if design == "Timber" else shelter_glass)(bm, lod)
        dk.props.bench(bm, loc=(0.0, y1 - 0.15, PLATFORM[2]), rot=0.0, length=1.8, lod=lod)
        if lod > 0:   # the bench as one block beyond 150 m
            dk.cbox(bm, (-0.9, y1 - 0.55, PLATFORM[2]), (0.9, y1 - 0.15, PLATFORM[2] + 0.45), ("timber", "planks_h"))
        ceiling_light(bm, (y0 + y1) / 2, min(zf, zb) - 0.12, lod)
        timetable(bm, w + 0.04, y0 + 0.9, lod)
        # Heavy snow: a cap on the roof with a roll at the low edge (split into the SnowCap object)
        if design == "Timber":
            tilted_slab(bm, -w - 0.15, w + 0.15, y0 - 0.2, zf + 0.09, y1 + 0.15, zb + 0.09, 0.18, SNOW)
            dk.snow_roll(bm, (-w - 0.15, y1 + 0.17, zb + 0.06), (w + 0.15, y1 + 0.17, zb + 0.06), 0.2, 0.18, lod=lod)
            dk.snow_roll(bm, (-w - 0.15, y0 - 0.22, zf + 0.09), (w + 0.15, y0 - 0.22, zf + 0.09), 0.2, 0.16, lod=lod)
        else:
            dk.cbox(bm, (-w - 0.1, y0 - 0.3, zf), (w + 0.1, y1 + 0.1, zf + 0.2), SNOW, c=0.04, lod=lod)
            dk.snow_roll(bm, (-w - 0.1, y0 - 0.33, zf), (w + 0.1, y0 - 0.33, zf), 0.18, 0.16, lod=lod)
            dk.snow_roll(bm, (-w - 0.1, y1 + 0.13, zf), (w + 0.1, y1 + 0.13, zf), 0.18, 0.16, lod=lod)
    return build


MODELS = {          # name: (builder, budget element, lit at night)
    "Infra_EdgePost": (edge_post, "edge-post", False),
    "Infra_LampPost": (lamp_post, "lamp-post", True),
    "Infra_PayMachine": (pay_machine, "pay-machine", False),
    "Infra_EntranceSign": (entrance_sign, "entrance-sign", False),
    "Infra_BusStop_Timber": (bus_stop("Timber"), "bus-stop", True),
    "Infra_BusStop_Glass": (bus_stop("Glass"), "bus-stop", True),
}
IN_GROUND = ("Infra_EdgePost", "Infra_LampPost", "Infra_EntranceSign", "Infra_PayMachine")   # foot below z 0: no ground plane in the bake


# --- build, report, review, export ----------------------------------------------------------------------------------


def _collection():
    col = bpy.data.collections.get(COLLECTION)
    if col is None:
        col = bpy.data.collections.new(COLLECTION)
        bpy.context.scene.collection.children.link(col)
    return col


def build_all(bake=True, only=None):
    col = _collection()
    roots = []
    for i, (name, (maker, _, _)) in enumerate(MODELS.items()):
        if only and name != only:
            continue
        root = bpy.data.objects.new(name, None)
        col.objects.link(root)
        root.location = (i * 14.0, 0.0, 0.0)
        for lod in (0, 1):
            bm = dk.new_bmesh()
            maker(bm, lod)
            ngons = [f for f in bm.faces if len(f.verts) > 4]
            if ngons:
                bmesh.ops.triangulate(bm, faces=ngons, quad_method="BEAUTY", ngon_method="EAR_CLIP")
            bad = len(dk.untagged_faces(bm))
            if bad:
                print(f"[infra] {name} LOD{lod}: {bad} untagged faces")
            obj = dk.to_object(bm, f"{name}_LOD{lod}", root, col)
            mb.finish(obj)
            cap = mb.split_snow(obj)
            if bake:
                mb.bake_ao(obj, cap, ground=name not in IN_GROUND, samples=32)
        roots.append(root)
    show(0)
    return roots


def show(lod, heavy=False):
    for o in _collection().all_objects:
        if o.type == "MESH":
            hidden = mb.lod_of(o.name) != lod or (not heavy and "_SnowCap_" in o.name)
            o.hide_set(hidden)
            o.hide_render = hidden


def report(only=None):
    lines = []
    for name, (_, element, _) in MODELS.items():
        if only and name != only:
            continue
        text, over = mb.triangle_report(name, element)
        lines.append(text)
        lines.append("OK" if not over else f"OVER {over}")
    return "\n".join(lines)


def review(only=None):
    import review_kit
    out = {}
    for name, (_, element, lit) in MODELS.items():
        if only and name != only:
            continue
        res = review_kit.review(bpy.data.objects[name], element, area="infrastructure", model=name, glow=lit,
                                report=False)
        out[name] = len(res)
    return out


def export(name, lit):
    import build_apartments as ba
    root = bpy.data.objects[name]
    saved = root.location.copy()
    root.location = (0.0, 0.0, 0.0)
    kids = [c for c in root.children_recursive if c.type == "MESH"]
    for o in kids:
        o.hide_set(False)
        o.hide_render = False
    bpy.context.view_layer.update()
    slots = [ba.merge_detail_slots(m) for m in kids]
    try:
        return mb.export_fbx(name, EXPORT_FOLDER, night_lean=mb.NIGHT_LEAN["warm"], dark=not lit)
    finally:
        for m, sl in zip(kids, slots):
            ba.restore_slots(m, sl)
        root.location = saved


def main():
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = a[a.index("--only") + 1] if "--only" in a else None
    bpy.ops.wm.read_factory_settings(use_empty=True)
    build_all(bake="--no-bake" not in a, only=only)
    rep = report(only)
    if not only:
        with open(os.path.join(HERE, "report.txt"), "w", newline="\n") as fh:
            fh.write(rep + "\n")
    print("REPORT\n" + rep)
    if "--review" in a:
        print("REVIEW", review(only))
    if "--no-export" not in a and not only:
        print("EXPORTS", [export(n, MODELS[n][2]) for n in MODELS])
    if "--no-save" not in a and not only:
        show(0)
        bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)


if __name__ == "__main__":
    main()
