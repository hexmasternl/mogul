"""Exports the visitor characters, gear and clips to Unity (assets-visitor-characters task 4.1).

Run headless on visitors.blend (nothing is saved back to the blend):
    blender -b art/blender/characters/visitors/visitors.blend --factory-startup \
        --python art/blender/characters/visitors/export_visitors.py

Writes to game/Assets/Mogul/Content/Models/Characters/Visitors/:
- Visitor_{sex}_{sport}_{nn}.fbx per catalogue character, named from its id `visitor.{sex}.{sport}.{nn}` (drop
  `visitor.`, dots to underscores): the character's rig (VisitorRig_Female or VisitorRig_Male, 28 bones) and its
  root `Visitor_{Sex}_{Sport}_{nn}` with the skinned meshes `_LOD0`, `_LOD1`, `_LOD2`;
- VisitorGear.fbx: VisitorRig_Male and the five gear roots with their LODs, skinned to the gear bones (gear is
  modelled at male rest; the baker uses the male gear-bone rest matrices for both proportions);
- VisitorClips.fbx: both rigs, no meshes, one take per clip and rig: `VisitorRig_Male|M_<Clip>` and
  `VisitorRig_Female|F_<Clip>` (44 takes, 30 fps, every frame keyed, loops with first frame == last frame).

Settings follow mogul_blender.export_fbx (1 unit = 1 m, -Z forward, Y up, FBX_SCALE_UNITS), except
bake_space_transform, which Blender documents as broken with armatures and animation: it is off here and Unity's
Bake Axis Conversion (ModelImport) turns the files to Y up. Only the `Region` colour attribute is exported (linear,
R = region / 255, G = fixed swatch / 255); the `Preview` review colours are dropped.
"""
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
import visitor_kit as v  # noqa: E402

OUT = os.path.join(v.mb.MODELS, "Characters", "Visitors")
GEAR = ["Skis_OnFeet", "Skis_Carried", "Poles_InHands", "Board_OnFeet", "Board_Carried"]


def file_id(root_name):
    """Visitor_Female_Snowboard_02 -> catalogue id visitor.female.snowboard.02 -> Visitor_female_snowboard_02."""
    _, sex, sport, nn = root_name.split("_")
    cid = f"visitor.{sex.lower()}.{sport.lower()}.{nn}"
    return cid, "Visitor_" + cid[len("visitor."):].replace(".", "_")


def export(path, objs, anim=False):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"ARMATURE", "EMPTY", "MESH"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=False,
        mesh_smooth_type="FACE",
        use_mesh_modifiers=True,
        colors_type="LINEAR",
        prioritize_active_color=True,
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        armature_nodetype="NULL",
        bake_anim=anim,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=anim,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
        path_mode="STRIP",
        embed_textures=False,
    )
    return path


def tag_actions():
    """FBX 'all actions' exports every action whose curves resolve on an armature, and both rigs share bone names.
    A constant curve on a custom property only the owning rig has keeps M_ actions on the male rig and F_ actions on
    the female rig."""
    from bpy_extras import anim_utils
    for sex, prefix in (("Male", "M_"), ("Female", "F_")):
        rig = bpy.data.objects[f"VisitorRig_{sex}"]
        prop = f"proportion_{sex.lower()}"
        rig[prop] = 1.0
        for act in [a for a in bpy.data.actions if a.name.startswith(prefix)]:
            bag = anim_utils.action_get_channelbag_for_slot(act, act.slots[0])
            fc = bag.fcurves.find(f'["{prop}"]') or bag.fcurves.new(f'["{prop}"]')
            fc.keyframe_points.clear()
            fc.keyframe_points.insert(act.frame_range[0], 1.0)
            fc.keyframe_points.insert(act.frame_range[1], 1.0)
        rig.animation_data_create()
        rig.animation_data.action = None


def main():
    os.makedirs(OUT, exist_ok=True)
    for o in bpy.data.objects:
        if o.type == "MESH" and "Preview" in o.data.color_attributes:
            o.data.color_attributes.remove(o.data.color_attributes["Preview"])
            o.data.color_attributes.active_color = o.data.color_attributes["Region"]
    for rig in (o for o in bpy.data.objects if o.type == "ARMATURE"):
        if rig.animation_data:
            rig.animation_data.action = None
        for pb in rig.pose.bones:
            pb.matrix_basis.identity()
    out = []
    roots = sorted((o for o in bpy.data.objects if o.type == "EMPTY" and o.name.startswith("Visitor_")
                   and len(o.name.split("_")) == 4), key=lambda o: o.name)
    for root in roots:
        cid, fname = file_id(root.name)
        sex = root.name.split("_")[1]
        objs = [bpy.data.objects[f"VisitorRig_{sex}"], root] + list(root.children)
        out.append((cid, export(os.path.join(OUT, fname + ".fbx"), objs)))
    gear = [bpy.data.objects["VisitorRig_Male"]]
    for g in GEAR:
        root = bpy.data.objects[g]
        gear += [root] + list(root.children)
    out.append(("gear", export(os.path.join(OUT, "VisitorGear.fbx"), gear)))
    tag_actions()
    out.append(("clips", export(os.path.join(OUT, "VisitorClips.fbx"),
                                [bpy.data.objects["VisitorRig_Male"], bpy.data.objects["VisitorRig_Female"]], anim=True)))
    for cid, path in out:
        print(f"EXPORTED {cid:28s} {os.path.relpath(path, v.mb.MODELS)}  {os.path.getsize(path) // 1024} KB")


if __name__ == "__main__":
    main()
