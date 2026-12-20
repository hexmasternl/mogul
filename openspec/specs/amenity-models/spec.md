# amenity-models Specification

## Purpose

TBD - created by archiving change game-play-guest-amenities. Update Purpose after archive.

## Requirements

### Requirement: One model per amenity

Each amenity SHALL have one model at real scale (1 unit = 1 m): timber or painted-panel walls on a stone or roughcast base under a flat, shallow or pitched roof. Colour MUST come only from the palette atlas, surface detail from the detail atlas and baked ambient occlusion, signs from the sign atlas. Each model MUST fit inside its catalogue footprint, its roof MUST reach no more than 1.2 m past its walls (Heavy snow lip not counted), and its entrance MUST face the front edge.

#### Scenario: Models fit
- **WHEN** each amenity model is measured
- **THEN** it lies inside its footprint, its roof overhang is at most 1.2 m and its entrance faces the front edge

#### Scenario: Baked shading
- **WHEN** a Locker room is seen in daylight from the default game camera
- **THEN** its corners, the area under its roof edge and the foot of its walls are darker than open wall faces

### Requirement: Snow levels

Each amenity model SHALL show the same four snow levels on its roof as the other buildings, following the snow cover at its position. Heavy MUST show a thick roof cap whose uneven lip droops over the roof edge, rounded snow on canopy edges and sills, icicles under the eaves, and snow banks along the walls with a gap in front of every door. Lower levels MUST show no icicles and no banks.

#### Scenario: Snow on the roof
- **WHEN** the snow cover at a Toilet block rises from none to deep
- **THEN** its roof passes through the four snow levels like a nearby apartment

#### Scenario: Heavy detail
- **WHEN** a Lift pass office is shown with Heavy snow
- **THEN** its roof snow hangs over the roof edge, icicles hang under the eaves, and snow banks lie along the walls with a gap in front of the staff door

#### Scenario: No icicles below Heavy
- **WHEN** a Locker room is shown with Moderate snow
- **THEN** it shows no icicles and no snow banks

### Requirement: Performance budget

Each amenity model SHALL have a detailed level, a simplified level and a distant impostor, and switch between them by distance. The detailed level MUST stay within 6,000 triangles including its props and snow geometry, the simplified level within 30 % of that, and the impostor within 12 triangles. Props MUST appear on the detailed level only. Every level MUST use only the shared palette atlas, the shared detail materials and the shared snow-collecting roof material.

#### Scenario: Budget check
- **WHEN** the automated model check runs over the amenity prefabs
- **THEN** every detailed level is within 6,000 triangles, every simplified level within 1,800 and has no props, and every prefab uses only shared materials

#### Scenario: Distance switch
- **WHEN** the camera moves away from a Locker room until it is a few pixels tall
- **THEN** the Locker room is drawn as its impostor

### Requirement: Amenities told apart

A player SHALL be able to name each amenity at the default game camera distance from its outside alone, and tell it from the retail and service buildings. The Lift pass office MUST show two warm-lit ticket windows under one canopy, queue barriers and a blue sign with a pass mark. The Locker room MUST show a wide glazed entrance with coloured locker doors behind the glass and a green sign with a key mark. The Toilet block MUST show two separate entrances with pictogram signs and a teal sign.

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

### Requirement: Detailed amenity parts

Every detailed amenity model SHALL show bevelled panels and posts, real openings with recessed glazing, trim, fascia, gutters and downpipes. The Lift pass office MUST add a counter ledge under each ticket window, a price board and a ticket machine. The Locker room MUST add a boot-heater sign. The Toilet block MUST add a small ventilation chimney and a wash basin visible through an open door.

#### Scenario: Pass office close up
- **WHEN** the detailed Lift pass office is viewed from the front
- **THEN** a counter ledge under each ticket window, a price board, the queue barriers and a ticket machine are visible

#### Scenario: Toilet block close up
- **WHEN** the detailed Toilet block is viewed from the front
- **THEN** each entrance has a pictogram sign, a wash basin is visible through one door, and a ventilation chimney stands on the roof

### Requirement: Amenity props

Every detailed amenity model SHALL show at least three props that say what the building is for, such as queue barriers, a ticket machine, a bench, a ski rack with skis or a waste bin. Props MUST stand within 1.5 m of the walls, inside the footprint, and MUST NOT change the amenity's footprint or placement rules.

#### Scenario: Props do not block
- **WHEN** an amenity is placed next to another building
- **THEN** whether the placement is valid is the same as for the amenity without props, and props and snow banks never count as part of the footprint

### Requirement: Amenities stay dark at night

No part of an amenity model SHALL light up at night. Its windows MUST carry no night-light window seed, its lamps MUST NOT be emissive night-light parts, and it MUST show no light pool. The ticket windows' warm interior is part of the daytime look and MUST NOT change with the time of day.

#### Scenario: Night
- **WHEN** a Lift pass office, a Locker room and a Toilet block are seen at 21:00
- **THEN** none of them shows a lit window, a lit lamp or a light pool, and the ticket windows look as they do by day
