# slope-markers Specification

## Purpose

Defines the number marker poles that stand along every built slope: where they stand, what they show and in which colour, how they stay current with the slope, and that they are scenery that never catches input.

## Requirements

### Requirement: Marker poles line the slope's run

Every built slope SHALL have marker poles standing in pairs, one just outside each edge of its strip, at regular intervals of about 50 m along its run between the official start and end points. Every slope MUST have at least one pair. Poles MUST stand on the ground and be thin and upright.

#### Scenario: Long slope
- **WHEN** a slope with a 600 m run is built
- **THEN** pairs of poles stand on both sides of the strip about every 50 m from the official start point to the official end point

#### Scenario: Very short slope
- **WHEN** a slope with a 30 m run is built
- **THEN** it has at least one pair of poles

#### Scenario: Poles follow the ground
- **WHEN** a slope's poles stand on uneven ground
- **THEN** each pole's foot is on the ground and the pole stands upright

### Requirement: No poles in zones

Start and end zones SHALL have no marker poles, whether a zone belongs to one slope or is shared by several.

#### Scenario: Shared end zone
- **WHEN** three slopes end in one zone
- **THEN** no pole stands inside that zone and each slope's poles stop at its official end point

### Requirement: Markers show the slope's number

Each pole SHALL be topped with a round marker that shows the slope's number on both faces. The number MUST be the number the game uses for the slope elsewhere ("Slope <number>").

#### Scenario: Slope 3
- **WHEN** the player looks at the poles of Slope 3
- **THEN** each marker shows "3"

### Requirement: Markers take the difficulty colour

A slope's poles and markers SHALL be in the slope's difficulty colour (green, blue, red or black) and MUST be lit like the rest of the scene, so they darken at night like other objects.

#### Scenario: Red slope
- **WHEN** a red slope is built
- **THEN** all its poles and markers are red

### Requirement: Markers stay current

A slope's markers SHALL change colour when its difficulty changes, be placed again when the ground under the slope changes, be drawn again when a game is loaded, and be removed when the slope is removed.

#### Scenario: Ground change makes a slope harder
- **WHEN** the ground under a blue slope is reshaped so the slope becomes red
- **THEN** its poles and markers turn red and stand on the new ground

#### Scenario: Load
- **WHEN** a game with two slopes is saved and loaded
- **THEN** both slopes have their poles with their numbers and colours

#### Scenario: Slope removed
- **WHEN** a slope is removed
- **THEN** none of its poles remain

### Requirement: Markers are scenery only

Marker poles SHALL NOT catch clicks or taps, and MUST NOT block building placement or visitors. A click or tap on a pole MUST act as a click or tap on whatever is behind it.

#### Scenario: Tap through a pole
- **WHEN** the player taps a pole that stands in front of a lift station
- **THEN** the lift station is selected as if the pole were not there
