# terrain-cover Specification

## Purpose

Everything that lies on the base map besides the ground and its snow: forest up to the treeline, boulders and outcrops, rock surfaces, walking paths, the service road and the mountain shacks. Each has its own rules for where it may and may not appear and for how it looks.

## Requirements

### Requirement: Forest below the treeline

The mountain below the treeline SHALL be covered in conifer forest of several kinds (spruce, pine and larch), with open clearings between the stands. At least 40% of the mountain's ground between the apron and the treeline is forest.

#### Scenario: Forest share
- **WHEN** the ground between the apron and 2,200 m is checked for tree cover
- **THEN** at least 40% of it lies within a forest stand

#### Scenario: Mixed kinds
- **WHEN** the trees on the map are counted by kind
- **THEN** spruce, pine and larch each make up at least 10% of them

### Requirement: Treeline at 1,000 m above the valley

No tree SHALL stand above 2,200 m, which is 1,000 m above the valley floor. Forest thins out towards the treeline, so the edge does not form a straight line. Between 2,100 m and 2,200 m there are at most half as many trees per hectare as between 1,700 m and 1,900 m.

#### Scenario: Nothing above the treeline
- **WHEN** all trees on the map are listed
- **THEN** none of them stands higher than 2,200 m

#### Scenario: Forest thins out
- **WHEN** tree density is compared between the 2,100–2,200 m band and the 1,700–1,900 m band
- **THEN** the upper band has at most half the density of the lower band

### Requirement: Where trees never grow

There SHALL be no trees on the valley floor, on the apron, on ground steeper than 40°, on the service road, on paths, or within 6 m of a shack.

#### Scenario: Excluded ground
- **WHEN** every tree's position is checked against the valley floor, the apron, ground steeper than 40°, roads, paths and the 6 m area around each shack
- **THEN** no tree lies in any of them

### Requirement: Snow-laden trees

Every tree SHALL be shown carrying snow on its branches. Larches are shown bare, without needles, with snow on their branches. Trees are low-to-mid poly, use the shared palette, and switch to simpler versions with distance.

#### Scenario: Trees in winter
- **WHEN** the forest is viewed from the overview
- **THEN** the spruce and pine show snow on dark green branches, and the larches show bare, snow-dusted branches

### Requirement: Boulders and rock outcrops

Boulders SHALL lie on the mountain, with more of them above the treeline than below it. Rock outcrops SHALL stand at the edges and feet of rock walls. Neither appears on the valley floor, the apron, roads or paths.

#### Scenario: More rock up high
- **WHEN** boulders per hectare are compared above and below 2,200 m
- **THEN** there are more per hectare above 2,200 m

#### Scenario: Clear of the valley and roads
- **WHEN** every boulder and outcrop position is checked
- **THEN** none lies on the valley floor, the apron, a road or a path

### Requirement: Rock surfaces on steep ground

In the standing cover, ground steeper than 40° SHALL show a rock surface instead of snow. Ground between 35° and 40° shows a mix of rock and snow. New snow covers rock up to 55°, as the snow-cover capability describes; faces of 55° or steeper always show rock.

#### Scenario: Rock wall
- **WHEN** a rock wall steeper than 45° is viewed at the start of a game
- **THEN** its face shows rock, not snow

#### Scenario: Near-vertical face after snowfall
- **WHEN** a rock face of 55° or steeper is viewed after 10 cm of new snow
- **THEN** its face still shows rock

### Requirement: Service road

A service road, 5 to 6 m wide, SHALL climb from the valley edge to above the treeline. It uses switchbacks so that no stretch of it is steeper than 12% (about 7°), and the ground across it is level. A branch of it reaches at least one shack. The road surface is shown as packed snow with clear edges.

#### Scenario: Road reaches above the treeline
- **WHEN** the service road is followed from the valley edge
- **THEN** it reaches an altitude above 2,200 m

#### Scenario: Road gradient
- **WHEN** the road's gradient is measured along its centre line over 20 m stretches
- **THEN** no stretch is steeper than 12%

### Requirement: Walking paths

The mountain SHALL have at least two walking paths, 1.5 to 2.5 m wide, that lead from the apron or the road through the forest to a shack or a viewpoint. They are shown as trodden snow tracks, set apart from the snow beside them.

#### Scenario: Paths present
- **WHEN** the base map's paths are listed
- **THEN** there are at least two, and each one ends at a shack or a viewpoint

### Requirement: Mountain shacks

Between three and six small shacks (mountain huts and hay barns) SHALL stand on the mountain, outside the valley floor and the apron. Each stands on ground of 10° or flatter, next to the road or a path. Their roofs carry snow.

#### Scenario: Shack placement
- **WHEN** the base map's shacks are listed
- **THEN** there are 3 to 6, each on ground of 10° or flatter, within 15 m of the road or a path, and none on the valley floor or the apron

#### Scenario: Snowy roofs
- **WHEN** a shack is viewed
- **THEN** its roof shows snow

### Requirement: Cover is part of the base map

Trees, boulders, outcrops, paths, the road and the shacks SHALL be generated together with the landform, from the same seed. They are committed as part of the base map, so every game shows them in the same places.

#### Scenario: Same objects every game
- **WHEN** two new games are started
- **THEN** every tree, boulder, outcrop, shack, path and road segment is in the same place in both
