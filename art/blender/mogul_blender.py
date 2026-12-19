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
import math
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

# The sign cell (game-art-detail-tow-lifts design D4): the last palette cell is a small shared sign atlas of 4 x 4
# glyph cells of 8 x 8 px, counted left to right from the top: the digits 0-9 (glyphs 0-9), a drag-lift pictogram
# (10, kept in the atlas but not on the tow signs: at 5 x 7 px it read as a digit), blank (11-15). White 5 x 7 glyphs on an enamel navy plate. Number quads point their UV0 at a glyph; the game
# re-points them at the lift's or pole's number (Mogul.Presentation.Lifts.LiftSignGlyphs mirrors this layout).
SIGN_CELL = 63
SIGN_GRID = 4
SIGN_PLATE = "1f2f55"
SIGN_INK = "ffffff"
GLYPH_PICTOGRAM = 10
GLYPH_BLANK = 11     # the tens slot of a number below 10 (no leading zero)
GLYPHS = (  # 5 x 7, top row first, bit 4 = leftmost column (the slope marker font, SlopeMarkerDigits)
    (0x0E, 0x11, 0x13, 0x15, 0x19, 0x11, 0x0E), (0x04, 0x0C, 0x04, 0x04, 0x04, 0x04, 0x0E),
    (0x0E, 0x11, 0x01, 0x02, 0x04, 0x08, 0x1F), (0x1F, 0x02, 0x04, 0x02, 0x01, 0x11, 0x0E),
    (0x02, 0x06, 0x0A, 0x12, 0x1F, 0x02, 0x02), (0x1F, 0x10, 0x1E, 0x01, 0x01, 0x11, 0x0E),
    (0x06, 0x08, 0x10, 0x1E, 0x11, 0x11, 0x0E), (0x1F, 0x01, 0x02, 0x04, 0x08, 0x08, 0x08),
    (0x0E, 0x11, 0x11, 0x0E, 0x11, 0x11, 0x0E), (0x0E, 0x11, 0x11, 0x0F, 0x01, 0x02, 0x0C),
    (0x0F, 0x03, 0x05, 0x09, 0x10, 0x00, 0x00),  # pictogram: an arrow up the slope (a T-bar read as a 1)
)
GLYPH_INSET = 0.05  # px: number quads keep their UV0 just inside the glyph cell, so the glyph is found from any corner


def glyph_uv(glyph):
    """(u0, v0, u1, v1) of a glyph cell of the sign cell, inset by GLYPH_INSET px."""
    size = CELLS * 32
    col, row = SIGN_CELL % CELLS, SIGN_CELL // CELLS
    px = 32 // SIGN_GRID
    x0 = col * 32 + (glyph % SIGN_GRID) * px
    y1 = (row + 1) * 32 - (glyph // SIGN_GRID) * px
    e = GLYPH_INSET
    return (x0 + e) / size, (y1 - px + e) / size, (x0 + px - e) / size, (y1 - e) / size


def _sign_cell_pixels():
    """{(x, y) bottom-up pixel in the cell: rgb} for the 32 x 32 sign cell."""
    plate = [int(SIGN_PLATE[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    ink = [int(SIGN_INK[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    px = 32 // SIGN_GRID
    out = {}
    for y in range(32):
        for x in range(32):
            out[(x, y)] = plate
    for g, rows in enumerate(GLYPHS):
        gx, gy_top = (g % SIGN_GRID) * px, 31 - (g // SIGN_GRID) * px   # top pixel row of the glyph cell
        for r, bits in enumerate(rows):
            for c in range(5):
                if bits & (0x10 >> c):
                    out[(gx + 1 + c, gy_top - r)] = ink
    return out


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
    ("glass", 8, 2.6, 2.6, 0.08, 0.0),       # sky gradient per 1.3 m along v, two periods per tile
    ("snow", 9, 5.0, 5.0, 0.55, 0.0),        # large soft noise, scale 1.2 (the colour comes from AO in the shader)
    ("fabric", 10, 0.5, 0.5, 0.85, 0.0),     # faint weave
    # Lifts (game-art-detail-tow-lifts task 1.3)
    ("concrete", 11, 2.0, 2.0, 0.9, 0.0),    # cast concrete: fine pores, formwork joints every 50 cm along v
    ("ladder", 12, 0.4, 0.6, 0.55, 0.3),     # a mast ladder: rails at u 0.1 / 0.3 (x = +-0.1 m), rungs 30 cm apart
    # Infrastructure (game-art-detail-infrastructure task 2.1, design D2); `concrete` (11) is shared with the lifts
    ("asphalt", 13, 2.0, 2.0, 0.85, 0.0),    # fine aggregate noise (scale 40), sparse light chips
    # Nature (game-art-detail-nature task 2.1, design D3). Only cells 14 and 15 were free, so the five planned cells
    # fold into two: `needles` holds three stripes across v (short spruce needles, long pine needles, bare twigs), each
    # periodic along u with an alpha cutout; `strata` holds the rock bedding and, mapped turned and at half scale,
    # the bark plates of the trunks and logs. Lichen is the palette's `lichen` swatch on rock faces, not a cell.
    ("needles", 14, 0.6, 0.6, 0.75, 0.0),    # 3 stripes of 0.2 m: needles, long needles, twigs; alpha cutout
    ("strata", 15, 2.0, 2.0, 0.85, 0.0),     # wavy bedding bands with cracks and joints, fine grain
)
DETAIL_SLICES = 16  # every slice holds a kind
# The stripes of the `needles` cell, as (v0, v1) in tile fractions; a card maps its width into one stripe and its
# length along u in metres (the nature exception to the planar Detail rule, design D3).
NEEDLE_STRIPES = {"needles": (0.0, 1.0 / 3.0), "needles_long": (1.0 / 3.0, 2.0 / 3.0), "twigs": (2.0 / 3.0, 1.0)}
# Share of the cell the cards stay clear of at each stripe edge, matched by the transparent gutter rows the atlas
# leaves there, so filtering and mips never pull the neighbour stripe into a card (design critic, 7.1).
NEEDLE_INSET = 0.025
ALPHA_KINDS = ("needles",)                   # kinds with an alpha cutout (the nature material clips at 0.5)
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
    col, row = SIGN_CELL % CELLS, SIGN_CELL // CELLS
    for (x, y), rgb_ in _sign_cell_pixels().items():
        start = ((row * cell + y) * size + col * cell + x) * 4
        px[start:start + 4] = list(rgb_) + [1.0]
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


# Night lights (game-play-building-night-lights design D3, game-art-detail-night-look design D1): lit parts carry
# two UV sets the palette shaders read, appended after the existing ones at export:
#   `NightLight`  x = the part's seed in (0, 1] (0 = never lit), y = kind + 0.5 + warmth lean (0 on unlit faces)
#   `NightPane`   u, v in 0..1 across the part (a window pane, a light-pool disc), 0.5, 0.5 at its centre
# Converted models: UV2 / UV3 (after `UVMap` and `Detail`); unconverted models: UV1 / UV2. Kinds: 1 window,
# 2 entrance or facade light, 3 light pool, 4 neon. The detail kit writes the kind and seed as face attributes
# (`mogul_night`, `mogul_night_seed`); without them only the "glass" swatch lights, as a window whose seed is
# hashed from its cell on a window-sized grid (all panes of one window share it). The "window" swatch (gold)
# stays the colour of lamps, head lights and lit signs.
GLAZING_SWATCHES = ("glass",)
NIGHT_LIGHT_UV = "NightLight"
NIGHT_PANE_UV = "NightPane"
NIGHT_KIND_ATTR, NIGHT_SEED_ATTR = "mogul_night", "mogul_night_seed"
NIGHT_NONE, NIGHT_WINDOW, NIGHT_ENTRANCE, NIGHT_POOL, NIGHT_NEON = range(5)
NIGHT_LEAN = {"warm": -0.3, "default": 0.0, "neutral": 0.3}
WINDOW_CELL = (1.6, 1.6, 2.8)  # metres along X, Y (Blender ground plane) and Z (one storey)


def _seed_of(ix, iy, iz):
    h = ((ix * 73856093) ^ (iy * 19349663) ^ (iz * 83492791)) & 0xFFFFFFFF
    h = (h * 2654435761) & 0xFFFFFFFF
    h ^= h >> 16
    return ((h % 65535) + 1) / 65536.0


def window_seed(centre):
    """The seed of the window around a glazing face centre: a hash of its grid cell, in (0, 1] on a 1/65536 grid."""
    return _seed_of(*(int((centre[i] // WINDOW_CELL[i])) for i in range(3)))


def part_seed(point):
    """The seed of a kit part (window, lantern) at `point`: a hash of the point on a 5 cm grid, so the LODs of one
    part share it."""
    return _seed_of(*(int(round(point[i] * 20.0)) for i in range(3)))


def night_code(kind, lean=0.0):
    """`NightLight.y`: kind + 0.5 + lean (lean clamped to -0.3..0.3); 0 for kind 0."""
    return kind + 0.5 + max(-0.3, min(0.3, lean)) if kind else 0.0


def _pane_axes(normal):
    ax, ay, az = abs(normal[0]), abs(normal[1]), abs(normal[2])
    if az >= ax and az >= ay:
        return 0, 1
    return (0, 2) if ay >= ax else (1, 2)


def tag_glazing(obj, lean=0.0, dark=False):
    """Writes the `NightLight` and `NightPane` UV sets of a mesh object; returns the number of lit faces. Kit parts
    get their pane from the extent of all faces sharing their (kind, seed) in their plane; models without `Detail`
    (unconverted) get the pane centre (0.5, 0.5). `dark` writes kind 0 and seed 0 on every face (glass and lanterns
    included), for buildings that never light (retail, building-night-lights)."""
    mesh = obj.data
    if not mesh.uv_layers:
        return 0
    converted = mesh.uv_layers.get(DETAIL_UV) is not None
    active = mesh.uv_layers.active_index
    base = mesh.uv_layers[0].data
    untag_glazing(obj)
    layer = mesh.uv_layers.new(name=NIGHT_LIGHT_UV)
    pane = mesh.uv_layers.new(name=NIGHT_PANE_UV)
    mesh.uv_layers.active_index = active
    attrs = mesh.attributes
    kinds, seeds = attrs.get(NIGHT_KIND_ATTR), attrs.get(NIGHT_SEED_ATTR)
    glazing = [swatch_uv(name) for name in GLAZING_SWATCHES]
    groups = {}
    for poly in mesh.polygons:
        kind = kinds.data[poly.index].value if kinds and not dark else 0
        seed = seeds.data[poly.index].value if seeds and kind else 0.0
        if not kind and not dark:
            u, v = base[poly.loop_indices[0]].uv
            if any(abs(u - gu) < 1e-3 and abs(v - gv) < 1e-3 for gu, gv in glazing):
                kind, seed = NIGHT_WINDOW, window_seed(poly.center)
        if kind and seed <= 0.0:
            seed = part_seed(poly.center)
        code = night_code(kind, lean) if kind else 0.0
        for li in poly.loop_indices:
            layer.data[li].uv = (seed if kind else 0.0, code)
            pane.data[li].uv = (0.5, 0.5)
        if kind:
            groups.setdefault((kind, round(seed * 65536)), []).append(poly)
    verts = mesh.vertices
    if converted:
        for polys in groups.values():
            n = sum((p.normal * p.area for p in polys), polys[0].normal * 0.0)
            i, j = _pane_axes(n if n.length > 1e-6 else polys[0].normal)
            cos = [verts[mesh.loops[li].vertex_index].co for p in polys for li in p.loop_indices]
            lo_i, hi_i = min(c[i] for c in cos), max(c[i] for c in cos)
            lo_j, hi_j = min(c[j] for c in cos), max(c[j] for c in cos)
            si, sj = max(hi_i - lo_i, 1e-4), max(hi_j - lo_j, 1e-4)
            for p in polys:
                for li in p.loop_indices:
                    co = verts[mesh.loops[li].vertex_index].co
                    pane.data[li].uv = ((co[i] - lo_i) / si, (co[j] - lo_j) / sj)
    return sum(len(p) for p in groups.values())


def untag_glazing(obj):
    for name in (NIGHT_PANE_UV, NIGHT_LIGHT_UV):
        layer = obj.data.uv_layers.get(name)
        if layer is not None:
            obj.data.uv_layers.remove(layer)


# --- detail finish (game-art-detail-foundation design D1, D2; look-and-feel §8.1, §8.3) ---------------------------

DETAIL_UV = "Detail"
AO_COLOUR = "AO"
DETAIL_MATERIAL = "MogulDetail_{}"
DETAIL_ROOF_MATERIAL = "MogulDetailRoof"
SWATCH_ATTR, KIND_ATTR, ROOF_ATTR = "mogul_swatch", "mogul_kind", "mogul_roof"


def detail_uv(normal, co):
    """The planar `Detail` coordinates in metres of a point `co` on a face with `normal` (design D1).

    The face normal's dominant axis picks the plane: X-Z for front and back faces (u = x, v = z), Y-Z for side faces
    (u = y, v = z), X-Y for floors and roofs. On a sloped Z face v runs up the slope and u along the ridge, so
    boards and shingle rows lie along the eaves whichever way the ridge runs:
        |n.x|, |n.y| < 0.001     (flat)            u = x,  v = y
        |n.y| >= |n.x|           (slope to -/+Y)   u = x,  v = -sign(n.y) * y
        otherwise                (slope to -/+X)   u = y,  v = -sign(n.x) * x
    The Unity detail shader builds its tangent frame with the same rule (tangent = d(position)/du).
    """
    ax, ay, az = abs(normal[0]), abs(normal[1]), abs(normal[2])
    if az >= ax and az >= ay:
        if ax < 1e-3 and ay < 1e-3:
            return co[0], co[1]
        if ay >= ax:
            return co[0], -math.copysign(1.0, normal[1]) * co[1]
        return co[1], -math.copysign(1.0, normal[0]) * co[0]
    if ay >= ax:
        return co[0], co[2]
    return co[1], co[2]


def _face_tags(mesh):
    """Per-polygon (swatch, kind, roof) from the kit's face attributes; None where untagged."""
    attrs = mesh.attributes
    sw, kd, rf = attrs.get(SWATCH_ATTR), attrs.get(KIND_ATTR), attrs.get(ROOF_ATTR)
    tags = []
    for i in range(len(mesh.polygons)):
        s = sw.data[i].value if sw else 0
        k = kd.data[i].value if kd else 0
        if s == 0 or k == 0:
            tags.append(None)
            continue
        kind = KIND_NAMES[k - 1] if k <= len(KIND_NAMES) else "?unknown"
        tags.append((SWATCHES[s - 1], kind, bool(rf.data[i].value) if rf else False))
    return tags


def _store_tags(mesh, tags):
    for name in (SWATCH_ATTR, KIND_ATTR, ROOF_ATTR):
        if mesh.attributes.get(name) is None:
            mesh.attributes.new(name, "INT", "FACE")
    sw, kd, rf = (mesh.attributes[n] for n in (SWATCH_ATTR, KIND_ATTR, ROOF_ATTR))
    for i, tag in enumerate(tags):
        if tag is None:
            continue
        sw.data[i].value = SWATCHES.index(tag[0]) + 1
        kd.data[i].value = kind_code(tag[1])
        rf.data[i].value = 1 if (len(tag) > 2 and tag[2]) else 0


def finish(obj, tags=None):
    """Finishes a tagged mesh object (look-and-feel §8.1 step 2): UV set 0 `UVMap` on the swatch centres, UV set 1
    `Detail` in metres (detail_uv), the corner colour `AO` (R = 1, G = kind index / 255, B = 0, A = 1) and one
    `MogulDetail_<kind>` material per kind (`MogulDetailRoof` on roof faces). `tags` optionally gives a
    (swatch, kind[, roof]) per polygon instead of the kit's face attributes. Returns a report dict with the faces
    per kind and the counts of unknown-kind and untagged faces (shaded plain, untagged ones on `timber`).

    `AO` is a float colour attribute: export_fbx writes it linear, so the values arrive in Unity unchanged."""
    mesh = obj.data
    if tags is not None:
        _store_tags(mesh, tags)
    tags = _face_tags(mesh)
    for layer in list(mesh.uv_layers):
        if layer.name not in ("UVMap", DETAIL_UV):
            mesh.uv_layers.remove(layer)
    uv0 = mesh.uv_layers.get("UVMap") or mesh.uv_layers.new(name="UVMap")
    uv1 = mesh.uv_layers.get(DETAIL_UV) or mesh.uv_layers.new(name=DETAIL_UV)
    if mesh.uv_layers[0].name != "UVMap":  # keep the order: UVMap is set 0, Detail set 1
        mesh.uv_layers.remove(uv0)
        mesh.uv_layers.remove(mesh.uv_layers[DETAIL_UV])
        uv0 = mesh.uv_layers.new(name="UVMap")
        uv1 = mesh.uv_layers.new(name=DETAIL_UV)
    mesh.uv_layers.active_index = 0
    old = mesh.color_attributes.get(AO_COLOUR)
    if old is not None:
        mesh.color_attributes.remove(old)
    ao = mesh.color_attributes.new(AO_COLOUR, "FLOAT_COLOR", "CORNER")
    mesh.color_attributes.active_color = ao
    mesh.color_attributes.render_color_index = mesh.color_attributes.find(AO_COLOUR)

    report = {"kinds": {}, "unknown": 0, "untagged": 0}
    mesh.materials.clear()
    slots = {}
    verts = mesh.vertices
    for poly, tag in zip(mesh.polygons, tags):
        if tag is None:
            report["untagged"] += 1
            tag = ("timber", "plain", False)
        swatch, kind, roof = tag
        if kind not in KIND_NAMES:
            report["unknown"] += 1
            kind = "plain"
        report["kinds"][kind] = report["kinds"].get(kind, 0) + 1
        mat_name = DETAIL_ROOF_MATERIAL if roof else DETAIL_MATERIAL.format(kind)
        if mat_name not in slots:
            slots[mat_name] = len(mesh.materials)
            mesh.materials.append(detail_roof_material() if roof else detail_material(kind))
        poly.material_index = slots[mat_name]
        su = swatch_uv(swatch)
        g = kind_index(kind) / 255.0
        n = poly.normal
        for li in poly.loop_indices:
            uv0.data[li].uv = su
            uv1.data[li].uv = detail_uv(n, verts[mesh.loops[li].vertex_index].co)
            ao.data[li].color = (1.0, g, 0.0, 1.0)
    if report["unknown"] or report["untagged"]:
        print(f"[mogul] {obj.name}: {report['unknown']} faces of an unknown kind and {report['untagged']} untagged "
              f"faces, shaded plain")
    return report


def split_snow(obj):
    """Moves the `snow` and `ice` faces of a finished object into its own object `<Name>_SnowCap_LODn` (or
    `<Name>_SnowCap` without a LOD suffix) with the same parent, collection and transform; returns it, or None
    when the object has no snow."""
    import bmesh
    tags = _face_tags(obj.data)
    snow = [t is not None and t[1] in SNOW_KINDS for t in tags]
    if not any(snow):
        return None
    base, lod = obj.name, ""
    if "_LOD" in base:
        base, lod = base.rsplit("_LOD", 1)
        lod = "_LOD" + lod
    cap = obj.copy()
    cap.data = obj.data.copy()
    cap.name = cap.data.name = f"{base}_SnowCap{lod}"
    for col in obj.users_collection:
        col.objects.link(cap)
    for target, keep_snow in ((obj, False), (cap, True)):
        bm = bmesh.new()
        bm.from_mesh(target.data)
        bm.faces.ensure_lookup_table()
        doomed = [f for f, s in zip(bm.faces, snow) if s != keep_snow]
        bmesh.ops.delete(bm, geom=doomed, context="FACES")
        bm.to_mesh(target.data)
        bm.free()
        _compact_materials(target)
    return cap


def _compact_materials(obj):
    """Drops material slots no face uses, keeping the faces on their materials."""
    mesh = obj.data
    used = sorted({p.material_index for p in mesh.polygons})
    if len(used) == len(mesh.materials):
        return
    mats = [mesh.materials[i] for i in used]
    remap = {old: new for new, old in enumerate(used)}
    indices = [remap[p.material_index] for p in mesh.polygons]
    mesh.materials.clear()
    for m in mats:
        mesh.materials.append(m)
    for p, i in zip(mesh.polygons, indices):
        p.material_index = i


# Blender review materials: the pilot's procedural look per kind (§8.3) on the Detail UV in metres, times the
# palette swatch and the AO colour's R. Unity remaps every MogulDetail_<kind> to MogulPaletteDetail.mat and
# MogulDetailRoof to the detail roof variant; these node trees only serve the review renders.
SNOW_SHADE = (0.42, 0.6, 0.86)
SNOW_WHITE = (0.96, 0.975, 1.0)


class _Nodes:
    def __init__(self, mat):
        self.nt = mat.node_tree
        self.nt.nodes.clear()
        self.x = 0

    def new(self, kind, **props):
        node = self.nt.nodes.new(kind)
        node.location = (self.x, 0)
        self.x += 180
        for k, v in props.items():
            setattr(node, k, v)
        return node

    def link(self, out, inp):
        self.nt.links.new(out, inp)

    @staticmethod
    def sock(sockets, name, stype=None):
        return next(s for s in sockets if s.name == name and (stype is None or s.type == stype) and s.enabled)

    def math(self, op, a, b=None, c=None):
        node = self.new("ShaderNodeMath", operation=op)
        for i, v in enumerate((a, b, c)):
            if v is None:
                continue
            if isinstance(v, (int, float)):
                node.inputs[i].default_value = v
            else:
                self.link(v, node.inputs[i])
        return node.outputs[0]

    def mix(self, blend, a, b, fac=1.0):
        node = self.new("ShaderNodeMix", data_type="RGBA", blend_type=blend)
        node.inputs[0].default_value = fac
        for name, v in (("A", a), ("B", b)):
            s = self.sock(node.inputs, name, "RGBA")
            if isinstance(v, tuple):
                s.default_value = (*v, 1.0) if len(v) == 3 else v
            else:
                self.link(v, s)
        return self.sock(node.outputs, "Result", "RGBA")

    def noise(self, vec, scale, detail=2.0, w=None):
        node = self.new("ShaderNodeTexNoise", noise_dimensions="3D")
        self.link(vec, node.inputs["Vector"])
        node.inputs["Scale"].default_value = scale
        node.inputs["Detail"].default_value = detail
        return node.outputs["Fac"]


def _pattern(nb, kind, uvw, u, v):
    """(tint, height) sockets of a kind's §8.3 pattern; height None means no relief."""
    m = nb.math

    def boards(coord, size, grain_vec):
        cell = m("FLOOR", m("DIVIDE", coord, size))
        frac = m("FRACT", m("DIVIDE", coord, size))
        groove = m("LESS_THAN", frac, 0.07)
        rnd = nb.new("ShaderNodeTexWhiteNoise", noise_dimensions="1D")
        nb.link(cell, rnd.inputs["W"])
        shade = m("ADD", m("MULTIPLY", m("SUBTRACT", rnd.outputs["Value"], 0.5), 0.2), 1.0)
        grain = m("ADD", m("MULTIPLY", m("SUBTRACT", nb.noise(grain_vec, 6.0, 4.0), 0.5), 0.12), 1.0)
        tint = m("MULTIPLY", m("MULTIPLY", shade, grain), m("SUBTRACT", 1.0, m("MULTIPLY", groove, 0.45)))
        return tint, m("SUBTRACT", 1.0, groove)

    def stretched(sx, sy):
        node = nb.new("ShaderNodeVectorMath", operation="MULTIPLY")
        nb.link(uvw, node.inputs[0])
        node.inputs[1].default_value = (sx, sy, 1.0)
        return node.outputs[0]

    if kind == "planks_h":
        return boards(v, 0.16, stretched(0.15, 4.0))
    if kind == "planks_v":
        return boards(u, 0.20, stretched(4.0, 0.15))
    if kind == "louvre":
        gap = m("LESS_THAN", m("FRACT", m("DIVIDE", v, 0.055)), 0.3)
        return m("SUBTRACT", 1.0, m("MULTIPLY", gap, 0.45)), m("SUBTRACT", 1.0, gap)
    if kind == "plaster":
        n = nb.noise(uvw, 22.0, 8.0)
        return m("ADD", 0.92, m("MULTIPLY", m("SUBTRACT", n, 0.5), 0.24)), n
    if kind == "shingle":
        brick = nb.new("ShaderNodeTexBrick", offset=0.5, offset_frequency=2)
        nb.link(uvw, brick.inputs["Vector"])
        brick.inputs["Scale"].default_value = 1.0
        brick.inputs["Brick Width"].default_value = 0.40
        brick.inputs["Row Height"].default_value = 0.26
        brick.inputs["Mortar Size"].default_value = 0.012
        brick.inputs["Color1"].default_value = (1.04, 1.04, 1.04, 1)
        brick.inputs["Color2"].default_value = (0.86, 0.86, 0.86, 1)
        brick.inputs["Mortar"].default_value = (0.5, 0.5, 0.5, 1)
        bw = nb.new("ShaderNodeRGBToBW")
        nb.link(brick.outputs["Color"], bw.inputs[0])
        row = m("ADD", 0.86, m("MULTIPLY", m("FRACT", m("DIVIDE", v, 0.26)), 0.16))  # darker at the lower edge
        return m("MULTIPLY", bw.outputs[0], row), m("SUBTRACT", 1.0, brick.outputs["Fac"])
    if kind == "logends":
        vor = nb.new("ShaderNodeTexVoronoi", feature="DISTANCE_TO_EDGE")
        nb.link(uvw, vor.inputs["Vector"])
        vor.inputs["Scale"].default_value = 7.0
        core = m("MINIMUM", m("MULTIPLY", vor.outputs["Distance"], 8.0), 1.0)
        return m("ADD", 0.4, m("MULTIPLY", core, 0.6)), core
    if kind == "glass":
        return m("ADD", 0.65, m("MULTIPLY", m("FRACT", m("DIVIDE", v, 1.3)), 0.35)), None
    if kind == "concrete":
        joint = m("LESS_THAN", m("FRACT", m("DIVIDE", v, 0.5)), 0.02)
        n = nb.noise(uvw, 14.0, 6.0)
        tint = m("MULTIPLY", m("ADD", 0.94, m("MULTIPLY", m("SUBTRACT", n, 0.5), 0.2)), m("SUBTRACT", 1.0, m("MULTIPLY", joint, 0.2)))
        return tint, m("SUBTRACT", 1.0, joint)
    if kind == "asphalt":
        n = nb.noise(uvw, 40.0, 4.0)
        chips = m("GREATER_THAN", nb.noise(uvw, 90.0, 2.0), 0.7)
        return m("ADD", m("ADD", 0.9, m("MULTIPLY", m("SUBTRACT", n, 0.5), 0.2)), m("MULTIPLY", chips, 0.12)), n
    if kind == "ladder":
        fu = m("FRACT", m("DIVIDE", u, 0.4))
        rail = m("MAXIMUM", m("LESS_THAN", m("ABSOLUTE", m("SUBTRACT", fu, 0.25)), 0.04),
                 m("LESS_THAN", m("ABSOLUTE", m("SUBTRACT", fu, 0.75)), 0.04))
        inside = m("GREATER_THAN", m("ABSOLUTE", m("SUBTRACT", fu, 0.5)), 0.25)  # between the rails (x within +-0.1 m)
        rung = m("MULTIPLY", inside, m("LESS_THAN", m("FRACT", m("DIVIDE", v, 0.3)), 0.1))
        bar = m("MAXIMUM", rail, rung)
        return m("SUBTRACT", 1.0, m("MULTIPLY", bar, 0.55)), bar
    scale, spread = {"plain": (10.0, 0.16), "metal": (8.0, 0.16), "fabric": (30.0, 0.1)}.get(kind, (10.0, 0.16))
    return m("ADD", 0.96, m("MULTIPLY", m("SUBTRACT", nb.noise(uvw, scale), 0.5), spread)), None


RELIEF = {"planks_h": 0.25, "planks_v": 0.25, "louvre": 0.5, "plaster": 0.18, "shingle": 0.45, "logends": 0.5,
          "snow": 0.35}
ROUGHNESS = {"ice": 0.12, "lit": 0.3}


def detail_material(kind, roof=False):
    """The Blender review material of a detail kind, `MogulDetail_<kind>` (or `MogulDetailRoof`), rebuilt on
    every call so node changes reach existing scenes."""
    name = DETAIL_ROOF_MATERIAL if roof else DETAIL_MATERIAL.format(kind)
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    nb = _Nodes(mat)
    row = {k[0]: k for k in DETAIL_KINDS}.get(kind)
    rough = ROUGHNESS.get(kind, row[4] if row else 0.8)
    metal = row[5] if row else 0.0
    uv0 = nb.new("ShaderNodeUVMap", uv_map="UVMap")
    uvd = nb.new("ShaderNodeUVMap", uv_map=DETAIL_UV)
    sep = nb.new("ShaderNodeSeparateXYZ")
    nb.link(uvd.outputs["UV"], sep.inputs[0])
    attr = nb.new("ShaderNodeVertexColor", layer_name=AO_COLOUR)
    rgb = nb.new("ShaderNodeSeparateColor")
    nb.link(attr.outputs["Color"], rgb.inputs[0])
    ao = rgb.outputs[0]
    out = nb.new("ShaderNodeOutputMaterial")
    bsdf = nb.new("ShaderNodeBsdfPrincipled")
    nb.link(bsdf.outputs[0], out.inputs["Surface"])
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    if kind == "snow":  # D5: shade blue in the folds to snow white on top by AO^1.6, soft noise +- 8 %
        fac = nb.math("POWER", ao, 1.6)
        col = nb.new("ShaderNodeMix", data_type="RGBA", blend_type="MIX")
        nb.link(fac, col.inputs[0])
        nb.sock(col.inputs, "A", "RGBA").default_value = (*SNOW_SHADE, 1)
        nb.sock(col.inputs, "B", "RGBA").default_value = (*SNOW_WHITE, 1)
        n = nb.noise(uvd.outputs["UV"], 1.2)
        tint = nb.math("ADD", 1.0, nb.math("MULTIPLY", nb.math("SUBTRACT", n, 0.5), 0.16))
        base = nb.mix("MULTIPLY", nb.sock(col.outputs, "Result", "RGBA"), _grey(nb, tint))
        height = n
    else:
        tex = nb.new("ShaderNodeTexImage", interpolation="Closest")
        tex.image = bpy.data.images.load(PALETTE_PNG, check_existing=True)
        nb.link(uv0.outputs["UV"], tex.inputs["Vector"])
        if kind in ATLAS_REVIEW_KINDS and row:
            tint, alpha = _atlas_cell(nb, uvd.outputs["UV"], row)
            height = None
            nb.link(alpha, bsdf.inputs["Alpha"])
            try:
                mat.surface_render_method = "DITHERED"
            except (AttributeError, TypeError):
                mat.blend_method = "CLIP"
            mat.use_backface_culling = False
        else:
            tint, height = _pattern(nb, kind, uvd.outputs["UV"], sep.outputs[0], sep.outputs[1])
        base = nb.mix("MULTIPLY", tex.outputs["Color"], _grey(nb, tint))
        if kind != "lit":
            base = nb.mix("MULTIPLY", base, _grey(nb, ao))
        if kind == "lit":
            nb.link(base, bsdf.inputs["Emission Color"])
            bsdf.inputs["Emission Strength"].default_value = 0.6
    nb.link(base, bsdf.inputs["Base Color"])
    if height is not None and kind in RELIEF:
        bump = nb.new("ShaderNodeBump")
        bump.inputs["Strength"].default_value = RELIEF[kind]
        bump.inputs["Distance"].default_value = 0.01
        nb.link(height, bump.inputs["Height"])
        nb.link(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


# Kinds whose review look samples the baked atlas cell itself (tint R and the alpha cutout), as the game does.
ATLAS_REVIEW_KINDS = ("needles", "strata")
DETAIL_ATLAS_PNG = os.path.join(REPO, "game", "Assets", "Mogul", "Content", "Textures", "DetailAtlas.png")


def _atlas_cell(nb, uv, row):
    """(tint, alpha) sockets of the kind's cell of DetailAtlas.png at the Detail UV (metres / tile, wrapped)."""
    index, tile_u, tile_v = row[1], row[2], row[3]
    scale = nb.new("ShaderNodeVectorMath", operation="MULTIPLY")
    nb.link(uv, scale.inputs[0])
    scale.inputs[1].default_value = (1.0 / tile_u, 1.0 / tile_v, 1.0)
    frac = nb.new("ShaderNodeVectorMath", operation="FRACTION")
    nb.link(scale.outputs[0], frac.inputs[0])
    place = nb.new("ShaderNodeVectorMath", operation="MULTIPLY_ADD")
    nb.link(frac.outputs[0], place.inputs[0])
    place.inputs[1].default_value = (0.25, 0.25, 1.0)
    place.inputs[2].default_value = ((index % 4) / 4.0, (3 - index // 4) / 4.0, 0.0)
    tex = nb.new("ShaderNodeTexImage", interpolation="Linear")
    tex.image = bpy.data.images.load(DETAIL_ATLAS_PNG, check_existing=True)
    tex.image.colorspace_settings.name = "Non-Color"
    tex.image.alpha_mode = "CHANNEL_PACKED"
    nb.link(place.outputs[0], tex.inputs["Vector"])
    rgb = nb.new("ShaderNodeSeparateColor")
    nb.link(tex.outputs["Color"], rgb.inputs[0])
    return rgb.outputs[0], tex.outputs["Alpha"]


def _grey(nb, value):
    node = nb.new("ShaderNodeCombineColor")
    for i in range(3):
        nb.link(value, node.inputs[i])
    return node.outputs[0]


def detail_roof_material():
    """`MogulDetailRoof`: the review look of a snow-collecting roof (slate shingles); Unity remaps it to the detail
    roof variant, which adds the shared snow coverage per snow level."""
    return detail_material("shingle", roof=True)


# --- ambient occlusion (look-and-feel §8.4, design D6) ------------------------------------------------------------

AO_SAMPLES = 96
AO_DISTANCE = 1.2
AO_FLOOR, AO_GAMMA = 0.3, 0.85          # ao = 0.3 + 0.7 * ao^0.85
SNOW_ON_SNOW_Z = 0.15                   # snow below this lies on ground snow: AO 1.0
WEATHER_Z, WEATHER_MIN = 0.6, 0.84      # non-snow faces darken linearly to 84 % at the ground below 0.6 m
_BAKE_LAYER = "AO_bake"


def _settings_snapshot(scene):
    """The render settings bake_ao changes, to restore them afterwards."""
    world = scene.world
    return {
        "engine": scene.render.engine,
        "samples": scene.cycles.samples,
        "device": scene.cycles.device,
        "target": scene.render.bake.target,
        "selected_to_active": scene.render.bake.use_selected_to_active,
        "world": world,
        "distance": world.light_settings.distance if world else None,
    }


def _settings_restore(scene, s):
    scene.render.engine = s["engine"]
    scene.cycles.samples = s["samples"]
    scene.cycles.device = s["device"]
    scene.render.bake.target = s["target"]
    scene.render.bake.use_selected_to_active = s["selected_to_active"]
    if s["world"] is not None:
        s["world"].light_settings.distance = s["distance"]
    scene.world = s["world"]


def _bake_raw(obj, scene):
    """Cycles AO bake of one object into a temporary corner colour; returns the per-corner AO values."""
    mesh = obj.data
    active = mesh.color_attributes.active_color_name
    tmp = mesh.color_attributes.new(_BAKE_LAYER, "FLOAT_COLOR", "CORNER")
    mesh.color_attributes.active_color = tmp
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    hidden = obj.hide_render
    obj.hide_render = False
    try:
        result = bpy.ops.object.bake(type="AO", target="VERTEX_COLORS")
        if "FINISHED" not in result:
            raise RuntimeError(f"AO bake of {obj.name} failed: {result}")
        tmp = mesh.color_attributes[_BAKE_LAYER]
        values = [tmp.data[i].color[0] for i in range(len(mesh.loops))]
    finally:
        obj.hide_render = hidden
        mesh.color_attributes.remove(mesh.color_attributes[_BAKE_LAYER])
        if active and mesh.color_attributes.get(active) is not None:
            mesh.color_attributes.active_color = mesh.color_attributes[active]
    return values


def _apply_ao(obj, raw):
    """Remap, snow on snow and weathering of the baked values into the AO colour's R (G keeps the kind)."""
    mesh = obj.data
    ao = mesh.color_attributes[AO_COLOUR]
    tags = _face_tags(mesh)
    world = obj.matrix_world
    out = []
    for poly, tag in zip(mesh.polygons, tags):
        snow = tag is not None and tag[1] in SNOW_KINDS
        for li in poly.loop_indices:
            z = (world @ mesh.vertices[mesh.loops[li].vertex_index].co).z
            value = AO_FLOOR + (1.0 - AO_FLOOR) * max(0.0, min(1.0, raw[li])) ** AO_GAMMA
            if snow and z < SNOW_ON_SNOW_Z:
                value = 1.0
            elif not snow and z < WEATHER_Z:
                value *= WEATHER_MIN + (1.0 - WEATHER_MIN) * max(0.0, z) / WEATHER_Z
            c = ao.data[li].color
            ao.data[li].color = (value, c[1], c[2], 1.0)
            out.append(value)
    return out


def bake_ao(body, cap=None, ground=True, samples=AO_SAMPLES, distance=AO_DISTANCE):
    """Bakes the ambient occlusion of a finished body (and its snow cap) into the `AO` colour's R (§8.4):
    Cycles AO to vertex colours, `samples` samples, AO distance `distance` m; the body with the cap hidden, the
    cap with the body under it; then the remap 0.3 + 0.7 x ao^0.85, snow on snow (snow faces below 0.15 m) 1.0
    and weathering of non-snow faces below 0.6 m to 84 % at the ground. Only the body, the cap and (with `ground`)
    a temporary ground plane at z = 0 occlude; every other object is hidden from the bake. The scene's render
    settings, world and visibility are restored afterwards. Returns {name: (min, max, mean before the remap,
    mean after)} per baked object."""
    scene = bpy.context.scene
    snap = _settings_snapshot(scene)
    others = {o: o.hide_render for o in scene.objects}
    selection = [o for o in bpy.context.view_layer.objects if o.select_get()]
    active = bpy.context.view_layer.objects.active
    temp = []
    stats = {}
    try:
        try:
            scene.render.engine = "CYCLES"
        except TypeError as exc:
            raise RuntimeError(f"bake_ao needs Cycles: {exc}") from exc
        scene.cycles.device = "CPU"
        scene.cycles.samples = samples
        scene.render.bake.target = "VERTEX_COLORS"
        scene.render.bake.use_selected_to_active = False
        if scene.world is None:
            scene.world = bpy.data.worlds.new("MogulBakeWorld")
            temp.append(scene.world)
        scene.world.light_settings.distance = distance
        for o in scene.objects:
            o.hide_render = True
        if ground:
            me = bpy.data.meshes.new("MogulBakeGround")
            me.from_pydata([(-60, -60, 0), (60, -60, 0), (60, 60, 0), (-60, 60, 0)], [], [(0, 1, 2, 3)])
            plane = bpy.data.objects.new("MogulBakeGround", me)
            scene.collection.objects.link(plane)
            plane.matrix_world.translation = body.matrix_world.translation
            temp += [plane, me]
        for target, visible in ((body, (body,)), (cap, (body, cap))):
            if target is None:
                continue
            for o in (body, cap):
                if o is not None:
                    o.hide_render = o not in visible
            raw = _bake_raw(target, scene)
            final = _apply_ao(target, raw)
            stats[target.name] = (min(final), max(final), sum(raw) / len(raw), sum(final) / len(final))
            target.hide_render = True
    finally:
        for o, hidden in others.items():
            o.hide_render = hidden
        for item in temp:
            if isinstance(item, bpy.types.Object):
                bpy.data.objects.remove(item)
            elif isinstance(item, bpy.types.Mesh):
                bpy.data.meshes.remove(item)
            else:
                bpy.data.worlds.remove(item)
        _settings_restore(scene, snap if snap["world"] is not None else {**snap, "world": None})
        for o in bpy.context.view_layer.objects:
            o.select_set(o in selection)
        bpy.context.view_layer.objects.active = active
    for name, (lo, hi, raw_mean, mean) in stats.items():
        print(f"[mogul] {name}: AO {lo:.2f}-{hi:.2f}, mean {raw_mean:.2f} before the remap, {mean:.2f} after")
    return stats


def triangles(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


# --- triangle budgets (look-and-feel §5, design D6) ---------------------------------------------------------------
# Triangles at LOD0 including snow, per element. LOD1 stays within `lod1_share` of the LOD0 budget (30 % unless the
# table says otherwise) or within an explicit `lod1` (and `lod2`) budget.
LOD1_SHARE = 0.3


def _b(lod0, lod1_share=LOD1_SHARE, **explicit):
    return {"lod0": lod0, "lod1_share": lod1_share, **explicit}


BUDGETS = {
    "visitor": _b(3000, lod1=900, lod2=250),
    "instructor": _b(3000, lod1=900, lod2=250),
    "apartment-small": _b(10000), "apartment-medium": _b(12000),
    "apartment-double": _b(16000), "apartment-large": _b(22000),
    "lodging-small": _b(10000), "lodging-medium": _b(14000), "lodging-large": _b(20000),  # chalet, guesthouse, hostel
    "hotel-large": _b(200000, lod1_share=0.25),  # widest Large, all modules
    "bar": _b(20000), "valley-restaurant": _b(32000), "mountain-restaurant": _b(45000), "slopeside-venue": _b(55000),
    "retail-village": _b(10000), "retail-slope": _b(6000),
    "amenity": _b(6000),  # pass office, lockers, toilets
    "garage": _b(14000), "medical-rescue": _b(10000),
    "ski-school": _b(14000), "ski-garden": _b(20000),
    "tow-station": _b(8000), "tow-pole": _b(900), "tow-carrier": _b(200),
    "chair-station": _b(12000), "chair-tower": _b(1400), "chair": _b(600),  # 450-600 by seats; the upper bound
    "detachable-terminal": _b(18000), "detachable-tower": _b(1800), "detachable-chair": _b(1000),  # 600-1,000
    "gondola-station": _b(24000), "gondola-tower": _b(2400), "gondola-cabin": _b(1400),
    "cablecar-station": _b(24000), "cablecar-tower": _b(4500), "cablecar-cabin": _b(3500),
    "groomer": _b(8000), "groomer-winch": _b(9000), "snowmobile": _b(2500), "rescue-sled": _b(3500),
    "car": _b(2500), "bus": _b(4000),
    # Infrastructure props (game-art-detail-infrastructure design D7)
    "edge-post": _b(80, lod1=24), "lamp-post": _b(500, lod1=120), "pay-machine": _b(400, lod1=100),
    "entrance-sign": _b(300, lod1=80), "bus-stop": _b(3500, lod1=900),
    "tree-spruce": _b(2500), "tree-pine": _b(2500), "tree-larch": _b(2000),
    # Rocks and small cover (game-art-detail-nature design D4, D5)
    "rock-boulder": _b(800), "rock-outcrop": _b(2500),
    "shrub": _b(300), "log": _b(400),
}


def lod_of(name):
    """The LOD level from an object's `_LODn` suffix; 0 without one."""
    if "_LOD" in name:
        tail = name.rsplit("_LOD", 1)[1]
        digits = "".join(ch for ch in tail if ch.isdigit())
        if digits:
            return int(digits)
    return 0


def lod_budget(element, lod):
    b = BUDGETS[element]
    if lod == 0:
        return b["lod0"]
    if f"lod{lod}" in b:
        return b[f"lod{lod}"]
    return round(b["lod0"] * b["lod1_share"]) if lod == 1 else None


def triangle_report(root, element, path=None):
    """The triangles per object and LOD of the model under `root` (an object or its name), snow caps included,
    against the §5 budget of `element` (a BUDGETS key). Returns (text, over) where `over` lists
    (lod, triangles, budget, excess) for every level over budget; the text flags them. Writes the text to `path`
    when given."""
    root = bpy.data.objects[root] if isinstance(root, str) else root
    meshes = sorted((o for o in [root, *root.children_recursive] if o.type == "MESH"), key=lambda o: (lod_of(o.name), o.name))
    lines = [f"Triangles of {root.name} against the {element} budget (look-and-feel §5)"]
    totals = {}
    for o in meshes:
        n = triangles(o)
        lod = lod_of(o.name)
        totals[lod] = totals.get(lod, 0) + n
        lines.append(f"  LOD{lod}  {o.name:<40} {n:>8,}")
    over = []
    for lod in sorted(totals):
        n, budget = totals[lod], lod_budget(element, lod)
        if budget is None:
            lines.append(f"LOD{lod} total {n:,} (no budget)")
            continue
        if n > budget:
            over.append((lod, n, budget, n - budget))
            lines.append(f"LOD{lod} total {n:,} / {budget:,}  OVER BUDGET by {n - budget:,} ({100.0 * (n - budget) / budget:.1f} %)")
        else:
            lines.append(f"LOD{lod} total {n:,} / {budget:,}  within budget ({100.0 * n / budget:.0f} %)")
    text = "\n".join(lines)
    print(text)
    if path:
        with open(path, "w", encoding="utf-8") as fh:
            fh.write(text + "\n")
    return text, over


def untagged_report(obj):
    """(untagged, unknown-kind) face counts of a mesh built with the detail kit; (0, 0) for models without tags."""
    attrs = obj.data.attributes
    sw, kd = attrs.get(SWATCH_ATTR), attrs.get(KIND_ATTR)
    if sw is None and kd is None:
        return 0, 0
    n = len(obj.data.polygons)
    untagged = sum(1 for i in range(n) if (sw and sw.data[i].value == 0) or (kd and kd.data[i].value == 0))
    unknown = sum(1 for i in range(n) if kd and kd.data[i].value == UNKNOWN_KIND)
    return untagged, unknown


def export_fbx(root_name, subfolder, folder=None, night_lean=0.0, dark=False):
    """Exports the empty <root_name> and its children to Models/<subfolder>/<root_name>.fbx (or into `folder`).

    UV sets go out in order: 0 `UVMap`, 1 `Detail` on finished models, then the temporary `NightLight` and
    `NightPane` layers, so the night data lands on TEXCOORD1/2 on unconverted models and TEXCOORD2/3 on converted
    ones (game-art-detail-night-look design D1). `night_lean` is the model's warmth lean (NIGHT_LEAN: -0.3 warm,
    +0.3 neutral). Colour attributes (`AO`) are written linear, so their values arrive unchanged. Warns about faces
    without a kit tag or with an unknown kind."""
    root = bpy.data.objects[root_name]
    bpy.ops.object.select_all(action="DESELECT")
    root.select_set(True)
    for child in root.children_recursive:
        child.select_set(True)
    folder = folder or os.path.join(MODELS, subfolder)
    os.makedirs(folder, exist_ok=True)
    path = os.path.join(folder, root_name + ".fbx")
    meshes = [o for o in [root, *root.children_recursive] if o.type == "MESH"]
    for o in meshes:
        untagged, unknown = untagged_report(o)
        if untagged or unknown:
            print(f"[mogul] WARNING {o.name}: {untagged} faces without a detail tag, {unknown} faces of an unknown "
                  f"kind (shaded plain)")
    glazing = sum(tag_glazing(o, night_lean, dark) for o in meshes)   # `dark`: no night light on any face
    print(f"[mogul] {root_name}: {glazing} faces tagged for night lights")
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
        colors_type="LINEAR",
    )
