# amenity-models Specification

## Purpose

TBD - created by archiving change game-play-guest-amenities. Update Purpose after archive.

## Requirements

### Requirement: One model per amenity

Each amenity SHALL have one model at real scale (1 unit = 1 m), in the alpine style of the other service buildings: timber walls on a stone base under a pitched roof, built from the shared palette and materials. Each model MUST fit inside its catalogue footprint, its roof MUST reach no more than 1.2 m past its walls, and its entrance MUST face the front edge.

#### Scenario: Models fit
- **WHEN** each amenity model is measured
- **THEN** it lies inside its footprint, its roof overhang is at most 1.2 m and its entrance faces the front edge

### Requirement: Snow levels

Each amenity model SHALL show the same four snow levels on its roof as the other buildings, following the snow cover at its position.

#### Scenario: Snow on the roof
- **WHEN** the snow cover at a Toilet block rises from none to deep
- **THEN** its roof passes through the four snow levels like a nearby apartment

### Requirement: Performance budget

Each amenity model SHALL have a detailed level, a simplified level and a distant impostor, and switch between them by distance. The detailed level MUST stay within 2,500 triangles including snow geometry, the simplified level within 30 % of that, and the impostor within 12 triangles. Every level MUST use only the shared palette atlas and the shared snow-collecting roof material.

#### Scenario: Budget check
- **WHEN** the automated model check runs over the amenity prefabs
- **THEN** every prefab is within the triangle budget and uses only shared materials

#### Scenario: Distance switch
- **WHEN** the camera moves away from a Locker room until it is a few pixels tall
- **THEN** the Locker room is drawn as its impostor

### Requirement: Amenities told apart

A player SHALL be able to name each amenity at the default game camera distance from its outside alone, and tell it from the retail and service buildings. The Lift pass office MUST show two lit ticket windows under one canopy, a queue rail in front and a blue sign with a pass mark. The Locker room MUST show a glazed front with rows of coloured locker doors behind it and a green sign with a key mark. The Toilet block MUST show two doors and a teal sign with pictograms.

#### Scenario: Side by side
- **WHEN** the three amenities, a slope-side rental and a rescue station stand side by side and are viewed at the default game camera distance
- **THEN** each amenity can be named from its shape and markings alone

### Requirement: Placeholder only without models

The world and the placement preview SHALL show an amenity with its model. The code-built placeholder MUST NOT be shown while the models are loaded; it is only a fallback when they are not, as in edit-mode tests.

#### Scenario: Placed in the game
- **WHEN** a Lift pass office is placed in the Game scene
- **THEN** it is shown with its model, not with the placeholder

#### Scenario: Preview
- **WHEN** the player is placing a Toilet block
- **THEN** the preview shows the Toilet block model
