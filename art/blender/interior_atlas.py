"""The interior sheet behind lit windows (game-art-detail-night-look design D2, look-and-feel §6.1).

    blender --background --factory-startup --python art/blender/interior_atlas.py

Writes game/Assets/Mogul/Content/Textures/InteriorAtlas.png: 512 x 512, 8 cells in a 4 x 2 grid (each 128 wide,
256 tall, like a window pane). The shader multiplies a cell with the window's warm colour, so the sheet is greyscale
with a little tint, mean about 0.8 (a lit window keeps about its old brightness):

    row 0 (top)     rooms: 0 curtains half drawn, 1 ceiling lamp over a table, 2 back wall with a picture,
                    3 shelf with a lamp
    row 1 (bottom)  busy:  4 bar counter with bottles, 5 people's silhouettes, 6 crowded table, 7 dance floor with
                    coloured spots (dancings only)

Cell (col, row) covers u in [col / 4, (col + 1) / 4] and v in [1 - (row + 1) / 2, 1 - row / 2] (v up).
Reproducible: numpy only, no randomness beyond a fixed seed. Runs in Blender's Python or any Python with numpy.
"""
import os
import struct
import zlib

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "game", "Assets", "Mogul", "Content", "Textures", "InteriorAtlas.png")
SIZE, CW, CH = 512, 128, 256
WALL = np.array([1.0, 0.97, 0.92])
rng = np.random.default_rng(1964)


def grid():
    y, x = np.mgrid[0:CH, 0:CW]
    return x / (CW - 1.0), 1.0 - y / (CH - 1.0)    # u right, v up


def blob(u, v, cu, cv, ru, rv):
    """1 inside an ellipse with a soft edge."""
    d = ((u - cu) / ru) ** 2 + ((v - cv) / rv) ** 2
    return np.clip((1.0 - d) * 4.0, 0.0, 1.0)


def box(u, v, u0, u1, v0, v1, soft=0.01):
    a = np.clip((u - u0) / soft, 0, 1) * np.clip((u1 - u) / soft, 0, 1)
    b = np.clip((v - v0) / soft, 0, 1) * np.clip((v1 - v) / soft, 0, 1)
    return a * b


def mix(img, mask, colour):
    return img * (1 - mask[..., None]) + np.asarray(colour)[None, None, :] * mask[..., None]


def base(u, v, top=0.95, bottom=0.72):
    """A lit back wall, brighter towards the ceiling, with a darker floor band."""
    g = bottom + (top - bottom) * v
    img = g[..., None] * WALL[None, None, :]
    return mix(img, box(u, v, -1, 2, -1, 0.14, 0.03), (0.6, 0.55, 0.5))


def person(u, v, cu, cv, s, tone=0.3):
    head = blob(u, v, cu, cv + 0.11 * s, 0.09 * s, 0.045 * s)
    body = blob(u, v, cu, cv - 0.05 * s, 0.2 * s, 0.13 * s) * (v < cv + 0.06 * s)
    return np.maximum(head, body), tone


def cell_curtains(u, v):
    img = base(u, v)
    for side in (0, 1):
        w = 0.3
        u0, u1 = (0.0, w) if side == 0 else (1 - w, 1.0)
        folds = 0.62 + 0.08 * np.sin((u - u0) / w * np.pi * 5)
        m = box(u, v, u0, u1, 0.0, 1.0, 0.02)
        img = mix(img, m, (0.0, 0.0, 0.0)) + (m * folds)[..., None] * np.array([0.95, 0.85, 0.75])[None, None, :]
    return img


def cell_lamp(u, v):
    img = base(u, v, 0.85, 0.65)
    glow = np.exp(-(((u - 0.5) / 0.35) ** 2 + ((v - 0.88) / 0.25) ** 2))
    img = img + (0.35 * glow)[..., None]
    img = mix(img, box(u, v, 0.47, 0.53, 0.9, 1.0), (0.35, 0.3, 0.25))            # cord
    img = mix(img, blob(u, v, 0.5, 0.86, 0.16, 0.035), (1.0, 0.96, 0.85))         # shade
    img = mix(img, box(u, v, 0.12, 0.88, 0.32, 0.36), (0.42, 0.33, 0.25))         # table top
    for leg in (0.18, 0.82):
        img = mix(img, box(u, v, leg - 0.025, leg + 0.025, 0.12, 0.33), (0.4, 0.32, 0.25))
    return img


def cell_picture(u, v):
    img = base(u, v)
    img = mix(img, box(u, v, 0.22, 0.78, 0.5, 0.78), (0.45, 0.38, 0.3))           # frame
    img = mix(img, box(u, v, 0.27, 0.73, 0.54, 0.74), (0.62, 0.7, 0.78))          # a mountain picture
    hill = (v < 0.54 + 0.12 * (1 - np.abs(u - 0.5) / 0.23)) & (v > 0.54)
    img = mix(img, box(u, v, 0.27, 0.73, 0.54, 0.74) * hill, (0.9, 0.92, 0.95))
    img = mix(img, box(u, v, 0.05, 0.6, 0.14, 0.3), (0.5, 0.42, 0.42))            # sofa back
    return img


def cell_shelf(u, v):
    img = base(u, v, 0.9, 0.7)
    for z in (0.35, 0.55, 0.75):
        img = mix(img, box(u, v, 0.05, 0.62, z, z + 0.018), (0.4, 0.32, 0.25))
        for i in range(5):
            bu = 0.08 + i * 0.1 + rng.uniform(-0.01, 0.01)
            img = mix(img, box(u, v, bu, bu + 0.06, z + 0.018, z + 0.018 + rng.uniform(0.07, 0.12)),
                      rng.choice([(0.55, 0.35, 0.3), (0.35, 0.42, 0.5), (0.6, 0.55, 0.4), (0.45, 0.45, 0.45)]))
    glow = np.exp(-(((u - 0.82) / 0.2) ** 2 + ((v - 0.55) / 0.18) ** 2))
    img = img + (0.3 * glow)[..., None]
    img = mix(img, blob(u, v, 0.82, 0.58, 0.09, 0.03), (1.0, 0.95, 0.82))         # table lamp shade
    img = mix(img, box(u, v, 0.81, 0.83, 0.36, 0.56), (0.35, 0.3, 0.25))
    return img


def cell_bar(u, v):
    img = base(u, v, 0.95, 0.78)
    for z in (0.62, 0.78):
        img = mix(img, box(u, v, 0.0, 1.0, z, z + 0.015), (0.45, 0.35, 0.28))
        for i in range(9):
            bu = 0.04 + i * 0.105
            img = mix(img, box(u, v, bu, bu + 0.04, z + 0.015, z + 0.015 + 0.08 + 0.02 * (i % 3)),
                      [(0.5, 0.75, 0.55), (0.85, 0.6, 0.35), (0.6, 0.55, 0.8)][i % 3])
    img = mix(img, box(u, v, 0.0, 1.0, 0.12, 0.38), (0.42, 0.3, 0.22))            # counter
    img = mix(img, box(u, v, 0.0, 1.0, 0.36, 0.4), (0.6, 0.48, 0.35))
    m, t = person(u, v, 0.65, 0.48, 1.0)
    return mix(img, m * (v > 0.38), (t, t * 0.95, t * 0.9))


def cell_people(u, v):
    img = base(u, v, 1.0, 0.8)
    for cu, cv, s, t in ((0.22, 0.42, 1.1, 0.32), (0.62, 0.5, 0.9, 0.4), (0.85, 0.36, 1.2, 0.28),
                         (0.42, 0.3, 1.3, 0.25)):
        m, _ = person(u, v, cu, cv, s)
        img = mix(img, m, (t, t * 0.95, t * 0.92))
    return img


def cell_table(u, v):
    img = base(u, v, 0.95, 0.75)
    glow = np.exp(-(((u - 0.5) / 0.4) ** 2 + ((v - 0.75) / 0.3) ** 2))
    img = img + (0.2 * glow)[..., None]
    for cu, s in ((0.18, 0.9), (0.5, 1.0), (0.82, 0.9)):
        m, t = person(u, v, cu, 0.42, s)
        img = mix(img, m, (t, t * 0.95, t * 0.9))
    img = mix(img, box(u, v, 0.02, 0.98, 0.26, 0.33), (0.5, 0.38, 0.28))          # table
    for cu in (0.3, 0.5, 0.7):
        img = mix(img, blob(u, v, cu, 0.345, 0.04, 0.018), (0.95, 0.9, 0.8))       # glasses, plates
    return img


def cell_dance(u, v):
    img = base(u, v, 0.7, 0.5)
    for cu, cv, colour in ((0.25, 0.75, (1.0, 0.45, 0.85)), (0.7, 0.6, (0.45, 0.9, 1.0)),
                           (0.45, 0.35, (1.0, 0.9, 0.4)), (0.85, 0.85, (0.6, 0.5, 1.0))):
        spot = np.exp(-(((u - cu) / 0.2) ** 2 + ((v - cv) / 0.12) ** 2))
        img = img + spot[..., None] * (np.asarray(colour)[None, None, :] * 0.6)
    for cu, cv, s in ((0.3, 0.35, 1.0), (0.72, 0.3, 1.1)):
        m, t = person(u, v, cu, cv, s)
        img = mix(img, m, (t, t, t))
    return img


CELLS = (cell_curtains, cell_lamp, cell_picture, cell_shelf, cell_bar, cell_people, cell_table, cell_dance)


def build():
    sheet = np.zeros((SIZE, SIZE, 3))
    u, v = grid()
    for i, fn in enumerate(CELLS):
        col, row = i % 4, i // 4
        sheet[row * CH:(row + 1) * CH, col * CW:(col + 1) * CW] = np.clip(fn(u, v), 0.0, 1.0)
    return sheet


def write_png(path, img):
    data = (np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8)
    raw = b"".join(b"\x00" + data[y].tobytes() for y in range(data.shape[0]))

    def chunk(tag, body):
        return struct.pack(">I", len(body)) + tag + body + struct.pack(">I", zlib.crc32(tag + body) & 0xFFFFFFFF)

    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", data.shape[1], data.shape[0], 8, 2, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")
    with open(path, "wb") as fh:
        fh.write(png)


if __name__ == "__main__":
    sheet = build()
    path = os.path.normpath(OUT)
    write_png(path, sheet)
    means = [round(float(sheet[(i // 4) * CH:(i // 4 + 1) * CH, (i % 4) * CW:(i % 4 + 1) * CW].mean()), 3)
             for i in range(8)]
    print(f"[mogul] interior atlas {path}: cell means {means}")
