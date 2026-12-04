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

Service building models SHALL follow the game's art direction: low-to-mid poly, real proportions, pitched roofs, timber and plaster on a stone or concrete base, and materials taken from the shared palette atlas and the shared snow-collecting roof material only.

#### Scenario: Shared materials
- **WHEN** the materials of the three building models are listed
- **THEN** they use only the shared palette atlas and the shared snow-collecting roof material

### Requirement: Triangle budgets and levels of detail

Each service building SHALL have a detailed level, a simplified level and a distant impostor, and switch between them by distance. The detailed level MUST stay within 6,000 triangles for the Maintenance garage and the Medical centre and 4,000 for the Rescue station, including snow geometry; the simplified level within 30% of that; the impostor within 12 triangles.

#### Scenario: Budget check
- **WHEN** the detailed Maintenance garage is shown with Heavy snow
- **THEN** it has no more than 6,000 triangles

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
