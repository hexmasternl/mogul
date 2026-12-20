# service-building-models Specification

## Purpose

Defines how the three service buildings look in the world: one model each in the game's alpine style, garage doors that fit their vehicles, buildings told apart from the default camera distance, levels of detail and the four building snow levels.

## Requirements

### Requirement: One model per building at real scale

Each of the 3 service buildings SHALL have its own model at real scale (1 unit = 1 m). The building and its forecourt MUST fit within the building's catalogue footprint, with a roof overhang of no more than 1.2 m past the walls.

#### Scenario: Fits its footprint
- **WHEN** the Maintenance garage model is measured
- **THEN** its walls and forecourt fit within 16 × 26 m and its roof reaches no more than 1.2 m past its walls

### Requirement: Garage doors that fit the vehicles

The Maintenance garage SHALL have two large garage doors side by side on its front, each at least 5.5 m wide and 4.5 m tall, so a piste groomer with its blade fits through. The Rescue station SHALL have at least one garage door at least 3.5 m wide and 2.8 m tall, so a snowmobile with its rescue sled fits through.

#### Scenario: Groomer fits
- **WHEN** a piste groomer model is set in front of either Maintenance garage door
- **THEN** its full width and height fit inside the door opening

#### Scenario: Two doors
- **WHEN** the Maintenance garage is viewed from the front at the default game camera distance
- **THEN** two separate large garage doors are visible

### Requirement: Buildings told apart from outside

A player SHALL be able to tell the three buildings apart from the default game camera distance by outside features only. The Medical centre MUST carry a clearly visible medical mark (a red cross on a white field) and have no garage door. The Rescue station MUST carry a visible mountain-rescue mark that differs from the medical mark.

#### Scenario: Medical mark
- **WHEN** the Medical centre is viewed from the front at the default game camera distance
- **THEN** a red cross on a white field is visible and no garage door is shown

#### Scenario: Side by side
- **WHEN** the three buildings stand side by side and are viewed at the default game camera distance
- **THEN** each can be named from its shape and markings alone

### Requirement: Alpine style from the shared palette

Service building models SHALL follow the game's art direction and the look-and-feel standard: real proportions, pitched roofs, steel cladding, timber and plaster on a stone or concrete base, bevelled edges and modelled depth where it reads. Colour MUST come only from the shared palette atlas, surface detail only from the shared detail atlas and baked ambient occlusion, and signs only from the shared sign atlas, never from a unique texture or material per model.

#### Scenario: Shared materials
- **WHEN** the materials of the three building models are listed
- **THEN** they use only the shared palette atlas, the shared detail materials and the shared snow-collecting roof material

#### Scenario: Baked shading
- **WHEN** a Maintenance garage is seen in daylight from the default game camera
- **THEN** its corners, the area under its eaves and the foot of its walls are darker than open wall faces

### Requirement: Triangle budgets and levels of detail

Each service building SHALL have a detailed level, a simplified level and a distant impostor, and switch between them by distance. The detailed level MUST stay within 14,000 triangles for the Maintenance garage and 10,000 for the Medical centre and the Rescue station, including props and snow geometry; the simplified level within 30% of that; the impostor within 12 triangles. Props MUST appear on the detailed level only.

#### Scenario: Budget check
- **WHEN** the detailed Maintenance garage is shown with Heavy snow
- **THEN** it has no more than 14,000 triangles

#### Scenario: Simplified level
- **WHEN** the simplified level of the Rescue station is shown with Heavy snow
- **THEN** it has no more than 3,000 triangles and shows no props

#### Scenario: Distance switch
- **WHEN** the camera moves away from a service building until it is a few pixels tall
- **THEN** the building is drawn as its impostor

### Requirement: Four snow levels

Every service building SHALL show exactly one of four snow levels at a time, None, Light, Moderate or Heavy, with the same looks and snow-depth thresholds as apartments and hotels. Snow appears only on upward-facing surfaces; walls and garage doors stay clear at every level.

#### Scenario: Start of game
- **WHEN** a service building is placed in a new game before any snow has fallen
- **THEN** it shows Moderate snow, like apartments placed at the same time

#### Scenario: Doors stay clear
- **WHEN** a Maintenance garage shows Heavy snow
- **THEN** its roof carries the heavy snow cap and its garage doors show no snow

### Requirement: Heavy snow detail on service buildings

At Heavy, every service building SHALL show a roof cap whose uneven lip droops over the eaves, rounded snow on canopy edges and sills, icicles under the eaves, and snow banks along the walls with a gap across every door, every garage door and the ambulance bay. Lower levels MUST show no icicles and no banks.

#### Scenario: Banks leave the doors free
- **WHEN** a Maintenance garage shows Heavy snow
- **THEN** its roof snow hangs over the eaves, icicles hang under them, and no snow bank lies in front of either garage door

#### Scenario: No icicles below Heavy
- **WHEN** a Medical centre shows Moderate snow
- **THEN** it shows no icicles and no snow banks

### Requirement: Detailed Maintenance garage

The detailed Maintenance garage SHALL show steel-clad walls, sectional garage doors with visible panel lines, a fuel pump, a stack of spare parts and drums, floodlights on its walls, recessed windows with sills, gutters and downpipes, and marked groomer bays on its forecourt.

#### Scenario: Garage close up
- **WHEN** the detailed Maintenance garage is viewed from the front
- **THEN** panel lines on both sectional doors, a fuel pump, a stack of parts and drums, and floodlights on the wall are visible

### Requirement: Detailed Medical centre

The detailed Medical centre SHALL show white plaster walls above a darker plinth, large recessed windows with sills, gutters and downpipes, and an ambulance bay under a canopy.

#### Scenario: Ambulance bay
- **WHEN** the detailed Medical centre is viewed from the front
- **THEN** an ambulance bay under a canopy is visible and the building shows no garage door

### Requirement: Detailed Rescue station

The detailed Rescue station SHALL show timber walls, a red-and-white sign, a garage standing open with a snowmobile and rescue sled visible inside, rescue sleds on a rack, an antenna mast, and recessed windows with sills, gutters and downpipes.

#### Scenario: Open rescue garage
- **WHEN** the detailed Rescue station is viewed from the front
- **THEN** its garage door is open, a snowmobile with a rescue sled stands inside, and the opening is at least 3.5 m wide and 2.8 m tall

### Requirement: Service building props

Every detailed service building model SHALL show at least three props that say what the building is for. Props MUST stand within 1.5 m of the walls or on the building's own forecourt, clear of the garage doors and the groomer bays, and MUST NOT change the building's footprint or placement rules.

#### Scenario: Props do not block
- **WHEN** a service building is placed next to another building
- **THEN** whether the placement is valid is the same as for the building without props, and props and snow banks never count as part of the footprint

#### Scenario: Bays stay free
- **WHEN** two piste groomers are parked in the Maintenance garage's bays
- **THEN** no prop stands in a bay or between a bay and its garage door

### Requirement: Service buildings stay dark at night

No part of a service building model SHALL light up at night. Its windows MUST carry no night-light window seed, its floodlights and lamps MUST NOT be emissive night-light parts, and it MUST show no light pool.

#### Scenario: Night
- **WHEN** the three service buildings are seen at 21:00
- **THEN** none of them shows a lit window, a lit floodlight or lamp, or a light pool
