"""Rewrites MogulPalette.png from mogul_blender.COLOURS and checks that no existing swatch moved or changed.

Headless:  blender -b --factory-startup --python art/blender/write_palette.py
Every cell that was a swatch before must keep its colour (existing models keep their UVs); new swatches are only
appended to SWATCHES, so they land in cells that were unused (magenta) before.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402

import mogul_blender as mb  # noqa: E402


def read_cells(path):
    img = bpy.data.images.load(path, check_existing=False)
    w = img.size[0]
    px = list(img.pixels)
    cells = []
    for i in range(mb.CELLS * mb.CELLS):
        col, row = i % mb.CELLS, i // mb.CELLS
        x, y = col * 32 + 16, row * 32 + 16
        k = (y * w + x) * 4
        cells.append("".join(f"{round(c * 255):02x}" for c in px[k:k + 3]))
    bpy.data.images.remove(img)
    return cells


before = read_cells(mb.PALETTE_PNG)
mb.write_palette()
after = read_cells(mb.PALETTE_PNG)
problems = []
for i, (b, a) in enumerate(zip(before, after)):
    if b != mb.UNUSED and b != a:
        problems.append(f"cell {i}: {b} -> {a}")
for i, name in enumerate(mb.SWATCHES):
    if after[i] != mb.COLOURS[name]:
        problems.append(f"cell {i} {name}: {after[i]} != {mb.COLOURS[name]}")
added = [f"{i}:{mb.SWATCHES[i]}={after[i]}" for i in range(len(mb.SWATCHES)) if before[i] == mb.UNUSED]
print("PALETTE added", added)
print("PALETTE", "OK" if not problems else "PROBLEMS " + "; ".join(problems))
