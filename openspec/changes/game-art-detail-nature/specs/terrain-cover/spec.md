## MODIFIED Requirements

### Requirement: Snow-laden trees

Every tree SHALL be shown carrying snow on its branches. Spruce and pine have layered branches with ragged needle edges, so their outline is irregular. Larches are shown bare, without needles, with fine twigs. Trees switch to simpler versions with distance and end in an impostor that matches the near model.

#### Scenario: Trees in winter
- **WHEN** the forest is viewed from the overview
- **THEN** the spruce and pine show snow on dark green branches, and the larches show bare, snow-dusted branches

#### Scenario: Branches up close
- **WHEN** a spruce or pine is viewed from the game camera at 40 m
- **THEN** its outline is broken up by separate branch layers with ragged needle edges, the sky or ground shows through gaps between them, and snow lies on the upper side of the branches

#### Scenario: Bare larch up close
- **WHEN** a larch is viewed from the game camera at 40 m
- **THEN** it shows a bark trunk, bare branches with fine twigs and snow along the branch tops, and no needles

#### Scenario: Far trees match near trees
- **WHEN** a tree switches from its last model to its impostor
- **THEN** the impostor shows the same tree with the same outline, colours and snow, rendered from the new model

### Requirement: Boulders and rock outcrops

Boulders SHALL lie on the mountain, with more of them above the treeline than below it. Rock outcrops SHALL stand at the edges and feet of rock walls. Neither appears on the valley floor, the apron, roads or paths. Boulders and outcrops have broken, faceted shapes with bevelled fracture edges, a rock surface with visible strata, and lichen in patches on their sides.

#### Scenario: More rock up high
- **WHEN** boulders per hectare are compared above and below 2,200 m
- **THEN** there are more per hectare above 2,200 m

#### Scenario: Clear of the valley and roads
- **WHEN** every boulder and outcrop position is checked
- **THEN** none lies on the valley floor, the apron, a road or a path

#### Scenario: Rock up close
- **WHEN** a boulder or outcrop is viewed from the game camera at 40 m
- **THEN** it shows faceted faces with lit fracture edges, strata bands across its faces and lichen patches on some sides

### Requirement: Cover is part of the base map

Trees, boulders, outcrops, small cover, paths, the road and the shacks SHALL be generated together with the landform, from the same seed. They are committed as part of the base map, so every game shows them in the same places. Adding or changing small cover never moves, adds or removes a tree, boulder or outcrop.

#### Scenario: Same objects every game
- **WHEN** two new games are started
- **THEN** every tree, boulder, outcrop, shrub, log, shack, path and road segment is in the same place in both

#### Scenario: Small cover leaves the forest as it was
- **WHEN** the base map is generated with and without the small-cover pass
- **THEN** both have the same trees, boulders and outcrops, in the same order and places

## ADDED Requirements

### Requirement: Small cover at forest edges

Shrubs and fallen logs SHALL lie at forest edges and in clearings, and shrubs also among boulders above the treeline. They never appear on the valley floor, the apron, roads, paths or within 6 m of a shack. Small cover is decoration: it never blocks building, is never charged in a quote, and is not shown where the trees or rocks it belongs to have been removed or where something has been built.

#### Scenario: Shrubs and logs at the edge
- **WHEN** a forest edge below 2,000 m is viewed from the game camera at 40 m
- **THEN** shrubs and fallen logs lie along it

#### Scenario: Never in the way
- **WHEN** the player places a building, lift or slope over ground with small cover
- **THEN** placement validity and the quote are the same as without the small cover

#### Scenario: Cleared with the forest
- **WHEN** a slope is built through a forest edge
- **THEN** no shrub or log is shown inside the slope's outline or next to a removed tree it belonged to, and this still holds after saving and loading the game

### Requirement: Nature stays within its budgets

Trees, rocks and small cover SHALL stay within these triangle budgets at their closest and second levels of detail: spruce and pine 2,500 and 750, larch 2,000 and 600, boulder 800 and 240, outcrop 2,500 and 750, shrub 300 and 90, log 400 and 120; a tree impostor is 4 triangles. All of them share a few instanced materials, and the forest on the full base map stays within the frame budget for terrain, trees and buildings on the Medium tier.

#### Scenario: Budgets
- **WHEN** the triangle report lists every nature model and level of detail
- **THEN** none is over its budget

#### Scenario: Full forest frame time
- **WHEN** the full base map is viewed from the default camera at 40, 150 and 350 m and from the overview on the Medium tier
- **THEN** terrain, trees and buildings together stay within 4 ms per frame

#### Scenario: Highlighted for clearing
- **WHEN** a pending edit would remove trees and rocks
- **THEN** the detailed trees and rocks, and the small cover belonging to them, show the amber clearing tint
