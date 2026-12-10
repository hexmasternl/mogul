## MODIFIED Requirements

### Requirement: Start set

In a new game, exactly the catalogue items in the start set SHALL be available to build: the Button lift, the T-bar, the Double chairlift, the four Regular apartments, the Regular restaurant, the Maintenance garage, the Rescue station, the Medical centre, the ski garden, the ski school and the parking lot. Every other catalogue item MUST be locked until a node that unlocks it is invented.

#### Scenario: New game availability
- **WHEN** a new game starts
- **THEN** the Button lift, the T-bar and the Double chairlift can be built, and the Triple and the Quad chairlift, every detachable chairlift, every gondola, every cable car and every hotel are locked

#### Scenario: Item unlocked by invention
- **GIVEN** a game in which the Triple chairlift is locked
- **WHEN** the node `research.lifts.triple-chair` is invented
- **THEN** the Triple chairlift can be built

### Requirement: Node states

Each node SHALL have exactly one state, derived from the research progress: **Invented** when it has been invented; **In progress** when it is the active project; **Queued** when it is in the research queue; **Coming soon** when it is planned; **Available** when every prerequisite is invented; **Locked** otherwise.

#### Scenario: Available after its prerequisite
- **GIVEN** a game where `research.lifts.triple-chair` is invented
- **WHEN** the state of `research.lifts.quad-chair` is read
- **THEN** it is Available

#### Scenario: Locked without its prerequisite
- **WHEN** the state of `research.lifts.quad-chair` is read in a new game
- **THEN** it is Locked

### Requirement: Prerequisites gate starting and queueing

A node SHALL be startable as the active project only when it is not planned, not invented, and every prerequisite is invented. A node SHALL be queueable only when it is not planned, not invented, not already active or queued, and every prerequisite is invented, active or earlier in the queue. A request that breaks these rules MUST be refused and change nothing. When a queued or active node is removed, every queued node that needs it MUST be removed from the queue too.

#### Scenario: Queue behind the active prerequisite
- **GIVEN** `research.lifts.triple-chair` is the active project
- **WHEN** the player queues `research.lifts.quad-chair`
- **THEN** it is queued

#### Scenario: Refuse a node with a missing prerequisite
- **WHEN** the player tries to start `research.lifts.quad-chair` in a new game
- **THEN** the request is refused and the active project is unchanged

#### Scenario: Removing a prerequisite clears its dependants
- **GIVEN** `research.lifts.triple-chair` is active and `research.lifts.quad-chair` is queued
- **WHEN** the player cancels `research.lifts.triple-chair`
- **THEN** `research.lifts.quad-chair` is no longer in the queue

### Requirement: Planned nodes

A planned node SHALL be part of the tree and shown, but MUST NOT be startable or queueable, and MUST NOT count as invented for any other node's prerequisites.

#### Scenario: Planned node cannot be started
- **WHEN** the player tries to start `research.snow.grooming-basics`
- **THEN** the request is refused

### Requirement: Older saves get research data

When any save is loaded, every node that is not planned and unlocks a catalogue item built in that save SHALL count as invented. A save written before research data existed SHALL also load with the start set available, no active project and an empty queue. Every built structure MUST be restored and keep working, whatever the lock state of its type.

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

## ADDED Requirements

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

A save SHALL load when it names a node id that the tree no longer holds, such as `research.lifts.tbar`. Such an id MUST be ignored wherever it appears (invented, active, queued or with saved points): it raises no error, unlocks nothing, applies no effect, and is not written back on the next save. An active project with such an id MUST NOT stay the active project, and its saved points are dropped.

#### Scenario: Invented T-bar node in a save
- **GIVEN** a save that lists `research.lifts.tbar` and `research.hospitality.hotels` as invented
- **WHEN** it is loaded
- **THEN** it loads without an error, `research.hospitality.hotels` is Invented, the T-bar can be built, and the next save does not list `research.lifts.tbar`

#### Scenario: Active T-bar node in a save
- **GIVEN** a save whose active project is `research.lifts.tbar` with 30 points and whose queue holds `research.hospitality.hotels`
- **WHEN** it is loaded
- **THEN** it loads without an error, `research.lifts.tbar` is not the active project, and `research.hospitality.hotels` is still queued or has become the active project

## REMOVED Requirements

### Requirement: First content
**Reason**: The Lifts branch changes: the T-bar node is gone because the T-bar is in the start set, the Triple chairlift node is the root and cheapest node, and the Gondola and Cable car nodes are no longer planned.
**Migration**: Replaced by "Shipped tree content", which holds the same table with the new Lifts branch and the Triple chairlift as the first research.
