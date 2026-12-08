# research-tree Specification

## Purpose

TBD - created by archiving change game-research-tree. Update Purpose after archive.

## Requirements

### Requirement: One data file defines the tree

The game SHALL load the research tree at start from one data file. The file MUST define the start set of catalogue items and every research node. Each node MUST have a stable id that never changes between versions, a branch, a display name, a description, a research cost, a list of prerequisite node ids, the catalogue item ids it unlocks, the upgrade effects it applies, and whether it is planned. A node that is not planned MUST unlock at least one item or apply at least one effect.

#### Scenario: Tree loaded at start
- **WHEN** a new game starts
- **THEN** the research tree from the data file is loaded and every node in it is known to the research system

#### Scenario: Stable node ids
- **WHEN** the node ids are read in two different game versions
- **THEN** each node has the same id in both

### Requirement: Five branches

Every node SHALL belong to exactly one of five branches, in this order: Lifts, Pistes & Snow, Hospitality, Infrastructure, Operations.

#### Scenario: Branches in order
- **WHEN** the branches of the tree are listed
- **THEN** they are Lifts, Pistes & Snow, Hospitality, Infrastructure and Operations, in that order

### Requirement: The tree is consistent

The tree SHALL meet these rules, checked by an automated test on the shipped data file: node ids are unique; every prerequisite names an existing node; prerequisites form no cycle; every unlock id of a node that is not planned is a known catalogue item; every known catalogue item is either in the start set or unlocked by exactly one node; every effect is a known effect; every cost is greater than zero. Prerequisites MAY name nodes in another branch.

#### Scenario: Shipped tree passes the check
- **WHEN** the consistency check runs on the shipped data file
- **THEN** it reports no problems

#### Scenario: Cycle detected
- **WHEN** a test tree where node A needs B and B needs A is checked
- **THEN** the check reports a cycle naming A and B

#### Scenario: Orphan catalogue item detected
- **WHEN** a test tree leaves `lift.chair.triple` out of the start set and out of every node
- **THEN** the check reports `lift.chair.triple` as not reachable

### Requirement: Start set

In a new game, exactly the catalogue items in the start set SHALL be available to build: the Button lift, the Double chairlift, the four Regular apartments, the Regular restaurant, the Maintenance garage, the Rescue station, the Medical centre, the ski garden, the ski school and the parking lot. Every other catalogue item MUST be locked until a node that unlocks it is invented.

#### Scenario: New game availability
- **WHEN** a new game starts
- **THEN** the Button lift and the Double chairlift can be built, and the T-bar, the Triple and the Quad chairlift, every detachable chairlift and every hotel are locked

#### Scenario: Item unlocked by invention
- **GIVEN** a game in which the T-bar is locked
- **WHEN** the node `research.lifts.tbar` is invented
- **THEN** the T-bar can be built

### Requirement: First content

The shipped tree SHALL hold at least these nodes with these prerequisites and unlocks (costs are tunable):

| Node id | Unlocks or effect | Needs | Planned |
| --- | --- | --- | --- |
| `research.lifts.tbar` | T-bar | – | no |
| `research.lifts.triple-chair` | Triple chairlift | `lifts.tbar` | no |
| `research.lifts.quad-chair` | Quad chairlift | `lifts.triple-chair` | no |
| `research.lifts.detachable-quad` | Detachable Quad | `lifts.quad-chair` | no |
| `research.lifts.detachable-six` | Detachable Six | `lifts.detachable-quad` | no |
| `research.lifts.detachable-eight` | Detachable Eight | `lifts.detachable-six` | no |
| `research.lifts.gondola` | Gondola | `lifts.detachable-six` | yes |
| `research.lifts.cable-car` | Cable car | `lifts.gondola` | yes |
| `research.snow.grooming-basics` | Grooming upgrade | – | yes |
| `research.snow.winch-groomer` | Winch groomer | `snow.grooming-basics` | yes |
| `research.snow.snowmaking` | Snowmaking | `snow.grooming-basics` | yes |
| `research.snow.terrain-park` | Terrain park | `snow.snowmaking` | yes |
| `research.snow.night-lighting` | Night lighting | `snow.terrain-park` | yes |
| `research.hospitality.luxury-apartments` | The four Luxurious apartments | – | no |
| `research.hospitality.village-dining` | Schnitzel paradise, Village pub, Lounge bar | – | no |
| `research.hospitality.mountain-huts` | Alpine hut | – | no |
| `research.hospitality.mountain-restaurants` | Mountain lodge, Panorama restaurant | `hospitality.mountain-huts` | no |
| `research.hospitality.hotels` | The three Regular hotels | – | no |
| `research.hospitality.luxury-hotels` | The three Luxurious hotels | `hospitality.hotels`, `hospitality.luxury-apartments` | no |
| `research.hospitality.spa` | Spa & wellness | `hospitality.luxury-hotels` | yes |
| `research.hospitality.apres-ski` | Après-ski bar, Disco | `hospitality.village-dining` | no |
| `research.hospitality.apres-ski-dancing` | Après-ski dancing, Nightclub | `hospitality.apres-ski` | no |
| `research.infrastructure.shuttle-bus` | Ski shuttle bus | – | yes |
| `research.infrastructure.roads` | Road extension | `infrastructure.shuttle-bus` | yes |
| `research.infrastructure.village-connection` | Village connection lift | `infrastructure.roads`, `lifts.gondola` | yes |
| `research.operations.lift-maintenance` | Lift wear −10 % | – | no |
| `research.operations.staff-training` | Mechanic work time −20 % | `operations.lift-maintenance` | no |
| `research.operations.ticket-gates` | Faster ticket gates | – | yes |

The T-bar node MUST have the lowest cost of all nodes that are not planned.

#### Scenario: T-bar is the first research
- **WHEN** a new game starts
- **THEN** `research.lifts.tbar` is Available and no other node that is not planned costs less

#### Scenario: Luxury hotels need two nodes
- **GIVEN** a game where `research.hospitality.hotels` is invented and `research.hospitality.luxury-apartments` is not
- **WHEN** the state of `research.hospitality.luxury-hotels` is read
- **THEN** it is Locked

### Requirement: Node states

Each node SHALL have exactly one state, derived from the research progress: **Invented** when it has been invented; **In progress** when it is the active project; **Queued** when it is in the research queue; **Coming soon** when it is planned; **Available** when every prerequisite is invented; **Locked** otherwise.

#### Scenario: Available after its prerequisite
- **GIVEN** a game where `research.lifts.tbar` is invented
- **WHEN** the state of `research.lifts.triple-chair` is read
- **THEN** it is Available

#### Scenario: Locked without its prerequisite
- **WHEN** the state of `research.lifts.quad-chair` is read in a new game
- **THEN** it is Locked

### Requirement: Prerequisites gate starting and queueing

A node SHALL be startable as the active project only when it is not planned, not invented, and every prerequisite is invented. A node SHALL be queueable only when it is not planned, not invented, not already active or queued, and every prerequisite is invented, active or earlier in the queue. A request that breaks these rules MUST be refused and change nothing. When a queued or active node is removed, every queued node that needs it MUST be removed from the queue too.

#### Scenario: Queue behind the active prerequisite
- **GIVEN** `research.lifts.tbar` is the active project
- **WHEN** the player queues `research.lifts.triple-chair`
- **THEN** it is queued

#### Scenario: Refuse a node with a missing prerequisite
- **WHEN** the player tries to start `research.lifts.quad-chair` in a new game
- **THEN** the request is refused and the active project is unchanged

#### Scenario: Removing a prerequisite clears its dependants
- **GIVEN** `research.lifts.tbar` is active and `research.lifts.triple-chair` is queued
- **WHEN** the player cancels `research.lifts.tbar`
- **THEN** `research.lifts.triple-chair` is no longer in the queue

### Requirement: Planned nodes

A planned node SHALL be part of the tree and shown, but MUST NOT be startable or queueable, and MUST NOT count as invented for any other node's prerequisites.

#### Scenario: Planned node cannot be started
- **WHEN** the player tries to start `research.lifts.gondola`
- **THEN** the request is refused

### Requirement: Upgrade effects

An upgrade effect SHALL change a named simulation value by a multiplier from the moment its node is invented. Effects on the same value MUST multiply. The active effects MUST follow only from the set of invented nodes, so a loaded game has the same effects as when it was saved. The known effects are: lift wear rate (`operations.lift-maintenance`, × 0.9) and mechanic work time (`operations.staff-training`, × 0.8).

#### Scenario: Effect applied on invention
- **WHEN** `research.operations.lift-maintenance` is invented
- **THEN** the lift wear multiplier becomes 0.9

#### Scenario: Effects survive loading
- **GIVEN** a game with `research.operations.lift-maintenance` and `research.operations.staff-training` invented
- **WHEN** it is saved and loaded
- **THEN** the lift wear multiplier is 0.9 and the mechanic work time multiplier is 0.8

### Requirement: Older saves get research data

A save written before research data existed SHALL load with the start set available, no active project, an empty queue, and every node counted as invented when any catalogue item it unlocks is built in that save. Every built structure MUST be restored and keep working, whatever the lock state of its type.

#### Scenario: Old save with a detachable
- **GIVEN** a save without research data that holds a built Detachable Six and a Button lift
- **WHEN** it is loaded
- **THEN** both lifts are restored and run, `research.lifts.detachable-six` is Invented, and the Detachable Six can be built again

#### Scenario: Old save keeps locks for unbuilt types
- **GIVEN** a save without research data that holds only Button lifts and Regular apartments
- **WHEN** it is loaded
- **THEN** the T-bar and every hotel are locked
