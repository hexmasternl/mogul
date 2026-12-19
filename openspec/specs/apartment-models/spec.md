# apartment-models Specification

## Purpose

Defines how the 8 apartment designs look in the world: one model per design in the game's alpine style, told apart from outside by size, levels and garage base, with LODs for distance and four snow levels.

## Requirements

### Requirement: One model per design

Each of the 8 apartment designs SHALL have its own model at real scale (1 unit = 1 m). Each model's walls MUST fit its design's footprint, its roof overhang MUST be no more than 1.2 m past the footprint on any side, and each level MUST be 2.8 to 3.2 m tall.

#### Scenario: Real size
- **WHEN** the Regular Medium model is measured
- **THEN** its walls fit within 12 × 9 m, its roof reaches no more than 1.2 m past them, and its one living level is between 2.8 and 3.2 m tall

### Requirement: Designs are told apart from outside

A player SHALL be able to tell all 8 designs apart from the default game camera distance by outside features only: footprint, number of living levels and whether there is a garage base. A Luxurious model MUST show its garage level as a masonry base with at least one garage door, under the same living levels as its Regular counterpart.

#### Scenario: Garage base
- **WHEN** the Regular and Luxurious Small models stand side by side
- **THEN** both have the same living level and roof, and the Luxurious one stands on a masonry level with a garage door

#### Scenario: Double shows two homes
- **WHEN** the Regular Double model is viewed from its front
- **THEN** it shows two separate entrance doors, one for each family unit

#### Scenario: Levels readable
- **WHEN** the Regular Medium, Double and Large models are viewed from the default game camera distance
- **THEN** each shows its number of living levels through rows of windows and balconies

### Requirement: Alpine style from the shared palette

Apartment models SHALL follow the game's art direction and the look-and-feel standard: real proportions, timber upper walls with a stone or plastered base, pitched roofs, bevelled edges and modelled depth where it reads. Colour MUST come only from the shared palette atlas; surface detail only from the shared detail atlas and baked ambient occlusion, never from a unique texture or material per model.

#### Scenario: Shared materials
- **WHEN** the materials of the 8 apartment models are listed
- **THEN** they use only the shared palette atlas, the shared detail materials and the shared snow-collecting roof material, and no material belongs to one model only

#### Scenario: Baked shading
- **WHEN** an apartment is seen in daylight from the default game camera
- **THEN** corners, the area under the roof overhang and balconies, and the foot of the walls are darker than open wall faces

### Requirement: Triangle budgets and levels of detail

Each apartment model SHALL have a detailed level, a simplified level and a distant impostor, and switch between them by distance. A detailed model MUST stay within 10,000 triangles for Small, 12,000 for Medium, 16,000 for Double and 22,000 for Large, including its props and snow geometry; the simplified level within 30% of that; the impostor within 12 triangles. Props MUST appear on the detailed level only.

#### Scenario: Budget check
- **WHEN** the detailed Luxurious Large model is shown with heavy snow
- **THEN** it has no more than 22,000 triangles

#### Scenario: Simplified level
- **WHEN** the simplified level of the Regular Medium model is shown with heavy snow
- **THEN** it has no more than 3,600 triangles, shows recessed windows and the roof with its overhang, and shows no props

#### Scenario: Distance switch
- **WHEN** the camera moves away from an apartment until it is a few pixels tall
- **THEN** the apartment is drawn as its impostor

### Requirement: Four snow levels

Every apartment SHALL show exactly one of four snow levels at a time: None, Light, Moderate or Heavy. Snow appears only on upward-facing surfaces; walls and the undersides of roofs, balconies and the building stay clear at every level.

#### Scenario: Only one level at a time
- **WHEN** an apartment's snow level is changed from Light to Heavy
- **THEN** it shows Heavy snow and nothing of the Light dusting is drawn on top of it

#### Scenario: Walls stay clear
- **WHEN** any apartment is shown with Heavy snow
- **THEN** its walls show no snow

### Requirement: What each snow level looks like

None SHALL show bare roofs. Light MUST show a patchy dusting through which the roof shows. Moderate MUST fully cover the roofs, window ledges and balcony floors with a thin layer. Heavy MUST add a thick, rounded snow cap on the roofs whose uneven lip droops over the eaves, rounded snow on balcony rails, window sills, flower boxes and the chimney cap, icicles under the eaves and snow banks at the foot of the walls, with gaps in front of doors and steps.

#### Scenario: Light versus Moderate
- **WHEN** the same apartment is shown with Light and then Moderate snow
- **THEN** the roof shows through the snow at Light and is fully white at Moderate

#### Scenario: Heavy has volume
- **WHEN** the same apartment is shown with Moderate and then Heavy snow
- **THEN** at Heavy the roof snow has visible thickness and its lip hangs over and below the roof edge, and the balcony rails and window sills carry rounded snow

#### Scenario: Icicles and banks
- **WHEN** an apartment is shown with Heavy snow
- **THEN** icicles hang under its eaves and snow banks lie along its walls, with a gap in front of every entrance door

#### Scenario: No icicles below Heavy
- **WHEN** an apartment is shown with Moderate snow
- **THEN** it shows no icicles and no snow banks

### Requirement: Snow level follows the snow depth

An apartment SHALL choose its snow level from the snow depth on it: None below 1 cm, Light from 1 to under 10 cm, Moderate from 10 to under 30 cm, and Heavy from 30 cm. A new game starts with 15 cm of standing snow on buildings, and new snow adds to it. For previews and debugging, the level MUST also be settable directly.

#### Scenario: Start of game
- **WHEN** an apartment is placed in a new game before any snow has fallen
- **THEN** it shows Moderate snow

#### Scenario: Heavy snowfall
- **WHEN** 15 cm or more of new snow has fallen
- **THEN** every apartment shows Heavy snow

#### Scenario: Set directly
- **WHEN** a preview sets an apartment's snow level to None
- **THEN** it shows bare roofs regardless of the snow depth

### Requirement: Detailed building parts

Every detailed apartment model SHALL show at least: a plinth standing proud of the wall; timber plank cladding with corner boards; windows recessed into the wall with a frame, a mullion, a sill and trim; a panelled entrance door with a step, a lamp and a house number; balconies or a veranda with posts, braces and board railings and a door onto each; a roof with rafter ends, a fascia, a ridge cap, gutters, downpipes and a chimney with a cap.

#### Scenario: Recessed windows
- **WHEN** a window of any detailed apartment model is measured
- **THEN** its glass lies at least 10 cm behind the outer wall face, inside a frame with a mullion, above a sill

#### Scenario: Roof parts
- **WHEN** the Regular Small model is viewed from below its eaves
- **THEN** rafter ends, a fascia board and a gutter with a downpipe are visible

#### Scenario: Entrance
- **WHEN** the front entrance of the Regular Double model is viewed close up
- **THEN** each of its two doors has panels, a step, a lamp beside it and a house number

### Requirement: Regular and Luxurious finish

Regular and Luxurious apartments SHALL carry the same level of detail and differ in materials and extras. Regular models MUST show shutters beside their front and side windows and a roughcast plinth; Luxurious models MUST show larger glazing without shutters, a cut-stone plinth and garage level with panelled garage doors, carved balcony boards, more than one lantern and a name board.

#### Scenario: Shutters on Regular only
- **WHEN** the Regular and Luxurious Medium models stand side by side
- **THEN** the Regular one has shutters beside its windows and the Luxurious one has larger windows without shutters

#### Scenario: Garage doors
- **WHEN** the garage level of any Luxurious model is viewed close up
- **THEN** its garage doors show panels and the level shows a stone surface

### Requirement: Props around the building

Every detailed apartment model SHALL show at least three props that say people live there, such as a ski rack with skis and poles, a bench, a sledge, a firewood stack or wheelie bins. Props MUST stand within 1.5 m of the walls and MUST NOT change the apartment's footprint or placement rules.

#### Scenario: Lived in
- **WHEN** the detailed Regular Medium model is viewed from the front
- **THEN** a ski rack with skis and at least two other props stand near its walls

#### Scenario: Props do not block
- **WHEN** an apartment is placed next to another building
- **THEN** whether the placement is valid is the same as for an apartment without props, and props and snow banks never count as part of the footprint

### Requirement: Snow banks never float

A Heavy snow bank SHALL be shown only on a side of an apartment where the floor stands no more than 0.5 m above the terrain; on every other side, for example the downhill side of an apartment on poles, no bank is shown.

#### Scenario: Apartment on poles
- **WHEN** an apartment stands on poles with its downhill floor 2 m above the terrain and shows Heavy snow
- **THEN** no snow bank is shown along its downhill side, and its uphill side shows a bank
