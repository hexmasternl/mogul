# lodging-models Specification

## Purpose

TBD - created by archiving change game-play-chalets-guesthouses-hostels. Update Purpose after archive.

## Requirements

### Requirement: One model per design

Each of the 9 lodging designs SHALL have its own model at real scale (1 unit = 1 m). Its walls MUST fit the design's footprint, its roof overhang MUST be no more than 1.2 m past the footprint on any side, and each level MUST be 2.8 to 3.2 m tall.

#### Scenario: Real size
- **WHEN** the Guesthouse Medium model is measured
- **THEN** its walls fit within 14 × 11 m, its roof reaches no more than 1.2 m past them, and it shows 3 levels each between 2.8 and 3.2 m tall

### Requirement: Types are told apart from outside

A player SHALL be able to tell the three types apart from the default game camera distance by outside features alone: a chalet is a single timber house with a steep gable roof, a large front balcony and an outdoor deck; a guesthouse is a plastered house with painted shutters, flower boxes and a sign over its single entrance; a hostel is a longer, plainer block with rows of identical small windows, a bike and ski rack and a wide entrance. Within a type, the sizes MUST be told apart by footprint and number of levels.

#### Scenario: Side by side
- **WHEN** a Medium chalet, a Medium guesthouse and a Medium hostel stand side by side
- **THEN** each is recognisable as its type without opening its details panel

### Requirement: Alpine style from the shared palette

Lodging models SHALL follow the game's art direction: low-to-mid poly, real proportions, pitched roofs, and materials from the shared palette atlas and the shared snow-collecting roof material only.

#### Scenario: Shared materials
- **WHEN** the materials of the 9 lodging models are listed
- **THEN** they use only the shared palette atlas and the shared snow-collecting roof material

### Requirement: Triangle budgets and levels of detail

Each lodging model SHALL have a detailed level, a simplified level and a distant impostor, switched by distance. A detailed model MUST stay within 4,000 triangles for Small, 6,000 for Medium and 8,000 for Large, including snow geometry; the simplified level within 30 % of that; the impostor within 12 triangles.

#### Scenario: Budget check
- **WHEN** the detailed Hostel Large model is shown with heavy snow
- **THEN** it has no more than 8,000 triangles

### Requirement: Snow levels

Every lodging building SHALL show one of the four snow levels None, Light, Moderate or Heavy, chosen from the snow depth by the same thresholds and with the same look as apartments, and settable directly for previews.

#### Scenario: Start of game
- **WHEN** a chalet is placed in a new game before any snow has fallen
- **THEN** it shows Moderate snow
