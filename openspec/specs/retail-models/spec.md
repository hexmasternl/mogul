# retail-models Specification

## Purpose

TBD - created by archiving change game-play-ski-rental-and-shop. Update Purpose after archive.

## Requirements

### Requirement: One model per design at real scale

Each of the 4 retail designs SHALL have its own model at real scale (1 unit = 1 m). The building and its forecourt MUST fit within the design's catalogue footprint, with a roof overhang of no more than 1.2 m past the walls, and the entrance door MUST face the front edge of the footprint.

#### Scenario: Fits its footprint
- **WHEN** the Ski rental model is measured
- **THEN** its walls and forecourt fit within 16 × 12 m, its roof reaches no more than 1.2 m past its walls, and its door is on the front

### Requirement: Rental and shop told apart

A player SHALL be able to tell a rental from a shop, and both from the other buildings, at the default game camera distance by outside features only. Both rental designs MUST show a rack of skis and snowboards beside the entrance and a rental sign; both shop designs MUST show a large shop window on the front and a shop sign that differs from the rental sign. A slope-side design MUST read as the smaller sibling of its village design (same sign and roof colours).

#### Scenario: Side by side
- **WHEN** the four retail designs, a ski school and a rescue station stand side by side and are viewed at the default game camera distance
- **THEN** each can be named from its shape and markings alone

### Requirement: Alpine style from the shared palette

Retail models SHALL follow the game's art direction: low-to-mid poly, real proportions, pitched roofs, timber and plaster on a stone base, and materials taken from the shared palette atlas and the shared snow-collecting roof material only.

#### Scenario: Shared materials
- **WHEN** the materials of the four retail models are listed
- **THEN** they use only the shared palette atlas and the shared snow-collecting roof material

### Requirement: Triangle budgets, levels of detail and snow

Each retail model SHALL have a detailed level, a simplified level and a distant impostor, and switch between them by distance. The detailed level MUST stay within 4,000 triangles for the village designs and 2,500 for the slope-side designs, including snow geometry; the simplified level within 30% of that; the impostor within 12 triangles. Each model MUST show the four building snow levels like the other buildings.

#### Scenario: Budget check
- **WHEN** the detailed Ski rental is shown with Heavy snow
- **THEN** it has no more than 4,000 triangles

#### Scenario: Distance switch
- **WHEN** the camera moves away from a retail building until it is a few pixels tall
- **THEN** the building is drawn as its impostor
