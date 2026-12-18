"""DetailSample: the test model of the detail pipeline (game-art-detail-foundation 4.2, design D9).

    blender --background --factory-startup --python art/blender/test/detail_sample.py

A small gabled hut (6 x 5 m, eaves at 3.0 m, pitch 30 deg, 0.8 m overhang) built with every helper of the shared kit
and every detail kind, at LOD0 and LOD1, with the Heavy snow cap, banks and icicles. The script is the worked example
of a converted model's pipeline, in order (look-and-feel §8.1):

    1. build the tagged bmesh with detail_kit (dk.*) and its props (dk.props.*)
    2. mb.finish(obj)                 UV0 swatch, UV1 Detail, colour AO (R 1, G kind), MogulDetail_<kind> materials
    3. mb.split_snow(obj)             snow and ice into <Name>_SnowCap_LODn
    4. mb.bake_ao(body, cap)          vertex AO, body without the cap, the cap with the body
    5. review_kit.review(root, ...)   the §8.10 review set and the triangle report
    6. mb.export_fbx(root, "Test")    Models/Test/DetailSample.fbx (UV0, UV1 Detail, UV2 NightLight, AO colour)

Kinds used: plain (frames, rafters), planks_h (walls, soffit), planks_v (gables, door), louvre (shutters), plaster
(plinth, chimney), shingle (roof, a MogulDetailRoof face), logends (firewood), metal (gutters, lantern, handle), glass
(windows, door light), snow (cap, rolls, banks), fabric (door mat); plus ice (icicles) and lit (lantern glass).
The mesh is not turned before the export: the Detail UV must be written in the frame that is exported.
"""
import math
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

import detail_kit as dk  # noqa: E402
import mogul_blender as mb  # noqa: E402
import review_kit as rk  # noqa: E402

NAME = "DetailSample"
ELEMENT = "apartment-small"
W, D, EAVE, PITCH, OVER, ROOF_T, PLINTH = 6.0, 5.0, 3.0, 30.0, 0.8, 0.22, 0.6
PLANKS, GABLE, PLINTH_TAG = ("timber", "planks_h"), ("timber-light", "planks_v"), ("concrete", "plaster")
DARK = ("timber-dark", "plain")
STEEL = ("steel", "metal")


def build(lod):
    """The hut at `lod` (0 full detail, 1 the same outline without bevels, grid, props or trim)."""
    bm = dk.new_bmesh()
    step = 1.0 if lod == 0 else 99.0
    x0, x1, y0, y1 = -W / 2, W / 2, -D / 2, D / 2
    t = math.tan(math.radians(PITCH))
    ridge = EAVE + D / 2 * t

    # plinth, walls with real openings, gables
    dk.gbox(bm, (x0 - 0.1, y0 - 0.1, 0), (x1 + 0.1, y1 + 0.1, PLINTH), PLINTH_TAG, skip=("-z",), step=step)
    front_openings = [(-1.6, 1.1, 1.0, 2.3), (1.0, 1.0, PLINTH, PLINTH + 2.1)]
    dk.wall(bm, "front", y0, x0, x1, PLINTH, EAVE, front_openings, PLANKS, step=step, lod=lod)
    dk.wall(bm, "back", y1, x0, x1, PLINTH, EAVE, [(0.0, 1.1, 1.0, 2.3)], PLANKS, step=step, lod=lod)
    for side, pos in (("left", x0), ("right", x1)):
        dk.wall(bm, side, pos, y0, y1, PLINTH, EAVE, [], PLANKS, step=step, lod=lod)
        dk.wall(bm, side, pos, y0, y1, EAVE, ridge, [(0.0, 0.8, EAVE + 0.35, EAVE + 1.15)], GABLE,
                limit=lambda a: EAVE + (D / 2 - abs(a)) * t, step=step, lod=lod)
    sills = [dk.window(bm, "front", y0, -1.6, 1.0, lod=lod), dk.window(bm, "back", y1, 0.0, 1.0, lod=lod)]
    for side, pos in (("left", x0), ("right", x1)):
        sills.append(dk.window(bm, side, pos, 0.0, EAVE + 0.35, w=0.8, h=0.8, shutters=False, lod=lod))
    dk.door(bm, "front", y0, 1.0, PLINTH, lod=lod)

    # roof: two slabs, slate shingles on top (the MogulDetailRoof faces), plank soffit, dark fascia
    half = D / 2 + OVER
    c, s = math.cos(math.radians(PITCH)), math.sin(math.radians(PITCH))
    for sgn in (-1, 1):
        normal = (0, sgn * s, c)
        eave = (0, sgn * half, EAVE - OVER * t + ROOF_T / 2)
        top = (0, 0, ridge + ROOF_T / 2)
        dk._obox(bm, (0.0, eave[1] / 2, (eave[2] + top[2]) / 2), ((1, 0, 0), (0, -sgn * c, s), normal),
                 (W / 2 + OVER, half / c / 2, ROOF_T / 2), ("timber", "planks_h"),
                 over={"+z": ("slate", "shingle", True), "+y": DARK, "-y": DARK, "+x": DARK, "-x": DARK}, step=step)
    # ridge cap, chimney with a slate cap plate
    dk.gbox(bm, (-W / 2 - OVER, -0.16, ridge + ROOF_T - 0.02), (W / 2 + OVER, 0.16, ridge + ROOF_T + 0.08), DARK)
    dk.gbox(bm, (1.4, 0.6, ridge - 0.6), (2.0, 1.2, ridge + 0.9), ("plaster", "plaster"), step=0.5 if lod == 0 else 99)
    dk.gbox(bm, (1.35, 0.55, ridge + 0.9), (2.05, 1.25, ridge + 0.96), ("slate", "plain"))

    if lod == 0:
        # corner boards (chamfered), rafter ends, knee braces under the eaves (beam)
        for cx in (x0, x1):
            for cy in (y0, y1):
                dk.cbox(bm, (cx - 0.09, cy - 0.09, PLINTH), (cx + 0.09, cy + 0.09, EAVE), DARK, c=0.01)
        for i in range(7):
            x = x0 + i * W / 6
            for sgn in (-1, 1):
                y_wall, y_eave = sgn * D / 2, sgn * (half - 0.05)
                z_wall = EAVE - 0.02
                dk.beam(bm, (x, y_wall, z_wall), (x, y_eave, z_wall - (OVER - 0.05) * t), 0.12, 0.16, DARK)
        for x in (-2.2, 2.2):
            dk.beam(bm, (x, y0, EAVE - 0.9), (x, y0 - 0.5, EAVE - 0.42), 0.1, 0.1, DARK, c=0.01)  # under the slab
        # gutters and a downpipe (tube)
        gz = EAVE - OVER * t - 0.08
        for sgn in (-1, 1):
            dk.tube(bm, [(x0 - OVER, sgn * (half + 0.05), gz), (x1 + OVER, sgn * (half + 0.05), gz)], 0.065, STEEL)
        dk.tube(bm, [(x1 + OVER - 0.1, -(half + 0.05), gz), (x1 + 0.1, y0 - 0.1, gz - 0.4), (x1 + 0.1, y0 - 0.1, 0.1)],
                0.045, STEEL)
        # entrance: lantern, props
        dk.lantern(bm, "front", y0, 1.95, lod=lod)
        dk.props.house_number(bm, (0.25, y0 - 0.02, 2.1), 0.0)
        dk.props.door_mat(bm, (1.0, y0 - 0.45, 0.0), 0.0)
        dk.props.flower_box(bm, (-1.6, y0 - 0.2, 0.82), 0.0, length=1.2, seed=3)
        dk.props.bench(bm, (-1.6, y0 - 0.55, 0.0), 0.0, length=1.5)
        dk.props.sledge(bm, (2.4, y0 - 0.3, 0.0), 0.0)
        dk.props.firewood(bm, (x1 + 0.5, 0.6, 0.0), math.pi / 2, length=1.6, depth=0.5)
        dk.props.ski_rack(bm, (x0 - 0.7, -0.6, 0.0), math.pi / 2, seed=2)
        dk.props.wheelie_bins(bm, (x0 - 0.6, 1.4, 0.0), math.pi / 2)
        # snow on the sills
        for p0, p1 in sills:
            dk.snow_roll(bm, p0, p1, width=0.16, height=0.09, lod=lod)

    # Heavy snow: roof cap, banks where the roof drops its snow, icicles under the eaves
    dk.roof_cap(bm, 0.0, 0.0, W, D, EAVE, along="x", pitch=PITCH, over_side=OVER, over_gable=OVER, thick=ROOF_T,
                lod=lod, seed=4)
    for sgn in (-1, 1):
        dk.bank(bm, (x0 - 0.8, sgn * (half + 0.45), 0), (x1 + 0.8, sgn * (half + 0.45), 0),
                gaps=[(3.0 + 0.4, 3.0 + 1.6)] if sgn < 0 else (), seed=5 + sgn, lod=lod)
        if lod == 0:
            dk.icicles(bm, (x0 - OVER, sgn * half, EAVE - OVER * t), (x1 + OVER, sgn * half, EAVE - OVER * t),
                       seed=9 + sgn, lod=lod)
    return bm


def clear():
    for o in [o for o in bpy.data.objects if o.name == NAME or o.name.startswith(NAME + "_")]:
        bpy.data.objects.remove(o, do_unlink=True)


def make():
    """Builds, finishes, splits and bakes both LODs under the empty `DetailSample`; returns the root."""
    clear()
    root = bpy.data.objects.new(NAME, None)
    bpy.context.scene.collection.objects.link(root)
    for lod in (0, 1):
        body = dk.to_object(build(lod), f"{NAME}_LOD{lod}", root)
        mb.finish(body)
        cap = mb.split_snow(body)
        mb.bake_ao(body, cap)
    return root


PROBES = os.path.join(HERE, "DetailSample.probes.json")


def write_probes(root, path=PROBES, every=37):
    """Writes sample corners of every mesh (Blender object-local position and normal, UV0, Detail, AO colour and the
    night seed the export writes) for the Unity channel tests (game-art-detail-foundation 4.3)."""
    import json
    data = []
    for o in sorted((c for c in root.children_recursive if c.type == "MESH"), key=lambda c: c.name):
        mesh = o.data
        mb.tag_glazing(o)
        try:
            uv0 = mesh.uv_layers["UVMap"].data
            uv1 = mesh.uv_layers[mb.DETAIL_UV].data
            night = mesh.uv_layers[mb.NIGHT_LIGHT_UV].data
            ao = mesh.color_attributes[mb.AO_COLOUR].data
            probes = []
            for poly in mesh.polygons:
                for li in poly.loop_indices:
                    if li % every:
                        continue
                    co = mesh.vertices[mesh.loops[li].vertex_index].co
                    probes.append({"co": [round(c, 5) for c in co], "normal": [round(c, 5) for c in poly.normal],
                                   "uv0": list(uv0[li].uv), "uv1": [round(c, 5) for c in uv1[li].uv],
                                   "ao": round(ao[li].color[0], 5), "g": round(ao[li].color[1], 5),
                                   "seed": night[li].uv[0]})
            values = [ao[li].color[0] for li in range(len(mesh.loops))]
            data.append({"name": o.name, "loops": len(mesh.loops), "ao_min": min(values), "ao_max": max(values),
                         "probes": probes})
        finally:
            mb.untag_glazing(o)
    with open(path, "w", encoding="utf-8") as fh:
        json.dump({"objects": data}, fh, indent=1)
    return path


def main(review=True, export=True):
    root = make()
    out = {}
    if review:
        out = rk.review(root, ELEMENT, area="test", model=NAME)
    if export:
        out["fbx"] = mb.export_fbx(NAME, "Test")
        out["probes"] = write_probes(root)
    return root, out


if __name__ == "__main__":
    main(review="--no-review" not in sys.argv, export="--no-export" not in sys.argv)
