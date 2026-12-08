# retail-placement Specification

## Purpose

TBD - created by archiving change game-play-ski-rental-and-shop. Update Purpose after archive.

## Requirements

### Requirement: Map and region limits

A retail building SHALL be placeable only where its whole footprint lies inside the playable map, with the reason "outside the map" otherwise. A Ski rental or Sports shop MUST additionally lie fully inside the valley region, with the reason "outside the valley" otherwise. The Slope-side rental and Slope-side shop MAY stand anywhere on the map.

#### Scenario: Slope-side rental at a base station
- **WHEN** a Slope-side rental is checked on 5° ground on the mountain beside a lift's base station, with 1.0 m of relief under it
- **THEN** the placement is valid

#### Scenario: Sports shop on the apron
- **WHEN** a Sports shop is checked where part of its footprint lies on the apron
- **THEN** the placement is invalid with the reason "outside the valley"

#### Scenario: Off the map
- **WHEN** a Slope-side rental is checked where part of its footprint lies outside the playable map
- **THEN** the placement is invalid with the reason "outside the map"

### Requirement: Flatness check

A retail placement SHALL be invalid when the ground anywhere under the footprint is steeper than 8°, with the reason "too steep", or when the highest and lowest terrain points under the footprint are more than 1.5 m apart, with the reason "too uneven". "Too steep" takes priority when both apply.

#### Scenario: Too steep
- **WHEN** a Slope-side shop is checked where part of the ground under it is 12° steep
- **THEN** the placement is invalid with the reason "too steep"

#### Scenario: Too uneven
- **WHEN** a Ski rental is checked on an even 7° slope running along its 16 m width
- **THEN** the placement is invalid with the reason "too uneven"

### Requirement: Retail keeps clear of other buildings

A retail placement SHALL be invalid with the reason "space taken" when its footprint overlaps the footprint of any built building: apartment, hotel, service building, ski school, ski garden, food and drink venue, parking lot or retail building. Footprints that only touch along an edge do not overlap. The overlap check MUST only report when the map, region and flatness checks pass.

#### Scenario: Shop on a rental
- **WHEN** a Sports shop is checked on the spot of a built Ski rental
- **THEN** the placement is invalid with the reason "space taken"

#### Scenario: Side by side
- **WHEN** a Ski rental is checked 0.5 m beside a built ski school
- **THEN** the placement is valid

### Requirement: Other buildings keep clear of retail

The placement of an apartment, hotel, service building, ski school, ski garden, food and drink venue or parking lot SHALL be invalid with the reason "space taken" when its footprint overlaps a built retail building, in the same way it is invalid when it overlaps another built building.

#### Scenario: Apartment on a shop
- **WHEN** an apartment is checked on the spot of a built Sports shop
- **THEN** the placement is invalid with the reason "space taken"

### Requirement: Sits level on a plinth

A placed retail building SHALL rest with its floor and forecourt horizontal at the altitude of the highest terrain point under its footprint, on a continuous stone plinth along the outline of its footprint that reaches down into the terrain everywhere, so no gap shows.

#### Scenario: Floor height
- **WHEN** a Slope-side rental is placed where the terrain under its footprint ranges from 1,850.0 m to 1,851.2 m
- **THEN** its floor is at 1,851.2 m and the plinth reaches the terrain along the whole outline

### Requirement: Trees under the building are removed

A valid placement SHALL list the trees whose trunk lies inside the footprint. Building it MUST remove exactly those trees; checking a placement MUST remove none.

#### Scenario: Trees in the footprint
- **WHEN** a Slope-side shop is built where 2 trees stand inside its footprint and 1 just outside
- **THEN** the 2 trees are removed and the third stays

### Requirement: Retail cards in the Services picker

The Services picker SHALL show a card for each of the 4 retail designs after the existing service items, each with its name, footprint, where it may stand, what it does with the design's own figure ("Rents gear, serves 90 per hour" or "Sells accessories, holds 20 shoppers") and its build price. Choosing a card MUST start placement of that design.

#### Scenario: Cards offered
- **WHEN** the Services picker is shown
- **THEN** it has cards for Ski rental, Slope-side rental, Sports shop and Slope-side shop after the service buildings and ski school items

### Requirement: Placing a retail building

Retail placement SHALL use the service build tool's flow: preview, Rotate left / Rotate right buttons, validity by colour, icon and text, tree marking, price and affordability line, and Place, Back and Cancel. Placing on a valid, affordable spot MUST charge the build cost, add the building to the session, remove the trees under it, show it and end the tool. Back and Cancel MUST leave no trace.

#### Scenario: Place a rental
- **WHEN** the player places a Ski rental on a valid spot in the valley with enough money
- **THEN** the build cost is charged, the session holds one Ski rental and the Build button is back

#### Scenario: Cancel leaves no trace
- **WHEN** the player moves a Sports shop preview into a forest and presses Cancel
- **THEN** every tree is still there, no preview remains and nothing is charged

#### Scenario: Touch only
- **WHEN** a player with only a touch screen builds a Slope-side shop
- **THEN** they can choose it, move it by tapping or dragging the preview, rotate it with the on-screen buttons, place it with Place and cancel with Cancel, and a tap never places

### Requirement: Built retail buildings are saved

A save SHALL contain every built retail building with its design, position, rotation and floor height. Continuing the saved game MUST show the same buildings, and saving it again MUST give the same content. A save from before this change MUST load with no retail buildings.

#### Scenario: Save and continue
- **WHEN** a game with a Ski rental and a Slope-side shop is saved and continued
- **THEN** both buildings stand at the same place with the same rotation and floor height

### Requirement: Placement result is deterministic

The same design, position, rotation, terrain and built buildings SHALL always give the same validity, reason, floor height and tree list.

#### Scenario: Repeated check
- **WHEN** the same retail placement is checked twice
- **THEN** both checks give the same validity, reason, floor height and trees
