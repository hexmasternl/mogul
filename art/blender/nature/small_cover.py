"""Small cover at forest edges, in clearings and among boulders (game-art-detail-nature design D5, D6; look-and-feel
§7.12): three shrubs and two fallen logs, each with LOD0 and LOD1, no impostor (culled at a screen height of about
0.01). Built, baked, reported and exported by build_nature.py into Content/Models/Nature.

- Shrub_Pine: dwarf mountain pine, a sprawling mound of long-needle cards, about 1.2 m high and 3 m across.
- Shrub_Juniper: a low, dense juniper cushion of short-needle cards, about 0.7 m.
- Shrub_Rose: alpine rose, an open tangle of twig cards with a few dark leaf cards, about 0.6 m.
- Log_A / Log_B: fallen trunks (bark tube, `logends` caps, broken branch stubs, snow on top), 5 m and 3.5 m.

Shrubs mark every vertex with vertex colour B = 1, so the nature material sinks them into new snow (gone at 30 cm).
Budgets (mb.BUDGETS): shrub 300 / 90, log 400 / 120.
"""
import math
import random

from mathutils import Vector

import nature_kit as nk
import mogul_blender as mb

UP = Vector((0, 0, 1))
ENDS = ("timber-light", "logends")


def shrub(name, seed, lod, height, spread, cards, stripe, swatches, snow, rise=(0.3, 0.8)):
    rng = random.Random(seed * 10 + lod)
    b = nk.Build(shrub=True)
    simple = lod > 0
    n = cards if not simple else max(5, cards // 3)
    for k in range(n):
        a = 2 * math.pi * k / n + rng.uniform(-0.3, 0.3)
        r = spread * rng.uniform(0.0, 0.25)
        start = Vector((math.cos(a) * r, math.sin(a) * r, height * rng.uniform(0.05, 0.6)))
        d = Vector((math.cos(a), math.sin(a), rng.uniform(*rise)))
        length = spread * rng.uniform(0.35, 0.55) * (1.15 if simple else 1.0)
        sec = b.card(start, d, length, length * rng.uniform(0.55, 0.8), length * 0.08, 2 if not simple else 1, stripe,
                     rng.choice(swatches), roll=rng.uniform(-0.4, 0.4))
        if rng.random() < snow * (0.6 if not simple else 0.8):
            b.snow_strip(sec, lift=0.04, share=0.6, start=0.2, end=0.8)
    return b


def log(name, seed, lod, length, radius, stubs):
    rng = random.Random(seed * 10 + lod)
    b = nk.Build()
    simple = lod > 0
    sides = 10 if not simple else 6
    segs = 4 if not simple else 1
    yaw = rng.uniform(0, math.pi)
    axis = Vector((math.cos(yaw), math.sin(yaw), 0))
    pts, radii = [], []
    for i in range(segs + 1):
        t = i / segs
        bow = math.sin(math.pi * t) * length * 0.02
        pts.append(axis * (t - 0.5) * length + Vector((-axis.y, axis.x, 0)) * bow + UP * radius * 0.8)
        radii.append(radius * (1.0 - 0.25 * t))
    rings = b.tube(pts, radii, sides, ("bark", "strata"), snow_up=0.55, cap=ENDS)
    b.face(list(reversed(rings[0][0])), ENDS, centre=pts[0] + axis * 0.1)
    for s in range(stubs if not simple else 0):
        t = rng.uniform(0.25, 0.75)
        base = axis * (t - 0.5) * length + UP * radius * 1.4
        out = (Vector((-axis.y, axis.x, 0)) * rng.choice((-1, 1)) + UP * rng.uniform(0.5, 1.2)).normalized()
        b.tube([base, base + out * rng.uniform(0.4, 0.8)], [radius * 0.25, radius * 0.18], 5, ("bark", "strata"),
               snow_up=0.6, cap=ENDS)
    return b


COVER = [
    # name, builder, seed, shape
    ("Shrub_Pine", shrub, 901, dict(height=1.2, spread=2.4, cards=34, stripe="needles_long",
                                    swatches=("pine", "pine-dark", "pine-light"), snow=0.6, rise=(0.3, 0.9))),
    ("Shrub_Juniper", shrub, 902, dict(height=0.6, spread=1.4, cards=36, stripe="needles",
                                       swatches=("pine-dark", "pine"), snow=0.5, rise=(0.5, 1.2))),
    ("Shrub_Rose", shrub, 903, dict(height=0.5, spread=1.2, cards=30, stripe="twigs",
                                    swatches=("larch-twig", "bark-red", "pine-dark"), snow=0.35, rise=(0.7, 1.6))),
    ("Log_A", log, 904, dict(length=5.0, radius=0.28, stubs=2)),
    ("Log_B", log, 905, dict(length=3.5, radius=0.22, stubs=1)),
]


def element(name):
    return "log" if name.startswith("Log") else "shrub"


def build_all(spacing=6.0, y=-55.0):
    names = [c[0] for c in COVER]
    nk.remove(names)
    out = []
    for i, (name, make, seed, shape) in enumerate(COVER):
        parent = nk.root(name)
        lods = []
        for lod in (0, 1):
            scale = 1.0
            while True:
                s = dict(shape)
                if "cards" in s:
                    s["cards"] = max(4, round(s["cards"] * scale))
                obj = make(name, seed, lod, **s).write(f"{name}_LOD{lod}", parent)
                if mb.triangles(obj) <= mb.lod_budget(element(name), lod) or scale < 0.3:
                    break
                import bpy
                bpy.data.objects.remove(obj, do_unlink=True)
                scale *= 0.85
            lods.append(obj)
        parent.location = (i * spacing, y, 0)
        lods[1].location = (0, -4.0, 0)
        out += lods
    return out


def report():
    return "\n\n".join(mb.triangle_report(c[0], element(c[0]))[0] for c in COVER)


def export_all():
    return [mb.export_fbx(c[0], "Nature", dark=True) for c in COVER]
