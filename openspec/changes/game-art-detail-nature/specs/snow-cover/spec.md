## ADDED Requirements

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
