"""Visitor animation clips (assets-visitor-characters design §4, tasks 3.1 and 3.2).

Run headless on visitors.blend (built by build_visitors.py):
    blender -b art/blender/characters/visitors/visitors.blend --factory-startup \
        --python art/blender/characters/visitors/animate_visitors.py -- [--no-render] [--fit-only]

Authors the 22 clips as Actions on both rigs (`M_<Clip>` on VisitorRig_Male, `F_<Clip>` on VisitorRig_Female), saves
the blend, rewrites visitors_report.txt (with the loop check) and renders the review sheets.

How a pose is made: every key is a small pose description in the RIDER FRAME (figure faces -Y, left is +X, metres
at male proportions). A solver turns it into bone rotations per rig: spine, neck and head take absolute rotations
(non-cumulative, relative to the T-pose), arms and legs are two-bone IK chains to wrist and foot targets. Body-relative
targets are scaled by the rig's height (1.68 / 1.80 for the female rig), lift contact points (chair seat, footrest
and bar, tow bar and stem) are absolute, so the same description gives a corrected pose on each proportion: feet stay
planted, hands reach the lift. Snowboard snow poses stand sideways on the board (left foot forward, board along the
rider frame's +X) and turn the whole pose by -90 degrees so the board points along -Y, the travel direction of all
clips. The back foot is placed on the board's back binding (0.50 m behind the front binding along the board).

Attach points for VisitorAttachPoints (task 5.3), in the visitor's root frame (Blender, +Y backward, Z up):
- Ride_Chair: root = the place's sitting point (seat surface middle), the visitor faces the chair's front (yaw 180 in
  the chair frame, whose front is +Y). Seat 0.54 m deep, backrest 0.30 m behind, bar 0.42 m in front at 0.38 m,
  footrest 0.55 m in front at -0.42 m: skis and board hang 0.06-0.12 m above the footrest (height scale 1.06-0.94).
- Ride_TBar: the bar's riding point (centre of the bar at the ridden height) is at TBAR_POINT_SKI / TBAR_POINT_BOARD
  from the root (skier 0.32 m beside the stem, bar behind the thighs; boarder sideways facing the stem 0.675 m away,
  the end of the bar between the legs behind the front thigh); authored for the place left of the stem (stem on
  the rider's right for the skier). The other place uses the same
  clip mirrored in X.
- Ride_Button: the disc is at BUTTON_POINT from the root.
"""
import math
import os
import sys

import bpy
from mathutils import Euler, Matrix, Quaternion, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
import visitor_kit as v  # noqa: E402
import report_visitors  # noqa: E402

FPS = 30
TBAR_POINT_SKI = (-0.32, 0.16, 0.75)
TBAR_POINT_BOARD = (-0.675, 0.0, 0.75)
BUTTON_POINT = (0.0, 0.02, 0.75)
STEP = 0.27            # half stride of the walk (male), so 1.08 m/s at 30 fps over a 30-frame loop
SEAT = 0.45            # Rest_Sit bench height

LIFT = ["Ride_Button", "Ride_TBar", "Ride_Chair"]
# clip -> (frames, {sport: gear meshes})
CLIPS = {}


def E(x=0.0, y=0.0, z=0.0):
    return Euler((math.radians(x), math.radians(y), math.radians(z)), "XYZ").to_quaternion()


def vec(p):
    return Vector(p)


def pose(**kw):
    p = dict(pelvis=(0, 0, 0.94), hips=(0, 0, 0), chest=(0, 0, 0), head=(0, 0, 0),
             fL=((0.10, -0.03, 0), (0, 0, 0)), fR=((-0.10, -0.03, 0), (0, 0, 0)),
             kL=(0.1, -1, 0), kR=(-0.1, -1, 0),
             hL=(0.24, -0.02, 0.92), hR=(-0.24, -0.02, 0.92), eL=(0.2, 1, -0.3), eR=(-0.2, 1, -0.3),
             gL=None, gR=None, yaw=0.0, scaled=True, board=False)
    p.update(kw)
    return p


# --- the solver ---------------------------------------------------------------------------------------------------


class Rig:
    def __init__(self, obj):
        self.obj = obj
        self.k = v.FZ if obj.name.endswith("Female") else 1.0
        self.head = {b.name: b.head_local.copy() for b in obj.data.bones}
        self.rot = {b.name: b.matrix_local.to_quaternion() for b in obj.data.bones}
        self.parent = {b.name: (b.parent.name if b.parent else None) for b in obj.data.bones}

    def length(self, a, b):
        return (self.head[b] - self.head[a]).length


def frame(d, p):
    x = d.normalized()
    y = (p - x * p.dot(x)).normalized()
    return Matrix((x, y, x.cross(y))).transposed()


def two_bone(rig, upper, lower, end, a, t, pole, rest_pole):
    l1, l2 = rig.length(upper, lower), rig.length(lower, end)
    dv = t - a
    dist = min(max(dv.length, abs(l1 - l2) + 1e-3), (l1 + l2) * 0.9999)
    d = dv.normalized()
    p = (pole - d * pole.dot(d)).normalized()
    along = (l1 * l1 - l2 * l2 + dist * dist) / (2 * dist)
    knee = a + d * along + p * math.sqrt(max(l1 * l1 - along * along, 0.0))
    tip = a + d * dist
    r1 = (rig.head[lower] - rig.head[upper]).normalized()
    r2 = (rig.head[end] - rig.head[lower]).normalized()
    g1 = (frame(knee - a, p) @ frame(r1, rest_pole).inverted()).to_quaternion()
    g2 = (frame(tip - knee, p) @ frame(r2, rest_pole).inverted()).to_quaternion()
    return g1, g2


def hand_rot(side, spec, gear_height, qf):
    """Hand rotation: an Euler (rider frame), a pole direction, or ('plant', (dx, dy)) to put the pole tip on the
    snow, or None for a relaxed hanging hand. Pole hands also turn the fingers forward."""
    s = 1 if side == ".L" else -1
    if spec is None:
        return qf @ E(0, 90 * s, 0)
    if isinstance(spec, tuple) and spec and spec[0] == "plant":
        dx, dy = spec[1]
        down = min(gear_height / 1.08, 0.99)
        h = Vector((dx, dy, 0)).normalized() * math.sqrt(1 - down * down)
        spec = ("pole", (h.x, h.y, -down))
    if isinstance(spec, tuple) and spec and spec[0] == "pole":
        d = Vector(spec[1]).normalized()
        return qf @ Vector((0, 0, -1)).rotation_difference(d) @ E(0, 0, -90 * s)
    return qf @ E(*spec)


def solve(rig, P):
    """Pose description -> {bone: global rotation}, root location (armature space)."""
    k = rig.k if P["scaled"] else 1.0
    qf = E(0, 0, P["yaw"])

    def at(p):
        return qf @ (Vector(p) * k)

    G = {"Root": qf, "Hips": qf @ E(*P["hips"])}
    chest = qf @ E(*P["chest"])
    for i, b in enumerate(("Spine", "Spine1", "Spine2", "Chest")):
        G[b] = G["Hips"].slerp(chest, (i + 1) / 4)
    head = qf @ E(*P["head"])
    G["Neck"] = chest.slerp(head, 0.5)
    G["Head"] = head
    pos = {"Root": at(P["pelvis"]) - qf @ rig.head["Hips"]}
    order = [b.name for b in rig.obj.data.bones]  # parents first

    def fk(b):
        par = rig.parent[b]
        pos[b] = pos[par] + G[par] @ (rig.head[b] - rig.head[par])

    foot_gear = {}
    for b in order:
        if b == "Root":
            continue
        side = b[-2:] if b[-2:] in (".L", ".R") else ""
        base = b[:-2] if side else b
        if base in ("Clavicle",):
            G[b] = G["Chest"]
        if base == "UpperArm":
            fk(b)
            t = at(P["h" + side[1]])
            g1, g2 = two_bone(rig, b, "ForeArm" + side, "Hand" + side, pos[b], t,
                              qf @ Vector(P["e" + side[1]]), Vector((0, 1, 0)))
            G[b], G["ForeArm" + side] = g1, g2
            continue
        if base == "Hand":
            fk(b)
            gh = pos[b] + (rig.head["Gear_Hand" + side] - rig.head[b])
            G[b] = hand_rot(side, P["g" + side[1]], gh.z, qf)
            continue
        if base == "Thigh":
            fk(b)
            gpos, geul = P["f" + side[1]]
            gq = qf @ E(*geul)
            gp = at(gpos)
            if P["board"] and side == ".R":
                gq = foot_gear[".L"][1]
                gp = foot_gear[".L"][0] + gq @ Vector((-0.50, 0, 0))
            foot_gear[side] = (gp, gq)
            ankle = gp + gq @ (rig.head["Foot" + side] - rig.head["Gear_Foot" + side])
            g1, g2 = two_bone(rig, b, "Shin" + side, "Foot" + side, pos[b], ankle,
                              qf @ Vector(P["k" + side[1]]), Vector((0, -1, 0)))
            G[b], G["Shin" + side] = g1, g2
            G["Foot" + side] = gq
            continue
        if base in ("Toe", "Gear_Foot"):
            G[b] = G["Foot" + side]
        if base == "Gear_Hand":
            G[b] = G["Hand" + side]
        if b not in G:
            G[b] = G[rig.parent[b]]
        fk(b)
    return G, pos["Root"]


def apply(rig, P, frame_no, prev):
    G, root = solve(rig, P)
    for pb in rig.obj.pose.bones:
        b = pb.name
        r = rig.rot[b]
        par = rig.parent[b]
        gp = G[par] if par else Quaternion()
        q = r.inverted() @ gp.inverted() @ G[b] @ r
        if b in prev and prev[b].dot(q) < 0:
            q.negate()
        prev[b] = q.copy()
        pb.rotation_mode = "QUATERNION"
        pb.rotation_quaternion = q
        pb.keyframe_insert("rotation_quaternion", frame=frame_no, group=b)
        if b == "Root":
            pb.location = r.inverted() @ root
            pb.keyframe_insert("location", frame=frame_no, group=b)
        else:
            pb.location = (0, 0, 0)


# --- the clips ----------------------------------------------------------------------------------------------------

SKIS = ["Skis_OnFeet", "Poles_InHands"]


def loop3(a, b, n=60):
    """Idle loop: a at the start and end, b in the middle."""
    return [(0, a), (n // 2, b), (n, a)]


def stand_hold_ski(s=0.0):
    return pose(pelvis=(0.01 * s, 0, 0.94), hips=(0, -2 * s, 0), chest=(0, 1.5 * s, 0), head=(0, 6, 0),
                hR=(-0.20, -0.22, 1.46), gR=(10, 0, 0), eR=(-0.5, 0.2, -1),
                hL=(0.24, -0.02 + 0.01 * s, 0.92))


def stand_hold_board(s=0.0):
    return pose(pelvis=(0.01 * s, 0, 0.94), hips=(0, -2 * s, 0), chest=(0, 1.5 * s, 0),
                hR=(-0.40, 0.0, 0.97), gR=(0, 0, 180), eR=(-1, 0.3, 0), hL=(0.24, -0.02 + 0.01 * s, 0.92))


def walk(upper, phase):
    """Walk key: phase 0 left foot forward, 1 passing (right foot lifted), 2 right foot forward, 3 passing."""
    st, lift = STEP, 0.07
    feet = {0: ((-st, 0), (st, 0)), 1: ((0, 0), (0, lift)), 2: ((st, 0), (-st, 0)), 3: ((0, lift), (0, 0))}[phase]
    (yl, zl), (yr, zr) = feet
    p = upper(0)
    p.update(pelvis=(0, 0, 0.90 if phase in (0, 2) else 0.93), hips=(0, 0, (-4, 0, 4, 0)[phase]),
             chest=(4, 0, (3, 0, -3, 0)[phase]),
             fL=((0.10, yl - 0.03, zl), (0, 0, 0)), fR=((-0.10, yr - 0.03, zr), (0, 0, 0)))
    p["hL"] = (0.24, (0.12, 0.0, -0.15, 0.0)[phase], 0.93)
    return p


def walk_keys(upper):
    return [(0, walk(upper, 0)), (8, walk(upper, 1)), (15, walk(upper, 2)), (23, walk(upper, 3)), (30, walk(upper, 0))]


def rest_stand(s=0.0):
    return pose(pelvis=(0.03 * s, 0, 0.94), hips=(0, -3 * s, 0), chest=(0, 2 * s, 0), head=(0, -2 * s, 3 * s),
                fL=((0.11, -0.10, 0), (0, 0, -8)), fR=((-0.11, 0.0, 0), (0, 0, 8)))


def rest_sit(s=0.0):
    return pose(pelvis=(0, 0.06, SEAT + 0.10), hips=(-8, 0, 0), chest=(-2 + 2 * s, 0, 0), head=(-4 * s, 0, 4 * s),
                fL=((0.13, -0.40, 0), (0, 0, -6)), fR=((-0.13, -0.40, 0), (0, 0, 6)),
                kL=(0.1, -1, 0.6), kR=(-0.1, -1, 0.6),
                hL=(0.17, -0.22, SEAT + 0.17), hR=(-0.17, -0.22, SEAT + 0.17), gL=(0, 0, -90), gR=(0, 0, 90),
                eL=(0.6, 1, -0.4), eR=(-0.6, 1, -0.4))


def ready_ski(s=0.0):
    return pose(pelvis=(0, 0.05, 0.90 - 0.01 * s), hips=(10, 0, 0), chest=(15 + 2 * s, 0, 0), head=(-8, 0, 0),
                fL=((0.11, -0.03, 0), (0, 0, 0)), fR=((-0.11, -0.03, 0), (0, 0, 0)),
                hL=(0.29, -0.20, 0.94), hR=(-0.29, -0.20, 0.94), gL=("plant", (0.5, 0.35)), gR=("plant", (-0.5, 0.35)),
                eL=(0.6, 1, -0.3), eR=(-0.6, 1, -0.3))


def ready_board(s=0.0):
    return pose(pelvis=(0.02, 0.02, 0.92 - 0.01 * s), hips=(4, 0, -5), chest=(6 + 2 * s, 0, -5), head=(-4, 0, 0),
                fL=((0.18, -0.03, 0), (0, 0, -75)), fR=((-0.15, 0.06, 0), (0, 0, 10)))


def button_ski(s=0.0):
    return pose(pelvis=(0, 0.04, 0.93), hips=(-4, 0, 0), chest=(-3 + s, 0, 0), head=(4, 0, 0),
                fL=((0.11, -0.03, 0), (0, 0, 0)), fR=((-0.11, -0.03, 0), (0, 0, 0)),
                hL=(0.05, -0.36, 1.12), hR=(-0.05, -0.27, 1.01),
                gL=("pole", (0.85, 0.25, -0.45)), gR=("pole", (-0.85, 0.25, -0.45)),
                eL=(1, 0.3, -0.5), eR=(-1, 0.3, -0.5), scaled=False)


def board_side(**kw):
    """Sideways snowboard stance, both feet on the board, the board along the rider frame's +X."""
    p = pose(yaw=-90, board=True, fL=((0.25, -0.03, 0), (0, 0, 0)), pelvis=(0, 0.02, 0.86), hips=(8, 0, 10),
             chest=(12, 0, 22), head=(-6, 0, 70), kL=(0.3, -1, 0), kR=(-0.3, -1, 0),
             hL=(0.42, -0.18, 1.02), hR=(-0.38, -0.08, 0.92), eL=(0.2, 1, -0.6), eR=(-0.2, 1, -0.6))
    p.update(kw)
    return p


def button_board(s=0.0):
    return board_side(pelvis=(0, 0.02, 0.88), hips=(2, 0, 10), chest=(2 + s, 0, 28), scaled=False,
                      hL=(0.30, -0.08, 1.12), hR=(0.20, -0.10, 1.00), gL=("pole", (0, 0, -1)),
                      gR=("pole", (0, 0, -1)), eL=(0, 0.5, -1), eR=(0, 0.6, -1))


def tbar_ski(s=0.0):
    sx, sy, sz = TBAR_POINT_SKI
    return pose(pelvis=(0, -0.02, 0.92), hips=(-3, 0, 0), chest=(-2 + s, 0, -4), head=(2, 0, -5),
                fL=((0.11, -0.03, 0), (0, 0, 0)), fR=((-0.11, -0.03, 0), (0, 0, 0)),
                hR=(sx + 0.09, sy, sz + 0.30), gR=("pole", (-0.12, -0.10, -0.99)), eR=(0.0, 1, -1),
                hL=(0.30, 0.0, 0.95), gL=("pole", (0.3, 0.35, -0.89)), eL=(0.6, 1, -0.3), scaled=False)


def tbar_board(s=0.0):
    # Stem in the rider frame (sideways stance turns the rider frame by -90 degrees: char (X, Y) = rider (y, -x)).
    # The end of the bar hooks between the legs behind the front thigh (rider beyond the pads), chest leant to the stem.
    sx, sy, sz = TBAR_POINT_BOARD
    stem = (-sy, sx)
    return board_side(pelvis=(0, 0.0, 0.90), hips=(8, 0, 0), chest=(26 + s, 0, 6), head=(-16, 0, 30), scaled=False,
                      kL=(1.0, -0.6, 0), kR=(-1.0, -0.6, 0),
                      hL=(stem[0] + 0.07, stem[1] + 0.14, 1.08), hR=(stem[0] - 0.07, stem[1] + 0.14, 0.98),
                      gL=(0, 0, -90), gR=(0, 0, 90), eL=(0.6, 0.5, -1), eR=(-0.6, 0.5, -1))


def chair_ski(s=0.0):
    # Hands rest just above the bar, poles hang between the bar and the seat front, skis hang above the footrest
    # (0.06-0.12 m over the height-scale range, so the shortest riders still bend their knees).
    return pose(pelvis=(0, 0.10, 0.15), hips=(-6, 0, 0), chest=(-4, 0, 0), head=(4, 0, 10 * s), scaled=False,
                fL=((0.10, -0.50, -0.30), (0, 0, 0)), fR=((-0.10, -0.50, -0.30), (0, 0, 0)),
                kL=(0.05, -0.6, 0.8), kR=(-0.05, -0.6, 0.8),
                hL=(0.20, -0.25, 0.50), hR=(-0.20, -0.25, 0.50), gL=("pole", (0, 0, -1)), gR=("pole", (0, 0, -1)),
                eL=(0.15, 0.6, -0.8), eR=(-0.15, 0.6, -0.8))


def chair_board(s=0.0):
    # Board on the front (left) foot pointing forward, hanging above the footrest.
    p = chair_ski(s)
    # Hands rest on the bar like the skiers' (the larger mittens of game-art-detail-visitors hit the bar's hangers
    # when resting on the thighs); the board is 7 cm further in, clear of the footrest hanger.
    p.update(fL=((0.05, -0.50, -0.30), (0, 0, 90)), fR=((-0.15, -0.45, -0.27), (0, 0, 0)),
             gL=(0, 0, -90), gR=(0, 0, 90), pelvis=(0, 0.06, 0.20))
    return p


def run_ski(turn=0, s=0.0):
    """turn -1 right, 0 straight, 1 left (towards +X)."""
    lean = 20 * turn
    bob = 0.03 * s
    p = pose(pelvis=(0.14 * turn, 0.10, 0.78 - bob - 0.03 * abs(turn)), hips=(25, lean, 0), chest=(32, lean * 0.4, 0),
             head=(-12, 0, 0),
             fL=((0.11 + 0.04 * turn, -0.03, 0.015 * abs(turn)), (0, lean, 0)),
             fR=((-0.11 + 0.04 * turn, -0.03, 0.015 * abs(turn)), (0, lean, 0)),
             hL=(0.30, -0.30, 0.88 - bob), hR=(-0.30, -0.30, 0.88 - bob),
             gL=("pole", (0.25, 0.85, -0.45)), gR=("pole", (-0.25, 0.85, -0.45)),
             eL=(0.6, 0.6, -0.4), eR=(-0.6, 0.6, -0.4))
    if turn > 0:
        p["gL"] = ("pole", (0.4, 0.3, -0.87))
        p["hL"] = (0.32, -0.36, 0.80)
    elif turn < 0:
        p["gR"] = ("pole", (-0.4, 0.3, -0.87))
        p["hR"] = (-0.32, -0.36, 0.80)
    return p


def run_board(turn=0, s=0.0):
    """turn 1 left = heelside (lean back, +Y in the rider frame), -1 right = toeside."""
    bob = 0.03 * s
    roll = -18 * turn
    lift = 0.135 * math.sin(math.radians(abs(roll)))
    if turn > 0:
        body = dict(pelvis=(0, 0.13, 0.74 - bob), hips=(-6, 0, 10), chest=(-2, 0, 25),
                    hL=(0.45, 0.05, 0.90), hR=(-0.40, 0.15, 0.85))
    elif turn < 0:
        body = dict(pelvis=(0, -0.10, 0.74 - bob), hips=(28, 0, 10), chest=(32, 0, 18),
                    hL=(0.40, -0.35, 0.80), hR=(-0.38, -0.30, 0.78))
    else:
        body = dict(pelvis=(0, 0.02, 0.80 - bob))
    return board_side(fL=((0.25, -0.03, lift), (roll, 0, 0)), **body)


def dance(s=0.0, up=0.0):
    """Terrace party (game-play-food-drink-catalogue-expansion 6.3): hips sway to side s, knees dip when up is 0,
    one arm raised high and the other at the shoulder, swapping with the sway. No gear."""
    return pose(pelvis=(0.05 * s, 0, 0.88 + 0.05 * up), hips=(0, 0, 8 * s), chest=(2, -4 * s, -6 * s), head=(-4, 4 * s, 0),
                fL=((0.13, -0.03, 0), (0, 0, -10)), fR=((-0.13, -0.03, 0), (0, 0, 10)),
                hL=(0.30, -0.10, 1.55 + 0.20 * s), hR=(-0.30, -0.10, 1.55 - 0.20 * s),
                eL=(0.8, 0.2, -0.4), eR=(-0.8, 0.2, -0.4))


def dance_keys():
    return [(0, dance(-1, 0)), (15, dance(0, 1)), (30, dance(1, 0)), (45, dance(0, 1)), (60, dance(-1, 0))]


def drink(up=0.0, s=0.0):
    """Terrace drink: relaxed stance, the right hand lifts a glass to the mouth and back; the left hangs. No gear."""
    p = rest_stand(s)
    p.update(head=(-6 * up, 0, 0), chest=(-2 * up, 0, 0),
             hR=(-0.22 + 0.15 * up, -0.20 - 0.02 * up, 1.10 + 0.42 * up), gR=(0, 0, 90), eR=(-1, 0.3, -0.6))
    return p


def drink_keys():
    return [(0, drink(0, -1)), (18, drink(1, -0.3)), (36, drink(1, 0.3)), (48, drink(0.2, 1)), (60, drink(0, -1))]


def build_clips():
    c = {
        "Stand_Hold_Ski": (60, ["Skis_Carried"], loop3(stand_hold_ski(-1), stand_hold_ski(1))),
        "Stand_Hold_Board": (60, ["Board_Carried"], loop3(stand_hold_board(-1), stand_hold_board(1))),
        "Walk_Carry_Ski": (30, ["Skis_Carried"], walk_keys(stand_hold_ski)),
        "Walk_Carry_Board": (30, ["Board_Carried"], walk_keys(stand_hold_board)),
        "Rest_Stand": (60, [], loop3(rest_stand(-1), rest_stand(1))),
        "Rest_Sit": (60, [], loop3(rest_sit(0), rest_sit(1))),
        "Ready_Ski": (60, SKIS, loop3(ready_ski(0), ready_ski(1))),
        "Ready_Board": (60, ["Board_OnFeet"], loop3(ready_board(0), ready_board(1))),
        "Ride_Button_Ski": (60, SKIS, loop3(button_ski(0), button_ski(1))),
        "Ride_Button_Board": (60, ["Board_OnFeet"], loop3(button_board(0), button_board(1))),
        "Ride_TBar_Ski": (60, SKIS, loop3(tbar_ski(0), tbar_ski(1))),
        "Ride_TBar_Board": (60, ["Board_OnFeet"], loop3(tbar_board(0), tbar_board(1))),
        "Ride_Chair_Ski": (60, SKIS, loop3(chair_ski(-1), chair_ski(1))),
        "Ride_Chair_Board": (60, ["Board_OnFeet"], loop3(chair_board(-1), chair_board(1))),
        "Run_Straight_Ski": (60, SKIS, loop3(run_ski(0, 0), run_ski(0, 1))),
        "Run_Left_Ski": (60, SKIS, loop3(run_ski(1, 0), run_ski(1, 1))),
        "Run_Right_Ski": (60, SKIS, loop3(run_ski(-1, 0), run_ski(-1, 1))),
        "Run_Straight_Board": (60, ["Board_OnFeet"], loop3(run_board(0, 0), run_board(0, 1))),
        "Run_Left_Board": (60, ["Board_OnFeet"], loop3(run_board(1, 0), run_board(1, 1))),
        "Run_Right_Board": (60, ["Board_OnFeet"], loop3(run_board(-1, 0), run_board(-1, 1))),
        "Party_Dance": (60, [], dance_keys()),
        "Party_Drink": (60, [], drink_keys()),
    }
    CLIPS.update(c)
    return c


def author():
    from bpy_extras import anim_utils
    scene = bpy.context.scene
    scene.render.fps = FPS
    for a in [a for a in bpy.data.actions if a.name[:2] in ("M_", "F_")]:
        bpy.data.actions.remove(a)
    rigs = [Rig(bpy.data.objects["VisitorRig_Male"]), Rig(bpy.data.objects["VisitorRig_Female"])]
    for rig in rigs:
        rig.obj.animation_data_create()
        prefix = "F_" if rig.k != 1.0 else "M_"
        for name, (frames, gear, keys) in build_clips().items():
            act = bpy.data.actions.new(prefix + name)
            act.use_fake_user = True
            act.use_frame_range = True
            act.frame_start, act.frame_end = 0, frames
            act.use_cyclic = True
            act["gear"] = ",".join(gear)
            act["loop"] = 1
            act["walk_speed"] = round(2 * 2 * STEP * rig.k * FPS / frames, 3) if name.startswith("Walk") else 0.0
            rig.obj.animation_data.action = act
            prev = {}
            for f, P in keys:
                apply(rig, P, f, prev)
            slot = rig.obj.animation_data.action_slot
            bag = anim_utils.action_get_channelbag_for_slot(act, slot)
            for fc in bag.fcurves:
                fc.modifiers.new("CYCLES")
                for kp in fc.keyframe_points:
                    kp.interpolation = "BEZIER"
                    kp.handle_left_type = kp.handle_right_type = "AUTO_CLAMPED"
                fc.update()
        rig.obj.animation_data.action = None
        for pb in rig.obj.pose.bones:
            pb.rotation_quaternion = (1, 0, 0, 0)
            pb.location = (0, 0, 0)


# --- review -------------------------------------------------------------------------------------------------------

def gear_for_rig(name, rig_obj, lod=0):
    """Gear mesh fitted to a rig: gear is modelled at male rest, so for the female rig each vertex is moved by
    F_rest @ M_rest^-1 of its gear bone (what the bone-texture baker does with the male gear rest matrices)."""
    src = bpy.data.objects[f"{name}_LOD{lod}"]
    me = src.data.copy()
    if rig_obj.name.endswith("Female"):
        male = bpy.data.objects["VisitorRig_Male"].data.bones
        fem = rig_obj.data.bones
        groups = {g.index: g.name for g in src.vertex_groups}
        for vx in me.vertices:
            bone = groups[max(vx.groups, key=lambda g: g.weight).group]
            vx.co = fem[bone].matrix_local @ male[bone].matrix_local.inverted() @ vx.co
    o = bpy.data.objects.new(f"{name}_tmp", me)
    bpy.context.scene.collection.objects.link(o)
    for g in src.vertex_groups:
        o.vertex_groups.new(name=g.name)
    for vx in src.data.vertices:
        for g in vx.groups:
            o.vertex_groups[src.vertex_groups[g.group].name].add([vx.index], g.weight, "REPLACE")
    mod = o.modifiers.new("Armature", "ARMATURE")
    mod.object = rig_obj
    return o


def snapshot(char_name, clip, frame_no, matrix, lod=0, with_gear=True):
    """Static Preview-coloured meshes of a character (and its clip's gear) in a pose, transformed by matrix."""
    sex = "Female" if "_Female_" in char_name else "Male"
    rig = bpy.data.objects[f"VisitorRig_{sex}"]
    act = bpy.data.actions[("F_" if sex == "Female" else "M_") + clip]
    rig.animation_data.action = act
    bpy.context.scene.frame_set(frame_no)
    srcs = [bpy.data.objects[f"{char_name}_LOD{lod}"]]
    tmp = []
    if with_gear:
        for g in [g for g in act["gear"].split(",") if g]:
            o = gear_for_rig(g, rig, lod)
            tmp.append(o)
            srcs.append(o)
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    out = []
    for s in srcs:
        me = bpy.data.meshes.new_from_object(s.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
        me.transform(matrix)
        if matrix.determinant() < 0:
            me.flip_normals()
        if "Preview" in me.color_attributes:
            me.color_attributes.active_color = me.color_attributes["Preview"]
        o = bpy.data.objects.new(s.name + "_snap", me)
        out.append(o)
    for o in tmp:
        bpy.data.objects.remove(o, do_unlink=True)
    rig.animation_data.action = None
    return out


SHEET_POSES = {
    "a": ["Stand_Hold", "Walk_Carry", "Rest_Stand", "Rest_Sit", "Ready", "Ride_Button"],
    "b": ["Ride_TBar", "Ride_Chair", "Run_Straight", "Run_Left", "Run_Right"],
}


def clip_name(pose_name, sport):
    return pose_name if pose_name.startswith("Rest") else f"{pose_name}_{sport}"


def pose_sheets():
    out = []
    pairs = {"Ski": ["Visitor_Female_Ski_02", "Visitor_Male_Ski_03"],
             "Board": ["Visitor_Female_Snowboard_02", "Visitor_Male_Snowboard_01"]}
    for sport, chars in pairs.items():
        for key, poses in SHEET_POSES.items():
            items, snaps = [], []
            for row, ch in enumerate(chars):
                for col, pn in enumerate(poses):
                    clip = clip_name(pn, sport)
                    f = 8 if pn == "Walk_Carry" else 15
                    off = Vector(((col - (len(poses) - 1) / 2) * 1.9, row * 3.2, row * 2.4))
                    if pn == "Ride_Chair":
                        off.z += 0.6  # sitting point 0.6 m up so the hanging gear stays above the floor line
                    for o in snapshot(ch, clip, f, Matrix.Translation(off)):
                        snaps.append(o)
                        items.append((o, (0, 0, 0)))
            path = os.path.join(HERE, f"visitors_poses_{sport.lower()}_{key}.png")
            out.append(v.review_render(items, path, (-6.0, -18.0, 7.5), (0, 1.6, 2.2), resolution=(2000, 1100),
                                       ortho=12.5))
            cleanup(snaps)
    return out


def cleanup(objs):
    for o in objs:
        me = o.data
        bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.meshes.remove(me)


def import_fbx(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == "MESH"]
    return new, meshes


def lift_mesh(meshes, name):
    """Joins imported meshes into one world-space mesh for rendering and overlap tests."""
    import bmesh
    bm = bmesh.new()
    for o in meshes:
        tmp = o.data.copy()
        tmp.transform(o.matrix_world)
        bm.from_mesh(tmp)
        bpy.data.meshes.remove(tmp)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    col = me.color_attributes.new("Preview", "BYTE_COLOR", "POINT")
    for d in col.data:
        d.color_srgb = (0.95, 0.55, 0.15, 1.0)
    me.color_attributes.active_color = col
    return bpy.data.objects.new(name, me)


def overlaps(a_objs, b_objs):
    """Number of intersecting triangle pairs, and where (rounded centres of the first set's faces)."""
    import bmesh
    from mathutils.bvhtree import BVHTree

    def tree(objs):
        bm = bmesh.new()
        for o in objs:
            bm.from_mesh(o.data)
        bm.faces.ensure_lookup_table()
        return BVHTree.FromBMesh(bm), bm
    (ta, bma), (tb, bmb) = tree(a_objs), tree(b_objs)
    pairs = ta.overlap(tb)
    where = sorted({tuple(round(c, 1) for c in bma.faces[i].calc_center_median()) for i, _ in pairs})
    bma.free()
    bmb.free()
    return len(pairs), where[:12]


def fit_renders():
    """Task 3.2: four riders on a Quad chair (bar down) and two on a T-bar, with mesh-overlap counts."""
    models = os.path.join(v.ART, "..", "..", "game", "Assets", "Mogul", "Content", "Models", "Lifts")
    lines, out = [], []
    scene_col = bpy.context.scene.collection
    # Quad chair, grip at z = 2.7 so the seat is at z = 0.
    new, meshes = import_fbx(os.path.join(models, "Chair", "ChairLift_Quad_Chair_BarDown.fbx"))
    chair = lift_mesh(meshes, "QuadChair_fit")
    for o in new:
        bpy.data.objects.remove(o, do_unlink=True)
    chair.data.transform(Matrix.Translation((0, 0, 2.7)))
    zs = [vx.co.z for vx in chair.data.vertices]
    lines.append(f"Quad chair imported: z {min(zs):.2f}..{max(zs):.2f} (seat at 0)")
    riders = [("Visitor_Female_Ski_01", 0.94), ("Visitor_Male_Snowboard_02", 1.06),
              ("Visitor_Female_Snowboard_03", 1.0), ("Visitor_Male_Ski_06", 1.03)]
    width, seats = 2.3, 4
    all_snaps, per = [], []
    for i, (ch, h) in enumerate(riders):
        x = -width / 2 + width / seats * (i + 0.5)
        sport = "Ski" if "_Ski_" in ch else "Board"
        m = Matrix.Translation((x, 0.02, 0)) @ Matrix.Rotation(math.pi, 4, "Z") @ Matrix.Scale(h, 4)
        snaps = snapshot(ch, f"Ride_Chair_{sport}", 15, m)
        per.append((ch, h, snaps))
        all_snaps += snaps
    for i, (ch, h, snaps) in enumerate(per):
        hit_chair = overlaps(snaps, [chair])
        hit_next = overlaps(snaps, per[i + 1][2]) if i + 1 < len(per) else (0, [])
        lines.append(f"  chair place {i + 1} {ch} x{h:.2f}: overlaps chair {hit_chair[0]} at {hit_chair[1]}, next rider {hit_next[0]} {hit_next[1]}")
    items = [(o, (0, 0, 0)) for o in all_snaps + [chair]]
    out.append(v.review_render(items, os.path.join(HERE, "visitors_fit_quad_chair.png"), (2.6, 4.2, 1.6),
                               (0, 0, 0.2), lens=35, resolution=(1600, 1000)))
    out.append(v.review_render(items, os.path.join(HERE, "visitors_fit_quad_chair_side.png"), (5.0, 0.3, 0.3),
                               (0, 0, 0.1), resolution=(1400, 1000), ortho=3.2))
    cleanup(all_snaps + [chair])
    # T-bar carrier, ridden pose: bar riding point 0.75 m above the snow at z = 0.
    new, meshes = import_fbx(os.path.join(models, "Tow", "TowLift_TBar_CarrierRidden.fbx"))
    bar = lift_mesh(meshes, "TBar_fit")
    for o in new:
        bpy.data.objects.remove(o, do_unlink=True)
    zs = [vx.co.z for vx in bar.data.vertices]
    bar.data.transform(Matrix.Translation((0, 0, 0.65 - min(zs))))  # seat pads' underside 0.10 m below the bar
    zs = [vx.co.z for vx in bar.data.vertices]
    lines.append(f"T-bar carrier: lowest point {min(zs):.2f} m (pads 0.65), top {max(zs):.2f}")
    # Riders face +Y (up the line): yaw 180. Left place: authored clip; right place: mirrored in X.
    pairs = [("Visitor_Male_Ski_04", "Ski", TBAR_POINT_SKI, 1.0, False),
             ("Visitor_Female_Snowboard_01", "Board", TBAR_POINT_BOARD, 0.97, True)]
    all_snaps, per = [], []
    for ch, sport, point, h, mirror in pairs:
        mir = Matrix.Scale(-1, 4, (1, 0, 0)) if mirror else Matrix.Identity(4)
        local = Matrix.Rotation(math.pi, 4, "Z") @ mir
        bar_pt = local @ Vector(point)
        # the bar point is fixed (lift geometry), so the rider is placed by it unscaled
        m = Matrix.Translation(Vector((0, 0, 0.75)) - bar_pt) @ local
        snaps = snapshot(ch, f"Ride_TBar_{sport}", 15, m)
        per.append((ch, snaps))
        all_snaps += snaps
    for i, (ch, snaps) in enumerate(per):
        hit = overlaps(snaps, [bar])
        other = overlaps(snaps, per[1][1]) if i == 0 else (0, [])
        lines.append(f"  T-bar {ch}: overlaps carrier {hit[0]} at {hit[1]}, other rider {other[0]} {other[1]}")
    items = [(o, (0, 0, 0)) for o in all_snaps + [bar]]
    out.append(v.review_render(items, os.path.join(HERE, "visitors_fit_tbar.png"), (2.2, 4.0, 1.8), (0, 0, 0.8),
                               lens=35, resolution=(1600, 1000)))
    out.append(v.review_render(items, os.path.join(HERE, "visitors_fit_tbar_back.png"), (0.3, -4.5, 1.2),
                               (0, 0, 0.8), lens=40, resolution=(1400, 1000)))
    cleanup(all_snaps + [bar])
    return out, lines


def main():
    a = v.args()
    if "--fit-only" not in a:
        author()
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "visitors.blend"), compress=True)
        rep = report_visitors.report()
        with open(os.path.join(HERE, "visitors_report.txt"), "w", newline="\n") as fh:
            fh.write(rep + "\n")
        print("REPORT\n" + rep)
        if "--no-render" not in a:
            print("RENDERS", pose_sheets())
    else:
        build_clips()
    if "--no-render" not in a:
        out, lines = fit_renders()
        print("FIT\n" + "\n".join(lines))
        with open(os.path.join(HERE, "visitors_fit.txt"), "w", newline="\n") as fh:
            fh.write("\n".join(lines) + "\n")
        print("RENDERS", out)


if __name__ == "__main__":
    main()
