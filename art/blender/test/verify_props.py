"""Bounding boxes of the detail kit props against look-and-feel §8.7 (game-art-detail-foundation 1.2).
Called by verify_detail_kit.py; returns a list of failure messages."""
import math

from mathutils import Vector

TOL = 0.03


def _bbox(bm, faces, swatch=None):
    ls = bm.faces.layers.int.get("mogul_swatch")
    import mogul_blender as mb
    pts = [v.co for f in faces if swatch is None or mb.SWATCHES[f[ls] - 1] == swatch for v in f.verts]
    lo = Vector([min(p[i] for p in pts) for i in range(3)])
    hi = Vector([max(p[i] for p in pts) for i in range(3)])
    return hi - lo, lo, hi


def run(dk):
    p = dk.props
    failures = []

    def expect(name, value, want, tol=TOL):
        ok = abs(value - want) <= tol
        print(f"{'ok  ' if ok else 'FAIL'} {name}: {value:.3f} (want {want:.3f} +- {tol})")
        if not ok:
            failures.append(f"{name}: {value:.3f} != {want:.3f}")

    def faces_of(result):
        return result[0] if isinstance(result, tuple) else result

    def fresh():
        return dk.new_bmesh()

    bm = fresh()
    size, lo, _ = _bbox(bm, p.ski_rack(bm, skis=False))
    expect("ski rack height", size.z, 1.10)
    bm = fresh()
    f = p.ski_rack(bm, pairs=3, pole_pairs=2)
    ski_faces = [x for x in f if dk.get_tag(bm, x)[0] in p.SKI_COLOURS]
    # every ski is a beam of 26 faces (no bevel: 6), measure the longest edge span of one ski
    one = ski_faces[:6]
    pts = [v.co for x in one for v in x.verts]
    expect("ski length", max((a - b).length for a in pts for b in pts), math.hypot(1.65, 0.08, 0.018), 0.02)
    expect("ski rack with skis stays under 1.65 m", min(_bbox(bm, f)[0].z, 1.65), _bbox(bm, f)[0].z, 0.0)
    bm = fresh()
    f = p.bench(bm)
    size, _, hi = _bbox(bm, f, "timber")
    seat_top = max(v.co.z for x in f if dk.get_tag(bm, x)[0] == "timber" for v in x.verts if v.co.y < -0.2)
    expect("bench seat height", seat_top, 0.43, 0.005)
    expect("bench length", size.x, 1.50, 0.005)
    bm = fresh()
    size, lo, _ = _bbox(bm, faces_of(p.firewood(bm)))
    expect("firewood height", size.z, 1.15, 0.02)
    expect("firewood on the ground", lo.z, 0.0, 0.001)
    bm = fresh()
    size, _, _ = _bbox(bm, p.wheelie_bins(bm, count=1))
    expect("wheelie bin width", size.x, 0.60, 0.02)
    expect("wheelie bin depth", size.y, 0.70, 0.02)
    expect("wheelie bin height", size.z, 1.00, 0.005)
    bm = fresh()
    size, _, _ = _bbox(bm, p.door_mat(bm))
    expect("door mat length", size.x, 0.80, 0.001)
    expect("door mat depth", size.y, 0.50, 0.001)
    bm = fresh()
    f = faces_of(p.flower_box(bm))
    size, _, _ = _bbox(bm, f, "timber")
    expect("flower box height", size.z, 0.22, 0.001)
    expect("flower box depth", size.y, 0.22, 0.001)
    sprig_faces = [x for x in f if dk.get_tag(bm, x)[0] == "pine"]
    expect("fir sprigs", len(sprig_faces) / 8, 6, 0)
    heights = [max(v.co.z for x in sprig_faces[i:i + 8] for v in x.verts) - min(v.co.z for x in sprig_faces[i:i + 8]
               for v in x.verts) for i in range(0, len(sprig_faces), 8)]
    expect("sprig height 16-22 cm", min(max(heights), 0.22) if min(heights) >= 0.16 else 0, max(heights), 0.0)
    bm = fresh()
    size, _, _ = _bbox(bm, p.house_number(bm))
    expect("house number width", size.x, 0.20, 0.001)
    bm = fresh()
    size, lo, _ = _bbox(bm, p.sledge(bm))
    expect("sledge stands on the ground", lo.z, 0.0, 0.001)
    # placement: turned 90 degrees and moved, a prop keeps its size
    bm = fresh()
    size, lo, _ = _bbox(bm, p.door_mat(bm, loc=(5, 3, 0), rot=math.pi / 2))
    expect("placed door mat along y", size.y, 0.80, 0.001)
    expect("placed door mat x", lo.x, 5 - 0.25, 0.001)
    # props are LOD0 only
    bm = fresh()
    expect("no props on LOD1", len(p.bench(bm, lod=1)), 0, 0)
    # every prop face is tagged
    bm = fresh()
    for fn in (p.ski_rack, p.bench, p.sledge, p.firewood, p.wheelie_bins, p.house_number, p.door_mat, p.flower_box):
        fn(bm)
    expect("untagged prop faces", len(dk.untagged_faces(bm)), 0, 0)
    return failures
