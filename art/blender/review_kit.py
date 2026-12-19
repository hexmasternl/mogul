"""The shared review set of look-and-feel §8.10 (game-art-detail-foundation design D7).

    import review_kit as rk
    paths = rk.review(root, "building_medium", old=old_root, area="buildings/apartments")

Every converted model's script calls `review` once, after `finish`, `split_snow` and `bake_ao`. It renders, into
`art/blender/<area>/review/<model>/`:

    game_<d>m.png            the game camera at d = 40, 150 and 350 m (60 deg vertical FOV, pitch from
                             CameraSettings.asset: 25 deg at 40 m rising to 55 deg at 1,800 m, log of the distance),
                             1920 x 1080, Heavy snow
    game_<d>m_crop_x4.png    the same frame cropped to the model at its true pixel size, enlarged 4 x (nearest)
    close_<front|back>_<bare|heavy>.png   close views; with `old` the old model stands beside the new one
    thumbnail.png            512 x 512 build thumbnail (bare, day)
    night_150m.png, night_close.png       the night stage (21:00): sun below the horizon, night ambient, glazing
                             (`MogulDetail_glass`, `MogulDetail_lit`) glowing gold
    night_thumbnail.png      the thumbnail at night: nothing lit (thumbnails stay dark in the game)
    triangles.txt            mb.triangle_report against the §5 budget of `element`

The stage is the same for every model (EEVEE, 64 samples, Standard view transform, sun 2.6 warm white 1.5 deg wide
from front-left above, sky (0.52, 0.68, 0.92) at 0.5, snow-white ground). Only the model (and `old`) render; LOD0
only. The stage objects are removed and every render setting, visibility, location and material it touched is
restored afterwards, so the script can run twice and give the same pictures.
"""
import math
import os
import re

import bpy
import numpy as np
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Vector

import mogul_blender as mb

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
CAMERA_SETTINGS = os.path.join(REPO, "game", "Assets", "Mogul", "Content", "Settings", "CameraSettings.asset")

SAMPLES = 64
VIEW_TRANSFORM = "Standard"
SUN_STRENGTH = 2.6
SUN_COLOUR = (1.0, 0.95, 0.88)
SUN_ANGLE = math.radians(1.5)
SUN_DIRECTION = Vector((1.0, 1.0, -1.25)).normalized()   # light travels from front-left above (front = -Y)
SKY = (0.52, 0.68, 0.92)
SKY_STRENGTH = 0.5
GROUND = (0.96, 0.975, 1.0)
GROUND_SIZE = 4000.0

GAME_FOV = math.radians(60.0)
GAME_FRAME = (1920, 1080)
GAME_DISTANCES = (40, 150, 350)
GAME_YAW = math.radians(-30.0)       # the camera stands front-left of the model
CROP_SCALE = 4
CLOSE_FRAME = (1600, 1000)
CLOSE_FOV = math.radians(35.0)
THUMBNAIL = 512

NIGHT_SKY = (0.035, 0.05, 0.09)
NIGHT_SKY_STRENGTH = 0.6
MOON_STRENGTH = 0.12
MOON_COLOUR = (0.7, 0.8, 1.0)
GOLD = (0.913, 0.485, 0.054)         # design token `gold` #f5b942, linear
GLOW_STRENGTH = 2.0
GLOW_MATERIALS = ("MogulDetail_glass", "MogulDetail_lit")

STAGE = "MogulReviewStage"
_STAMPS = tuple(p.identifier for p in bpy.types.RenderSettings.bl_rna.properties if p.identifier.startswith("use_stamp"))
SNOW_CAP = "_SnowCap_"


# --- camera settings ---------------------------------------------------------------------------------------------

def camera_limits(path=CAMERA_SETTINGS):
    """(min distance, max distance, pitch at min, pitch at max) from CameraSettings.asset."""
    values = {"MinDistance": 40.0, "MaxDistance": 1800.0, "PitchAtMinDistance": 25.0, "PitchAtMaxDistance": 55.0}
    if os.path.exists(path):
        text = open(path, encoding="utf-8").read()
        for key in values:
            m = re.search(rf"^\s*{key}:\s*([-0-9.]+)", text, re.M)
            if m:
                values[key] = float(m.group(1))
    return values["MinDistance"], values["MaxDistance"], values["PitchAtMinDistance"], values["PitchAtMaxDistance"]


def game_pitch(distance, limits=None):
    """CameraRigMath.BasePitch: the pitch follows the log of the distance between the two limits (degrees)."""
    lo, hi, p_lo, p_hi = limits or camera_limits()
    t = min(1.0, max(0.0, math.log(max(distance, 1e-3) / lo) / math.log(hi / lo)))
    return p_lo + (p_hi - p_lo) * t


# --- scene state -------------------------------------------------------------------------------------------------

class _Saved:
    """Everything the review touches, restored by `restore`."""

    def __init__(self, scene):
        r, v = scene.render, scene.view_settings
        self.scene = scene
        self.render = dict(engine=r.engine, resolution_x=r.resolution_x, resolution_y=r.resolution_y,
                           resolution_percentage=r.resolution_percentage, filepath=r.filepath,
                           film_transparent=r.film_transparent)
        self.file_format = r.image_settings.file_format
        self.colour_mode = r.image_settings.color_mode
        self.view = dict(view_transform=v.view_transform, look=v.look, exposure=v.exposure, gamma=v.gamma)
        self.samples = getattr(scene.eevee, "taa_render_samples", None)
        self.stamps = {p: getattr(r, p) for p in _STAMPS}
        self.camera = scene.camera
        self.world = scene.world
        self.hidden = {o.name: o.hide_render for o in scene.objects}
        self.locations = {}
        self.materials = {}

    def move(self, obj, location):
        self.locations.setdefault(obj.name, obj.location.copy())
        obj.location = location

    def keep_material(self, mat):
        if mat.name in self.materials:
            return
        bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        colour = bsdf.inputs["Emission Color"]
        strength = bsdf.inputs["Emission Strength"]
        links = [(l.from_socket, l.to_socket) for l in mat.node_tree.links if l.to_socket == colour]
        self.materials[mat.name] = (tuple(colour.default_value), strength.default_value, links)

    def restore(self):
        scene = self.scene
        for key, value in self.render.items():
            try:
                setattr(scene.render, key, value)
            except TypeError:
                pass
        scene.render.image_settings.file_format = self.file_format
        scene.render.image_settings.color_mode = self.colour_mode
        for key, value in self.view.items():
            setattr(scene.view_settings, key, value)
        for key, value in self.stamps.items():
            setattr(scene.render, key, value)
        if self.samples is not None:
            scene.eevee.taa_render_samples = self.samples
        scene.camera = self.camera
        scene.world = self.world
        for name, hidden in self.hidden.items():
            o = bpy.data.objects.get(name)
            if o is not None:
                o.hide_render = hidden
        for name, loc in self.locations.items():
            o = bpy.data.objects.get(name)
            if o is not None:
                o.location = loc
        for name, (colour, strength, links) in self.materials.items():
            mat = bpy.data.materials.get(name)
            if mat is None:
                continue
            bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
            for l in list(mat.node_tree.links):
                if l.to_socket == bsdf.inputs["Emission Color"]:
                    mat.node_tree.links.remove(l)
            for a, b in links:
                mat.node_tree.links.new(a, b)
            bsdf.inputs["Emission Color"].default_value = colour
            bsdf.inputs["Emission Strength"].default_value = strength


# --- the stage ---------------------------------------------------------------------------------------------------

def _stage_collection(scene):
    col = bpy.data.collections.get(STAGE)
    if col is None:
        col = bpy.data.collections.new(STAGE)
    if col.name not in scene.collection.children:
        scene.collection.children.link(col)
    return col


def _remove_stage():
    col = bpy.data.collections.get(STAGE)
    if col is None:
        return
    for o in list(col.objects):
        data = o.data
        bpy.data.objects.remove(o, do_unlink=True)
        if data is not None and data.users == 0:
            if isinstance(data, bpy.types.Light):
                bpy.data.lights.remove(data)
            elif isinstance(data, bpy.types.Camera):
                bpy.data.cameras.remove(data)
            elif isinstance(data, bpy.types.Mesh):
                bpy.data.meshes.remove(data)
    bpy.data.collections.remove(col)
    for name in ("MogulReviewWorld", "MogulReviewNight", "MogulReviewGround"):
        block = bpy.data.worlds.get(name) or bpy.data.materials.get(name)
        if block is not None and block.users == 0:
            (bpy.data.worlds if isinstance(block, bpy.types.World) else bpy.data.materials).remove(block)


def _world(name, colour, strength):
    world = bpy.data.worlds.get(name) or bpy.data.worlds.new(name)
    world.use_nodes = True
    bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs[0].default_value = (*colour, 1.0)
    bg.inputs[1].default_value = strength
    return world


def build_stage(scene):
    """The §8.10 day stage: returns (sun, camera)."""
    col = _stage_collection(scene)
    sun = bpy.data.objects.new("MogulReviewSun", bpy.data.lights.new("MogulReviewSun", "SUN"))
    col.objects.link(sun)
    sun.data.energy = SUN_STRENGTH
    sun.data.color = SUN_COLOUR
    sun.data.angle = SUN_ANGLE
    sun.rotation_euler = SUN_DIRECTION.to_track_quat("-Z", "Y").to_euler()

    me = bpy.data.meshes.new("MogulReviewGround")
    h = GROUND_SIZE / 2
    me.from_pydata([(-h, -h, -0.01), (h, -h, -0.01), (h, h, -0.01), (-h, h, -0.01)], [], [(0, 1, 2, 3)])
    ground = bpy.data.objects.new("MogulReviewGround", me)
    col.objects.link(ground)
    mat = bpy.data.materials.get("MogulReviewGround") or bpy.data.materials.new("MogulReviewGround")
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (*GROUND, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.8
    me.materials.append(mat)

    cam = bpy.data.objects.new("MogulReviewCamera", bpy.data.cameras.new("MogulReviewCamera"))
    col.objects.link(cam)
    cam.data.sensor_fit = "VERTICAL"
    cam.data.clip_start = 0.1
    cam.data.clip_end = 5000.0
    scene.camera = cam

    scene.world = _world("MogulReviewWorld", SKY, SKY_STRENGTH)
    try:
        scene.render.engine = "BLENDER_EEVEE"
    except TypeError as e:  # the message lists the engines of this Blender
        raise RuntimeError(f"review_kit needs EEVEE: {e}")
    scene.eevee.taa_render_samples = SAMPLES
    scene.view_settings.view_transform = VIEW_TRANSFORM
    scene.view_settings.look = "None"
    scene.view_settings.exposure = 0.0
    scene.view_settings.gamma = 1.0
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = False
    for p in _STAMPS:  # no date, time or render-time text chunks: a second run writes the same bytes
        setattr(scene.render, p, False)
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    return sun, cam


# --- shots -------------------------------------------------------------------------------------------------------

def _bounds(objects):
    pts = [o.matrix_world @ Vector(c) for o in objects for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return lo, hi, pts


def _aim(cam, eye, target, fov, frame):
    scene = bpy.context.scene
    cam.data.angle_y = fov
    cam.location = eye
    cam.rotation_euler = (Vector(target) - Vector(eye)).to_track_quat("-Z", "Y").to_euler()
    scene.render.resolution_x, scene.render.resolution_y = frame
    bpy.context.view_layer.update()


def _render(path):
    scene = bpy.context.scene
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    return path


def _orbit(target, distance, pitch_deg, yaw):
    p = math.radians(pitch_deg)
    h = Vector((math.sin(yaw), -math.cos(yaw), 0.0))   # yaw 0: in front of the model (towards -Y)
    return Vector(target) + distance * (h * math.cos(p) + Vector((0, 0, math.sin(p))))


def _fit_distance(radius, fov, frame):
    """Distance at which a sphere of `radius` fills the frame's shorter side."""
    aspect = frame[0] / frame[1]
    half = min(fov / 2, math.atan(math.tan(fov / 2) * aspect))
    return radius / math.sin(half) * 0.8   # the bounding sphere is loose: frame a little tighter


def crop_true_pixels(frame_path, points, cam, out_path, scale=CROP_SCALE, pad=2):
    """Crops the rendered frame to the projected bounding box of `points` and enlarges it `scale` x (nearest)."""
    scene = bpy.context.scene
    w, h = scene.render.resolution_x, scene.render.resolution_y
    xs, ys = [], []
    for p in points:
        v = world_to_camera_view(scene, cam, p)
        xs.append(v.x * w)
        ys.append(v.y * h)
    x0, x1 = max(0, int(math.floor(min(xs))) - pad), min(w, int(math.ceil(max(xs))) + pad)
    y0, y1 = max(0, int(math.floor(min(ys))) - pad), min(h, int(math.ceil(max(ys))) + pad)
    img = bpy.data.images.load(frame_path, check_existing=False)
    try:
        px = np.empty(img.size[0] * img.size[1] * 4, dtype=np.float32)
        img.pixels.foreach_get(px)
        px = px.reshape(img.size[1], img.size[0], 4)   # rows from the bottom
    finally:
        bpy.data.images.remove(img)
    crop = px[y0:y1, x0:x1]
    big = np.repeat(np.repeat(crop, scale, axis=0), scale, axis=1)
    out = bpy.data.images.new("MogulReviewCrop", big.shape[1], big.shape[0], alpha=True)
    try:
        out.pixels.foreach_set(big.ravel())
        out.filepath_raw = out_path
        out.file_format = "PNG"
        out.save()
    finally:
        bpy.data.images.remove(out)
    return out_path, (x1 - x0, y1 - y0)


def _glow(saved, on):
    """Night: the glazing materials glow gold (or stop glowing)."""
    for name in GLOW_MATERIALS:
        mat = bpy.data.materials.get(name)
        if mat is None or not mat.use_nodes:
            continue
        saved.keep_material(mat)
        bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        colour = bsdf.inputs["Emission Color"]
        for l in list(mat.node_tree.links):
            if l.to_socket == colour and on:
                mat.node_tree.links.remove(l)
        if on:
            colour.default_value = (*GOLD, 1.0)
            bsdf.inputs["Emission Strength"].default_value = GLOW_STRENGTH
        else:
            original = saved.materials[name]
            colour.default_value = original[0]
            bsdf.inputs["Emission Strength"].default_value = 0.0


def _set_visible(objects, show_caps, lod=0):
    for o in objects:
        if o.type != "MESH":
            continue
        o.hide_render = mb.lod_of(o.name) != lod or (SNOW_CAP in o.name and not show_caps)


def review(root, element, old=None, area="test", model=None, folder=None, night=True, report=True,
           glow=True):
    """Renders the review set of the model under `root` (an object or its name) into
    art/blender/<area>/review/<model>/ (or `folder`); `old` is the old model's root for the close views. Returns
    {name: path} and, with `report`, the triangle report text under "triangles". Restores the scene afterwards.
    `glow=False` keeps the glazing dark in the night renders too, for buildings that are never lit at night (the ski
    school, building-night-lights)."""
    root = bpy.data.objects[root] if isinstance(root, str) else root
    old = bpy.data.objects[old] if isinstance(old, str) else old
    model = model or root.name
    folder = folder or os.path.join(HERE, area, "review", model)
    os.makedirs(folder, exist_ok=True)
    scene = bpy.context.scene
    saved = _Saved(scene)
    out = {}
    try:
        _remove_stage()
        sun, cam = build_stage(scene)
        stage = set(bpy.data.collections[STAGE].objects)
        new_objs = [root, *root.children_recursive]
        old_objs = [old, *old.children_recursive] if old is not None else []
        keep = set(new_objs) | set(old_objs) | stage
        for o in scene.objects:
            if o not in keep:
                o.hide_render = True
        if old is not None:
            old.hide_render = True
            for o in old_objs:
                o.hide_render = True

        _set_visible(new_objs, show_caps=True)
        meshes = [o for o in new_objs if o.type == "MESH" and not o.hide_render]
        lo, hi, pts = _bounds(meshes)
        centre = (lo + hi) / 2
        radius = (hi - lo).length / 2
        limits = camera_limits()

        # Game camera, Heavy snow
        for d in GAME_DISTANCES:
            _aim(cam, _orbit(centre, d, game_pitch(d, limits), GAME_YAW), centre, GAME_FOV, GAME_FRAME)
            path = _render(os.path.join(folder, f"game_{d}m.png"))
            out[f"game_{d}m"] = path
            crop, size = crop_true_pixels(path, pts, cam, os.path.join(folder, f"game_{d}m_crop_x{CROP_SCALE}.png"))
            out[f"game_{d}m_crop"] = crop
            out[f"game_{d}m_pixels"] = size

        # Close views: front and back, bare and Heavy, the old model beside the new one
        width = hi.x - lo.x
        if old is not None:
            olo, ohi, _ = _bounds([o for o in old_objs if o.type == "MESH"])
            saved.move(old, old.location + Vector((hi.x + 3.0 - olo.x, 0.0, 0.0)))
            bpy.context.view_layer.update()
            for o in old_objs:
                o.hide_render = o.type != "MESH" or mb.lod_of(o.name) != 0
            olo, ohi, _ = _bounds([o for o in old_objs if o.type == "MESH" and not o.hide_render])
            lo2 = Vector((min(lo.x, olo.x), min(lo.y, olo.y), min(lo.z, olo.z)))
            hi2 = Vector((max(hi.x, ohi.x), max(hi.y, ohi.y), max(hi.z, ohi.z)))
        else:
            lo2, hi2 = lo, hi
        c2 = (lo2 + hi2) / 2
        r2 = (hi2 - lo2).length / 2
        for side, yaw in (("front", math.radians(-25.0)), ("back", math.radians(155.0))):
            for snow in ("bare", "heavy"):
                _set_visible(new_objs, show_caps=snow == "heavy")
                d = _fit_distance(r2, CLOSE_FOV, CLOSE_FRAME)
                _aim(cam, _orbit(c2, d, 18.0, yaw), c2, CLOSE_FOV, CLOSE_FRAME)
                out[f"close_{side}_{snow}"] = _render(os.path.join(folder, f"close_{side}_{snow}.png"))
        if old is not None:
            for o in old_objs:
                o.hide_render = True
            old.location = saved.locations[old.name]
            bpy.context.view_layer.update()

        # Thumbnail: bare, day, square
        _set_visible(new_objs, show_caps=False)
        thumb_fov = math.radians(30.0)
        d = _fit_distance(radius, thumb_fov, (THUMBNAIL, THUMBNAIL))
        thumb_eye = _orbit(centre, d, 28.0, math.radians(-35.0))
        _aim(cam, thumb_eye, centre, thumb_fov, (THUMBNAIL, THUMBNAIL))
        out["thumbnail"] = _render(os.path.join(folder, "thumbnail.png"))

        if night:
            sun.data.energy = MOON_STRENGTH
            sun.data.color = MOON_COLOUR
            sun.rotation_euler = Vector((-0.6, 0.5, -0.62)).normalized().to_track_quat("-Z", "Y").to_euler()
            scene.world = _world("MogulReviewNight", NIGHT_SKY, NIGHT_SKY_STRENGTH)
            # The build thumbnail stays dark at night: no glow.
            _glow(saved, False)
            _aim(cam, thumb_eye, centre, thumb_fov, (THUMBNAIL, THUMBNAIL))
            out["night_thumbnail"] = _render(os.path.join(folder, "night_thumbnail.png"))
            _glow(saved, glow)
            _set_visible(new_objs, show_caps=True)
            _aim(cam, _orbit(centre, 150, game_pitch(150, limits), GAME_YAW), centre, GAME_FOV, GAME_FRAME)
            out["night_150m"] = _render(os.path.join(folder, "night_150m.png"))
            d = _fit_distance(radius, CLOSE_FOV, CLOSE_FRAME)
            _aim(cam, _orbit(centre, d, 15.0, math.radians(-25.0)), centre, CLOSE_FOV, CLOSE_FRAME)
            out["night_close"] = _render(os.path.join(folder, "night_close.png"))

        if report:
            text, over = mb.triangle_report(root, element, os.path.join(folder, "triangles.txt"))
            out["triangles"] = text
            out["over_budget"] = over
    finally:
        _remove_stage()
        saved.restore()
    return out
