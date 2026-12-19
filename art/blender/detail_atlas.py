"""The shared detail atlas (game-art-detail-foundation design D3; look-and-feel §4.2, §8.3).

Bakes the detail kinds of mogul_blender.DETAIL_KINDS into two 2048 x 2048 sheets of 4 x 4 cells of 512 px:

    DetailAtlas.png         R = greyscale tint (multiplied with the palette colour), G = smoothness, B = 0, A = 1
    DetailAtlasNormal.png   tangent-space normal from the kind's height (OpenGL: +X along u, +Y along v)
    DetailKinds.json        the kind table: index, name, tile size (u, v) in metres, smoothness, metallic

Cell i (the kind with index i, the texture-array slice i) sits at column i % 4, row i // 4 counted from the top,
which is the slice order of Unity's 2D-array import of a 4 x 4 sheet. A cell covers one tile of its kind: a whole
number of pattern periods (`tile` in DETAIL_KINDS, e.g. 12 boards of 16 cm = 1.92 m), its noise is periodic over
the tile (value noise on a wrapping lattice, Voronoi on a wrapping point grid) and the normal is taken with wrapping
differences, so each slice tiles without a seam. Cells 14-15 are reserved and hold `plain`.

Run headless:  blender --background --factory-startup --python art/blender/detail_atlas.py
"""
import json
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mogul_blender as mb  # noqa: E402

CELL = 512
GRID = 4
SHEET = CELL * GRID
TEXTURES = os.path.join(mb.REPO, "game", "Assets", "Mogul", "Content", "Textures")
REVIEW = os.path.join(mb.REPO, "art", "blender", "review", "detail_atlas_tiled.png")
TINT_PNG, NORMAL_PNG, KINDS_JSON = "DetailAtlas.png", "DetailAtlasNormal.png", "DetailKinds.json"
SEED = 20261218
RELIEF = {"planks_h": 0.25, "planks_v": 0.25, "louvre": 0.5, "plaster": 0.18, "shingle": 0.45, "logends": 0.5,
          "snow": 0.35, "fabric": 0.1, "concrete": 0.15, "ladder": 0.6, "asphalt": 0.1}
NORMAL_GAIN = 4.0  # slope per unit of height change per pixel, times the kind's relief


# --- periodic primitives ------------------------------------------------------------------------------------------


def _coords(n=CELL):
    """Pixel centres in [0, 1) of the tile, u along columns and v along rows (row 0 = v 0, the bottom)."""
    t = (np.arange(n) + 0.5) / n
    return np.meshgrid(t, t)  # u[j, i], v[j, i]


def value_noise(rng, periods_u, periods_v, octaves=1, gain=0.5):
    """Fractal value noise over the tile, periodic: `periods` lattice cells across the tile per octave 0. Normalised
    to about 0..1 (mean 0.5, +-2 sigma)."""
    u, v = _coords()
    total = np.zeros_like(u)
    amp = 1.0
    for o in range(octaves):
        pu, pv = periods_u * 2 ** o, periods_v * 2 ** o
        lat = rng.random((pv, pu))
        x, y = u * pu, v * pv
        ix, iy = np.floor(x).astype(int), np.floor(y).astype(int)
        fx, fy = x - ix, y - iy
        sx, sy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
        x0, x1, y0, y1 = ix % pu, (ix + 1) % pu, iy % pv, (iy + 1) % pv
        a = lat[y0, x0] * (1 - sx) + lat[y0, x1] * sx
        b = lat[y1, x0] * (1 - sx) + lat[y1, x1] * sx
        total += amp * (a * (1 - sy) + b * sy)
        amp *= gain
    total = (total - total.mean()) / (4.0 * total.std() + 1e-9) + 0.5
    return np.clip(total, 0.0, 1.0)


def voronoi_edge(rng, cells):
    """Distance to the nearest Voronoi edge in cell units ((F2 - F1) / 2) of a wrapping jittered grid."""
    u, v = _coords()
    x, y = u * cells, v * cells
    ix, iy = np.floor(x).astype(int), np.floor(y).astype(int)
    jitter = rng.random((cells, cells, 2))
    f1 = np.full_like(x, 9.0)
    f2 = np.full_like(x, 9.0)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            cx, cy = ix + dx, iy + dy
            j = jitter[cy % cells, cx % cells]
            d = np.hypot(cx + j[..., 0] - x, cy + j[..., 1] - y)
            f2 = np.where(d < f1, f1, np.minimum(f2, d))
            f1 = np.minimum(f1, d)
    return (f2 - f1) / 2.0


def blur(a, passes=2):
    """A wrapping 3 x 3 box blur."""
    for _ in range(passes):
        a = sum(np.roll(np.roll(a, dy, 0), dx, 1) for dy in (-1, 0, 1) for dx in (-1, 0, 1)) / 9.0
    return a


def normal_from_height(h, relief):
    """Tangent-space normal (x along u, y along v, z out) from a wrapping height field, as 0..1 colours."""
    k = relief * NORMAL_GAIN
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2.0
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / 2.0
    n = np.stack([-k * dx, -k * dy, np.ones_like(h)], axis=-1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return n * 0.5 + 0.5


# --- the kinds (§8.3) ---------------------------------------------------------------------------------------------


def _boards(rng, along_u, count, groove=0.07):
    """Boards across the tile: `count` boards, a groove of 7 % of a board (tint 0.55 x), each board +-10 %
    brightness, a wood grain along the board. `along_u` True: the boards run along u (planks_h)."""
    u, v = _coords()
    across = v if along_u else u
    board = np.floor(across * count).astype(int) % count
    frac = across * count - np.floor(across * count)
    shade = 1.0 + (rng.random(count) - 0.5) * 0.2
    grain = value_noise(rng, 3, 64, octaves=3) if along_u else value_noise(rng, 64, 3, octaves=3)
    is_groove = frac < groove
    tint = shade[board] * (1.0 + (grain - 0.5) * 0.12) * np.where(is_groove, 0.55, 1.0)
    height = blur(np.where(is_groove, 0.0, 1.0), 1)
    return tint, height, is_groove


def pattern(kind, rng):
    """(tint, height, rough) arrays of one cell; height None means no relief, rough a multiplier field or None."""
    row = {k[0]: k for k in mb.DETAIL_KINDS}.get(kind)
    tile_u, tile_v = (row[2], row[3]) if row else (2.0, 2.0)
    u, v = _coords()
    if kind == "planks_h":
        tint, h, groove = _boards(rng, True, round(tile_v / 0.16))
        return tint, h, np.where(groove, 1.15, 1.0)
    if kind == "planks_v":
        tint, h, groove = _boards(rng, False, round(tile_u / 0.20))
        return tint, h, np.where(groove, 1.15, 1.0)
    if kind == "louvre":
        slats = round(tile_v / 0.055)
        frac = v * slats - np.floor(v * slats)
        gap = frac < 0.3
        return np.where(gap, 0.55, 1.0) * (0.98 + 0.04 * value_noise(rng, 8, 8)), blur(np.where(gap, 0.0, 1.0), 1), None
    if kind == "plaster":
        n = value_noise(rng, round(22 * tile_u), round(22 * tile_v), octaves=4)
        return 0.92 + (n - 0.5) * 0.24, n, None
    if kind == "shingle":
        rows, per_row = round(tile_v / 0.26), round(tile_u / 0.40)
        y = v * rows
        r = np.floor(y).astype(int)
        fy = y - r
        x = u * per_row + 0.5 * (r % 2)
        c = np.floor(x).astype(int) % per_row
        fx = x - np.floor(x)
        mortar_u = 0.012 / 0.40
        mortar_v = 0.012 / 0.26
        mortar = (fx < mortar_u) | (fy < mortar_v)
        shade = 0.86 + rng.random((rows, per_row)) * 0.18           # 0.86-1.04 per shingle
        row_shade = 0.86 + 0.16 * fy                                  # darker at the row's lower edge
        tint = np.where(mortar, 0.5, shade[r % rows, c] * row_shade)
        tint *= 1.0 + (value_noise(rng, 40, 40, octaves=2) - 0.5) * 0.06
        height = np.where(mortar, 0.0, 1.0 - 0.5 * fy)                # each row overlaps the one below
        return tint, blur(height, 1), np.where(mortar, 1.2, 1.0)
    if kind == "logends":
        edge = voronoi_edge(rng, round(7 * tile_u))
        core = np.minimum(edge * 8.0, 1.0)
        rings = 1.0 + 0.05 * np.sin(edge * 60.0)
        return (0.4 + 0.6 * core) * rings, core, None
    if kind == "metal":
        n = value_noise(rng, round(8 * tile_u), round(8 * tile_v), octaves=2)
        return 0.96 + (n - 0.5) * 0.16, None, None
    if kind == "glass":
        periods = round(tile_v / 1.3)
        return 0.65 + 0.35 * (v * periods - np.floor(v * periods)), None, None
    if kind == "snow":
        n = value_noise(rng, round(1.2 * tile_u), round(1.2 * tile_v), octaves=3)
        return 1.0 + (n - 0.5) * 0.16, n, None
    if kind == "fabric":
        weave = round(tile_u / 0.01)
        w = 0.5 + 0.5 * np.sin(2 * np.pi * u * weave) * np.sin(2 * np.pi * v * weave)
        return 0.95 + (w - 0.5) * 0.06 + (value_noise(rng, 25, 25) - 0.5) * 0.04, w, None
    if kind == "concrete":
        n = value_noise(rng, round(14 * tile_u), round(14 * tile_v), octaves=4)
        pores = value_noise(rng, round(60 * tile_u), round(60 * tile_v)) > 0.85
        joints = round(tile_v / 0.5)
        joint = (v * joints - np.floor(v * joints)) < 0.02
        tint = (0.94 + (n - 0.5) * 0.2) * np.where(joint, 0.8, 1.0) * np.where(pores, 0.88, 1.0)
        return tint, np.where(joint | pores, 0.0, 0.5 + 0.5 * n), np.where(joint, 1.1, 1.0)
    if kind == "asphalt":
        # fine aggregate (scale 40, tint 0.9 +- 0.1) with sparse light chips; slightly rougher on the chips
        n = value_noise(rng, round(40 * tile_u), round(40 * tile_v), octaves=3)
        chips = value_noise(rng, round(90 * tile_u), round(90 * tile_v)) > 0.8
        tint = 0.9 + (n - 0.5) * 0.2 + np.where(chips, 0.12, 0.0)
        return tint, np.where(chips, 1.0, 0.4 * n), np.where(chips, 1.05, 1.0)
    if kind == "ladder":
        # rails at u 0.25 / 0.75 of the tile (x = +-0.1 m on a mast), rungs between them every 30 cm along v
        rail = (np.abs(u - 0.25) < 0.04) | (np.abs(u - 0.75) < 0.04)
        between = np.abs(u - 0.5) > 0.25
        rungs = round(tile_v / 0.3)
        rung = between & ((v * rungs - np.floor(v * rungs)) < 0.1)
        bar = rail | rung
        return np.where(bar, 0.45, 1.0) * (0.98 + 0.04 * value_noise(rng, 4, 6)), blur(np.where(bar, 1.0, 0.0), 1), \
            np.where(bar, 0.9, 1.0)
    n = value_noise(rng, round(10 * tile_u), round(10 * tile_v), octaves=2)   # plain
    return 0.96 + (n - 0.5) * 0.16, None, None


def kind_table():
    """The 16 entries of the kind table; slices without a kind are `plain` (reserved)."""
    kinds = {k[1]: k for k in mb.DETAIL_KINDS}
    plain = kinds[0]
    table = []
    for i in range(mb.DETAIL_SLICES):
        name, _, tu, tv, rough, metal = kinds.get(i, (f"reserved{i}",) + plain[1:])
        table.append({"index": i, "name": name, "pattern": name if i in kinds else "plain", "tileU": tu, "tileV": tv,
                      "smoothness": round(1.0 - rough, 3), "metallic": metal})
    return table


def bake_cells():
    """{index: (tint+smoothness RGBA cell, normal RGBA cell)}, rows from v = 0 (bottom) up."""
    cells = {}
    for entry in kind_table():
        rng = np.random.default_rng(SEED + entry["index"] if entry["pattern"] != "plain" else SEED)
        tint, height, rough = pattern(entry["pattern"], rng)
        smooth = np.full_like(tint, entry["smoothness"])
        if rough is not None:
            smooth = np.clip(1.0 - (1.0 - smooth) * rough, 0.0, 1.0)
        rgba = np.stack([np.clip(tint, 0, 1), smooth, np.zeros_like(tint), np.ones_like(tint)], axis=-1)
        if height is None:
            nrm = np.zeros(tint.shape + (3,))
            nrm[...] = (0.5, 0.5, 1.0)
        else:
            nrm = normal_from_height(height, RELIEF.get(entry["pattern"], 0.2))
        nrm = np.concatenate([nrm, np.ones(tint.shape + (1,))], axis=-1)
        cells[entry["index"]] = (rgba, nrm)
    return cells


def sheet(cells, which):
    """The 2048 x 2048 sheet, rows top-down: cell i at column i % 4, row i // 4 from the top."""
    out = np.zeros((SHEET, SHEET, 4))
    for i, pair in cells.items():
        r, c = i // GRID, i % GRID
        out[r * CELL:(r + 1) * CELL, c * CELL:(c + 1) * CELL] = np.flipud(pair[which])
    return out


def save_png(top_down, path):
    """Writes a top-down RGBA float array as an 8-bit PNG without colour conversion."""
    import bpy
    h, w = top_down.shape[:2]
    name = "MogulAtlasOut"
    img = bpy.data.images.get(name)
    if img is not None:
        bpy.data.images.remove(img)
    img = bpy.data.images.new(name, w, h, alpha=True)
    img.colorspace_settings.name = "Non-Color"
    img.pixels.foreach_set(np.ascontiguousarray(np.flipud(top_down), dtype=np.float32).ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)
    return path


def seam_report(cells):
    """Per cell and channel: the difference across the wrap line against the largest difference between any two
    neighbouring interior lines (pattern edges included). A ratio above 1.05 means a visible seam."""
    rows = []
    for i, (rgba, nrm) in cells.items():
        for label, a in (("tint", rgba[..., 0]), ("normal", nrm[..., :3])):
            worst = 0.0
            for axis in (0, 1):
                d = np.abs(np.diff(a, axis=axis))
                interior = d.mean(axis=tuple(k for k in range(d.ndim) if k != axis)).max()
                first = np.take(a, 0, axis=axis)
                last = np.take(a, -1, axis=axis)
                wrap = np.abs(first - last).mean()
                worst = max(worst, wrap / (interior + 1e-6) if interior > 1e-6 else (0.0 if wrap < 1e-6 else 99.0))
            rows.append((i, label, worst))
    return rows


def review_image(cells, path=REVIEW):
    """Each cell lit by a fixed light and tiled 3 x 3; the middle 1024 px (all four seams of the centre tile)
    halved to 512 px, 4 x 4 kinds on one 2048 x 2048 sheet."""
    light = np.array([-0.4, 0.5, 0.77])
    light /= np.linalg.norm(light)
    out = np.ones((SHEET, SHEET, 4))
    for i, (rgba, nrm) in cells.items():
        n = nrm[..., :3] * 2.0 - 1.0
        shade = np.clip(n @ light, 0, 1) / light[2]
        grey = np.clip(rgba[..., 0] * (0.35 + 0.65 * shade), 0, 1)
        tiled = np.tile(grey, (3, 3))[CELL // 2:CELL // 2 + 2 * CELL, CELL // 2:CELL // 2 + 2 * CELL]
        half = tiled.reshape(CELL, 2, CELL, 2).mean(axis=(1, 3))
        r, c = i // GRID, i % GRID
        block = np.flipud(half)
        out[r * CELL:(r + 1) * CELL, c * CELL:(c + 1) * CELL, :3] = block[..., None]
    os.makedirs(os.path.dirname(path), exist_ok=True)
    return save_png(out, path)


def build(folder=TEXTURES, review=REVIEW):
    """Bakes the sheets and the kind table into `folder` and the tiled review image; returns the seam report."""
    cells = bake_cells()
    os.makedirs(folder, exist_ok=True)
    save_png(sheet(cells, 0), os.path.join(folder, TINT_PNG))
    save_png(sheet(cells, 1), os.path.join(folder, NORMAL_PNG))
    with open(os.path.join(folder, KINDS_JSON), "w", encoding="utf-8") as fh:
        json.dump({"slices": mb.DETAIL_SLICES, "cellSize": CELL, "kinds": kind_table()}, fh, indent=2)
        fh.write("\n")
    if review:
        review_image(cells, review)
    rows = seam_report(cells)
    for i, label, ratio in rows:
        print(f"[mogul] atlas cell {i:2d} {kind_table()[i]['name']:<10} {label:<6} seam ratio {ratio:.2f}"
              f"{'  SEAM' if ratio > 1.05 else ''}")
    return rows


if __name__ == "__main__":
    build()
