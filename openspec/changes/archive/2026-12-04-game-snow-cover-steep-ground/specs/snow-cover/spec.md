## MODIFIED Requirements

### Requirement: Snow cover is consistent across the map

New snow SHALL build up everywhere except rock surfaces of 55° or steeper. On the already snowy mountain this whitens the road, the paths and the rock edges, and gradually covers the bare ground between 40° and 55°.

#### Scenario: Road whitens
- **WHEN** 10 cm of new snow have fallen
- **THEN** the service road and the paths show fresh snow over their packed surface, and rock walls of 55° or steeper still show rock

## ADDED Requirements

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
