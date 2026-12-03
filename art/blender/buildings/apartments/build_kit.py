"""Lays out the apartment kit parts at real scale in the "Kit" collection for review (task 4.1).

Run inside Blender with art/blender and art/blender/buildings/apartments on sys.path:
    import build_kit; build_kit.build_kit(); print(build_kit.kit_report())
The parts are the same functions build_apartments.py assembles the 8 designs from; nothing here is exported.
"""
import bmesh
import bpy

import apartment_kit as k
import mogul_blender as mb

COLLECTION = "Kit"


def _part(name, fn, x, col):
    bm, tags = bmesh.new(), {}
    fn(bm, tags)
    obj = k.finish(f"Kit_{name}", bm, tags, None, col)
    obj.location = (x, -40.0, 0.0)
    return obj


def build_kit():
    col = bpy.data.collections.get(COLLECTION)
    if col is None:
        col = bpy.data.collections.new(COLLECTION)
        bpy.context.scene.collection.children.link(col)
    for o in list(col.objects):
        bpy.data.objects.remove(o, do_unlink=True)

    def wall_bay_window(bm, tags):
        k.box(bm, tags, (-1.5, 0, 0), (1.5, 0.3, 3.0), "timber")
        k.window(bm, tags, "front", 0.0, 0.0, 1.55)

    def wall_bay_door(bm, tags):
        k.box(bm, tags, (-1.5, 0, 0), (1.5, 0.3, 3.0), "plaster")
        k.door(bm, tags, "front", 0.0, 0.0, 0.3)

    def plinth_and_posts(bm, tags):
        k.level_shell(bm, tags, 3.0, 3.0, 0.0, "timber", plinth=True)

    def balcony_module(bm, tags):
        k.box(bm, tags, (-1.5, 0, 0), (1.5, 0.3, 4.0), "timber")
        seg = k.balcony(bm, tags, "front", 0.0, 0.0, 1.5, 2.0)
        k.snow_roll(bm, tags, seg, 0.14, 0.16)

    def roof_sample(bm, tags):
        k.box(bm, tags, (-2, -2, 0), (2, 2, 3), "timber")
        ridge = k.gable_roof(bm, tags, 0, 0, 4, 4, 3.0, "x")
        for a in (-2, 2):
            k.gable_wall(bm, tags, 0, 0, a, 4, 3.0, ridge, "x")
        k.rafter_ends(bm, tags, 4, 4, 3.0, "x")

    def roof_cap(bm, tags):
        k.roof_snow_cap(bm, tags, 0, 0, 4, 4, 3.0, "x")

    def garage_bay(bm, tags):
        k.garage_level(bm, tags, 6.0, 4.0, doors=1)

    def beam(bm, tags):
        k.perimeter_beam(bm, tags, 4.0, 3.0)

    def chimney(bm, tags):
        k.chimney(bm, tags, 0, 0, 0, 2.0)

    def stair(bm, tags):
        k.side_stair(bm, tags, "right", 0.0, 8.0, 3.0)

    parts = [("WallBay_Window", wall_bay_window), ("WallBay_Door", wall_bay_door), ("Plinth_Posts", plinth_and_posts),
             ("Balcony", balcony_module), ("Roof_25deg", roof_sample), ("HeavyCap", roof_cap),
             ("GarageBay", garage_bay), ("PerimeterBeam", beam), ("Chimney", chimney), ("SideStair", stair)]
    x = 0.0
    for name, fn in parts:
        _part(name, fn, x, col)
        x += 9.0
    return [o.name for o in col.objects]


def kit_report():
    col = bpy.data.collections[COLLECTION]
    return "\n".join(f"{o.name:22s} {mb.triangles(o):5d} tris  {tuple(round(d, 2) for d in o.dimensions)} m"
                     for o in col.objects)
