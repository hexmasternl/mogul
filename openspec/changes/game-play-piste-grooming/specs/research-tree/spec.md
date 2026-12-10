## MODIFIED Requirements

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

#### Scenario: Winch groomer is reachable
- **GIVEN** a game where `research.snow.grooming-basics` is invented
- **WHEN** the state of `research.snow.winch-groomer` is read
- **THEN** it is Available
