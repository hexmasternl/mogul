"""Review sheet for the terrace party clips (game-play-food-drink-catalogue-expansion 6.3).

    blender -b art/blender/characters/visitors/visitors.blend --factory-startup \
        --python art/blender/characters/visitors/render_party_poses.py
Writes visitors_poses_party.png: Party_Dance and Party_Drink at four frames, a woman and a man.
"""
import os
import sys

from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
import animate_visitors as a  # noqa: E402
import visitor_kit as v  # noqa: E402

items, snaps = [], []
chars = ["Visitor_Female_Ski_02", "Visitor_Male_Snowboard_01"]
cols = [("Party_Dance", f) for f in (0, 15, 30, 45)] + [("Party_Drink", f) for f in (0, 18, 36, 48)]
for row, ch in enumerate(chars):
    for col, (clip, f) in enumerate(cols):
        off = Vector(((col - (len(cols) - 1) / 2) * 1.6, row * 3.2, row * 2.4))
        for o in a.snapshot(ch, clip, f, Matrix.Translation(off)):
            snaps.append(o)
            items.append((o, (0, 0, 0)))
print("RENDER", v.review_render(items, os.path.join(HERE, "visitors_poses_party.png"), (-6.0, -18.0, 7.5), (0, 1.6, 2.2),
                                resolution=(2000, 1100), ortho=12.5))
a.cleanup(snaps)
