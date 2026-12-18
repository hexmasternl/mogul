# tow-lift-line Specification

## Purpose

Defines how a tow lift line is laid out between the base and top station the player placed: a straight line, support poles placed automatically about every 30 m with heights chosen so the cable stays at the right height above the track, and the checks that decide whether the line can be built, each with a reason the player can read.

## Requirements

### Requirement: Straight line between the stations

A tow lift line SHALL run in a straight line, seen from above, from the base station's bullwheel to the top station's bullwheel. Both stations MUST face along the line: the base station looks up the line and the top station looks down it. The up cable MUST run on the right side of the line seen from the base station looking uphill, with the track under it, and the down cable on the left.

#### Scenario: Stations face each other
- **WHEN** the player places a base station and then a top station to its north-east
- **THEN** the line runs straight from base to top and both stations are turned to face along it

#### Scenario: Up side
- **WHEN** a built tow lift is viewed from its base station looking uphill
- **THEN** loaded carriers would travel up on the right cable and empty carriers come down on the left

### Requirement: Poles placed automatically

The game SHALL place the support poles itself; the player MUST NOT be able to move, add or remove them. Poles stand on the line, evenly spaced, with the number of spans equal to the line length divided by 30 m, rounded to the nearest whole number and at least 1. The same stations on the same terrain MUST always give the same poles.

#### Scenario: Even spacing
- **WHEN** a line of 300 m crosses an even slope
- **THEN** it gets 9 poles, 30 m apart, and none can be moved by the player

#### Scenario: Short line
- **WHEN** a line is 50 m long
- **THEN** it gets 1 pole in the middle

#### Scenario: Repeatable
- **WHEN** the same two stations are placed on the same terrain twice
- **THEN** both lines have the same poles at the same positions and heights

### Requirement: Extra poles where the ground needs them

Where the cable cannot keep its height above the track over a span, the game SHALL add a pole in the middle of that span, as long as both new spans stay at least 15 m long.

#### Scenario: Extra pole over a hump
- **WHEN** the track crosses a rounded hump in the middle of a span so the cable would be too low there
- **THEN** a pole is added on the hump and the line is valid

### Requirement: Cable height above the track

Every pole SHALL have a height between 4.5 m and 10 m in steps of 0.5 m, measured from the ground to the cable. The game MUST choose the heights so that the up cable is between 3.5 m and 8.0 m above the ground everywhere along the track, staying as close to 6 m as it can. The cable MUST NOT bend by more than 15° up or down over any pole. If no heights and no extra poles can meet this, the line is invalid with the reason "The ground is too uneven for the cable".

#### Scenario: Even slope
- **WHEN** a line crosses an even slope
- **THEN** every pole is about 6 m tall and the cable stays between 3.5 and 8.0 m above the ground along the whole track

#### Scenario: Dip in the track
- **WHEN** the track crosses a dip so the cable would be more than 8 m above the ground
- **THEN** the poles on either side are made shorter, or a pole is added in the dip, so the cable stays within the limits

#### Scenario: Ground too uneven
- **WHEN** the track crosses a sharp ridge that no pole height or extra pole can follow
- **THEN** the line is invalid with "The ground is too uneven for the cable" and the place is marked on the line

### Requirement: Line checks

A line SHALL be valid only when every check in "Terrain checks" and "Obstacle checks" passes. Each failed check MUST give the player its reason, with the actual and allowed values where there are any, and MUST mark where on the line or at which station the problem is. When several checks fail, all reasons MUST be available and the first in the order of those two tables (terrain before obstacles) is shown first.

#### Scenario: Valid line
- **WHEN** a Button lift runs 300 m up an even 15° snow slope with no obstacles
- **THEN** the line is valid and has no reasons

#### Scenario: Several problems
- **WHEN** a line is both too long and too steep
- **THEN** both reasons are available and "Too long" is shown first

### Requirement: Terrain checks

A line SHALL fail the terrain checks in this order: on the map ("Outside the map."), uphill (top station at least 5 m above the base, else "The top station must be higher than the base station."), length within the type's range ("Too short: 40 m, min 50 m for a Button lift." / "Too long: …"), then "Track checks", then "Cable height above the track".

#### Scenario: Too long for the type
- **WHEN** a Button lift line is 620 m long
- **THEN** it is invalid with "Too long: 620 m, max 500 m for a Button lift.", and the same stations are valid for a T-bar

#### Scenario: Top lower than base
- **WHEN** the top station is placed lower than the base station
- **THEN** the line is invalid with "The top station must be higher than the base station."

### Requirement: Track checks

Measured over 10 m along the track, a line SHALL fail with "Too steep: 34°, max 30° for a tow lift." (with the actual angle) where the track is steeper than 30°, and with "The track goes downhill here." where it drops more than 5°. These checks MUST read the ground as it will be after any planned station levelling (`lift-station-levelling`). A station footprint steeper than 12° or varying more than 1.5 m in height MUST get a station levelling; when that levelling is refused, the line MUST fail with "Ground too steep to level for the base station." or "Ground too steep to level for the top station.", or with the levelling's conflict reason.

#### Scenario: Too steep
- **WHEN** the track crosses a 34° step
- **THEN** the line is invalid with "Too steep: 34°, max 30° for a tow lift." and the step is marked

#### Scenario: Station on a bank
- **WHEN** the top station's footprint lies on 18° ground with nothing in the way
- **THEN** the top station gets a levelling, and the line is not made invalid by its station ground

#### Scenario: Station on a cliff
- **WHEN** levelling the top station's footprint would raise or lower the ground by more than 8 m
- **THEN** the line is invalid with "Ground too steep to level for the top station."

### Requirement: Obstacle checks

After the terrain checks, a line SHALL fail when something lies in a station footprint or the line corridor: a shack ("A shack is in the way."), a boulder or rock outcrop ("Rocks are in the way."), the road ("The road is in the way.") or a footprint or corridor of a built lift ("Another lift is in the way."). The corridor runs from station to station, 4 m to the right of the line centre (under the up cable and the track) and 3 m to the left.

#### Scenario: Shack on the line
- **WHEN** a mountain shack stands within the line corridor
- **THEN** the line is invalid with "A shack is in the way." and the shack is marked

#### Scenario: Crossing another lift
- **WHEN** the new line's corridor crosses a tow lift that is already built
- **THEN** the line is invalid with "Another lift is in the way."

#### Scenario: Walking path is not an obstacle
- **WHEN** the line crosses a walking path
- **THEN** the path does not make the line invalid

### Requirement: Trees on the line are cleared

Trees standing within the line corridor or a station footprint SHALL NOT make the line invalid. The preview MUST show which trees will be cleared, and building the lift MUST remove exactly those trees from the world.

#### Scenario: Line through forest
- **WHEN** a valid line runs through forest
- **THEN** the trees inside the corridor are marked, and after Confirm they are gone while the trees outside the corridor remain

### Requirement: Base station on its own

Before a top station is placed, the base station SHALL be checked on its own for "On the map", "Station ground" (including its levelling and the levelling's limits and conflicts), "Obstacles" and "Other lifts" in every direction it could face, so the player knows the spot is usable before moving up the hill.

#### Scenario: Base on a steep bank
- **WHEN** the player places a base station on 20° ground with nothing in the way
- **THEN** it is shown as valid with its levelling before any top station is placed

#### Scenario: Base too steep to level
- **WHEN** the player places a base station where levelling would need more than 8 m of cut or fill
- **THEN** it is shown as invalid with "Ground too steep to level for the base station." before any top station is placed

### Requirement: Slope clearance

After the obstacle checks, a line SHALL fail with "A slope is in the way." when a station footprint or the line corridor comes within 10 m of a built slope's middle section, and the place MUST be marked. A slope's zones and end sections MUST NOT make the line invalid.

#### Scenario: Across the middle of a slope
- **WHEN** the new line's corridor crosses a built slope 200 m below the slope's official start point on a 600 m run
- **THEN** the line is invalid with "A slope is in the way." and the crossing is marked

#### Scenario: Top station in a start zone
- **WHEN** the new line's top station stands inside a built slope's start zone and its corridor crosses only that zone and the slope's first 50 m
- **THEN** the slope does not make the line invalid
