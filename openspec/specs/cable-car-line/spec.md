# cable-car-line Specification

## Purpose

Defines how a cable car line is laid out between the base and top station the player placed: a straight line, the towers the game suggests and the player may adjust, the sagging cabin path between supports, and the checks that decide whether the line can be built, each with a reason the player can read and a place on the line.

## Requirements

### Requirement: Straight line between the stations

A cable car line SHALL run in a straight line, seen from above, from the base station's platform to the top station's platform, with both stations facing along it. The two cabins MUST each keep their own track, 12 m apart, one on each side of the line centre.

#### Scenario: Stations face each other
- **WHEN** the player places a base station and then a top station 2 km to its north-east
- **THEN** the line runs straight from base to top and both stations face along it

### Requirement: Supports and spans

The supports of a line SHALL be its two stations and its towers. Towers MUST stand on the line between the stations, in order, at least 100 m from a station and from each other. A span is the stretch between two neighbouring supports.

#### Scenario: Line with two towers
- **WHEN** a line has two towers
- **THEN** it has three spans: base to tower 1, tower 1 to tower 2, and tower 2 to top

### Requirement: Towers suggested by the game

For a base and a top station, the game SHALL suggest the fewest towers, from 0 to 3, that make the line pass its checks, with their positions and heights. When no tower layout of up to 3 towers passes, it MUST suggest the layout with the fewest problems. The same stations on the same terrain MUST always give the same suggestion.

#### Scenario: Free span over a valley
- **WHEN** the stations stand on two ridges 1,800 m apart with a deep valley between them
- **THEN** the game suggests no towers and the line is valid

#### Scenario: Line along a convex slope
- **WHEN** a 3,000 m line runs up a convex slope where a free span would bring the cabin too close to the ground
- **THEN** the game suggests one or more towers on the bulge so the cabin keeps its clearance

#### Scenario: Repeatable
- **WHEN** the same two stations are placed on the same terrain twice
- **THEN** both suggestions have the same towers at the same positions and heights

### Requirement: Towers adjusted by the player

The player SHALL be able to move a tower along the line, add a tower (up to 3) and remove a tower. After each change, the game MUST choose every tower's height again, from 15 to 60 m in 5 m steps, and check the line again.

#### Scenario: Move a tower
- **WHEN** the player moves tower 1 of a valid line 200 m uphill
- **THEN** the tower stands at its new place, its height is chosen again and the checks run again

#### Scenario: No fourth tower
- **WHEN** a line already has 3 towers
- **THEN** no tower can be added

### Requirement: Cabin path sags between supports

Between two supports, the cabin path SHALL hang below the straight line joining the supports' saddles, by 4% of the span's horizontal length at mid-span, as a smooth curve. At a tower the path passes over the saddle at the top of the tower; at a station it reaches the platform.

#### Scenario: Sag of a long span
- **WHEN** a span is 2,000 m long
- **THEN** the cabin path at mid-span is 80 m below the straight line between the two saddles

### Requirement: Cabin clearance

Outside the station approaches (the first and last 60 m of the line), the bottom of a cabin on its path SHALL be at least 15 m above the ground and at least 5 m above the crown of any tree under it. Where it is not, the line MUST fail with "The cabin passes too close to the ground here. Add a tower or move one." and the place is marked.

#### Scenario: Too close over a hump
- **WHEN** a free span crosses a hump so that the cabin would pass 8 m above the ground
- **THEN** the line is invalid with "The cabin passes too close to the ground here. Add a tower or move one." and the hump is marked

#### Scenario: High over forest
- **WHEN** a line passes 40 m above a forest
- **THEN** the forest does not make the line invalid and no tree under it is cleared

### Requirement: Span, gradient and bend checks

A line SHALL fail with "Span 2,700 m, max 2,500 m. Add a tower." (with the actual span) where a span is longer than 2,500 m; with "Too steep: 64°, max 60° for a cable car." (with the actual angle, measured over 10 m of the cabin path) where the path is steeper than 60°; and with "The track rope bends too much at tower 2. Move it or add a tower." where the path changes direction by more than 25° over a tower.

#### Scenario: Span too long
- **WHEN** a 3,200 m line has no towers
- **THEN** the line is invalid with "Span 3,200 m, max 2,500 m. Add a tower."

#### Scenario: Steep face
- **WHEN** the cabin path climbs a 64° stretch below the summit
- **THEN** the line is invalid with "Too steep: 64°, max 60° for a cable car." and the stretch is marked

### Requirement: Terrain checks

A line SHALL fail the terrain checks in this order: on the map ("Outside the map."), uphill (top station at least 5 m above the base, else "The top station must be higher than the base station."), length within 1,000–3,500 m ("Too short: 800 m, min 1,000 m for a cable car." / "Too long: …"), station and tower ground, then the span, gradient, bend and clearance checks.

#### Scenario: Too short
- **WHEN** the top station is placed 800 m from the base
- **THEN** the line is invalid with "Too short: 800 m, min 1,000 m for a cable car."

#### Scenario: Several problems
- **WHEN** a line is both too long and has a span that is too long
- **THEN** both reasons are available and "Too long" is shown first

### Requirement: Station and tower ground

A base station footprint (30 × 18 m) steeper than 10° or varying more than 2 m in height SHALL get a station levelling (`lift-station-levelling`); when that levelling is refused, the line MUST fail with "Ground too steep to level for the base station." or with the levelling's conflict reason. The top station stands on a rock plinth and is never levelled: its footprint (24 × 16 m) MUST be no steeper than 45° and vary no more than 25 m, else "Ground too steep for the top station.". A tower's footprint (10 × 10 m) MUST be no steeper than 45°, else "Ground too steep for tower 2.". Every line check MUST read the ground as it will be after the base station's levelling.

#### Scenario: Top station on summit rock
- **WHEN** the top station is placed on 38° rock with 18 m height difference across its footprint
- **THEN** the station ground is accepted and no levelling is planned for it

#### Scenario: Base on a bank
- **WHEN** the base station is placed on 15° ground with nothing in the way
- **THEN** the base station gets a levelling and the line is not made invalid by its station ground

#### Scenario: Base too steep to level
- **WHEN** levelling the base station would raise or lower the ground by more than 8 m
- **THEN** the line is invalid with "Ground too steep to level for the base station."

### Requirement: Obstacle checks

After the terrain checks, a line SHALL fail when a shack ("A shack is in the way."), the road ("The road is in the way.") or a built lift's footprint ("Another lift is in the way.") lies in a station footprint, a tower footprint or a station approach (the first and last 60 m of the line, 8 m each side of each track). Under the rest of the line, buildings, roads, slopes and paths MUST NOT make the line invalid.

#### Scenario: Slope under the line
- **WHEN** a cable car line passes high over a built slope and a walking path
- **THEN** neither makes the line invalid

#### Scenario: Shack in the approach
- **WHEN** a mountain shack stands 30 m from the top station on the line
- **THEN** the line is invalid with "A shack is in the way." and the shack is marked

### Requirement: Crossing other lifts

A cable car line SHALL be allowed to cross over another built lift's line when the bottom of its cabin is at least 15 m above that lift's cable and carriers at the crossing. Otherwise the line MUST fail with "Another lift is in the way." and the crossing is marked.

#### Scenario: High over a chairlift
- **WHEN** a cable car crosses a fixed-grip chairlift with its cabin 60 m above the chairlift's cable
- **THEN** the crossing does not make the line invalid

#### Scenario: Too low over a T-bar
- **WHEN** a cable car crosses a T-bar near the base station with its cabin 10 m above the T-bar's cable
- **THEN** the line is invalid with "Another lift is in the way."

### Requirement: What building clears

Trees and rocks in the station footprints, the tower footprints and the station approaches SHALL NOT make the line invalid; the preview MUST mark them, and building the cable car MUST remove exactly those trees and rocks. Nothing under the rest of the line is cleared.

#### Scenario: Summit rocks cleared
- **WHEN** a valid top station stands on rock with boulders in its footprint
- **THEN** the boulders are marked and are gone after the cable car is built

### Requirement: Base station on its own

Before a top station is placed, the base station SHALL be checked on its own for being on the map, its ground (including its levelling and the levelling's limits and conflicts) and obstacles in its footprint, in every direction it could face, so the player knows the spot is usable before moving up the mountain.

#### Scenario: Base on a steep bank
- **WHEN** the player places a cable car base station on 15° ground with nothing in the way
- **THEN** it is shown as valid with its levelling before any top station is placed

#### Scenario: Base too steep to level
- **WHEN** the player places a cable car base station where levelling would need more than 8 m of cut or fill
- **THEN** it is shown as invalid with "Ground too steep to level for the base station." before any top station is placed

### Requirement: Slope clearance at stations and towers

After the obstacle checks, a line SHALL fail with "A slope is in the way." when a station or tower footprint lies within 5 m of a built slope's middle section, and the station or tower MUST be marked. A slope's zones and end sections MUST NOT make the line invalid, and the cable passing over a slope MUST NOT either.

#### Scenario: Tower in the middle of a slope
- **WHEN** a cable car tower would stand on a built slope's middle section
- **THEN** the line is invalid with "A slope is in the way." and the tower is marked

#### Scenario: Base station in an end zone
- **WHEN** a cable car's base station stands inside a built slope's end zone
- **THEN** the slope does not make the line invalid
