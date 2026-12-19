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
from mathutils import Vector  # noqa: E402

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


# Sides per part and LOD (look-and-feel §8.8): torso 12, legs 9, arms 8, head and headwear 10 at LOD0; 7 / 5 / 5 / 7
# at LOD1, which also drops every second ring.
SIDES = {0: dict(torso=12, leg=9, arm=8, head=10, small=6, boot=8),
         1: dict(torso=7, leg=5, arm=5, head=7, small=4, boot=4)}
G = v.GLOSS_MATTE, v.GLOSS_SOFT, v.GLOSS_PLASTIC, v.GLOSS_SHINY
MATTE, SOFT, PLASTIC, SHINY = G

# Male T-pose measures (look-and-feel §8.8), rings (z, a, b, y offset); a across X, b front to back, -Y is the front.
# The top leg ring (0.98 m) is narrower than §8.8 (8.0 x 8.6 cm, not 9.4) so it stays inside the jacket hem.
LEG = [(0.98, 0.080, 0.086, 0.0), (0.88, 0.092, 0.095, 0.0), (0.76, 0.082, 0.088, 0.0), (0.64, 0.071, 0.078, 0.0),
       (0.55, 0.067, 0.075, -0.012), (0.46, 0.064, 0.070, 0.0), (0.38, 0.066, 0.072, 0.0), (0.31, 0.073, 0.077, 0.0),
       (0.25, 0.078, 0.083, 0.0)]
JACKET_RINGS = [(0.90, 0.192, 0.130, 0.0), (0.98, 0.183, 0.122, 0.0), (1.06, 0.168, 0.115, 0.0),
                (1.15, 0.172, 0.118, 0.0), (1.24, 0.183, 0.125, 0.0), (1.32, 0.197, 0.134, 0.0),
                (1.38, 0.207, 0.130, 0.0), (1.42, 0.205, 0.118, 0.0), (1.455, 0.150, 0.100, 0.0),
                (1.475, 0.095, 0.080, 0.0)]
ARM = [(0.13, 0.078, 0.082), (0.20, 0.072, 0.074), (0.30, 0.063, 0.064), (0.40, 0.057, 0.057), (0.47, 0.053, 0.055),
       (0.55, 0.050, 0.051), (0.64, 0.048, 0.047), (0.695, 0.053, 0.053), (0.715, 0.056, 0.056)]
SKULL = [(1.548, 0.040, 0.046, -0.034), (1.575, 0.063, 0.076, -0.014), (1.62, 0.079, 0.094, 0.0),
         (1.695, 0.085, 0.100, 0.005), (1.75, 0.078, 0.092, 0.008), (1.785, 0.055, 0.066, 0.008),
         (1.802, 0.014, 0.017, 0.008)]
HEAD_W = {"Head": 1.0}


def head_w(z):
    return HEAD_W


def leg_w(side, z):
    th, sh, ft = "Thigh" + side, "Shin" + side, "Foot" + side
    if z >= 0.95:
        return {th: 0.7, "Hips": 0.3}
    if z >= 0.62:
        return {th: 1.0}
    if z > 0.46:
        t = (z - 0.46) / 0.16
        return {th: t, sh: 1.0 - t}
    if z > 0.14:
        return {sh: 1.0}
    t = max(0.0, (z - 0.04) / 0.10)
    return {sh: t, ft: 1.0 - t}


def arm_w(side, x):
    cl, ua, fa, hd = ("Clavicle" + side, "UpperArm" + side, "ForeArm" + side, "Hand" + side)
    x = abs(x)
    if x < 0.17:
        return {cl: 0.5, ua: 0.5}
    if x < 0.42:
        return {ua: 1.0}
    if x < 0.54:
        t = (x - 0.42) / 0.12
        return {ua: 1.0 - t, fa: t}
    if x < 0.70:
        return {fa: 1.0}
    if x < 0.76:
        t = (x - 0.70) / 0.06
        return {fa: 1.0 - t, hd: t}
    return {hd: 1.0}


def cut_of(spec):
    return "Quilted" if spec.quilted else spec.style


def leg_profile(spec, s, lod):
    """Trousers (or suit legs) round one leg, looser than the leg by cut; women's hips 8 % wider above 0.80 m."""
    cut = cut_of(spec)
    extra = {"Baggy": 0.028, "OnePiece": 0.0}.get(cut, 0.008)
    hip = 1.08 if spec.sex == "Female" else 1.0
    rings = []
    for z, a, b, yo in LEG:
        if cut == "Baggy" and z == 0.25:
            z = 0.20
        a = (a + extra) * spec.build * (hip if z > 0.80 else 1.0)
        rings.append((z, a, (b + extra) * spec.build, yo))
    rings.sort()
    return v.Profile(thin(rings, lod), SIDES[lod]["leg"], x=0.10 * s)


def jacket_profile(spec, lod):
    """The jacket (suit torso) rings per cut, before quilting; staff (game-art-detail-staff) lay their marks on it."""
    cut = cut_of(spec)
    female = spec.sex == "Female"
    g = spec.build
    rings = []
    for z, a, b, yo in JACKET_RINGS:
        if z == 0.90:
            z = {"Quilted": 0.89, "OnePiece": 0.86, "Baggy": 0.78}.get(cut, 0.90)
            if cut == "Baggy":
                a, b = 0.25, 0.165
        elif cut == "Baggy":
            add = 0.02 if z <= 1.42 else 0.01
            a, b = a + add, b + add
        if female:
            if z < 1.0:
                a *= 1.08
            if z == 1.06:
                a *= 0.86
            if z == 1.32:
                b, yo = 0.142 + (0.02 if cut == "Baggy" else 0.0), -0.015
        rings.append((z, a * g, b * g, yo))
    return v.Profile(rings, SIDES[lod]["torso"])


def figure(m, spec, lod):
    """LOD0 / LOD1 figure in male space (look-and-feel §8.8; the female shaping is done here, the proportions by
    female_map). Leaves the jacket, leg and arm profiles in m.profiles for parts laid on later (staff marks)."""
    legs(m, spec, lod)
    jacket(m, spec, lod)
    arms(m, spec, lod)
    boots(m, spec, lod)
    head(m, spec, lod)
    hair(m, spec, lod)
    headwear(m, spec, lod)
    eyewear(m, spec, lod)
    if spec.backpack:
        backpack(m, spec, lod)


# 2.1 Legs, pelvis and trousers.
def legs(m, spec, lod):
    region = JACKET if spec.style == "OnePiece" else TROUSERS
    for s, side in ((1, ".L"), (-1, ".R")):
        prof = leg_profile(spec, s, lod)
        m.profiles["leg" + side] = prof
        m.profile_tube(prof, region, lambda z, side=side: leg_w(side, z))
    if spec.style == "TwoPiece" and lod == 0:   # pelvis under every two-piece jacket (quilted too)
        hip = 1.08 if spec.sex == "Female" else 1.0
        a, b = 0.176 * spec.build * hip, 0.116 * spec.build
        m.profile_tube(v.Profile([(0.84, a, b, 0.0), (1.0, a, b, 0.0)], SIDES[lod]["torso"]), TROUSERS, spine_w)


# 2.2 Jacket.
def jacket(m, spec, lod):
    cut = cut_of(spec)
    base = jacket_profile(spec, lod)
    prof = base.quilted(z0=base.rings[0][0], z1=1.42) if cut == "Quilted" and lod == 0 else base
    if lod == 1:
        prof = v.Profile(thin(prof.rings, 1), prof.n)
    m.profiles["jacket"] = prof
    m.profile_tube(prof, JACKET, spine_w, caps=(True, False))
    one = spec.style == "OnePiece"
    # Accent shoulder yoke, 4 mm proud, at the jacket's own vertex angles (LOD1: the mittens carry the accent).
    if lod == 0 and getattr(spec, "yoke", True):
        m.band(prof, 1.37, 1.445, ACCENT, spine_w, proud=0.004, thick=0.006)
    if one:  # belt in the trousers colour, so a one-piece keeps the jacket, trousers and headwear regions
        b0, b1 = getattr(spec, "belt", (1.00, 1.05))   # staff workers: the tool belt 0.985-1.03 m (§8.8)
        m.band(prof, b0, b1, TROUSERS, spine_w, proud=0.004, thick=0.006)
    hem = prof.rings[0][0]
    if lod == 0:
        m.panel(prof, hem + 0.01, 1.455, -1.8, 1.8, FIXED, spine_w, proud=0.003, thick=0.005, swatch="graphite",
                smooth=False)                                                      # zip
        if spec.style == "TwoPiece" and not getattr(spec, "no_pockets", False):   # hip pockets with accent flaps
            for t0 in (38.0, 294.0):
                m.panel(prof, hem + 0.03, hem + 0.13, t0, t0 + 28.0, JACKET, spine_w, proud=0.004, thick=0.006)
                m.panel(prof, hem + 0.11, hem + 0.14, t0 - 1.0, t0 + 29.0, ACCENT, spine_w, proud=0.008,
                        thick=0.006)
    collar_region = TROUSERS if one else JACKET
    if spec.headwear != "Hood":
        # Stand-up collar 1.455-1.56 m (§8.8 said 1.578; lowered so the jaw from 1.565 m shows), round the neck.
        g = spec.build
        m.shell([(1.455, 0.080 * g, 0.074 * g, 0.004), (1.56, 0.072, 0.067, 0.006)], 0.0, 360.0,
                SIDES[lod]["torso"], 0.012, collar_region, spine_w, inner=lod == 0)
        if lod == 0:  # stowed hood roll behind the collar
            path = [ellipse_pt(0.112 * g, 0.098 * g, 0.006, 1.478, t) for t in (118, 150, 180, 210, 242)]
            m.tube([(p, 0.026, 0.02, spine_w(1.478)) for p in path], 6, JACKET, ref=(0, 0, 1))
    if one:
        m.profiles["collar_region"] = collar_region


def ellipse_pt(a, b, yo, z, th):
    return tuple(v.ellipse((0.0, yo, z), a, b, th))


# 2.3 Arms, mittens and boots.
def arms(m, spec, lod):
    n = SIDES[lod]["arm"]
    cut = cut_of(spec)
    add = 0.012 if cut == "Baggy" else 0.0
    for s, side in ((1, ".L"), (-1, ".R")):
        rings = []
        for i, (x, a, b) in enumerate(ARM):
            q = 0.01 if cut == "Quilted" and i % 2 == 1 and x < 0.69 and lod == 0 else 0.0
            rings.append(((x * s, 0.0, 1.42), (b + add + q) * spec.build, (a + add + q) * spec.build,
                          arm_w(side, x)))
        m.tube(thin(rings, lod), n, JACKET, ref=(0, 1, 0))
        mitten(m, s, side, lod)


def mitten(m, s, side, lod):
    """Accent mitten: a gauntlet cuff from 0.69 m over the sleeve, a flat hand 4.7 x 3.0 cm to 0.885 m, a thumb."""
    rings = [(0.69, 0.064, 0.064), (0.75, 0.059, 0.057), (0.775, 0.046, 0.031), (0.83, 0.047, 0.030),
             (0.872, 0.040, 0.025), (0.885, 0.022, 0.014)]
    if lod == 1:
        rings = [rings[0], rings[1], rings[3], rings[5]]
    n = 8 if lod == 0 else 4
    m.tube([((x * s, 0.0, 1.42 - (0.004 if x > 0.76 else 0.0)), a, b, arm_w(side, x)) for x, a, b in rings], n,
           ACCENT, ref=(0, 1, 0))
    if lod == 0:  # thumb, three rings angled forward
        pts = [(0.775, -0.022, 1.425), (0.805, -0.048, 1.427), (0.83, -0.062, 1.425)]
        m.tube([((x * s, y, z), r, r, {"Hand" + side: 1.0}) for (x, y, z), r in zip(pts, (0.016, 0.014, 0.010))], 5,
               ACCENT, ref=(0, 0, 1))


BOOT_FOOT = [(0.075, 0.050, 0.045, 0.070), (0.04, 0.062, 0.060, 0.085), (-0.03, 0.066, 0.058, 0.080),
             (-0.10, 0.066, 0.045, 0.065), (-0.165, 0.058, 0.035, 0.055), (-0.195, 0.040, 0.025, 0.050)]


def boots(m, spec, lod):
    """A foot lofted heel to toe on a dark 2.2 cm sole, a cuff to 0.30 m (skiers) or 0.24 m (snowboarders); ski
    boots are glossy shells with three steel buckles on the outer side, snowboard boots softer and lower."""
    ski = spec.sport != "Snowboard"
    gl = PLASTIC if ski else SOFT
    sm = not ski
    n = SIDES[lod]["boot"]
    for s, side in ((1, ".L"), (-1, ".R")):
        x = 0.10 * s
        foot = {"Foot" + side: 1.0}
        rings = BOOT_FOOT if lod == 0 else [BOOT_FOOT[0], BOOT_FOOT[2], BOOT_FOOT[5]]
        m.tube([((x, y, zc), a * (1.0 if ski else 0.95), b, foot) for y, a, b, zc in rings], n, EQUIPMENT,
               gloss=gl, smooth=sm)
        top = 0.30 if ski else 0.24
        m.tube([((x, 0.012, 0.06), 0.066, 0.072, leg_w(side, 0.06)), ((x, 0.010, top), 0.064, 0.068,
                leg_w(side, top))], n, EQUIPMENT, gloss=gl, smooth=sm)
        m.box((x - 0.068, -0.205, 0.0), (x + 0.068, 0.085, 0.022), FIXED, foot, swatch="rubber", gloss=SOFT)
        if ski and lod == 0:
            for z in (0.12, 0.19, 0.26):
                x0, x1 = sorted((x + 0.060 * s, x + 0.072 * s))
                m.box((x0, -0.035, z - 0.009), (x1, 0.012, z + 0.009), FIXED, leg_w(side, z), swatch="steel",
                      gloss=PLASTIC)


# 2.4 Neck, head, hair and beards.
def head(m, spec, lod):
    n = SIDES[lod]["head"]
    m.tube([((0, 0.006, 1.47), 0.052, 0.052, spine_w(1.47)), ((0, 0.006, 1.585), 0.052, 0.052, spine_w(1.585))],
           SIDES[lod]["arm"], SKIN)
    skull = v.Profile(SKULL if lod == 0 else [SKULL[0], SKULL[2], SKULL[3], SKULL[5], SKULL[6]], n)
    m.profiles["skull"] = skull
    m.profile_tube(skull, SKIN, head_w)
    if lod > 0:
        return
    # Nose wedge and ears; eye hints only without eyewear.
    m.hexa([(-0.011, -0.093, 1.625), (0.011, -0.093, 1.625), (0.006, -0.112, 1.632), (-0.006, -0.112, 1.632),
            (-0.008, -0.096, 1.672), (0.008, -0.096, 1.672), (0.003, -0.101, 1.668), (-0.003, -0.101, 1.668)],
           SKIN, HEAD_W)
    for s in (1, -1):
        x0, x1 = sorted((0.080 * s, 0.093 * s))
        m.box((x0, -0.006, 1.635), (x1, 0.022, 1.685), SKIN, HEAD_W)
        if spec.eyewear is None:
            x0, x1 = sorted((0.024 * s, 0.040 * s))
            m.box((x0, -0.094, 1.670), (x1, -0.084, 1.679), FIXED, HEAD_W, swatch="graphite")


def hair(m, spec, lod):
    n = SIDES[lod]["head"]
    hw = spec.headwear
    if hw not in ("Helmet", "Hood"):   # a shell over the skull, the face left open
        shell = [(1.645, 0.090, 0.092, 0.018), (1.70, 0.091, 0.106, 0.006), (1.75, 0.084, 0.098, 0.008),
                 (1.79, 0.058, 0.068, 0.008), (1.812, 0.014, 0.017, 0.008)]
        m.profile_tube(v.Profile(thin(shell, lod), n), HAIR, head_w, caps=(False, True))
    steps, inner = (8, True) if lod == 0 else (3, False)
    top = 1.70 if hw in ("Beanie", "Cap") else 1.74
    h = spec.hair
    if h == "long":
        m.shell([(1.44, 0.075, 0.085, 0.030, 115, 245), (1.60, 0.093, 0.101, 0.020, 100, 260),
                 (top, 0.094, 0.106, 0.008, 95, 265)], 0, 0, steps, 0.02, HAIR, head_w, inner=inner)
    elif h == "bob":
        m.shell([(1.575, 0.097, 0.108, 0.012, 62, 298), (top, 0.098, 0.110, 0.006, 62, 298)], 0, 0, steps, 0.015,
                HAIR, head_w, inner=inner)
    elif h == "ponytail":
        pts = [((0, 0.098, 1.665), 0.030, 0.026), ((0, 0.128, 1.59), 0.027, 0.024), ((0, 0.122, 1.49), 0.012, 0.012)]
        m.tube([(c, a, b, HEAD_W) for c, a, b in pts], 6 if lod == 0 else 4, HAIR, ref=(1, 0, 0))
    elif h == "shaggy":
        m.shell([(1.605, 0.098, 0.109, 0.010, 72, 288), (top, 0.100, 0.111, 0.006, 72, 288)], 0, 0, steps, 0.016,
                HAIR, head_w, inner=inner)
    if spec.beard:
        m.shell([(1.548, 0.048, 0.054, -0.034, -90, 90), (1.585, 0.071, 0.084, -0.012, -105, 105),
                 (1.628, 0.087, 0.101, 0.0, -105, 105)], 0, 0, steps, 0.010, HAIR, head_w, inner=False)


# 2.5 Headwear, eyewear and the backpack.
def helmet_rings(lod):
    rings = [(1.625, 0.118, 0.133, 0.010), (1.70, 0.121, 0.135, 0.010), (1.77, 0.107, 0.121, 0.010),
             (1.82, 0.075, 0.086, 0.010), (1.846, 0.018, 0.022, 0.010)]
    return rings if lod == 0 else [rings[0], rings[1], rings[3], rings[4]]


def headwear(m, spec, lod):
    w = spec.headwear
    n = SIDES[lod]["head"]
    if w == "Helmet":
        rings = helmet_rings(lod)
        prof = v.Profile(rings, n)
        lip = [((0, yo, z), a - 0.012, b - 0.012, HEAD_W) for z, a, b, yo in rings[:1]]

        def rim(i, k, co):  # the rim rises 7 cm over the brow
            if i > 1:
                return co
            th = math.radians(v.theta_of(k, n))
            return co + Vector((0, 0, 0.07 * max(0.0, math.cos(th)) ** 2))
        m.tube(lip + [((0, yo, z), a, b, HEAD_W) for z, a, b, yo in rings], n, HEADWEAR, gloss=SHINY,
               caps=(False, True), warp=rim)
        if lod == 0:  # three dark vents on the crown
            for t0 in (-24.0, -6.0, 12.0):
                m.panel(prof, 1.785, 1.812, t0, t0 + 12.0, FIXED, head_w, proud=0.003, thick=0.005,
                        swatch="graphite", gloss=PLASTIC, smooth=False)
    elif w == "Beanie":
        rings = [(1.68, 0.098, 0.110, 0.006), (1.725, 0.098, 0.110, 0.006), (1.78, 0.088, 0.099, 0.006),
                 (1.82, 0.060, 0.068, 0.006), (1.842, 0.015, 0.018, 0.006)]
        prof = v.Profile(rings if lod == 0 else [rings[0], rings[2], rings[4]], n)
        m.profile_tube(prof, HEADWEAR, head_w, caps=(False, True))
        if lod == 0:
            m.band(prof, 1.68, 1.725, HEADWEAR, head_w, proud=0.006, thick=0.008)   # turn-up
        bob = [(1.838, 0.012), (1.85, 0.030), (1.868, 0.035), (1.888, 0.028), (1.902, 0.010)]
        if lod == 1:
            bob = [bob[0], bob[2], bob[4]]
        m.tube([((0, 0.006, z), r, r, HEAD_W) for z, r in bob], 6 if lod == 0 else 4, ACCENT)
    elif w == "Cap":
        rings = [(1.70, 0.097, 0.109, 0.006), (1.76, 0.090, 0.101, 0.006), (1.81, 0.065, 0.074, 0.006),
                 (1.836, 0.015, 0.018, 0.006)]
        m.profile_tube(v.Profile(thin(rings, lod), n), HEADWEAR, head_w, caps=(False, True))
        cap_peak(m, spec, lod)
    elif w == "Hood":
        # The face opening is kept to +-36-42 deg (§8.8 allows 42-58) and edged with a proud rim, so the hood wraps
        # the face and does not read as long hair (design review).
        rings = [(1.47, 0.125, 0.125, 0.045, 40, 320), (1.58, 0.128, 0.128, 0.040, 38, 322),
                 (1.70, 0.122, 0.126, 0.030, 36, 324), (1.79, 0.100, 0.110, 0.025, 42, 318),
                 (1.85, 0.050, 0.060, 0.025, 58, 302)]
        if lod == 1:
            rings = [rings[0], rings[2], rings[4]]
        hood_w = lambda z: spine_w(z) if z < 1.55 else HEAD_W  # noqa: E731
        m.shell(rings, 0, 0, 10 if lod == 0 else 6, 0.014, HEADWEAR, hood_w, inner=lod == 0)
        if lod == 0:  # rim round the face opening, 8 mm proud, on both edges
            for side in (0, 1):
                rim = [(z, a + 0.008, b + 0.008, yo, *((t0, t0 + 9.0) if side == 0 else (t1 - 9.0, t1)))
                       for z, a, b, yo, t0, t1 in rings[:4]]
                m.shell(rim, 0, 0, 1, 0.012, HEADWEAR, hood_w, inner=False)


def cap_peak(m, spec, lod):
    """A curved peak 20 cm across, worn forward or backward."""
    steps = 6 if lod == 0 else 2
    back = 180.0 if spec.cap_back else 0.0
    a, b, yo, z = 0.097, 0.109, 0.006, 1.705
    top, bot = [], []
    for i in range(steps + 1):
        th = -64.0 + 128.0 * i / steps
        inner = Vector(v.ellipse((0, yo, z), a, b, th + back))
        out_d = Vector((math.sin(math.radians(th + back)), -math.cos(math.radians(th + back)), 0.0))
        reach = 0.075 * math.cos(math.radians(th)) ** 0.7 + 0.005
        outer = inner + out_d * reach - Vector((0, 0, 0.012 + 0.008 * abs(th) / 64.0))
        top.append((inner, outer))
    vs = []
    for inner, outer in top:
        vs.append([m.vert(p, HEADWEAR, HEAD_W) for p in (inner, outer, outer - Vector((0, 0, 0.008)),
                                                         inner - Vector((0, 0, 0.008)))])
    for r0, r1 in zip(vs, vs[1:]):
        for k in range(4):
            j = (k + 1) % 4
            m.face((r0[k], r1[k], r1[j], r0[j]), False)
    m.face(list(reversed(vs[0])), False)
    m.face(vs[-1], False)


def eyewear(m, spec, lod):
    e = spec.eyewear
    if e is None:
        return
    steps = 8 if lod == 0 else 4
    if e == "sunglasses":
        m.shell([(1.640, 0.088, 0.104, 0.002), (1.668, 0.089, 0.105, 0.002)], -62.0, 62.0, steps, 0.006, FIXED,
                head_w, swatch="cab-glass", gloss=SHINY, smooth=True)
        return
    helmet = spec.headwear == "Helmet"
    a, b = (0.096, 0.114) if helmet else (0.091, 0.108)
    m.shell([(1.638, a, b, 0.003), (1.705, a + 0.002, b + 0.001, 0.003)], -72.0, 72.0, steps, 0.014, FIXED, head_w,
            swatch="cab-glass", gloss=SHINY, smooth=True, inner=lod == 0)
    if lod > 0:
        return
    m.shell([(1.630, a - 0.004, b - 0.004, 0.003), (1.713, a - 0.002, b - 0.004, 0.003)], -76.0, 76.0, steps, 0.012,
            ACCENT, head_w, gloss=PLASTIC)                                         # frame
    sa, sb = (0.124, 0.139) if helmet else (0.094, 0.106)
    if spec.headwear == "Hood":
        sa, sb = 0.094, 0.106
    m.shell([(1.655, sa, sb, 0.010), (1.69, sa, sb, 0.010)], 76.0, 284.0, 8, 0.006, ACCENT, head_w,
            inner=False)                                                           # strap round the back


def backpack(m, spec, lod):
    """Accent backpack 1.03-1.39 m on the back with two dark shoulder straps."""
    prof = m.profiles["jacket"]
    yb = prof.point(1.22, 180.0).y
    rings = [(1.03, 0.135, 0.058, yb + 0.062), (1.09, 0.142, 0.066, yb + 0.068), (1.33, 0.138, 0.062, yb + 0.066),
             (1.39, 0.118, 0.045, yb + 0.056)]
    if lod == 1:
        rings = [rings[0], rings[1], rings[3]]
    m.profile_tube(v.Profile(rings, 8 if lod == 0 else 4), ACCENT, spine_w)
    if lod == 0:
        for t0 in (18.0, 330.0):
            m.panel(prof, 1.18, 1.445, t0, t0 + 12.0, FIXED, spine_w, proud=0.006, thick=0.006, swatch="rubber",
                    smooth=False)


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


def build_figure(name, spec, lod, col, rig, sport="Ski"):
    spec.sport = sport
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
            build_figure(f"{name}_LOD{lod}", spec, lod, char_col, rigs[sex], sport).parent = root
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


# Gear (design §4, look-and-feel §8.8): separate meshes skinned only to the gear bones, modelled in the MALE rest
# frame. The bone-texture baker uses the male gear-bone rest matrices for both proportions, so one gear mesh fits both
# rigs. Skis and boards lie on the ground under the boot soles. Ski and board tops are glossy (SHINY), bindings,
# plates and poles plastic or steel (PLASTIC), and everything is flat-shaded.
SKI_LEN, POLE_LEN, BOARD_LEN, BOARD_W = 1.70, 1.20, 1.55, 0.268
# Along the ski from the tip (s, half-width, height of the base): tip 4.7 cm at 17 cm rising 6.8 cm, waist 3.6 cm,
# tail 4.3 cm rising 1.4 cm.
SKI_RINGS = [(0.0, 0.030, 0.068), (0.05, 0.040, 0.038), (0.11, 0.045, 0.013), (0.17, 0.047, 0.0), (0.55, 0.040, 0.0),
             (0.85, 0.036, 0.0), (1.20, 0.039, 0.0), (1.58, 0.043, 0.0), (1.66, 0.041, 0.006), (1.70, 0.034, 0.014)]
SKI_T = 0.016
# Along the board from the tail end (fraction, half-width, height): nose and tail rising 4.2 cm, waist 0.248 m.
BOARD_RINGS = [(0.0, 0.070, 0.042), (0.02, 0.105, 0.032), (0.05, 0.128, 0.016), (0.10, 0.134, 0.004),
               (0.16, 0.134, 0.0), (0.50, 0.124, 0.0), (0.84, 0.134, 0.0), (0.90, 0.134, 0.004), (0.95, 0.128, 0.016),
               (0.98, 0.105, 0.032), (1.0, 0.070, 0.042)]
BOARD_T = 0.014


def ski(m, x, z, lod, w, tip_y=-0.90):
    """One ski along Y, tip towards -Y (forward), tail at tip_y + SKI_LEN: sidecut, raised tip and tail, 1.6 cm thick,
    graphite toe and heel pieces on a steel plate under the boot (boot centre 0.85 m behind the tip)."""
    if lod == 2:
        m.box((x - 0.04, tip_y, z), (x + 0.04, tip_y + SKI_LEN, z + 0.02), EQUIPMENT, w, gloss=SHINY)
        return
    rings = SKI_RINGS if lod == 0 else [SKI_RINGS[i] for i in (0, 2, 3, 5, 7, 9)]
    m.tube([((x, tip_y + s, z + h + SKI_T / 2), *v.rect(hw, SKI_T / 2), w) for s, hw, h in reversed(rings)], 4,
           EQUIPMENT, gloss=SHINY, smooth=False)
    c = tip_y + 0.85                     # boot centre
    top = z + SKI_T
    m.box((x - 0.030, c - 0.17, top), (x + 0.030, c + 0.17, top + 0.008), FIXED, w, swatch="steel", gloss=PLASTIC)
    if lod == 0:
        m.box((x - 0.028, c - 0.21, top), (x + 0.028, c - 0.145, top + 0.045), FIXED, w, swatch="graphite",
              gloss=PLASTIC)
        m.hexa([(x - 0.03, c + 0.145, top), (x + 0.03, c + 0.145, top), (x + 0.03, c + 0.22, top),
                (x - 0.03, c + 0.22, top), (x - 0.028, c + 0.145, top + 0.05), (x + 0.028, c + 0.145, top + 0.05),
                (x + 0.026, c + 0.20, top + 0.035), (x - 0.026, c + 0.20, top + 0.035)], FIXED, w, swatch="graphite",
               gloss=PLASTIC)


def pole(m, a, b, lod, w, ref=(1, 0, 0)):
    """A pole from grip end a to tip b: steel shaft tapering 9.5 to 6 mm, a 16 cm rubber grip, an 8-sided basket
    (r 4.8 cm) 9 cm above the tip."""
    a, b = Vector(a), Vector(b)
    d = (b - a).normalized()
    n = {0: 6, 1: 4}.get(lod, 3)
    shaft = [(a, 0.00475, 0.00475, w), (b - d * 0.01, 0.003, 0.003, w), (b, 0.0015, 0.0015, w)]
    m.tube(shaft if lod == 0 else [shaft[0], shaft[2]], n, FIXED, ref=ref, swatch="steel", gloss=PLASTIC)
    if lod == 2:
        return
    g = [(a - d * 0.005, 0.013, 0.013), (a + d * 0.01, 0.017, 0.017), (a + d * 0.16, 0.0125, 0.0125)]
    if lod == 0:
        m.tube([(p, r, r2, w) for p, r, r2 in g], 6, FIXED, ref=ref, swatch="rubber", gloss=SOFT)
    k = b - d * 0.09
    m.tube([(k - d * 0.004, 0.048, 0.048, w), (k + d * 0.004, 0.048, 0.048, w)], 8 if lod == 0 else 4, FIXED,
           ref=ref, swatch="rubber", gloss=SOFT)


def skis_on_feet(m, lod):
    for s, side in ((1, ".L"), (-1, ".R")):
        ski(m, 0.10 * s, 0.0, lod, {"Gear_Foot" + side: 1.0})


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


def board(m, lod, w, cx):
    """A board along X in its local frame (centre cx, 0; base on z 0): raised nose and tail, two bindings at
    cx + 0.25 and cx - 0.25 with a graphite base plate, a 22 cm highback on the heel side (+Y) and two dark straps."""
    if lod == 2:
        m.box((cx - BOARD_LEN / 2, -BOARD_W / 2, 0.0), (cx + BOARD_LEN / 2, BOARD_W / 2, 0.02), EQUIPMENT, w,
              gloss=SHINY)
        return
    rings = BOARD_RINGS if lod == 0 else [BOARD_RINGS[i] for i in (0, 2, 4, 5, 6, 8, 10)]
    x0 = cx - BOARD_LEN / 2
    m.tube([((x0 + f * BOARD_LEN, 0.0, h + BOARD_T / 2), *v.rect(hw, BOARD_T / 2), w) for f, hw, h in rings], 4,
           EQUIPMENT, ref=(0, 1, 0), gloss=SHINY, smooth=False)
    top = BOARD_T
    for bx in (cx + 0.25, cx - 0.25):
        m.box((bx - 0.065, -0.11, top), (bx + 0.065, 0.11, top + 0.012), FIXED, w, swatch="graphite", gloss=PLASTIC)
        m.hexa([(bx - 0.06, 0.085, top), (bx + 0.06, 0.085, top), (bx + 0.06, 0.11, top), (bx - 0.06, 0.11, top),
                (bx - 0.05, 0.115, top + 0.22), (bx + 0.05, 0.115, top + 0.22), (bx + 0.05, 0.135, top + 0.22),
                (bx - 0.05, 0.135, top + 0.22)], FIXED, w, swatch="graphite", gloss=PLASTIC)
        if lod == 0:
            for y0, y1, z1 in ((0.005, 0.04, 0.13), (-0.11, -0.08, 0.085)):
                m.box((bx - 0.072, y0, top + 0.012), (bx + 0.072, y1, top + z1), FIXED, w, swatch="rubber",
                      gloss=SOFT)


def board_on_feet(m, lod):
    """Board along X under the feet (sideways stance), skinned to the left (front) foot's gear bone: the front
    binding is under the left foot's rest position (x 0.10), the back binding 0.50 m behind it; heel side +Y."""
    cy = -0.03
    m.xf = lambda p: p + Vector((0.0, cy, 0.0))
    board(m, lod, {"Gear_Foot.L": 1.0}, -0.15)
    m.xf = None


def board_carried(m, lod):
    """Board held by its edge in the right hand: along Y, upright, base facing the body, bindings facing out."""
    m.xf = lambda p: Vector((-0.87 - p.z, p.x, 1.44 - BOARD_W / 2 + p.y))
    board(m, lod, {"Gear_Hand.R": 1.0}, 0.0)
    m.xf = None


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


if __name__ == "__main__":
    main()
