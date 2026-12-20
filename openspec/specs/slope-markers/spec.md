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

Each pole SHALL be topped with a round marker plate that shows the slope's number on both faces. The number MUST be the number the game uses for the slope elsewhere ("Slope <number>"). At the look-and-feel level (`docs/look-and-feel.md` §7.13), the plate MUST have a raised rim and a visible thickness, and the pole MUST be round with bevelled ends, meet the ground with a darker contact strip, and carry a small snow cap on the plate's upper rim with Heavy snow. Pole and plate MUST stay within the instanced budget of 160 triangles at the detailed level.

#### Scenario: Slope 3
- **WHEN** the player looks at the poles of Slope 3
- **THEN** each marker shows "3"

#### Scenario: Marker up close
- **WHEN** a marker pole is viewed from the closest game camera distance in daylight
- **THEN** the pole is round, the plate has a rim and a thickness, and the number reads on both faces

### Requirement: Markers take the difficulty colour

A slope's poles, marker plates and direction-sign boards SHALL be in the slope's difficulty colour (green, blue, red or black), and MUST be lit like the rest of the scene, so they darken at night like other objects and never glow.

#### Scenario: Red slope
- **WHEN** a red slope is built
- **THEN** all its poles, its markers and its direction-sign boards are red

#### Scenario: Night
- **WHEN** a slope's markers and signs are viewed at 22:00
- **THEN** they are darker than at noon and do not glow

### Requirement: Markers stay current

A slope's markers and direction-sign boards SHALL change colour when its difficulty changes, be placed again when the ground under the slope changes, be drawn again when a game is loaded, and be removed when the slope is removed. A sign post MUST be removed when no slope starts at it any more.

#### Scenario: Ground change makes a slope harder
- **WHEN** the ground under a blue slope is reshaped so the slope becomes red
- **THEN** its poles, markers and direction-sign board turn red and stand on the new ground

#### Scenario: Load
- **WHEN** a game with two slopes is saved and loaded
- **THEN** both slopes have their poles with their numbers and colours and their direction-sign boards

#### Scenario: Slope removed
- **WHEN** a slope is removed
- **THEN** none of its poles remain, and its board is gone from the sign post at its start

#### Scenario: Last slope at a start removed
- **WHEN** the only slope that starts at a sign post is removed
- **THEN** the sign post is removed too

### Requirement: Markers are scenery only

Marker poles and direction signs SHALL NOT catch clicks or taps, and MUST NOT block building placement or visitors. A click or tap on a pole or sign MUST act as a click or tap on whatever is behind it.

#### Scenario: Tap through a pole
- **WHEN** the player taps a pole that stands in front of a lift station
- **THEN** the lift station is selected as if the pole were not there

#### Scenario: Tap through a sign
- **WHEN** the player taps a direction sign that stands in front of a slope
- **THEN** the slope is selected as if the sign were not there

### Requirement: Direction signs at slope starts

At each slope's official start point there SHALL be a direction sign: a post with one layered board for every slope that starts there. Each board:

- is in the slope's difficulty colour;
- shows the slope's number and an arrow;
- points along the slope's first leg.

Slopes that start in one shared start zone MUST share one post, with their boards stacked by slope number, lowest at the top, and at most six boards per post (a second post stands beside it for more). The post MUST stand just outside the slope's strip on the side towards its start zone's centre, never inside a start or end zone, and its foot MUST be on the ground. The boards are layered: a coloured board with a white face plate and a raised rim. The sign MUST be computed from the slopes and MUST NOT be saved.

#### Scenario: One slope
- **WHEN** Slope 4, a blue slope, is built
- **THEN** one post stands at its official start point with one blue board showing "4" and an arrow pointing down the slope

#### Scenario: Shared start
- **WHEN** Slopes 2 (red) and 5 (green) start in the same start zone
- **THEN** one post stands there with a red board "2" above a green board "5", each pointing along its own slope

#### Scenario: Load
- **WHEN** a game with three slopes is saved and loaded
- **THEN** the same direction signs stand at the same places with the same boards
