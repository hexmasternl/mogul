"""Review renders for the detailed nature (game-art-detail-nature task 7.1), called by build_nature.py --review.

A lean §8.10 set: one model per kind, run through review_kit.review (game camera at its distances with the
true-pixel crop, close views bare and Heavy, LOD views, night) into art/blender/nature/review/<model>/.
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

import review_kit  # noqa: E402

# One representative per kind keeps the render time reasonable; the others share their recipe.
REVIEWED = {
    "trees": ("Spruce_A", "Pine_B", "Larch_A"),
    "rocks": ("Boulder_A", "Outcrop_B"),
    "cover": ("Shrub_Pine", "Log_A"),
}


def review(label, names, element):
    """Renders the review set for the representatives of `label` that were built (`names`)."""
    for name in REVIEWED.get(label, ()):
        if name not in names:
            continue
        out = review_kit.review(name, element(name), folder=os.path.join(HERE, "review", name), glow=False)
        print("[mogul] review", name, len(out), "renders")
