# snow-cover Specification

## Purpose

How snow looks on the base map. It covers the standing cover a game starts with, falling snow, and the layer that builds up gradually on the ground and on buildings while it snows. One snowfall input drives it, which the weather service will supply later.

## Requirements

### Requirement: Standing snow cover at the start of a game

A new game SHALL start with the standing snow cover. The valley floor shows snow in irregular patches over 30% to 60% of its ground, and frozen meadow and earth show between them. At least 85% of the mountain's ground, apart from rock surfaces, shows snow.

#### Scenario: Patchy valley
- **WHEN** a new game starts
- **THEN** between 30% and 60% of the valley floor shows snow, in irregular patches

#### Scenario: Snowy mountain
- **WHEN** a new game starts
- **THEN** at least 85% of the mountain's ground, apart from ground steeper than 40°, shows snow

### Requirement: Snow is shaded, not flat white

Snow SHALL be shaded from white in sunlight to the design system's `sky` blue in shade. North-facing and shadowed slopes look bluer than sunlit ones.

#### Scenario: North face
- **WHEN** a sunlit south face and a shaded north face of the mountain are viewed together
- **THEN** the north face's snow looks bluer than the south face's

### Requirement: A single snowfall input

Snow cover SHALL be driven by one snowfall input: the snowfall rate, in centimetres of new snow per game hour, where 0 means it is not snowing. The weather service supplies it with the snowfall rate at village height, so a new game starts with whatever the weather is at its first hour.

#### Scenario: No snowfall at start
- **WHEN** a new game starts and the weather service gives no snowfall in the village at that hour
- **THEN** the snowfall rate is 0, no snow is falling, and only the standing snow cover is shown

#### Scenario: Weather brings snow
- **WHEN** the weather service gives 1.5 cm of snow per hour in the village
- **THEN** the snowfall rate is 1.5 cm per hour, falling snow is shown and snow builds up

### Requirement: Falling snow

While the snowfall rate is above 0, falling snow SHALL be shown around the camera, and more of it falls at higher rates. When the rate returns to 0, the falling snow fades out within 5 seconds.

#### Scenario: Snow starts and stops
- **WHEN** the snowfall rate goes from 0 to 2 cm per hour, and later back to 0
- **THEN** falling snow appears around the camera, and after the rate is back at 0 it fades out within 5 seconds

### Requirement: Snow builds up gradually on the ground

While it snows, the new snow that has fallen SHALL add up. The snow patches on the valley floor grow and join as it does. With 10 cm or more of new snow, at least 95% of the valley floor shows snow. The cover grows smoothly with the new snow: it never jumps from patchy to white in one step.

#### Scenario: Partial build-up
- **WHEN** 3 cm of new snow have fallen on the valley
- **THEN** the valley floor shows more snow than at the start of the game, but less than 95% of it

#### Scenario: Valley turns white
- **WHEN** 10 cm of new snow have fallen
- **THEN** at least 95% of the valley floor shows snow

#### Scenario: No sudden jump
- **WHEN** the snow cover is sampled after each additional 0.5 cm of new snow, from 0 to 10 cm
- **THEN** the share of the valley floor that shows snow never falls, and never rises by more than 15 percentage points between two samples

### Requirement: Built-up snow stays after snowfall

When the snowfall rate returns to 0, the snow that has built up SHALL stay as it is. Melting is not part of this capability.

#### Scenario: Snowfall stops
- **WHEN** 6 cm of new snow have fallen and the snowfall rate then returns to 0
- **THEN** the snow cover on the ground and on buildings stays as it was when the snow stopped

### Requirement: Snow builds up on buildings

Buildings and other objects made to collect snow SHALL gain snow on their roofs and other upward-facing surfaces, driven by the same new snow as the ground. Walls and downward-facing surfaces stay clear. With 5 cm or more of new snow, roofs show full snow cover.

#### Scenario: Roofs fill up
- **WHEN** 5 cm of new snow have fallen
- **THEN** the roofs of the shacks show full snow cover, and their walls do not

#### Scenario: Gradual roofs
- **WHEN** 2 cm of new snow have fallen
- **THEN** the shack roofs show more snow than at the start of the game, but not yet full cover

### Requirement: Any building can collect snow

Every building model added to the game SHALL be able to collect snow through one shared look, with no snow logic of its own. A building that uses it gets the build-up described above.

#### Scenario: A new building model
- **WHEN** a new building model that uses the shared snow-collecting look is placed in the valley while it is snowing
- **THEN** its roof gains snow at the same rate as the shack roofs

### Requirement: Snow cover is consistent across the map

New snow SHALL build up everywhere except rock surfaces of 55° or steeper. On the already snowy mountain this whitens the road, the paths and the rock edges, and gradually covers the bare ground between 40° and 55°.

#### Scenario: Road whitens
- **WHEN** 10 cm of new snow have fallen
- **THEN** the service road and the paths show fresh snow over their packed surface, and rock walls of 55° or steeper still show rock

### Requirement: Snowfall controls for development

Development builds and the editor SHALL offer Debug controls to start snowfall at a chosen rate, to stop it, to hand control back to the weather, and to reset the built-up snow to the standing cover. While a Debug rate or stop is set, it overrides the weather service's snowfall. The controls work by click and by tap. Release builds MUST NOT include them.

#### Scenario: Try snowfall by hand
- **WHEN** a developer starts snowfall from the Debug controls in a development build, and later chooses reset
- **THEN** snow falls and builds up, and after the reset only the standing snow cover is shown

#### Scenario: Back to the weather
- **WHEN** a developer has stopped snowfall from the Debug controls during a frontal snow day and then hands control back to the weather
- **THEN** the snowfall rate follows the weather service again

#### Scenario: Release build
- **WHEN** the game is built as a release build
- **THEN** the snowfall Debug controls are not present

### Requirement: New snow covers steep ground

Ground between 40° and 55° SHALL start bare and gain snow as new snow builds up, gentler ground first. With 10 cm or more of new snow, all ground flatter than 55° shows snow. Ground of 55° or steeper never shows snow.

#### Scenario: Steep ground bare at the start
- **WHEN** a new game starts
- **THEN** the mountain's ground steeper than 40° shows rock, not snow

#### Scenario: Heavy snow buries the steep ground
- **WHEN** 10 cm of new snow have fallen
- **THEN** at least 98% of the mountain's ground flatter than 55° shows snow

#### Scenario: Rock walls stay bare
- **WHEN** 20 cm of new snow have fallen
- **THEN** ground of 55° or steeper still shows rock

#### Scenario: Gentler ground first
- **WHEN** 5 cm of new snow have fallen
- **THEN** more of the ground between 40° and 45° shows snow than of the ground between 50° and 55°

### Requirement: Steep ground fills in smoothly

The share of steep ground that shows snow SHALL grow smoothly with new snow, never jumping from rock to white in one step.

#### Scenario: No sudden jump on steep ground
- **WHEN** the snow cover of the mountain's ground between 40° and 55° is sampled after each additional 0.5 cm of new snow, from 0 to 10 cm
- **THEN** the share that shows snow never falls, and never rises by more than 15 percentage points between two samples

### Requirement: Reset restores the bare rock

Resetting the built-up snow from the Debug controls SHALL bring back the standing cover on steep ground as well, so ground steeper than 40° shows rock again.

#### Scenario: Reset after heavy snow
- **WHEN** 10 cm of new snow have fallen and a developer then chooses reset in the Debug controls
- **THEN** the mountain's ground steeper than 40° shows rock again

### Requirement: Boulders and outcrops collect snow

Boulders and rock outcrops SHALL use the shared snow-collecting look, so their upward-facing surfaces gain snow at the same rate as shack roofs and their sides stay clear.

#### Scenario: Boulder tops fill up
- **WHEN** 5 cm of new snow have fallen
- **THEN** the upward faces of the boulders and outcrops show full snow cover, and their steep sides do not

### Requirement: Trees collect snow on their branches

Trees SHALL keep their standing snow on the branches from the start of a game and gain more snow on the upper sides of their branches as new snow falls, driven by the same new snow and at the same rate as roofs and boulders. The undersides of branches and the trunks stay clear.

#### Scenario: Forest whitens with a snowfall
- **WHEN** 5 cm of new snow have fallen
- **THEN** the upper sides of the spruce, pine and larch branches show more snow than at the start of the game, and their undersides and trunks do not

#### Scenario: Snow reset
- **WHEN** the built-up snow is reset from the Debug controls
- **THEN** the trees show their standing snow again, as at the start of a game

### Requirement: Shrubs are buried by deep new snow

Shrubs SHALL poke through thin snow and sink into the snow as new snow builds up, so they are hidden under 30 cm of new snow. Fallen logs collect snow on their upward faces like boulders.

#### Scenario: Thin snow
- **WHEN** a forest edge is viewed at the start of a game
- **THEN** its shrubs show above the snow

#### Scenario: Deep snow
- **WHEN** 30 cm of new snow have fallen
- **THEN** no shrub shows above the snow, and the fallen logs show snow on top
