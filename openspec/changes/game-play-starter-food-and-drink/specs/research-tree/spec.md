# Spec Delta

## MODIFIED Requirements

### Requirement: Start set

In a new game, exactly the catalogue items in the start set SHALL be available to build: the Button lift, the T-bar, the Double chairlift, the four Regular apartments, the Regular restaurant (Gasthof zur Post), the Burger Shack, the Village Pub, the Schnapps Hütte, the Maintenance garage, the Rescue station, the Medical centre, the ski garden, the ski school and the parking lot. Every other catalogue item MUST be locked until a node that unlocks it is invented.

#### Scenario: New game availability
- **WHEN** a new game starts
- **THEN** the Button lift, the T-bar and the Double chairlift can be built, and the Triple and the Quad chairlift, every detachable chairlift, every gondola, every cable car and every hotel are locked

#### Scenario: Food and drink at the start
- **WHEN** a new game starts
- **THEN** Gasthof zur Post, the Burger Shack, the Village Pub and the Schnapps Hütte can be built, and every other food and drink design is locked

#### Scenario: Start venues in an older save
- **GIVEN** a save written before this change, in which neither `research.hospitality.village-dining` nor `research.hospitality.apres-ski` is invented
- **WHEN** it is loaded
- **THEN** the Burger Shack, the Village Pub and the Schnapps Hütte can be built, and the Pizzeria is locked

#### Scenario: Item unlocked by invention
- **GIVEN** a game in which the Triple chairlift is locked
- **WHEN** the node `research.lifts.triple-chair` is invented
- **THEN** the Triple chairlift can be built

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
| `research.hospitality.village-dining` | Schnitzel Paradise, Lounge Bar, Pizzeria Bella Neve, Crêperie & Café | – | no |
| `research.hospitality.regional-cuisine` | Bierstube, Käsestube, Asia Noodle Bar, Irish Pub | `hospitality.village-dining` | no |
| `research.hospitality.fine-dining` | Steakhouse Grill, Gourmet Restaurant "Edelweiss", Wine Bar "Vinothek" | `hospitality.regional-cuisine` | no |
| `research.hospitality.mountain-huts` | Alpine hut | – | no |
| `research.hospitality.mountain-restaurants` | Mountain lodge, Panorama restaurant | `hospitality.mountain-huts` | no |
| `research.hospitality.hotels` | The three Regular hotels | – | no |
| `research.hospitality.luxury-hotels` | The three Luxurious hotels | `hospitality.hotels`, `hospitality.luxury-apartments` | no |
| `research.hospitality.spa` | Spa & wellness | `hospitality.luxury-hotels` | yes |
| `research.hospitality.apres-ski` | Après-ski Bar, Disco, Karaoke Bar, Igloo Bar | `hospitality.village-dining` | no |
| `research.hospitality.apres-ski-dancing` | Après-ski dancing (legacy), Nightclub, Mountain Party Alm, Snow Lounge | `hospitality.apres-ski` | no |
| `research.infrastructure.shuttle-bus` | Ski shuttle bus | – | yes |
| `research.infrastructure.roads` | Road extension | `infrastructure.shuttle-bus` | yes |
| `research.infrastructure.village-connection` | Village connection lift | `infrastructure.roads`, `lifts.gondola` | yes |
| `research.operations.lift-maintenance` | Lift wear −10 % | – | no |
| `research.operations.staff-training` | Mechanic work time −20 % | `operations.lift-maintenance` | no |
| `research.operations.ticket-gates` | Faster ticket gates | – | yes |

The tree MUST NOT hold a node that unlocks the T-bar, the Burger Shack, the Village Pub or the Schnapps Hütte. The Triple chairlift node MUST have the lowest cost of all nodes that are not planned.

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

#### Scenario: Village dining after the start venues moved
- **WHEN** `research.hospitality.village-dining` is invented in a new game
- **THEN** Schnitzel Paradise, the Lounge Bar, the Pizzeria and the Crêperie & Café can be built, and its unlocks text reads "Schnitzel Paradise, Lounge Bar, Pizzeria and Crêperie"

#### Scenario: Après-ski after the start venues moved
- **WHEN** `research.hospitality.apres-ski` is invented
- **THEN** the Après-ski Bar, the Disco, the Karaoke Bar and the Igloo Bar can be built, and its unlocks text reads "Après-ski Bar, Disco, Karaoke Bar and Igloo Bar"
