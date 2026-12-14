# amenity-placement Specification

## Purpose

TBD - created by archiving change game-play-guest-amenities. Update Purpose after archive.

## Requirements

### Requirement: Map limits and flatness

An amenity SHALL be placeable only where its whole footprint lies inside the playable map, with the reason "outside the map" otherwise. The placement MUST be invalid when the ground anywhere under the footprint is steeper than 8°, with the reason "too steep", or when the highest and lowest terrain points under it are more than 1.5 m apart, with the reason "too uneven". "Too steep" takes priority when both apply.

#### Scenario: Toilet block at a base station
- **WHEN** a Toilet block is checked on 5° ground on the mountain beside a lift's base station, with 0.8 m of relief under it
- **THEN** the placement is valid

#### Scenario: Too steep
- **WHEN** a Lift pass office is checked where part of the ground under it is 12° steep
- **THEN** the placement is invalid with the reason "too steep"

### Requirement: Amenities keep clear of other buildings

An amenity placement SHALL be invalid with the reason "space taken" when its footprint overlaps the footprint of any built building: apartment, hotel, service building, ski school, ski garden, food and drink venue, parking lot, retail building or amenity. Footprints that only touch along an edge do not overlap. The overlap check MUST only report when the map and flatness checks pass.

#### Scenario: Lockers on a pass office
- **WHEN** a Locker room is checked on the spot of a built Lift pass office
- **THEN** the placement is invalid with the reason "space taken"

### Requirement: Other buildings keep clear of amenities

The placement of an apartment, hotel, service building, ski school, ski garden, food and drink venue, parking lot or retail building SHALL be invalid with the reason "space taken" when its footprint overlaps a built amenity.

#### Scenario: Apartment on a toilet block
- **WHEN** an apartment is checked on the spot of a built Toilet block
- **THEN** the placement is invalid with the reason "space taken"

### Requirement: Sits level on a plinth

A placed amenity SHALL rest with its floor horizontal at the altitude of the highest terrain point under its footprint, on a continuous plinth along its outline that reaches into the terrain everywhere, so no gap shows.

#### Scenario: Floor height
- **WHEN** a Locker room is placed where the terrain under it ranges from 1,640.0 m to 1,640.9 m
- **THEN** its floor is at 1,640.9 m and the plinth reaches the terrain along the whole outline

### Requirement: Trees under an amenity are removed

A valid placement SHALL list the trees whose trunk lies inside the footprint. Building it MUST remove exactly those trees; checking a placement MUST remove none.

#### Scenario: Trees in the footprint
- **WHEN** a Toilet block is built where 1 tree stands inside its footprint and 1 just outside
- **THEN** the tree inside is removed and the other stays

### Requirement: Amenity cards in the Services picker

The Services picker SHALL show a card for each amenity after the retail cards, each with the picture of its model, its name, footprint, its capacity in words ("Sells lift passes, 120 per hour", "80 lockers", "6 at once"), "Anywhere" and its build price. Choosing a card MUST start placement of that amenity.

#### Scenario: Cards offered
- **WHEN** the Services picker is shown
- **THEN** it has cards for Lift pass office, Locker room and Toilet block after the retail cards

#### Scenario: Card pictures
- **WHEN** the Services picker is shown
- **THEN** the Lift pass office, Locker room and Toilet block cards each show a render of that amenity's model, not the placeholder picture

### Requirement: Placing an amenity

Amenity placement SHALL use the service build tool's flow: preview, Rotate left / Rotate right buttons, validity by colour, icon and text, tree marking, price and affordability line, and Place, Back and Cancel. Placing on a valid, affordable spot MUST charge the build cost, add the amenity to the session, remove the trees under it, show it and end the tool. Back and Cancel MUST leave no trace. A tap on the terrain MUST move the preview and never place.

#### Scenario: Place a pass office
- **WHEN** the player places a Lift pass office on a valid spot with enough money
- **THEN** the build cost is charged, the session holds one Lift pass office and the Build button is back

#### Scenario: Touch only
- **WHEN** a player with only a touch screen builds a Toilet block
- **THEN** they can choose it, move it by tapping or dragging the preview, rotate it with the on-screen buttons, place it with Place and cancel with Cancel

#### Scenario: Cancel leaves no trace
- **WHEN** the player moves a Locker room preview into a forest and presses Cancel
- **THEN** every tree is still there, no preview remains and nothing is charged

### Requirement: Built amenities are saved

A save SHALL contain every built amenity with its design, position, rotation, floor height and build date. Continuing the saved game MUST show the same amenities, and saving it again MUST give the same content. A save from before this change MUST load with no amenities.

#### Scenario: Round trip
- **WHEN** a game with a Lift pass office and two Toilet blocks is saved and continued
- **THEN** the same three amenities stand in the same places and a second save has identical content

### Requirement: Placement result is deterministic

Checking the same amenity at the same position and rotation on the same terrain SHALL always give the same result, reason, floor height and tree list.

#### Scenario: Repeat check
- **WHEN** a Toilet block placement is checked twice at the same spot
- **THEN** both checks give the same result
