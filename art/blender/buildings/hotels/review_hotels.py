"""The §8.10 review set of the hotels (game-art-detail-hotels task 3.3), from the kit built by build_hotels.

Headless, on the saved kit:
    blender -b art/blender/buildings/hotels/hotels.blend --factory-startup \
        --python art/blender/buildings/hotels/review_hotels.py -- [--only Regular_Straight,Luxurious_Angled]

Assembles a widest Medium hotel per (variant, shape) as the HotelAssembler does (Guest variants per floor from the
same hash, Heavy cap and banks as caps) under a review root turned so its front faces -Y (the review cameras' front),
and renders review_kit.review into art/blender/buildings/hotels/review/<Variant>_<Shape>/: the game camera at 40,
150 and 350 m with the true-pixel crops, close views front and back, bare and Heavy, the thumbnail and the night
renders at 21:00. The committed PNGs next to this file are the renders of the old kit (the "old" close views).
"""
import math
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
BLENDER = os.path.dirname(os.path.dirname(HERE))
for path in (BLENDER, os.path.dirname(HERE), HERE):
    if path not in sys.path:
        sys.path.insert(0, path)

import build_hotels as bh  # noqa: E402
import hotel_kit as k  # noqa: E402

CASES = {
    "Regular_Straight": ("Regular", False),
    "Luxurious_Angled": ("Luxurious", True),
    "Regular_Angled": ("Regular", True),
    "Luxurious_Straight": ("Luxurious", False),
}


def assemble_root(name, variant, angled, size="Medium", lod=0):
    """A review root with one assembled hotel; the Heavy pieces are named *_SnowCap_* so the review kit shows them
    only in the Heavy views."""
    bh.clear_review()
    col = bh.collection(bh.REVIEW)
    root = bpy.data.objects.new(name, None)
    col.objects.link(root)
    n = bh.WIDEST[size]
    placed = bh.assemble(variant, size, n, n, angled, lod=lod, heavy=True, name=name, parent=root)
    for o in placed:
        if "_SnowBank_" in o.name:
            o.name = o.name.replace("_SnowBank_", "_SnowCap_Bank_")
    root.rotation_euler = (0.0, 0.0, math.pi)      # front (+Y in the kit) to -Y for the review cameras
    bpy.context.view_layer.update()
    return root


def review_all(argv=()):
    import review_kit as rk
    argv = list(argv)
    only = argv[argv.index("--only") + 1].split(",") if "--only" in argv else ["Regular_Straight", "Luxurious_Angled"]
    bh.hide_kit(True)
    out = {}
    for case in only:
        variant, angled = CASES[case]
        root = assemble_root(f"Hotel_{case}", variant, angled)
        out[case] = rk.review(root, "hotel-large", area=os.path.join("buildings", "hotels"), model=case)
    bh.hide_kit(False)
    return out


if __name__ == "__main__":
    review_all(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
