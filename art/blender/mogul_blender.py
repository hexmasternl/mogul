"""Mogul Blender conventions: palette, swatch UVs and FBX export for Unity.

Run inside Blender (the MCP server execs this file, then calls the helpers).

Conventions
- 1 Blender unit = 1 metre, real sizes. Objects stand on the origin (pivot at ground level).
- Every model uses the one material "MogulPalette" over game/Assets/Mogul/Content/Textures/MogulPalette.png
  (256 x 256, 8 x 8 swatches of 32 px). Faces are coloured by putting all their UVs on a swatch centre.
- LODs are separate objects named <Asset>_LOD0, <Asset>_LOD1, ... under one empty named <Asset>;
  Unity builds the LODGroup from the _LOD suffixes.
- Export: FBX, Y up, -Z forward, transforms applied, scale 1 (FBX units), one file per asset into
  game/Assets/Mogul/Content/Models/{Nature,Buildings}/. Sources (.blend) live here in art/blender/ (LFS).
"""
import os
import bpy

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
PALETTE_PNG = os.path.join(REPO, "game", "Assets", "Mogul", "Content", "Textures", "MogulPalette.png")
MODELS = os.path.join(REPO, "game", "Assets", "Mogul", "Content", "Models")

# index = row * 8 + col, row 0 at the bottom of the image (UV v = 0)
SWATCHES = [
    "snow", "snow-shade", "pine", "pine-light", "bark", "larch-twig", "rock", "rock-dark",
    "timber", "timber-dark", "slate", "steel", "hay", "window", "lichen", "earth",
    "pine-dark", "bark-red",
    # Apartments (assets-apartment-assets task 3.4)
    "plaster", "stone", "glass", "timber-light",
    # Tow lifts (assets-tow-lifts task 4.2): frame colours per type, drive and ground parts
    "lift-yellow", "lift-orange", "galvanised", "motor-green", "concrete", "rubber",
    # Hotels (assets-hotel-assets task 5.2): Luxurious roof trim and name board
    "copper", "brass",
    # Fixed-grip chairlifts (assets-chair-lift-elements task 4.5): steel, seat cushion, counterweight
    "chair-steel", "cushion", "counterweight",
    # Detachable chairlifts (assets-detachable-chair-lift-models task 4.5): steel, seat padding, conveyor tyre,
    # terminal cladding. Chair covers use the extra transparent material MogulCoverGlass (smoked orange, no shadows).
    "detachable-steel", "seat-padding", "tyre", "cladding",
    # Service buildings and vehicles (game-play-build-service-buildings task 3.1): groomer red, rescue sled orange
    # and dark cab glass. Concrete grey and rubber black reuse "concrete" and "rubber".
    "signal-red", "rescue-orange", "cab-glass",
    # Ski school (assets-ski-school task 3.4): instructor suit, garden safety netting, instructors' faces
    "instructor-orange", "netting-orange", "skin",
    # Food and drink (assets-restaurants-and-bars task 3.1): "lit" warm white, magenta and cyan for signs, light
    # strips and string lights (bright colours, no light sources), parasol red and a weathered deck timber.
    "lit-warm", "lit-magenta", "lit-cyan", "parasol-red", "deck-timber",
    # Visitor characters (assets-visitor-characters task 1.2): the clothing colours not already in the palette (Classic
    # navy; Bright lemon, turquoise, pink, lime; Earth olive, sand; the Rental jacket blue) and five more skin tones.
    # Everything else reuses swatches: black "rubber", red "signal-red", white "snow", grey "concrete", orange
    # "rescue-orange", rust "copper", brown "bark", rental trousers "slate"; hair "tyre", "timber-dark", "timber",
    # "hay", "bark-red", "concrete"; skin "skin".
    "navy", "lemon", "turquoise", "pink", "lime", "olive", "sand", "rental-blue",
    "skin-pale", "skin-tan", "skin-olive", "skin-brown", "skin-dark",
    # Gondolas (game-play-gondola-lift 3.2): the two cabin colours not already in the palette (GondolaCabinColours
    # Green and Graphite); Red, Blue, Yellow and White reuse "signal-red", "rental-blue", "lift-yellow" and "snow".
    "cabin-green", "graphite",
]
COLOURS = {
    "snow": "ffffff", "snow-shade": "9cc8ee", "pine": "2e4a3a", "pine-light": "3f6b4f",
    "bark": "5a3d2b", "larch-twig": "7a6550", "rock": "6e6a68", "rock-dark": "4a4746",
    "timber": "8a5a32", "timber-dark": "5e3b1e", "slate": "3d4a57", "steel": "8a96a3",
    "hay": "c8a45a", "window": "f5b942", "lichen": "8e9a6a", "earth": "6b5a44",
    "pine-dark": "1f3329", "bark-red": "9a5a3a",
    "plaster": "e6dcc8", "stone": "8f8780", "glass": "5d7a8f", "timber-light": "b07a4a",
    "lift-yellow": "e8b422", "lift-orange": "d9622b", "galvanised": "b9c1c8", "motor-green": "3e6b4c",
    "concrete": "a7a39b", "rubber": "2a2a2a",
    "copper": "b8693d", "brass": "c9a646",
    "chair-steel": "2f5d8a", "cushion": "b03a2e", "counterweight": "7d7a74",
    "detachable-steel": "4a5560", "seat-padding": "1f4f7a", "tyre": "1a1a1a", "cladding": "c4cbd2",
    "signal-red": "d22a1e", "rescue-orange": "f26a12", "cab-glass": "22303b",
    "instructor-orange": "ff8a1c", "netting-orange": "ff5420", "skin": "d9a483",
    "lit-warm": "fff1cc", "lit-magenta": "ff3cc8", "lit-cyan": "3ce6ff", "parasol-red": "c4282e", "deck-timber": "a37a52",
    "navy": "1f2f55", "lemon": "f2d81e", "turquoise": "1fb5ad", "pink": "e8508a", "lime": "8cc63f",
    "olive": "5f6b2e", "sand": "cdb48a", "rental-blue": "1e78c8",
    "skin-pale": "f1cfb6", "skin-tan": "c08a64", "skin-olive": "a2714c", "skin-brown": "7a4a2e", "skin-dark": "4f2f1d",
    "cabin-green": "297f47", "graphite": "383b40",
}
UNUSED = "ff00ff"
CELLS = 8


# Detail kinds (game-art-detail-foundation design D2, D3; look-and-feel §8.3). The index is the face's byte in the
# G channel of the `AO` colour and the slice of the detail texture arrays. Tile sizes are whole pattern periods in
# metres along the Detail UV (u, v), so each slice wraps without a seam. Columns: name, index, tile u, tile v,
# roughness, metallic.
DETAIL_KINDS = (
    ("plain", 0, 2.0, 2.0, 0.8, 0.0),        # soft noise, scale 10
    ("planks_h", 1, 1.92, 1.92, 0.75, 0.0),  # 12 boards of 16 cm along v, grain along u
    ("planks_v", 2, 2.0, 2.0, 0.75, 0.0),    # 10 boards of 20 cm along u, grain along v
    ("louvre", 3, 1.1, 1.1, 0.6, 0.0),       # 20 slats of 5.5 cm along v
    ("plaster", 4, 1.0, 1.0, 0.92, 0.0),     # fine roughcast noise, scale 22
    ("shingle", 5, 2.0, 2.08, 0.7, 0.0),     # 5 shingles of 40 cm along u, 8 rows of 26 cm along v
    ("logends", 6, 1.0, 1.0, 0.8, 0.0),      # Voronoi cells, scale 7
    ("metal", 7, 2.0, 2.0, 0.45, 0.5),       # faint noise, scale 8
    ("glass", 8, 1.3, 1.3, 0.08, 0.0),       # sky gradient per 1.3 m along v
    ("snow", 9, 5.0, 5.0, 0.55, 0.0),        # large soft noise, scale 1.2 (the colour comes from AO in the shader)
    ("fabric", 10, 0.5, 0.5, 0.85, 0.0),     # faint weave
)
DETAIL_SLICES = 16  # slices 11-15 are reserved for later kinds and hold `plain`
# Kinds that only exist in Blender: their faces are shaded `plain` in the game (index 0). `ice` keeps its palette
# swatch (`snow-shade`), `lit` its lit-* palette swatch; the review materials give them gloss and emission.
EXTRA_KINDS = ("ice", "lit")
KIND_NAMES = tuple(k[0] for k in DETAIL_KINDS) + EXTRA_KINDS
SNOW_KINDS = ("snow", "ice")  # moved into the snow cap by split_snow
UNKNOWN_KIND = 255  # face code of a kind name not in KIND_NAMES; rendered plain, reported by finish and export


def kind_code(name):
    """The face code of a detail kind: 1 + its position in KIND_NAMES (0 means untagged), UNKNOWN_KIND if unknown."""
    try:
        return KIND_NAMES.index(name) + 1
    except ValueError:
        print(f"[mogul] unknown detail kind {name!r}: rendered as plain")
        return UNKNOWN_KIND


def kind_index(name):
    """The game index of a detail kind (G byte of the AO colour); 0 (plain) for Blender-only and unknown kinds."""
    for k in DETAIL_KINDS:
        if k[0] == name:
            return k[1]
    return 0


def swatch_uv(name):
    """UV of the centre of a swatch."""
    i = SWATCHES.index(name)
    col, row = i % CELLS, i // CELLS
    return ((col + 0.5) / CELLS, (row + 0.5) / CELLS)


def write_palette(path=PALETTE_PNG):
    """Writes the palette PNG from COLOURS: 32 px swatches, unused cells magenta so a wrong UV shows up."""
    size, cell = CELLS * 32, 32
    img = bpy.data.images.new("MogulPaletteOut", size, size, alpha=True)
    px = [0.0] * (size * size * 4)

    def rgb(hexcode):
        return [int(hexcode[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]

    for i in range(CELLS * CELLS):
        colour = rgb(COLOURS[SWATCHES[i]] if i < len(SWATCHES) else UNUSED) + [1.0]
        col, row = i % CELLS, i // CELLS
        for y in range(row * cell, (row + 1) * cell):
            start = (y * size + col * cell) * 4
            px[start:start + cell * 4] = colour * cell
    img.pixels = px
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)
    existing = bpy.data.images.get(os.path.basename(path))
    if existing is not None:
        existing.reload()
    return path


def palette_material():
    mat = bpy.data.materials.get("MogulPalette")
    if mat is None:
        mat = bpy.data.materials.new("MogulPalette")
        mat.use_nodes = True
    nodes = mat.node_tree.nodes
    bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    tex = next((n for n in nodes if n.type == "TEX_IMAGE"), None)
    if tex is None:
        tex = nodes.new("ShaderNodeTexImage")
        mat.node_tree.links.new(tex.outputs[0], bsdf.inputs[0])
    tex.image = bpy.data.images.load(PALETTE_PNG, check_existing=True)
    tex.interpolation = "Closest"
    bsdf.inputs["Roughness"].default_value = 0.9
    return mat


def paint(obj, swatch, faces=None):
    """Puts the UVs of the given faces (all by default) on one swatch and assigns the palette."""
    mesh = obj.data
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    if not mesh.materials:
        mesh.materials.append(palette_material())
    uv = mesh.uv_layers.active.data
    u, v = swatch_uv(swatch)
    for poly in mesh.polygons:
        if faces is None or poly.index in faces:
            for li in poly.loop_indices:
                uv[li].uv = (u, v)


# Night lights (game-play-building-night-lights design D3): glazing carries a per-window seed in a second UV channel
# (Unity UV2, TEXCOORD1) so the palette shader can find it. x is the seed in (0, 1], 0 on every other face; all panes
# of one window share a seed because it is hashed from the pane's cell on a window-sized grid. Only the "glass"
# swatch is glazing: "window" (gold) stays the colour of lamps, head lights and lit signs.
GLAZING_SWATCHES = ("glass",)
NIGHT_LIGHT_UV = "NightLight"
WINDOW_CELL = (1.6, 1.6, 2.8)  # metres along X, Y (Blender ground plane) and Z (one storey)


def window_seed(centre):
    """The seed of the window around a glazing face centre: a hash of its grid cell, in (0, 1] on a 1/65536 grid."""
    ix, iy, iz = (int((centre[i] // WINDOW_CELL[i])) for i in range(3))
    h = ((ix * 73856093) ^ (iy * 19349663) ^ (iz * 83492791)) & 0xFFFFFFFF
    h = (h * 2654435761) & 0xFFFFFFFF
    h ^= h >> 16
    return ((h % 65535) + 1) / 65536.0


def tag_glazing(obj):
    """Writes the night-light UV channel of a mesh object; returns the number of tagged glazing faces."""
    mesh = obj.data
    if not mesh.uv_layers:
        return 0
    active = mesh.uv_layers.active_index
    base = mesh.uv_layers[0].data
    layer = mesh.uv_layers.get(NIGHT_LIGHT_UV) or mesh.uv_layers.new(name=NIGHT_LIGHT_UV)
    mesh.uv_layers.active_index = active
    glazing = [swatch_uv(name) for name in GLAZING_SWATCHES]
    tagged = 0
    for poly in mesh.polygons:
        u, v = base[poly.loop_indices[0]].uv
        is_glass = any(abs(u - gu) < 1e-3 and abs(v - gv) < 1e-3 for gu, gv in glazing)
        seed = window_seed(poly.center) if is_glass else 0.0
        tagged += 1 if is_glass else 0
        for li in poly.loop_indices:
            layer.data[li].uv = (seed, 0.0)
    return tagged


def untag_glazing(obj):
    layer = obj.data.uv_layers.get(NIGHT_LIGHT_UV)
    if layer is not None:
        obj.data.uv_layers.remove(layer)


def triangles(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def export_fbx(root_name, subfolder):
    """Exports the empty <root_name> and its children to Models/<subfolder>/<root_name>.fbx."""
    root = bpy.data.objects[root_name]
    bpy.ops.object.select_all(action="DESELECT")
    root.select_set(True)
    for child in root.children_recursive:
        child.select_set(True)
    folder = os.path.join(MODELS, subfolder)
    os.makedirs(folder, exist_ok=True)
    path = os.path.join(folder, root_name + ".fbx")
    meshes = [o for o in [root, *root.children_recursive] if o.type == "MESH"]
    glazing = sum(tag_glazing(o) for o in meshes)
    print(f"[mogul] {root_name}: {glazing} glazing faces tagged for night lights")
    try:
        _export(path)
    finally:
        for o in meshes:
            untag_glazing(o)
    return path


def _export(path):
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"EMPTY", "MESH"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        mesh_smooth_type="FACE",
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        path_mode="STRIP",
        embed_textures=False,
    )
