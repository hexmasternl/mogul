"""The staff review set (look-and-feel §8.10, game-art-detail-staff-uniforms task 1.3) on the shared review stage.

Headless, on the blend written by build_staff.py:
    blender -b art/blender/characters/staff/staff.blend --factory-startup --python art/blender/characters/staff/review_staff.py

Writes into review/ next to this script:
- staff_front.png, staff_back.png: the six staff figures in a pose from the existing clips (instructors and medics
  Ready on skis, the male instructor on a board, workers Rest_Stand), with their fixed uniform;
- staff_kinds.png: an instructor, a worker and a medic next to each other, close;
- staff_crowd_40m_x4.png: the three among 36 random visitors from the game camera at 40 m, true pixels x 4;
- staff_snowmobile.png: a worker in Rest_Sit on the snowmobile seat (anchor offset SEAT_OFFSET, used in the game);
- staff_night.png: the three at 21:00 under the moon (nothing glows, bands stay silver-grey).
"""
import math
import os
import random
import sys

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
VISITORS = os.path.join(os.path.dirname(HERE), "visitors")
ART = os.path.dirname(os.path.dirname(HERE))
for p in (HERE, VISITORS, ART):
    if p not in sys.path:
        sys.path.insert(0, p)
import animate_visitors as a  # noqa: E402
import build_staff as bs  # noqa: E402
import review_kit as rk  # noqa: E402
import review_visitors as rv  # noqa: E402

OUT = os.path.join(HERE, "review")
SNOWMOBILE = os.path.join(rk.REPO, "game", "Assets", "Mogul", "Content", "Models", "Vehicles", "Vehicle_Snowmobile.fbx")
# Rest_Sit root on the snowmobile (Blender frame, front -Y): the snowmobile model's Seat marker (0, 0.15, 0.80; vehicles.py
# SEAT_POINT) minus the clip's 0.45 m bench, so the pelvis sits on the seat top and the hands reach the grips. The game
# places the figure the same way (MechanicView.ClipSeatHeight, game-art-detail-service-vehicles 3.5).
SEAT_OFFSET = (0.0, 0.15, 0.35)  # the Seat marker (0.80 m) minus the Rest_Sit bench (0.45 m)


def look(kind, rng):
    return bs.STAFF_LOOK[kind] + [rng.choice(rv.SKIN), rng.choice(rv.HAIR)], 0.94 + rng.random() * 0.12


def clip(kind, sex):
    if kind == "Worker":
        return "Rest_Stand"
    return "Ready_Board" if kind == "Instructor" and sex == "Male" else "Ready_Ski"


def lineup(col, yaw):
    objs = []
    i = 0
    for kind in bs.KINDS:
        for sex in bs.SEXES:
            sw, h = look(kind, random.Random(kind + sex))
            m = Matrix.Translation(((i - 2.5) * 1.5, 0, 0)) @ Matrix.Rotation(yaw, 4, "Z") @ Matrix.Scale(h, 4)
            objs += rv.figure(bs.root_name(kind, sex), clip(kind, sex), 15, m, sw, col)
            i += 1
    return objs


def three(col, x0=0.0, y0=0.0):
    objs = []
    for i, (kind, sex) in enumerate((("Instructor", "Female"), ("Worker", "Male"), ("Medic", "Female"))):
        sw, h = look(kind, random.Random(i))
        m = Matrix.Translation((x0 + (i - 1) * 1.4, y0, 0)) @ Matrix.Rotation(0.5, 4, "Z") @ Matrix.Scale(h, 4)
        objs += rv.figure(bs.root_name(kind, sex), clip(kind, sex), 15, m, sw, col)
    return objs


def main():
    os.makedirs(OUT, exist_ok=True)
    scene = bpy.context.scene
    for o in scene.objects:
        o.hide_render = True
    sun, cam = rk.build_stage(scene)
    col = bpy.data.collections.new("StaffReview")
    scene.collection.children.link(col)
    made = []
    for name, yaw, eye in (("front", 0.0, (-1.6, -10.5, 2.2)), ("back", math.pi, (-1.6, -10.5, 2.2))):
        objs = lineup(col, yaw)
        rk._aim(cam, Vector(eye), Vector((0, 0, 0.9)), math.radians(32), (2400, 800))
        made.append(rk._render(os.path.join(OUT, f"staff_{name}.png")))
        a.cleanup(objs)
    objs = three(col)
    rk._aim(cam, Vector((-1.2, -5.2, 1.8)), Vector((0, 0, 0.95)), math.radians(40), (1600, 1000))
    made.append(rk._render(os.path.join(OUT, "staff_kinds.png")))
    a.cleanup(objs)
    # The three staff among 36 random visitors (the visitor review crowd), game camera at 40 m.
    rng = random.Random(36)
    every = rv.designs("Female") + rv.designs("Male")
    clips = {"Ski": ["Ready_Ski", "Run_Straight_Ski", "Stand_Hold_Ski", "Rest_Stand"],
             "Snowboard": ["Ready_Board", "Run_Straight_Board", "Stand_Hold_Board", "Rest_Stand"]}
    objs, pts = [], []
    staff_cells = {8: ("Instructor", "Male"), 20: ("Worker", "Female"), 27: ("Medic", "Male")}
    for k in range(39):
        x, y = (k % 6 - 2.5) * 1.6 + rng.uniform(-0.3, 0.3), (k // 6 - 3.0) * 1.8 + rng.uniform(-0.3, 0.3)
        rot = Matrix.Rotation(rng.uniform(-0.6, 0.6), 4, "Z")
        if k in staff_cells:
            kind, sex = staff_cells[k]
            sw, h = look(kind, rng)
            objs += rv.figure(bs.root_name(kind, sex), clip(kind, sex), rng.randrange(30),
                              Matrix.Translation((x, y, 0)) @ rot @ Matrix.Scale(h, 4), sw, col)
            continue
        n = rng.choice(every)
        sport = "Snowboard" if "_Snowboard_" in n else "Ski"
        sw, h = rv.look(sport, rng)
        objs += rv.figure(n, rng.choice(clips[sport]), rng.randrange(30),
                          Matrix.Translation((x, y, 0)) @ rot @ Matrix.Scale(h, 4), sw, col)
    for o in objs:
        pts += [o.matrix_world @ Vector(c) for c in o.bound_box]
    eye = rk._orbit(Vector((0, 0, 0.9)), 40.0, rk.game_pitch(40.0), rk.GAME_YAW)
    rk._aim(cam, eye, Vector((0, 0, 0.9)), rk.GAME_FOV, rk.GAME_FRAME)
    frame = rk._render(os.path.join(OUT, "staff_crowd_40m_frame.png"))
    made.append(rk.crop_true_pixels(frame, pts, cam, os.path.join(OUT, "staff_crowd_40m_x4.png"))[0])
    os.remove(frame)
    a.cleanup(objs)
    # A worker seated on the snowmobile.
    new, meshes = a.import_fbx(SNOWMOBILE)
    sled = bpy.data.materials.new("SnowmobileReview")
    sled.diffuse_color = (*rv.linear("rock-dark"), 1.0)
    try:
        sled.use_nodes = True
    except AttributeError:
        pass
    next(n for n in sled.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (*rv.linear("rock-dark"), 1.0)
    for o in new:
        if o.parent is None:
            o.rotation_euler.z += math.pi   # the FBX import turns the nose to +Y; back to the build frame (-Y)
        if o.type == "MESH":
            o.data.materials.clear()
            o.data.materials.append(sled)
            if "LOD" in o.name and not o.name.endswith("LOD0"):
                o.hide_render = True
    sw, h = look("Worker", random.Random(3))
    objs = rv.figure(bs.root_name("Worker", "Male"), "Rest_Sit", 15, Matrix.Translation(SEAT_OFFSET), sw, col)
    rk._aim(cam, Vector((-3.2, -2.6, 2.0)), Vector((0, 0.1, 0.8)), math.radians(40), (1600, 1000))
    made.append(rk._render(os.path.join(OUT, "staff_snowmobile.png")))
    rk._aim(cam, Vector((-4.0, 0.2, 1.2)), Vector((0, 0.1, 0.8)), math.radians(40), (1600, 1000))
    made.append(rk._render(os.path.join(OUT, "staff_snowmobile_side.png")))
    a.cleanup(objs)
    for o in new:
        bpy.data.objects.remove(o, do_unlink=True)
    # Night, 21:00: moon light only, the review's night world.
    sun.data.energy = rk.MOON_STRENGTH
    sun.data.color = rk.MOON_COLOUR
    sun.rotation_euler = Vector((-0.6, 0.5, -0.62)).normalized().to_track_quat("-Z", "Y").to_euler()
    scene.world = rk._world("MogulReviewNight", rk.NIGHT_SKY, rk.NIGHT_SKY_STRENGTH)
    objs = three(col)
    rk._aim(cam, Vector((-1.2, -5.2, 1.8)), Vector((0, 0, 0.95)), math.radians(40), (1600, 1000))
    made.append(rk._render(os.path.join(OUT, "staff_night.png")))
    a.cleanup(objs)
    print("RENDERS", made)


if __name__ == "__main__":
    main()
