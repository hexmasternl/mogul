# model-detail-standard Specification

## Purpose

TBD - created by archiving change game-art-detail-foundation. Update Purpose after archive.

## Requirements

### Requirement: Surface detail from one shared detail atlas

Every converted model SHALL take its colour from the shared palette atlas and its surface detail from one shared detail atlas, multiplied together. The atlas MUST hold the detail kinds of look-and-feel §8.3 (`plain`, `planks_h`, `planks_v`, `louvre`, `plaster`, `shingle`, `logends`, `metal`, `glass`, `snow`, `fabric`), each as a greyscale tint with a subtle normal and a smoothness. No converted model SHALL use a texture of its own.

#### Scenario: One plank texture in any colour
- **WHEN** two converted buildings use `planks_h` cladding, one in `timber` and one in `timber-dark`
- **THEN** both show the same board pattern, each in its own palette colour

#### Scenario: Recolouring is a palette change
- **WHEN** the palette swatch of a converted model's surface changes
- **THEN** the surface shows the new colour with the same detail pattern, without any change to the detail atlas

#### Scenario: Unknown kind falls back to plain
- **WHEN** a face is tagged with a detail kind the atlas has no cell for
- **THEN** it renders with the `plain` detail and the export reports the face count of the unknown kind

### Requirement: Detail at real-world scale

The detail of a surface SHALL be mapped at real-world scale, projected along the face normal's dominant axis, so a detail pattern has the same size on every model regardless of the model's size or placement: horizontal boards 16 cm high, vertical boards 20 cm wide, shingles 40 × 26 cm, louvre slats 5.5 cm. The pattern MUST tile without visible seams at the cell edges.

#### Scenario: Same board height on a small and a large building
- **WHEN** a small and a large converted building with `planks_h` cladding stand side by side
- **THEN** their boards are 16 cm high on both

#### Scenario: No seams across a large wall
- **WHEN** a 12 m wide wall with `planks_h` is seen at the closest zoom
- **THEN** the boards continue across the tile edges without a visible seam or jump

### Requirement: Baked ambient occlusion and weathering

Every converted model SHALL carry ambient occlusion baked into its vertex colour, with an occlusion distance of 1.2 m and the remap `ao = 0.3 + 0.7 × ao^0.85`. The body MUST be baked with its snow cap hidden and the cap with the body under it. Non-snow faces below 0.6 m SHALL darken linearly to 84 % at the ground; no other weathering (streaks, rust, damage) SHALL be added.

#### Scenario: Dark under the eaves, bright on open walls
- **WHEN** a converted building is seen in daylight
- **THEN** the wall just under the roof overhang is visibly darker than the middle of the open wall, and no surface is darker than 30 % of its unoccluded brightness from AO alone

#### Scenario: Bare day looks right
- **WHEN** a converted building with a snow cap is shown with no snow
- **THEN** its roof and walls show no dark shadow of the hidden snow cap

#### Scenario: Foot of the wall
- **WHEN** a wall face reaches down to the ground
- **THEN** it darkens gradually over its lowest 0.6 m to 84 % at the ground

### Requirement: Snow on snow stays bright

Snow faces SHALL be shaded from a cold blue in their folds to snow white on top, driven by their ambient occlusion, as in look-and-feel §8.3. Snow faces lying on other snow (below 0.15 m) MUST keep full brightness, so no dark contact line appears where modelled snow meets ground snow.

#### Scenario: Snow bank meets ground snow
- **WHEN** a Heavy-snow bank beside a converted building is seen from the game camera
- **THEN** there is no dark line where the bank meets the ground snow

#### Scenario: Snow cap folds
- **WHEN** a Heavy-snow roof cap is seen close up
- **THEN** its lip and folds show a cold blue shade and its top is snow white

### Requirement: Shared materials keep batching and instancing

All converted models SHALL share one detail material for their body and one detail variant of the snow-collecting roof material per snow level, with no material per object, per detail kind or per instance. A scene of converted models MUST batch and instance at least as well as the same scene with the same models on today's palette material.

#### Scenario: One material for every kind
- **WHEN** a converted model uses five detail kinds
- **THEN** its body renders with the one shared detail material

#### Scenario: Village of copies
- **WHEN** 200 copies of the detail sample model are drawn, day and night
- **THEN** the frame draws no more batches than 200 copies of the same model on today's palette material, and the frame times are recorded

### Requirement: Snow-collecting roofs keep collecting snow

Roofs of converted buildings SHALL keep collecting snow with the shared snow coverage at the Light and Moderate snow levels, as unconverted roofs do today, while showing their detail kind (for example slate shingles) where the snow does not cover them.

#### Scenario: Moderate snow on a shingle roof
- **WHEN** a converted building with a `shingle` roof is shown at the Moderate snow level
- **THEN** the roof is covered by the shared snow coverage, and the shingles show where the coverage leaves them bare

### Requirement: Converted and unconverted models live side by side

Models that are not converted SHALL keep today's materials and look exactly as before. A converted and an unconverted model MUST be placeable in the same scene without errors, and converting a model MUST NOT change how any other model looks.

#### Scenario: Mixed village
- **WHEN** the detail sample model stands next to an unconverted apartment
- **THEN** the unconverted apartment looks as it did before this change and both render without errors

### Requirement: Night glazing and dark previews on converted models

Converted models SHALL keep the night lights of `building-night-lights`: glazing tagged with a window seed glows `gold` after dark on buildings that have a light class, and is shown with the daytime glass look by day. Build cards, placement previews, thumbnails and the model gallery MUST stay dark. The detail texture MUST NOT turn a lit window into a patterned or dark one.

#### Scenario: Lit window on a converted model
- **WHEN** the detail sample model is spawned with an accommodation light class and seen at 20:30
- **THEN** its tagged glazing glows warm `gold` like an unconverted building's windows

#### Scenario: Thumbnail stays dark
- **WHEN** a thumbnail of a converted model is rendered at night time
- **THEN** none of its windows or lamps are lit

### Requirement: UV channel layout of converted models

Every converted model SHALL be exported with this channel layout: UV set 0 holds the palette swatch, UV set 1 holds the `Detail` coordinates in metres, and the night-light data sits on the next free UV sets (2 and up). The vertex colour holds the baked ambient occlusion and the face's detail kind. Importing a converted model MUST keep every one of these channels.

#### Scenario: Channels survive the import
- **WHEN** the detail sample model is exported from Blender and imported into Unity
- **THEN** the mesh has UV sets 0 and 1, the night-light UV set, and vertex colours, with the same values as in Blender

#### Scenario: Detail never read as a window seed
- **WHEN** a converted model with no glazing is seen at night
- **THEN** none of its faces glow

### Requirement: Low-tier fallback

On the Low quality tier, converted models SHALL keep the palette colour, the detail tint and the baked ambient occlusion, and MAY drop the detail normal and smoothness maps. Switching the quality tier MUST NOT need a different model or material asset.

#### Scenario: Low tier
- **WHEN** the quality tier is set to Low
- **THEN** converted models still show their board and shingle patterns and their AO, without the normal-map relief

### Requirement: Review set for every converted model

Every converted model SHALL be judged with the same review set of look-and-feel §8.10, produced by its build script from the shared review module: the game camera at 40, 150 and 350 m with a true-pixel crop enlarged 4 ×, close views (old and new, bare and Heavy, front and back), a 512 × 512 thumbnail and a night render at 21:00. Running the script again MUST give the same pictures.

#### Scenario: Review set of the detail sample
- **WHEN** the detail sample model's script runs its review
- **THEN** it writes the stage renders at 40, 150 and 350 m, the true-pixel crops, the close views, the thumbnail and the night renders

#### Scenario: Same stage for every model
- **WHEN** two different converted models are reviewed
- **THEN** both are rendered with the same sun, sky, ground, view transform and camera settings

### Requirement: Triangle report against the budgets

Every converted model's script SHALL report the triangles per object and level of detail, including the snow cap, against the LOD0 budget of look-and-feel §5 for its element, and LOD1 against its allowed share of LOD0 (30 % unless the budget says otherwise). A model over its budget MUST be flagged in the report.

#### Scenario: Within budget
- **WHEN** a model's LOD0 and LOD1 triangle counts are within their budgets
- **THEN** the report lists them as within budget

#### Scenario: Over budget
- **WHEN** a model's LOD0 has more triangles than its §5 budget
- **THEN** the report flags it as over budget with the excess
