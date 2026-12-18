"""Visitor characters (assets-visitor-characters design §3, §5, §7): the shared rig, the base female and
male bodies, and the 20 catalogue characters built from the clothing kits (two-piece, one-piece, baggy; helmet,
beanie, cap, hood; hair styles) on those bodies.

Headless (regenerates visitors.blend, visitors_report.txt and the review renders in this folder):
    blender -b --factory-startup --python art/blender/characters/visitors/build_visitors.py [-- --no-render]

See visitor_kit.py for the frame, the rig, the female mapping and the per-vertex region and weight layout.
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402

import report_visitors  # noqa: E402
import visitor_kit as v  # noqa: E402
from visitor_kit import ACCENT, EQUIPMENT, FIXED, HAIR, HEADWEAR, JACKET, SKIN, TROUSERS  # noqa: E402

HERE = v.HERE
BLEND = os.path.join(HERE, "visitors.blend")

SPINE = [(0.97, "Hips"), (1.08, "Spine"), (1.18, "Spine1"), (1.28, "Spine2"), (1.39, "Chest"), (1.51, "Neck"),
         (1.65, "Head")]


def spine_w(z):
    """Weights along the spine chain: linear between neighbouring bone centres."""
    if z <= SPINE[0][0]:
        return {SPINE[0][1]: 1.0}
    for (z0, b0), (z1, b1) in zip(SPINE, SPINE[1:]):
        if z <= z1:
            t = (z - z0) / (z1 - z0)
            return {b0: 1.0 - t, b1: t}
    return {SPINE[-1][1]: 1.0}


def thin(rings, lod):
    """LOD1 keeps every other ring (always the first and last)."""
    if lod == 0 or len(rings) <= 2:
        return rings
    out = rings[::2]
    if out[-1] is not rings[-1]:
        out.append(rings[-1])
    return out


class Spec:
    """One figure (look-and-feel §8.8): outfit style, headwear, hair, build (girth factor), cap peak backwards, and
    the design extras quilted down, eyewear and backpack."""

    def __init__(self, sex, style="TwoPiece", headwear=None, hair="short", build=1.0, beard=False, cap_back=False,
                 quilted=False, eyewear=None, backpack=False):
        self.sex, self.style, self.headwear, self.hair = sex, style, headwear, hair
        self.build, self.beard, self.cap_back = build, beard, cap_back
        self.quilted, self.backpack = quilted and style == "TwoPiece", backpack
        # Every helmet carries goggles (look-and-feel §8.8).
        self.eyewear = "goggles" if headwear == "Helmet" else eyewear


def figure(m, spec, lod):
    """LOD0 / LOD1 figure in male space (the female shaping is done here, the proportions by female_map)."""
    female = spec.sex == "Female"
    g = spec.build
    nl = 8 if lod == 0 else 4      # limbs
    nb = 10 if lod == 0 else 6     # torso, head, headwear
    baggy, one = spec.style == "Baggy", spec.style == "OnePiece"
    hip_f = 1.08 if female else 1.0
    waist_f = 0.88 if female else 1.0

    # Boots (equipment colour): sole block and a tall cuff.
    for s, side in ((1, ".L"), (-1, ".R")):
        x = 0.10 * s
        m.box((x - 0.06, -0.17, 0.0), (x + 0.06, 0.07, 0.10), EQUIPMENT, {"Foot" + side: 1.0})
        if lod == 0:
            m.box((x - 0.065, -0.075, 0.10), (x + 0.065, 0.075, 0.26), EQUIPMENT,
                  {"Shin" + side: 0.6, "Foot" + side: 0.4})

    # Legs: trousers (jacket colour in a one-piece suit).
    leg_region = JACKET if one else TROUSERS
    extra = 0.03 if baggy else (0.0 if one else 0.008)
    for s, side in ((1, ".L"), (-1, ".R")):
        x = (0.105 if baggy else 0.10) * s
        th, sh = "Thigh" + side, "Shin" + side
        rings = [((x, 0, 0.96), 0.085, 0.085, {th: 1.0}), ((x, 0, 0.74), 0.075, 0.08, {th: 1.0}),
                 ((x, 0, 0.52), 0.06, 0.065, {th: 0.5, sh: 0.5}), ((x, 0, 0.32), 0.058, 0.063, {sh: 1.0}),
                 ((x, 0, 0.17 if baggy else 0.24), 0.06, 0.065, {sh: 1.0})]
        rings = [(c, (a + extra) * g * (hip_f if c[2] > 0.8 else 1.0), (b + extra) * g, w) for c, a, b, w in rings]
        if baggy:  # wide hem over the boot
            c, a, b, w = rings[-1]
            rings[-1] = (c, a + 0.015, b + 0.015, w)
        m.tube(thin(rings, lod), nl, leg_region)

    # Pelvis (trousers) under a two-piece jacket; part of the suit in a one-piece.
    if spec.style == "TwoPiece":
        m.tube([((0, 0, 0.86), 0.17 * g * hip_f, 0.11 * g, spine_w(0.86)),
                ((0, 0, 1.0), 0.175 * g * hip_f, 0.115 * g, spine_w(1.0))], nb, TROUSERS)

    # Jacket / suit torso.
    hem = {"TwoPiece": (0.92, 0.19, 0.125), "Baggy": (0.78, 0.25, 0.16), "OnePiece": (0.86, 0.17, 0.11)}[spec.style]
    loose = 0.02 if baggy else 0.0
    torso = [((0, 0, hem[0]), hem[1] * hip_f, hem[2]),
             ((0, 0, 0.98), 0.18 * hip_f + loose * 2, 0.115 + loose),
             ((0, 0, 1.08), 0.165 * waist_f + loose, 0.11 + loose),
             ((0, 0, 1.20), 0.175 + loose, 0.12 + loose),
             ((0, -0.01 if female else 0, 1.32), 0.195 + loose, (0.14 if female else 0.13) + loose),
             ((0, 0, 1.42), 0.205 + loose * 0.5, 0.12 + loose * 0.5),
             ((0, 0, 1.49), 0.09, 0.075)]
    m.tube(thin([(c, a * g, b * g, spine_w(c[2])) for c, a, b in torso], lod), nb, JACKET)
    if one:  # contrast belt and collar in the trousers colour, so a one-piece keeps all three regions
        m.tube([((0, 0, 1.0), 0.185 * hip_f * g, 0.122 * g, spine_w(1.0)),
                ((0, 0, 1.05), 0.18 * g * (hip_f + waist_f) / 2, 0.12 * g, spine_w(1.05))], nb, TROUSERS)
    if lod == 0 and spec.headwear != "Hood":  # collar
        m.tube([((0, 0, 1.45), 0.085, 0.08, spine_w(1.45)), ((0, 0, 1.53), 0.07, 0.068, spine_w(1.53))], nb,
               TROUSERS if one else JACKET)

    # Arms (sleeves) and gloves.
    sl = 0.012 if baggy else 0.0
    for s, side in ((1, ".L"), (-1, ".R")):
        cl, ua, fa, hd = ("Clavicle" + side, "UpperArm" + side, "ForeArm" + side, "Hand" + side)
        rings = [((0.15 * s, 0, 1.42), 0.07, 0.07, {cl: 0.5, ua: 0.5}), ((0.30 * s, 0, 1.42), 0.06, 0.06, {ua: 1.0}),
                 ((0.47 * s, 0, 1.42), 0.05, 0.052, {ua: 0.5, fa: 0.5}), ((0.62 * s, 0, 1.42), 0.046, 0.046, {fa: 1.0}),
                 ((0.72 * s, 0, 1.42), 0.053, 0.053, {fa: 1.0})]
        m.tube(thin([(c, (a + sl) * g, (b + sl) * g, w) for c, a, b, w in rings], lod), nl, JACKET, ref=(0, 1, 0))
        x0, x1 = sorted((0.715 * s, 0.86 * s))
        m.box((x0, -0.035, 1.375), (x1, 0.035, 1.465), ACCENT, {hd: 1.0})

    # Neck and head.
    m.tube([((0, 0, 1.46), 0.05, 0.05, spine_w(1.46)), ((0, 0, 1.57), 0.05, 0.05, spine_w(1.57))], nl, SKIN)
    head = [((0, 0, 1.555), 0.065, 0.075), ((0, 0, 1.60), 0.08, 0.095), ((0, 0, 1.67), 0.09, 0.1),
            ((0, 0, 1.74), 0.088, 0.098), ((0, 0, 1.785), 0.06, 0.07), ((0, 0, 1.80), 0.02, 0.025)]
    if lod == 1:
        head = [head[0], head[2], head[3], head[5]]
    hw = {"Head": 1.0}
    m.tube([(c, a, b, hw) for c, a, b in head], nb, SKIN)
    if lod == 0:  # nose: shows which way the face looks
        m.box((-0.013, -0.117, 1.635), (0.013, -0.095, 1.68), SKIN, hw)

    hair(m, spec, lod, hw)
    headwear(m, spec, lod, nb, hw)


def hair(m, spec, lod, hw):
    hidden_top = spec.headwear in ("Helmet", "Hood")
    if not hidden_top:  # hair shell over the top and back of the head
        shell = [((0, 0.035, 1.64), 0.094, 0.09), ((0, 0.003, 1.73), 0.097, 0.106), ((0, 0.005, 1.785), 0.071, 0.081),
                 ((0, 0.005, 1.81), 0.02, 0.025)]
        m.tube(thin([(c, a, b, hw) for c, a, b in shell], lod), 10 if lod == 0 else 6, HAIR)
    h = spec.hair
    if h == "long":
        m.box((-0.09, 0.03, 1.44), (0.09, 0.115, 1.74), HAIR, hw)
    elif h == "bob":
        m.box((-0.106, -0.02, 1.57), (0.106, 0.112, 1.74), HAIR, hw)
    elif h == "ponytail":
        m.box((-0.035, 0.09, 1.49), (0.035, 0.15, 1.71), HAIR, hw)
    elif h == "shaggy":
        m.box((-0.102, 0.0, 1.61), (0.102, 0.112, 1.74), HAIR, hw)
    if spec.beard:
        m.box((-0.072, -0.108, 1.555), (0.072, -0.03, 1.635), HAIR, hw)


def headwear(m, spec, lod, nb, hw):
    w = spec.headwear
    if w is None:
        return
    if w == "Helmet":
        rings = [((0, 0.01, 1.655), 0.115, 0.128), ((0, 0.01, 1.74), 0.11, 0.125), ((0, 0.01, 1.795), 0.08, 0.09),
                 ((0, 0.01, 1.835), 0.03, 0.035)]
        m.tube(thin([(c, a, b, hw) for c, a, b in rings], lod), nb, HEADWEAR)
        m.box((-0.09, -0.137, 1.66), (0.09, -0.105, 1.715), FIXED, hw, swatch="cab-glass")   # goggles
    elif w == "Beanie":
        rings = [((0, 0.005, 1.69), 0.101, 0.113), ((0, 0.005, 1.725), 0.101, 0.113), ((0, 0.005, 1.79), 0.08, 0.09),
                 ((0, 0.005, 1.835), 0.03, 0.035)]
        m.tube(thin([(c, a, b, hw) for c, a, b in rings], lod), nb, HEADWEAR)
        m.box((-0.03, -0.025, 1.825), (0.03, 0.035, 1.885), ACCENT, hw)                     # bobble
    elif w == "Cap":
        rings = [((0, 0.005, 1.715), 0.099, 0.112), ((0, 0.005, 1.79), 0.08, 0.09), ((0, 0.005, 1.825), 0.03, 0.035)]
        m.tube([(c, a, b, hw) for c, a, b in rings], nb, HEADWEAR)
        y0, y1 = (0.10, 0.20) if spec.cap_back else (-0.20, -0.10)
        m.box((-0.07, y0, 1.71), (0.07, y1, 1.728), HEADWEAR, hw)                              # peak
    elif w == "Hood":
        rings = [((0, 0.045, 1.48), 0.13, 0.12), ((0, 0.04, 1.60), 0.13, 0.125), ((0, 0.035, 1.72), 0.125, 0.125),
                 ((0, 0.03, 1.81), 0.095, 0.10), ((0, 0.03, 1.855), 0.04, 0.04)]
        m.tube(thin([(c, a, b, spine_w(min(c[2], 1.6)) if c[2] < 1.55 else hw) for c, a, b in rings], lod), nb,
               HEADWEAR)


# The 20 catalogue characters (VisitorCharacterCatalogue.cs, same order): (sex, sport, number, style, headwear) from
# the catalogue, plus the design record of look-and-feel §8.8: hair, build (girth), beard, cap_back, and the extras
# `quilted` (a TwoPiece variant: quilted down; the saved outfit style stays TwoPiece), `eyewear` (None, "sunglasses"
# or "goggles"; every helmet carries goggles anyway) and `backpack`.
CHARACTERS = [
    ("Female", "Ski", 1, "TwoPiece", "Helmet", dict(hair="ponytail", build=1.0)),
    ("Female", "Ski", 2, "TwoPiece", "Beanie", dict(hair="long", build=0.94, quilted=True, eyewear="sunglasses")),
    ("Female", "Ski", 3, "OnePiece", "Helmet", dict(hair="bob", build=0.96)),
    ("Female", "Ski", 4, "OnePiece", "Beanie", dict(hair="ponytail", build=1.04, eyewear="goggles")),
    ("Female", "Ski", 5, "TwoPiece", "Cap", dict(hair="long", build=1.06, eyewear="sunglasses", backpack=True)),
    ("Female", "Ski", 6, "TwoPiece", "Hood", dict(hair="bob", build=1.0, quilted=True, eyewear="sunglasses")),
    ("Female", "Ski", 7, "OnePiece", "Hood", dict(hair="long", build=0.92)),
    ("Female", "Snowboard", 1, "Baggy", "Beanie", dict(hair="long", build=1.0, eyewear="goggles")),
    ("Female", "Snowboard", 2, "Baggy", "Hood", dict(hair="bob", build=1.06, eyewear="sunglasses", backpack=True)),
    ("Female", "Snowboard", 3, "Baggy", "Helmet", dict(hair="ponytail", build=0.96)),
    ("Male", "Ski", 1, "TwoPiece", "Helmet", dict(hair="short", build=1.0, backpack=True)),
    ("Male", "Ski", 2, "TwoPiece", "Beanie", dict(hair="short", build=1.08, beard=True, quilted=True,
                                                  eyewear="sunglasses")),
    ("Male", "Ski", 3, "TwoPiece", "Cap", dict(hair="short", build=0.94, eyewear="sunglasses")),
    ("Male", "Ski", 4, "TwoPiece", "Hood", dict(hair="short", build=1.04, beard=True, quilted=True)),
    ("Male", "Ski", 5, "OnePiece", "Helmet", dict(hair="short", build=0.94)),
    ("Male", "Ski", 6, "OnePiece", "Beanie", dict(hair="shaggy", build=1.0, eyewear="goggles")),
    ("Male", "Ski", 7, "Baggy", "Helmet", dict(hair="short", build=1.1, backpack=True)),
    ("Male", "Snowboard", 1, "Baggy", "Beanie", dict(hair="shaggy", build=0.96, eyewear="goggles")),
    ("Male", "Snowboard", 2, "Baggy", "Cap", dict(hair="short", build=1.0, beard=True, cap_back=True,
                                                  eyewear="sunglasses")),
    ("Male", "Snowboard", 3, "Baggy", "Hood", dict(hair="shaggy", build=0.94, eyewear="goggles", backpack=True)),
]
LODS = (0, 1, 2)


def char_name(sex, sport, number):
    """Root name for catalogue id visitor.{sex}.{sport}.{nn}; the export (task 4.1) maps it to Visitor_{Id}.fbx."""
    return f"Visitor_{sex}_{sport}_{number:02d}"


def build_figure(name, spec, lod, col, rig):
    m = v.Mesher(lod)
    (figure_lod2 if lod == 2 else figure)(m, spec, lod)
    return m.finish(name, col, rig, female=spec.sex == "Female")


def figure_lod2(m, spec, lod=2):
    """Distant figure: boxes with one bone per vertex, keeping the jacket, trousers and headwear regions (and skin)."""
    g = spec.build
    baggy, one = spec.style == "Baggy", spec.style == "OnePiece"
    leg_region = JACKET if one else TROUSERS
    for s, side in ((1, ".L"), (-1, ".R")):
        x, r = 0.10 * s, (0.085 if baggy else 0.07) * g
        m.box((x - r, -0.08, 0.0), (x + r, 0.08, 0.95), leg_region, None,
              wfun=lambda p, side=side: {("Thigh" if p[2] > 0.5 else "Shin") + side: 1.0})
        x0, x1 = sorted((0.15 * s, 0.86 * s))
        m.box((x0, -0.05, 1.37), (x1, 0.05, 1.47), JACKET, None,
              wfun=lambda p, side=side: {("UpperArm" if abs(p[0]) < 0.47 else "ForeArm") + side: 1.0})
    hem = {"TwoPiece": 0.92, "Baggy": 0.78, "OnePiece": 0.86}[spec.style]
    hw = (0.22 if baggy else 0.18) * g
    m.box((-hw, -0.12 * g, hem), (hw, 0.12 * g, 1.47), JACKET, None,
          wfun=lambda p: {("Hips" if p[2] < 1.1 else "Chest"): 1.0})
    if one:
        m.box((-0.185 * g, -0.125 * g, 1.0), (0.185 * g, 0.125 * g, 1.05), TROUSERS, {"Hips": 1.0})
    head = {"Head": 1.0}
    m.box((-0.085, -0.1, 1.53), (0.085, 0.1, 1.80), SKIN, head)
    box = {"Helmet": ((-0.11, -0.12, 1.66), (0.11, 0.14, 1.83)), "Beanie": ((-0.1, -0.11, 1.69), (0.1, 0.12, 1.84)),
           "Cap": ((-0.1, -0.2, 1.715), (0.1, 0.12, 1.82)), "Hood": ((-0.125, -0.08, 1.48), (0.125, 0.17, 1.85))}
    if spec.headwear in box:
        m.box(*box[spec.headwear], HEADWEAR, head)


def build():
    rig_col = v.collection("Rig")
    rigs = {sex: v.make_rig(sex, rig_col) for sex in ("Female", "Male")}
    body_col = v.collection("Bodies")
    bodies = {}
    for sex in ("Female", "Male"):
        spec = Spec(sex, hair="ponytail" if sex == "Female" else "short")
        bodies[sex] = build_figure(f"Body_{sex}_LOD0", spec, 0, body_col, rigs[sex])
    char_col = v.collection("Characters")
    chars = {}
    for sex, sport, num, style, hw, extra in CHARACTERS:
        name = char_name(sex, sport, num)
        root = bpy.data.objects.new(name, None)
        char_col.objects.link(root)
        spec = Spec(sex, style, hw, **extra)
        for lod in LODS:
            build_figure(f"{name}_LOD{lod}", spec, lod, char_col, rigs[sex]).parent = root
        chars[name] = root
    gear_col = v.collection("Gear")
    gear = {}
    for name, maker in GEAR.items():
        root = bpy.data.objects.new(name, None)
        gear_col.objects.link(root)
        for lod in LODS:
            m = v.Mesher(lod)
            maker(m, lod)
            m.finish(f"{name}_LOD{lod}", gear_col, rigs["Male"]).parent = root
        gear[name] = root
    return rigs, bodies, chars, gear


# Gear (design §4): separate meshes skinned only to the gear bones, modelled in the MALE rest frame. The bone-texture
# baker (task 4.2) must use the male gear-bone rest matrices for both proportions so one gear mesh fits both rigs.
# Skis and boards sit 0-2 cm above the ground inside the boot soles, so no root offset is needed on skis.
SKI_LEN, POLE_LEN, BOARD_LEN, BOARD_W = 1.70, 1.20, 1.55, 0.27


def ski(m, x, z, lod, w, tip_y=-0.90):
    """One ski along Y, tip towards -Y (forward), tail at tip_y + SKI_LEN; 8 cm wide, 2 cm thick, upturned tip."""
    tail, bend = tip_y + SKI_LEN, tip_y + 0.12
    if lod == 2:
        m.box((x - 0.04, tip_y, z), (x + 0.04, tail, z + 0.02), EQUIPMENT, w)
        return
    m.box((x - 0.04, bend, z), (x + 0.04, tail, z + 0.02), EQUIPMENT, w)
    m.hexa([(x - 0.04, bend, z), (x + 0.04, bend, z), (x + 0.04, bend, z + 0.02), (x - 0.04, bend, z + 0.02),
            (x - 0.035, tip_y, z + 0.05), (x + 0.035, tip_y, z + 0.05), (x + 0.035, tip_y, z + 0.07),
            (x - 0.035, tip_y, z + 0.07)], EQUIPMENT, w)


def pole(m, a, b, lod, w, ref=(1, 0, 0)):
    """A pole from grip end a to tip b: steel shaft, rubber grip and basket (fixed colours)."""
    from mathutils import Vector
    a, b = Vector(a), Vector(b)
    d = (b - a).normalized()
    n = 4 if lod == 0 else 3
    m.tube([(a, 0.009, 0.009, w), (b, 0.006, 0.006, w)], n, FIXED, ref=ref, swatch="steel")
    if lod == 0:
        g0, g1 = a, a + d * 0.16
        m.tube([(g0, 0.018, 0.018, w), (g1, 0.016, 0.016, w)], 4, FIXED, ref=ref, swatch="rubber")
        k0, k1 = b - d * 0.09, b - d * 0.08
        m.tube([(k0, 0.045, 0.045, w), (k1, 0.045, 0.045, w)], 4, FIXED, ref=ref, swatch="rubber")


def skis_on_feet(m, lod):
    for s, side in ((1, ".L"), (-1, ".R")):
        w = {"Gear_Foot" + side: 1.0}
        ski(m, 0.10 * s, 0.0, lod, w)
        if lod == 0:  # binding round the boot
            m.box((0.10 * s - 0.045, -0.20, 0.02), (0.10 * s + 0.045, 0.12, 0.05), FIXED, w, swatch="rubber")


def poles_in_hands(m, lod):
    """One pole per hand, hanging from the grip in the T-pose (the clips swing them)."""
    for s, side in ((1, ".L"), (-1, ".R")):
        top = 1.42 + 0.10
        pole(m, (0.80 * s, 0.0, top), (0.80 * s, 0.0, top - POLE_LEN), lod, {"Gear_Hand" + side: 1.0})


def skis_carried(m, lod):
    """Both skis side by side and the poles, along Y through the right hand (clips lift it onto the shoulder)."""
    w = {"Gear_Hand.R": 1.0}
    for x in (-0.845, -0.755):
        ski(m, x, 1.40, lod, w, tip_y=-0.55)
    if lod < 2:
        for x in (-0.82, -0.78):
            pole(m, (x, -0.35, 1.37), (x, -0.35 + POLE_LEN, 1.37), lod, w, ref=(1, 0, 0))


def board_outline(cx, cy, length, width, seg, along="x"):
    """Board outline with rounded nose and tail: points (along, across)."""
    pts, r, half = [], width / 2, length / 2 - width / 2
    for i in range(seg + 1):
        a = -math.pi / 2 + math.pi * i / seg
        pts.append((cx + half + r * math.cos(a) * 0.6, cy + r * math.sin(a)))
    for i in range(seg + 1):
        a = math.pi / 2 + math.pi * i / seg
        pts.append((cx - half + r * math.cos(a) * 0.6, cy + r * math.sin(a)))
    # scale the rounded ends so the tip-to-tail length is exact
    span = max(p[0] for p in pts) - min(p[0] for p in pts)
    return [(cx + (p[0] - cx) * length / span, p[1]) for p in pts]


def board_on_feet(m, lod):
    """Board along X under the feet (sideways stance), skinned to the left (front) foot's gear bone: the front
    binding is under the left foot's rest position (x 0.10), the back binding 0.50 m behind it."""
    w = {"Gear_Foot.L": 1.0}
    cx, cy = -0.15, -0.03
    if lod == 2:
        m.box((cx - BOARD_LEN / 2, cy - BOARD_W / 2, 0.0), (cx + BOARD_LEN / 2, cy + BOARD_W / 2, 0.02), EQUIPMENT, w)
        return
    m.prism(board_outline(cx, cy, BOARD_LEN, BOARD_W, 4 if lod == 0 else 2), 0.0, 0.02, EQUIPMENT, w)
    for bx in (0.10, -0.40):
        m.box((bx - 0.06, cy - 0.12, 0.02), (bx + 0.06, cy + 0.12, 0.06), FIXED, w, swatch="rubber")
        if lod == 0:  # highback on the heel side
            m.box((bx - 0.06, cy + 0.08, 0.06), (bx + 0.06, cy + 0.11, 0.2), FIXED, w, swatch="rubber")


def board_carried(m, lod):
    """Board held by its edge in the right hand: along Y, upright, base facing the body, bindings facing out."""
    w = {"Gear_Hand.R": 1.0}
    x0, x1, z1 = -0.89, -0.87, 1.44
    if lod == 2:
        m.box((x0, -BOARD_LEN / 2, z1 - BOARD_W), (x1, BOARD_LEN / 2, z1), EQUIPMENT, w)
        return
    m.prism(board_outline(0.0, z1 - BOARD_W / 2, BOARD_LEN, BOARD_W, 4 if lod == 0 else 2), x0, x1, EQUIPMENT, w,
            plane="yz")
    for by in (0.25, -0.25):
        m.box((x0 - 0.04, by - 0.06, z1 - 0.25), (x0, by + 0.06, z1 - 0.02), FIXED, w, swatch="rubber")


GEAR = {"Skis_OnFeet": skis_on_feet, "Skis_Carried": skis_carried, "Poles_InHands": poles_in_hands,
        "Board_OnFeet": board_on_feet, "Board_Carried": board_carried}


def lineup(chars, sex, lod=0):
    roots = [r for n, r in chars.items() if f"_{sex}_" in n]
    return [(next(c for c in r.children if c.name.endswith(f"_LOD{lod}")), ((i - 4.5) * 1.9, 0, 0))
            for i, r in enumerate(roots)]


def renders(bodies, chars, gear):
    items = [(bodies["Female"], (-1.0, 0, 0)), (bodies["Male"], (1.0, 0, 0))]
    out = [v.review_render(items, os.path.join(HERE, "visitors_bodies_tpose.png"), (1.2, -5.5, 1.3), (0, 0, 0.95),
                           lens=40, resolution=(1600, 900))]
    for sex in ("Female", "Male"):
        out.append(v.review_render(lineup(chars, sex), os.path.join(HERE, f"visitors_lineup_{sex.lower()}.png"),
                                   (-3.0, -20.0, 2.5), (0, 0, 0.9), resolution=(2400, 520), ortho=19.4))
    out.append(v.review_render(gear_items(bodies, gear, 0), os.path.join(HERE, "visitors_gear.png"),
                               (-6.0, -14.0, 7.0), (0, 0, 0.8), resolution=(2000, 900), ortho=12.0))
    # LOD0 / LOD1 / LOD2 (rows back to front) of four characters with their on-feet gear.
    items = []
    picks = [("Visitor_Female_Ski_01", ["Skis_OnFeet", "Poles_InHands"]), ("Visitor_Female_Snowboard_02", ["Board_OnFeet"]),
             ("Visitor_Male_Ski_03", ["Skis_OnFeet", "Poles_InHands"]), ("Visitor_Male_Snowboard_03", ["Board_OnFeet"])]
    for lod in (0, 1, 2):
        for i, (name, gs) in enumerate(picks):
            off = ((i - 1.5) * 2.2, lod * 3.0, 0)
            for root in [chars[name]] + [gear[g] for g in gs]:
                items.append((next(c for c in root.children if c.name.endswith(f"_LOD{lod}")), off))
    out.append(v.review_render(items, os.path.join(HERE, "visitors_lods.png"), (-5.0, -16.0, 9.0), (0, 3.0, 0.8),
                               resolution=(1800, 1100), ortho=12.0))
    return out


def gear_items(bodies, gear, lod):
    """The male base body with each gear set (T-pose rest): skis + poles, skis carried, board on feet, board carried."""
    sets = [["Skis_OnFeet", "Poles_InHands"], ["Skis_Carried"], ["Board_OnFeet"], ["Board_Carried"]]
    items = []
    for i, names in enumerate(sets):
        off = ((i - 1.5) * 2.6, 0, 0)
        items.append((bodies["Male"], off))
        items += [(next(c for c in gear[n].children if c.name.endswith(f"_LOD{lod}")), off) for n in names]
    return items


def main():
    a = v.args()
    v.reset_scene()
    rigs, bodies, chars, gear = build()
    if "--no-render" not in a:
        print("RENDERS", renders(bodies, chars, gear))
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    rep = report_visitors.report()
    with open(os.path.join(HERE, "visitors_report.txt"), "w", newline="\n") as fh:
        fh.write(rep + "\n")
    print("REPORT\n" + rep)


main()
