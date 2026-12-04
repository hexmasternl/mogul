"""Ski instructors (assets-ski-school design §8, task 3.3): a male (1.80 m) and a female (1.68 m) standing figure in a
one-piece orange suit with a 10 cm white waist stripe, white helmet and dark goggles, and the two props they hold:
a pair of skis with poles, and a snowboard. One body per sex covers both variants (design §8).

Headless (regenerates instructors.blend, instructors_report.txt, the review renders and four FBX files):
    blender -b --factory-startup --python art/blender/services/ski-school/build_instructors.py [-- --no-export --no-render]

Frame (Blender): X = width, the figure FACES -Y, Z up, pivot between the feet on the ground. The props are modelled
in the same frame at the left hand (+X), so body and prop share the pivot. The export turns the meshes 180° about Z
so the figures face Unity +Z.

Assets (each an empty with _LOD children):
    Instructor_Male / Instructor_Female   _LOD0, _LOD1, _LOD2 (distant: 2 quads, front and back)
    Instructor_Skis / Instructor_Board    _LOD0, _LOD1 (no distant level: the body's 2 quads stand for both)
Budget: body + prop LOD0 <= 1,500 triangles; LOD1 <= 30 % of LOD0.
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bmesh  # noqa: E402
import bpy  # noqa: E402

import ski_kit as s  # noqa: E402
from ski_kit import box, k  # noqa: E402

HERE = s.HERE
BLEND = os.path.join(HERE, "instructors.blend")
MALE, FEMALE, SKIS, BOARD = "Instructor_Male", "Instructor_Female", "Instructor_Skis", "Instructor_Board"
HEIGHT = {MALE: 1.80, FEMALE: 1.68}
RANGE = {MALE: (1.75, 1.85), FEMALE: (1.63, 1.73)}
BUDGET = 1500
SUIT, STRIPE = "instructor-orange", "snow"
STRIPE_Z = (0.98, 1.08)          # male waist band (scaled for the female): 10 cm


def ring(cx, cy, rx, ry, n):
    return s.ellipse(cx, cy, rx, ry, n, start=math.pi / n)


def body(name, lod):
    """The figure, built at male proportions and scaled to its height; the female is narrower at the shoulders."""
    female = name == FEMALE
    f = HEIGHT[name] / 1.80
    sh = 0.88 if female else 1.0      # shoulder / chest width factor
    hp = 1.04 if female else 1.0      # hip width factor
    n = 10
    bm, tags = bmesh.new(), {}

    def z(v):
        return v * f

    if lod == 1:
        return body_lod1(female, f, sh, hp)

    # Ski boots.
    for sx in (-1, 1):
        x = sx * 0.11
        box(bm, tags, (x - 0.065, -0.16, 0.0), (x + 0.065, 0.11, z(0.3)), "slate", top="slate")
    # Legs (orange), boots to hips.
    for sx in (-1, 1):
        x = sx * 0.11 * hp
        rings = [(z(0.28), ring(x, -0.01, 0.068, 0.07, n)), (z(0.4), ring(x, 0.0, 0.074, 0.078, n)),
                 (z(0.52), ring(x, -0.005, 0.07, 0.074, n)), (z(0.72), ring(x, 0.0, 0.088, 0.09, n)),
                 (z(0.92), ring(x, 0.0, 0.1 * hp, 0.1, n))]
        if lod == 1:
            rings = [rings[0], rings[2]]
        s.loft_z(bm, tags, rings, SUIT)
    # Pelvis, white waist band, chest and shoulders: separate stacked lofts so the band is its own faces.
    m = 12
    s0, s1 = STRIPE_Z
    s.loft_z(bm, tags, [(z(0.86), ring(0, 0, 0.2 * hp, 0.12, m)), (z(s0), ring(0, 0, 0.18 * hp, 0.115, m))], SUIT)
    s.loft_z(bm, tags, [(z(s0), ring(0, 0, 0.183 * hp, 0.118, m)), (z(s1), ring(0, 0, 0.183 * sh, 0.118, m))], STRIPE)
    chest = [(z(s1), ring(0, 0, 0.18 * sh, 0.115, m)), (z(1.3), ring(0, 0.005, 0.2 * sh, 0.13, m)),
             (z(1.45), ring(0, 0.01, 0.2 * sh, 0.11, m)), (z(1.5), ring(0, 0.01, 0.075, 0.07, m))]
    if lod == 1:
        chest = [chest[0], chest[2], chest[3]]
    s.loft_z(bm, tags, chest, SUIT)
    # Arms: left (+X) bent, holding the prop at about 1.0 m; right hanging.
    shoulder = 0.22 * sh
    r = 0.048
    sides = 6 if lod == 0 else 4
    for elbow, hand in (((shoulder + 0.07, 0.03, z(1.16)), (0.39, -0.04, z(1.03))),
                        ((-shoulder - 0.05, 0.03, z(1.15)), (-shoulder - 0.06, -0.02, z(0.9)))):
        top = (math.copysign(shoulder, elbow[0]), 0.01, z(1.43))
        s.bar(bm, tags, top, elbow, r, SUIT, sides)
        s.bar(bm, tags, elbow, hand, r * 0.9, SUIT, sides)
        hx, hy, hz = hand
        box(bm, tags, (hx - 0.045, hy - 0.05, hz - 0.1), (hx + 0.045, hy + 0.05, hz + 0.02), "rubber")  # glove
    # Neck, head, helmet and goggles.
    hn = 10
    s.loft_z(bm, tags, [(z(1.49), ring(0, 0.01, 0.05, 0.05, hn)), (z(1.56), ring(0, 0.01, 0.05, 0.05, hn))], "skin")
    head = [(z(1.55), ring(0, 0.0, 0.07, 0.08, hn)), (z(1.62), ring(0, 0.0, 0.09, 0.1, hn)),
            (z(1.68), ring(0, 0.0, 0.092, 0.105, hn))]
    if lod == 1:
        head = [head[0], head[2]]
    s.loft_z(bm, tags, head, "skin")
    helmet = [(z(1.665), ring(0, 0.01, 0.112, 0.126, hn)), (z(1.74), ring(0, 0.01, 0.105, 0.12, hn)),
              (z(1.785), ring(0, 0.01, 0.07, 0.082, hn)), (1.80 * f, ring(0, 0.01, 0.025, 0.03, hn))]
    if lod == 1:
        helmet = [helmet[0], helmet[1], helmet[3]]
    s.loft_z(bm, tags, helmet, "snow")
    # Goggles: dark lens on the helmet front (resting on the forehead line), orange strap round the helmet.
    box(bm, tags, (-0.085, -0.122, z(1.63)), (0.085, -0.09, z(1.69)), "cab-glass")
    if lod == 0:
        s.loft_z(bm, tags, [(z(1.65), ring(0, 0.01, 0.114, 0.128, hn)), (z(1.675), ring(0, 0.01, 0.114, 0.128, hn))],
                 "lift-orange", caps=False)
        if female:  # ponytail below the helmet
            box(bm, tags, (-0.035, 0.09, z(1.46)), (0.035, 0.14, z(1.64)), "hay")
    elif female:
        box(bm, tags, (-0.035, 0.09, z(1.5)), (0.035, 0.13, z(1.64)), "hay")
    return bm, tags


def body_lod1(female, f, sh, hp):
    """Boxes only: boots, legs, pelvis, white band, chest, arms, head, helmet, goggles."""
    bm, tags = bmesh.new(), {}

    def z(v):
        return v * f

    s0, s1 = STRIPE_Z
    for sx in (-1, 1):
        x = sx * 0.11
        box(bm, tags, (x - 0.065, -0.16, 0.0), (x + 0.065, 0.11, z(0.3)), "slate")
        box(bm, tags, (x * hp - 0.08, -0.08, z(0.3)), (x * hp + 0.08, 0.08, z(0.9)), SUIT)
    box(bm, tags, (-0.19 * hp, -0.11, z(0.88)), (0.19 * hp, 0.11, z(s0)), SUIT)
    box(bm, tags, (-0.18 * hp, -0.115, z(s0)), (0.18 * hp, 0.115, z(s1)), STRIPE)
    box(bm, tags, (-0.2 * sh, -0.12, z(s1)), (0.2 * sh, 0.12, z(1.47)), SUIT)
    shoulder = 0.22 * sh
    s.bar(bm, tags, (shoulder, 0.01, z(1.43)), (0.39, -0.04, z(1.0)), 0.05, SUIT, 3)
    s.bar(bm, tags, (-shoulder, 0.01, z(1.43)), (-shoulder - 0.06, -0.02, z(0.85)), 0.05, SUIT, 3)
    box(bm, tags, (-0.085, -0.095, z(1.47)), (0.085, 0.095, z(1.67)), "skin")
    box(bm, tags, (-0.11, -0.12, z(1.66)), (0.11, 0.13, 1.80 * f), "snow")
    box(bm, tags, (-0.085, -0.125, z(1.63)), (0.085, -0.095, z(1.69)), "cab-glass")
    if female:
        box(bm, tags, (-0.035, 0.09, z(1.5)), (0.035, 0.13, z(1.64)), "hay")
    return bm, tags


def distant(name):
    """Two quads: the figure's front and back silhouette rectangle (orange), 10 cm apart."""
    bm, tags = bmesh.new(), {}
    h = HEIGHT[name]
    for y, flip in ((-0.05, False), (0.05, True)):
        vs = [bm.verts.new(p) for p in ((-0.24, y, 0.0), (0.24, y, 0.0), (0.24, y, h), (-0.24, y, h))]
        face = bm.faces.new(vs if not flip else list(reversed(vs)))
        tags[face] = SUIT
    bm.normal_update()
    for face in bm.faces:  # front quad faces -Y, back quad +Y
        if (face.calc_center_median().y < 0) != (face.normal.y < 0):
            face.normal_flip()
    return bm, tags


def skis(lod):
    """A pair of skis (1.65 m) standing on their tails at the left hand, tips bent forward, and two poles."""
    bm, tags = bmesh.new(), {}
    if lod == 1:  # the pair as one slab with a bent tip
        box(bm, tags, (0.365, -0.065, 0.0), (0.495, -0.015, 1.5), "chair-steel")
        k.hexa(bm, tags, [(0.365, -0.065, 1.5), (0.495, -0.065, 1.5), (0.495, -0.015, 1.5), (0.365, -0.015, 1.5),
                          (0.37, -0.11, 1.65), (0.49, -0.11, 1.65), (0.49, -0.08, 1.65), (0.37, -0.08, 1.65)],
               "chair-steel")
        return bm, tags
    for dy in (-0.015, 0.015):
        y = -0.04 + dy
        for x in (0.40, 0.46):
            box(bm, tags, (x - 0.035, y - 0.009, 0.0), (x + 0.035, y + 0.009, 1.5), "chair-steel")
            # bent tip, turned towards the front
            k.hexa(bm, tags, [(x - 0.035, y - 0.009, 1.5), (x + 0.035, y - 0.009, 1.5), (x + 0.035, y + 0.009, 1.5),
                              (x - 0.035, y + 0.009, 1.5), (x - 0.03, y - 0.07, 1.65), (x + 0.03, y - 0.07, 1.65),
                              (x + 0.03, y - 0.05, 1.65), (x - 0.03, y - 0.05, 1.65)], "chair-steel")
            if lod == 0:  # binding
                box(bm, tags, (x - 0.04, y - 0.03, 0.68), (x + 0.04, y + 0.03, 0.86), "rubber")
        if lod == 1:
            break
    if lod == 0:
        for x in (0.355, 0.505):  # poles leaning in the hand
            s.bar(bm, tags, (x, 0.02, 0.0), (0.39 + (x - 0.43) * 0.3, -0.04, 1.12), 0.009, "steel", 4)
            box(bm, tags, (x - 0.025, 0.0, 0.08), (x + 0.025, 0.04, 0.09), "rubber")  # basket
    return bm, tags


def board(lod):
    """A snowboard (1.50 m x 0.27 m) standing on its tail at the left hand, its top sheet facing the front."""
    bm, tags = bmesh.new(), {}
    cx, w, L, t = 0.5, 0.27, 1.5, 0.02
    seg = 4 if lod == 0 else 2
    out = []
    for i in range(seg + 1):          # rounded nose (top) and tail (bottom)
        a = math.pi * i / seg
        out.append((cx + w / 2 * math.cos(a), L - 0.12 + 0.12 * math.sin(a)))
    for i in range(seg + 1):
        a = math.pi + math.pi * i / seg
        out.append((cx + w / 2 * math.cos(a), 0.12 + 0.12 * math.sin(a)))
    s.prism_y(bm, tags, out, -0.06, -0.06 + t, "lift-yellow")
    f = -0.06
    box(bm, tags, (cx - 0.11, f - 0.004, 0.45), (cx + 0.11, f, 0.62), "signal-red")       # top sheet graphic
    if lod == 0:
        box(bm, tags, (cx - 0.11, f - 0.004, 0.88), (cx + 0.11, f, 1.05), "signal-red")
        for zc in (0.55, 0.95):                                                           # bindings at the back
            box(bm, tags, (cx - 0.1, f + t, zc - 0.07), (cx + 0.1, f + t + 0.08, zc + 0.07), "rubber")
    return bm, tags


def build():
    col = s.collection("Instructors")
    roots = {}
    for i, name in enumerate((MALE, FEMALE)):
        root = k.empty(name, col)
        for lod in (0, 1):
            s.finish(f"{name}_LOD{lod}", *body(name, lod), root, col)
        s.finish(f"{name}_LOD2", *distant(name), root, col)
        roots[name] = root
    for name, maker in ((SKIS, skis), (BOARD, board)):
        root = k.empty(name, col)
        for lod in (0, 1):
            s.finish(f"{name}_LOD{lod}", *maker(lod), root, col)
        roots[name] = root
    return roots, col


def report(roots):
    lines, ok = [], True
    for name in (MALE, FEMALE):
        lo, hi = s.bounds(s.lod_objects(roots[name], 0))
        height = hi[2] - lo[2]
        lo_h, hi_h = RANGE[name]
        stripe = (STRIPE_Z[1] - STRIPE_Z[0]) * HEIGHT[name] / 1.80
        for prop in (SKIS, BOARD):
            t0 = s.tris(s.lod_objects(roots[name], 0) + s.lod_objects(roots[prop], 0))
            t1 = s.tris(s.lod_objects(roots[name], 1) + s.lod_objects(roots[prop], 1))
            t2 = s.tris(s.lod_objects(roots[name], 2))
            good = lo_h <= height <= hi_h and t0 <= BUDGET and t1 <= 0.3 * t0 and t2 <= 4 and 0.08 <= stripe <= 0.12
            ok &= good
            lines.append(f"{name[11:]:6s} + {prop[11:]:5s}  height {height:.2f} m ({lo_h}-{hi_h})  waist stripe {stripe * 100:.1f} cm"
                         f"  tris LOD0 {t0} / {BUDGET}  LOD1 {t1} ({t1 / t0:.0%} of LOD0, max 30%)  LOD2 {t2} (2 quads)"
                         f"  {'ok' if good else 'OVER'}")
    for prop in (SKIS, BOARD):
        lo, hi = s.bounds(s.lod_objects(roots[prop], 0))
        lines.append(f"{prop:17s} {hi[2] - lo[2]:.2f} m tall  tris LOD0 {s.tris(s.lod_objects(roots[prop], 0))}"
                     f"  LOD1 {s.tris(s.lod_objects(roots[prop], 1))}")
    mats = s.materials([o for r in roots.values() for o in r.children])
    lines.append(f"materials {mats}")
    lines.append("ALL OK" if ok else "SOME OVER")
    return "\n".join(lines)


def render_reviews(roots, col):
    """All four variants in a row (male skis, female board, female skis, male board: the presenter's order)."""
    k.review_stage(size=60.0)
    bpy.context.scene.eevee.taa_render_samples = 16
    review = s.collection("InstructorReview")
    variants = [(MALE, SKIS), (FEMALE, BOARD), (FEMALE, SKIS), (MALE, BOARD)]
    for o in col.objects:
        if o.type == "MESH":
            o.hide_render = True
    for lod, y0 in ((0, 0.0), (1, 3.0)):
        for i, (b, p) in enumerate(variants):
            for src in (f"{b}_LOD{lod}", f"{p}_LOD{lod}"):
                o = bpy.data.objects.new(f"{src}_review_{i}", bpy.data.objects[src].data)
                o.location = (i * 1.3 - 1.95, y0, 0.0)
                review.objects.link(o)
    out = [k.render_review(os.path.join(HERE, "instructors_review.png"), (-2.2, -6.5, 2.2), (0.0, 1.0, 0.95), lens=40,
                           resolution=(1800, 1000))]
    out.append(k.render_review(os.path.join(HERE, "instructors_front.png"), (0.0, -5.5, 1.1), (0.0, 0.0, 0.9), lens=50,
                               resolution=(1800, 900)))
    for o in list(review.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(review)
    for o in col.objects:
        if o.type == "MESH":
            o.hide_render = False
    return out


def main():
    a = s.args()
    s.reset_scene()
    roots, col = build()
    for i, root in enumerate(roots.values()):
        root.location = (i * 1.5, 8.0, 0.0)
    rep = report(roots)
    with open(os.path.join(HERE, "instructors_report.txt"), "w", newline="\n") as fh:
        fh.write(rep + "\n")
    print("REPORT\n" + rep)
    if "--no-render" not in a:
        print("RENDERS", render_reviews(roots, col))
    if "--no-export" not in a:
        print("EXPORT", [s.export(n, turn=True) for n in roots])
    s.show(col, 0)
    s.save(BLEND)


main()
