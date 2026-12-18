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

In a new game, exactly the catalogue items in the start set SHALL be available to build: the Button lift, the T-bar, the Double chairlift, the four Regular apartments, the Regular restaurant (Gasthof zur Post), the Maintenance garage, the Rescue station, the Medical centre, the ski garden, the ski school and the parking lot. Every other catalogue item MUST be locked until a node that unlocks it is invented.

#### Scenario: New game availability
- **WHEN** a new game starts
- **THEN** the Button lift, the T-bar and the Double chairlift can be built, and the Triple and the Quad chairlift, every detachable chairlift, every gondola, every cable car and every hotel are locked

#### Scenario: Item unlocked by invention
- **GIVEN** a game in which the Triple chairlift is locked
- **WHEN** the node `research.lifts.triple-chair` is invented
- **THEN** the Triple chairlift can be built

### Requirement: Node states

Each node SHALL have exactly one state, derived from the research progress: **Invented** when it has been invented; **Coming soon** when it is planned; **On** when it is switched on; **Off** when every prerequisite is invented and it is not switched on; **Locked** otherwise. A node is **available** when it is On or Off. The states are used by the simulation and the Research panel list; the tree itself is not shown to the player.

#### Scenario: Available after its prerequisite
- **GIVEN** a game where `research.lifts.triple-chair` is invented
- **WHEN** the state of `research.lifts.quad-chair` is read
- **THEN** it is Off, and so available

#### Scenario: Locked without its prerequisite
- **WHEN** the state of `research.lifts.quad-chair` is read in a new game
- **THEN** it is Locked

#### Scenario: Switched on
- **GIVEN** a new game where the player switched on `research.lifts.triple-chair`
- **WHEN** its state is read
- **THEN** it is On

### Requirement: Planned nodes

A planned node SHALL be part of the tree and shown, but MUST NOT be startable or queueable, and MUST NOT count as invented for any other node's prerequisites.

#### Scenario: Planned node cannot be started
- **WHEN** the player tries to start `research.snow.snowmaking`
- **THEN** the request is refused

### Requirement: Upgrade effects

An upgrade effect SHALL change a named simulation value by a multiplier from the moment its node is invented. Effects on the same value MUST multiply. The active effects MUST follow only from the set of invented nodes, so a loaded game has the same effects as when it was saved. The known effects are: lift wear rate (`operations.lift-maintenance`, × 0.9), mechanic work time (`operations.staff-training`, × 0.8) and groomer speed (`snow.grooming-basics`, × 1.25).

#### Scenario: Effect applied on invention
- **WHEN** `research.operations.lift-maintenance` is invented
- **THEN** the lift wear multiplier becomes 0.9

#### Scenario: Groomer speed
- **WHEN** `research.snow.grooming-basics` is invented
- **THEN** the groomer speed multiplier becomes 1.25, and a standard groomer grooms 3.75 hectares per hour

#### Scenario: Effects survive loading
- **GIVEN** a game with `research.operations.lift-maintenance` and `research.operations.staff-training` invented
- **WHEN** it is saved and loaded
- **THEN** the lift wear multiplier is 0.9 and the mechanic work time multiplier is 0.8

### Requirement: Older saves get research data

When any save is loaded, every node that is not planned and unlocks a catalogue item built in that save SHALL count as invented. A save written before research data existed SHALL also load with the start set available and no node switched on. Every built structure MUST be restored and keep working, whatever the lock state of its type.

#### Scenario: Old save with a detachable
- **GIVEN** a save without research data that holds a built Detachable Six and a Button lift
- **WHEN** it is loaded
- **THEN** both lifts are restored and run, `research.lifts.detachable-six` is Invented, and the Detachable Six can be built again

#### Scenario: Old save keeps locks for unbuilt types
- **GIVEN** a save without research data that holds only Button lifts and Regular apartments
- **WHEN** it is loaded
- **THEN** the T-bar and the Double chairlift can be built, and the Triple chairlift and every hotel are locked

#### Scenario: Save with a gondola built before gondolas were gated
- **GIVEN** a save with research data in which `research.lifts.gondola` is not invented and a Gondola 8 is built
- **WHEN** it is loaded
- **THEN** the gondola is restored and runs, `research.lifts.gondola` is Invented, and Gondola 8 and Gondola 10 can be built

#### Scenario: Switched-on node invented by a built item
- **GIVEN** a save in which `research.lifts.gondola` is switched on and not invented, and a Gondola 8 is built
- **WHEN** it is loaded
- **THEN** `research.lifts.gondola` is Invented and no longer switched on

### Requirement: Shipped tree content

The shipped tree SHALL hold at least these nodes with these prerequisites and unlocks (costs are tunable):

| Node id | Unlocks or effect | Needs | Planned |
| --- | --- | --- | --- |
| `research.lifts.triple-chair` | Triple chairlift | – | no |
| `research.lifts.quad-chair` | Quad chairlift | `lifts.triple-chair` | no |
| `research.lifts.detachable-quad` | Detachable Quad | `lifts.quad-chair` | no |
| `research.lifts.detachable-six` | Detachable Six | `lifts.detachable-quad` | no |
| `research.lifts.detachable-eight` | Detachable Eight | `lifts.detachable-six` | no |
| `research.lifts.gondola` | Gondola 8, Gondola 10 | `lifts.detachable-six` | no |
| `research.lifts.cable-car` | Cable car 80, 100, 150 | `lifts.gondola` | no |
| `research.snow.grooming-basics` | Groomer speed +25 % | – | no |
| `research.snow.winch-groomer` | Winch groomer | `snow.grooming-basics` | no |
| `research.snow.snowmaking` | Snowmaking | `snow.grooming-basics` | yes |
| `research.snow.terrain-park` | Terrain park | `snow.snowmaking` | yes |
| `research.snow.night-lighting` | Night lighting | `snow.terrain-park` | yes |
| `research.hospitality.luxury-apartments` | The four Luxurious apartments | – | no |
| `research.hospitality.village-dining` | Schnitzel Paradise, Village Pub, Lounge Bar, Pizzeria Bella Neve, Burger Shack, Crêperie & Café | – | no |
| `research.hospitality.regional-cuisine` | Bierstube, Käsestube, Asia Noodle Bar, Irish Pub | `hospitality.village-dining` | no |
| `research.hospitality.fine-dining` | Steakhouse Grill, Gourmet Restaurant "Edelweiss", Wine Bar "Vinothek" | `hospitality.regional-cuisine` | no |
| `research.hospitality.mountain-huts` | Alpine hut | – | no |
| `research.hospitality.mountain-restaurants` | Mountain lodge, Panorama restaurant | `hospitality.mountain-huts` | no |
| `research.hospitality.hotels` | The three Regular hotels | – | no |
| `research.hospitality.luxury-hotels` | The three Luxurious hotels | `hospitality.hotels`, `hospitality.luxury-apartments` | no |
| `research.hospitality.spa` | Spa & wellness | `hospitality.luxury-hotels` | yes |
| `research.hospitality.apres-ski` | Après-ski Bar, Disco, Schnapps Hütte, Karaoke Bar, Igloo Bar | `hospitality.village-dining` | no |
| `research.hospitality.apres-ski-dancing` | Après-ski dancing (legacy), Nightclub, Mountain Party Alm, Snow Lounge | `hospitality.apres-ski` | no |
| `research.infrastructure.shuttle-bus` | Ski shuttle bus | – | yes |
| `research.infrastructure.roads` | Road extension | `infrastructure.shuttle-bus` | yes |
| `research.infrastructure.village-connection` | Village connection lift | `infrastructure.roads`, `lifts.gondola` | yes |
| `research.operations.lift-maintenance` | Lift wear −10 % | – | no |
| `research.operations.staff-training` | Mechanic work time −20 % | `operations.lift-maintenance` | no |
| `research.operations.ticket-gates` | Faster ticket gates | – | yes |

The tree MUST NOT hold a node that unlocks the T-bar. The Triple chairlift node MUST have the lowest cost of all nodes that are not planned.

#### Scenario: Triple chairlift is the first research
- **WHEN** a new game starts
- **THEN** `research.lifts.triple-chair` is Available and no other node that is not planned costs less

#### Scenario: No T-bar node
- **WHEN** the nodes of the shipped tree are listed
- **THEN** none of them has the id `research.lifts.tbar` and none of them unlocks the T-bar

#### Scenario: Luxury hotels need two nodes
- **GIVEN** a game where `research.hospitality.hotels` is invented and `research.hospitality.luxury-apartments` is not
- **WHEN** the state of `research.hospitality.luxury-hotels` is read
- **THEN** it is Locked

#### Scenario: Winch groomer is reachable
- **GIVEN** a game where `research.snow.grooming-basics` is invented
- **WHEN** the state of `research.snow.winch-groomer` is read
- **THEN** it is Available

#### Scenario: Fine dining needs regional cuisine
- **GIVEN** a game where `research.hospitality.village-dining` is invented and `research.hospitality.regional-cuisine` is not
- **WHEN** the state of `research.hospitality.fine-dining` is read
- **THEN** it is Locked

#### Scenario: Party venues come with après-ski dancing
- **WHEN** `research.hospitality.apres-ski-dancing` is invented
- **THEN** the Mountain Party Alm and the Snow Lounge can be built

### Requirement: Every other lift type needs research

Every lift type of every lift catalogue (tow lifts, fixed-grip chairlifts, detachable chairlifts, gondolas and cable cars) SHALL be a catalogue item the tree check knows. The Button lift, the T-bar and the Double chairlift MUST be in the start set. Every other lift type MUST be unlocked by exactly one node that is not planned.

#### Scenario: Gondolas and cable cars are checked
- **WHEN** a test tree leaves `lift.gondola.10` out of the start set and out of every node
- **THEN** the consistency check reports `lift.gondola.10` as not reachable

#### Scenario: Gondola locked in a new game
- **WHEN** a new game starts and Gondola 8 and Cable car 80 are checked for being unlocked
- **THEN** both are locked, naming `research.lifts.gondola` and `research.lifts.cable-car` as the nodes that unlock them

#### Scenario: Gondola unlocked by invention
- **GIVEN** a game where `research.lifts.gondola` is invented
- **WHEN** Gondola 8 and Gondola 10 are checked for being unlocked
- **THEN** both are unlocked, and the cable car types are still locked

### Requirement: Removed node ids in saves

A save SHALL load when it names a node id that the tree no longer holds, such as `research.lifts.tbar`. Such an id MUST be ignored wherever it appears (invented, switched on, active, queued or with saved points): it raises no error, unlocks nothing, applies no effect, is not switched on, and is not written back on the next save. Its saved points are dropped.

#### Scenario: Invented T-bar node in a save
- **GIVEN** a save that lists `research.lifts.tbar` and `research.hospitality.hotels` as invented
- **WHEN** it is loaded
- **THEN** it loads without an error, `research.hospitality.hotels` is Invented, the T-bar can be built, and the next save does not list `research.lifts.tbar`

#### Scenario: Active T-bar node in a save
- **GIVEN** an older save whose active project is `research.lifts.tbar` with 30 points and whose queue holds `research.hospitality.hotels`
- **WHEN** it is loaded
- **THEN** it loads without an error, `research.lifts.tbar` is not switched on and not written back, and `research.hospitality.hotels` is switched on

### Requirement: Lift upgrade nodes

A node SHALL be able to unlock lift upgrade ids from the lift upgrade catalogue, in the same `unlocks` list as catalogue items. The tree check MUST treat every lift upgrade id like a catalogue item: each MUST be unlocked by exactly one node or be in the start set. The shipped tree MUST hold these nodes (costs are tunable):

| Node id | Branch | Unlocks | Needs | Cost |
| --- | --- | --- | --- | --- |
| `research.lifts.extra-carriers` | Lifts | `upgrade.lift.extra-carriers` | – | 1.5 months |
| `research.lifts.weather-covers` | Lifts | `upgrade.lift.weather-covers` | `lifts.detachable-quad` | 2 months |
| `research.lifts.heated-seats` | Lifts | `upgrade.lift.heated-seats` | `lifts.weather-covers` | 2 months |
| `research.operations.stronger-drive` | Operations | `upgrade.lift.stronger-drive` | `operations.lift-maintenance` | 2 months |
| `research.operations.heavy-duty-sheaves` | Operations | `upgrade.lift.heavy-duty-sheaves` | `operations.lift-maintenance` | 1.5 months |

#### Scenario: Upgrade unlocked by invention
- **GIVEN** a game in which Extra carriers is locked
- **WHEN** `research.lifts.extra-carriers` is invented
- **THEN** Extra carriers can be bought for a T-bar

#### Scenario: Unreachable upgrade reported
- **WHEN** a test tree has no node that unlocks `upgrade.lift.heated-seats`
- **THEN** the tree check reports that the upgrade is not reachable

#### Scenario: Older save with a covered detachable
- **WHEN** a save without research data for these nodes holds a detachable with covers
- **THEN** it loads with `research.lifts.weather-covers` invented

### Requirement: Prerequisites gate switching on

A node SHALL be switchable on only when it is not planned, not invented, and every prerequisite is invented. A request that breaks this rule MUST be refused and change nothing. A switched-on node never loses its prerequisites, because invented nodes stay invented.

#### Scenario: Refuse a node with a missing prerequisite
- **WHEN** the player tries to switch on `research.lifts.quad-chair` in a new game
- **THEN** the request is refused and no node is switched on

#### Scenario: Switch on after the prerequisite
- **GIVEN** `research.lifts.triple-chair` is invented
- **WHEN** the player switches on `research.lifts.quad-chair`
- **THEN** it is On
