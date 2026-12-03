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

Apartment models SHALL follow the game's art direction: low-to-mid poly, real proportions, timber upper walls with a stone or plastered base, pitched roofs, and materials taken from the shared palette atlas rather than a unique texture per model.

#### Scenario: Shared materials
- **WHEN** the materials of the 8 apartment models are listed
- **THEN** they use only the shared palette atlas and the shared snow-collecting roof material

### Requirement: Triangle budgets and levels of detail

Each apartment model SHALL have a detailed level, a simplified level and a distant impostor, and switch between them by distance. A detailed model MUST stay within 4,000 triangles for Small and Medium, 6,000 for Double and 8,000 for Large, including its snow geometry; the simplified level within 30% of that; the impostor within 12 triangles.

#### Scenario: Budget check
- **WHEN** the detailed Luxurious Large model is shown with heavy snow
- **THEN** it has no more than 8,000 triangles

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

None SHALL show bare roofs. Light MUST show a patchy dusting through which the roof shows. Moderate MUST fully cover the roofs, window ledges and balcony floors with a thin layer. Heavy MUST add a thick, rounded snow cap on the roofs that overhangs the eaves, plus snow piled on balcony rails and window ledges.

#### Scenario: Light versus Moderate
- **WHEN** the same apartment is shown with Light and then Moderate snow
- **THEN** the roof shows through the snow at Light and is fully white at Moderate

#### Scenario: Heavy has volume
- **WHEN** the same apartment is shown with Moderate and then Heavy snow
- **THEN** at Heavy the roof snow has visible thickness and overhangs the roof edge, and the balcony rails carry snow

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
