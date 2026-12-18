"""Headless check of mogul_blender.BUDGETS and triangle_report (game-art-detail-foundation 1.6).

    blender --background --factory-startup --python art/blender/test/verify_budgets.py

One model within its budget and one over it: the report lists every object per LOD, snow caps included, and
flags only the over-budget level with its excess.
"""
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))

import mogul_blender as mb  # noqa: E402
import detail_kit as dk  # noqa: E402

failures = []


def check(cond, msg):
    print(("ok   " if cond else "FAIL ") + msg)
    if not cond:
        failures.append(msg)


def model(name, boxes0, boxes1, cap=True):
    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    for lod, boxes in ((0, boxes0), (1, boxes1)):
        bm = dk.new_bmesh()
        for i in range(boxes):
            dk.gbox(bm, (i * 2, 0, 0), (i * 2 + 1, 1, 1), ("timber", "plain"), step=None)  # 12 triangles each
        dk.to_object(bm, f"{name}_LOD{lod}", root)
        if cap:
            bm = dk.new_bmesh()
            dk.gbox(bm, (0, 0, 1), (1, 1, 1.2), ("snow", "snow"), step=None)
            dk.to_object(bm, f"{name}_SnowCap_LOD{lod}", root)
    return root


# tow-carrier: LOD0 200, LOD1 60 (30 %)
inside = model("Inside", 15, 4)                     # 180 + 12 = 192 / 200; 48 + 12 = 60 / 60
text, over = mb.triangle_report(inside, "tow-carrier")
check(over == [], f"inside: nothing flagged ({over})")
check("Inside_SnowCap_LOD0" in text and "within budget" in text, "inside: caps listed, within budget")
big = model("Over", 20, 4)                          # 240 + 12 = 252 / 200 -> 52 over; LOD1 60 / 60
text, over = mb.triangle_report(big, "tow-carrier")
check(over == [(0, 252, 200, 52)], f"over: LOD0 flagged with the excess ({over})")
check("OVER BUDGET by 52" in text, "over: the text flags the excess")
check(mb.lod_budget("hotel-large", 1) == 50000 and mb.lod_budget("visitor", 1) == 900
      and mb.lod_budget("apartment-medium", 1) == 3600, "LOD1 budgets: hotel 25 %, visitor explicit, default 30 %")
check(all(b["lod0"] > 0 for b in mb.BUDGETS.values()), f"{len(mb.BUDGETS)} budgets")
print("RESULT", "FAIL" if failures else "OK", len(failures))
sys.exit(1 if failures else 0)
