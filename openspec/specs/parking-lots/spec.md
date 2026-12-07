# parking-lots Specification

## Purpose

A buildable parking lot in the valley where day visitors arrive and leave, whose capacity limits how many day visitors can come.

## Requirements

### Requirement: Parking lot in the Services build row

The Services build row SHALL offer a **Parking lot** next to the service buildings. Choosing it MUST start the same placement flow as the service buildings: a preview on the terrain, move and rotate by mouse, touch and keyboard, validity feedback, trees to be removed marked, and explicit Confirm and Cancel buttons of at least 44 × 44 reference pixels.

#### Scenario: Place by touch
- **WHEN** the player taps Build, Services, Parking lot, drags the preview to a flat valley spot and taps Confirm
- **THEN** a parking lot is built there

#### Scenario: Cancel
- **WHEN** the player cancels the parking lot preview
- **THEN** nothing is built and no tree is removed

### Requirement: Footprint, placement and capacity

A parking lot SHALL be 40 m × 25 m, hold 60 cars, and take up to 150 day visitors a day (2.5 per car). It MUST stand fully inside the valley region on ground no steeper than 5°, and MUST NOT overlap another building, lift station or slope.

#### Scenario: Too steep
- **WHEN** the player moves the preview onto ground steeper than 5°
- **THEN** the preview shows as invalid with the reason "Too steep" and Confirm is disabled

### Requirement: Looks like a parking lot

A built parking lot SHALL be shown as a flat cleared area that follows the ground, with marked parking bays and an entrance sign, in the design system's palette. It MUST carry snow like the ground around it.

#### Scenario: Built lot
- **WHEN** a parking lot is built
- **THEN** a flat area with marked bays and an entrance sign is shown at the placed spot

### Requirement: Parking lot costs

Building a parking lot SHALL cost its build price from the price list, and a built lot MUST have a running cost per game hour, as for other buildable types.

#### Scenario: Charged on confirm
- **WHEN** the player confirms a parking lot
- **THEN** its build price is taken from the balance

### Requirement: Parking lots are saved

Built parking lots SHALL be saved with the game and restored on load.

#### Scenario: Round trip
- **WHEN** the player builds a parking lot, saves and loads
- **THEN** the parking lot stands at the same place with the same rotation
