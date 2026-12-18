# Spec Delta

## ADDED Requirements

### Requirement: Research cost follows the node size

Every node SHALL have one of four sizes: **Small**, **Medium**, **Large** or **Major**. The tree file MUST hold one table with the cost of Small, Medium and Large in months at the Medium budget; the shipped values are Small 0.5 month (25 points), Medium 1 month (50 points) and Large 2 months (100 points). A Small, Medium or Large node MUST cost exactly its size's cost and MUST NOT carry a cost of its own. A Major node MUST carry its own cost. Every node that unlocks a lift type MUST be Major.

#### Scenario: Small node cost
- **WHEN** the cost of `research.lifts.extra-carriers` (Small) is read from the shipped tree
- **THEN** it is 25 research points

#### Scenario: Tuning a size
- **GIVEN** a test tree whose size table sets Medium to 1.5 months
- **WHEN** the cost of a Medium node is read
- **THEN** it is 75 research points

#### Scenario: Lift types keep their cost
- **WHEN** the costs of `research.lifts.triple-chair` and `research.lifts.gondola` are read from the shipped tree
- **THEN** they are 60 points and 8 months (400 points), both Major

#### Scenario: Small project finishes in weeks
- **GIVEN** a new game on 1 November with the budget at Medium and only `research.lifts.extra-carriers` switched on
- **WHEN** time runs
- **THEN** Extra carriers is invented at the end of 16 November (16 instalments of Tl 1,666)

## MODIFIED Requirements

### Requirement: One data file defines the tree

The game SHALL load the research tree at start from one data file. The file MUST define the start set of catalogue items, the cost table of the node sizes, and every research node. Each node MUST have a stable id that never changes between versions, a branch, a display name, a description, a size, a research cost (from its size, or its own cost when Major), a list of prerequisite node ids, the catalogue item ids it unlocks, the upgrade effects it applies, and whether it is planned. A node that is not planned MUST unlock at least one item or apply at least one effect.

#### Scenario: Tree loaded at start
- **WHEN** a new game starts
- **THEN** the research tree from the data file is loaded and every node in it is known to the research system

#### Scenario: Stable node ids
- **WHEN** the node ids are read in two different game versions
- **THEN** each node has the same id in both

### Requirement: The tree is consistent

The tree SHALL meet these rules, checked by an automated test on the shipped data file: node ids are unique; every prerequisite names an existing node; prerequisites form no cycle; every unlock id of a node that is not planned is a known catalogue item; every known catalogue item is either in the start set or unlocked by exactly one node; every effect is a known effect; every cost is greater than zero; every node has a known size; every Small, Medium and Large node has no cost of its own; every Major node has a cost of its own; every node that unlocks a lift type is Major. Prerequisites MAY name nodes in another branch.

#### Scenario: Shipped tree passes the check
- **WHEN** the consistency check runs on the shipped data file
- **THEN** it reports no problems

#### Scenario: Cycle detected
- **WHEN** a test tree where node A needs B and B needs A is checked
- **THEN** the check reports a cycle naming A and B

#### Scenario: Orphan catalogue item detected
- **WHEN** a test tree leaves `lift.chair.triple` out of the start set and out of every node
- **THEN** the check reports `lift.chair.triple` as not reachable

#### Scenario: Missing size detected
- **WHEN** a test tree has a node without a size
- **THEN** the check reports that node as having no size

#### Scenario: Sized node with its own cost detected
- **WHEN** a test tree gives the Small node `research.lifts.extra-carriers` its own cost of 2 months
- **THEN** the check reports that the node's cost does not follow its size

#### Scenario: Lift type that is not Major detected
- **WHEN** a test tree makes `research.lifts.quad-chair` a Medium node
- **THEN** the check reports that a lift-type node must be Major

### Requirement: Shipped tree content

The shipped tree SHALL hold at least these nodes with these prerequisites, unlocks and sizes (the size costs and the Major costs are tunable):

| Node id | Unlocks or effect | Needs | Size | Planned |
| --- | --- | --- | --- | --- |
| `research.lifts.triple-chair` | Triple chairlift | – | Major | no |
| `research.lifts.quad-chair` | Quad chairlift | `lifts.triple-chair` | Major | no |
| `research.lifts.detachable-quad` | Detachable Quad | `lifts.quad-chair` | Major | no |
| `research.lifts.detachable-six` | Detachable Six | `lifts.detachable-quad` | Major | no |
| `research.lifts.detachable-eight` | Detachable Eight | `lifts.detachable-six` | Major | no |
| `research.lifts.gondola` | Gondola 8, Gondola 10 | `lifts.detachable-six` | Major | no |
| `research.lifts.cable-car` | Cable car 80, 100, 150 | `lifts.gondola` | Major | no |
| `research.snow.grooming-basics` | Groomer speed +25 % | – | Small | no |
| `research.snow.winch-groomer` | Winch groomer | `snow.grooming-basics` | Medium | no |
| `research.snow.snowmaking` | Snowmaking | `snow.grooming-basics` | Large | yes |
| `research.snow.terrain-park` | Terrain park | `snow.snowmaking` | Medium | yes |
| `research.snow.night-lighting` | Night lighting | `snow.terrain-park` | Medium | yes |
| `research.hospitality.luxury-apartments` | The four Luxurious apartments | – | Small | no |
| `research.hospitality.village-dining` | Schnitzel Paradise, Lounge Bar, Pizzeria Bella Neve, Crêperie & Café | – | Small | no |
| `research.hospitality.regional-cuisine` | Bierstube, Käsestube, Asia Noodle Bar, Irish Pub | `hospitality.village-dining` | Medium | no |
| `research.hospitality.fine-dining` | Steakhouse Grill, Gourmet Restaurant "Edelweiss", Wine Bar "Vinothek" | `hospitality.regional-cuisine` | Large | no |
| `research.hospitality.mountain-huts` | Alpine hut | – | Small | no |
| `research.hospitality.mountain-restaurants` | Mountain lodge, Panorama restaurant | `hospitality.mountain-huts` | Medium | no |
| `research.hospitality.hotels` | The three Regular hotels | – | Medium | no |
| `research.hospitality.luxury-hotels` | The three Luxurious hotels | `hospitality.hotels`, `hospitality.luxury-apartments` | Large | no |
| `research.hospitality.spa` | Spa & wellness | `hospitality.luxury-hotels` | Large | yes |
| `research.hospitality.apres-ski` | Après-ski Bar, Disco, Karaoke Bar, Igloo Bar | `hospitality.village-dining` | Medium | no |
| `research.hospitality.apres-ski-dancing` | Après-ski dancing (legacy), Nightclub, Mountain Party Alm, Snow Lounge | `hospitality.apres-ski` | Large | no |
| `research.infrastructure.shuttle-bus` | Ski shuttle bus | – | Medium | no |
| `research.infrastructure.roads` | Road extension | `infrastructure.shuttle-bus` | Medium | yes |
| `research.infrastructure.village-connection` | Village connection lift | `infrastructure.roads`, `lifts.gondola` | Major | yes |
| `research.operations.lift-maintenance` | Lift wear −10 % | – | Small | no |
| `research.operations.staff-training` | Mechanic work time −20 % | `operations.lift-maintenance` | Medium | no |
| `research.operations.ticket-gates` | Faster ticket gates | – | Small | yes |

The tree MUST NOT hold a node that unlocks the T-bar, the Burger Shack, the Village Pub or the Schnapps Hütte. The Triple chairlift node MUST have the lowest cost of all Major nodes that are not planned. Small, Medium and Large nodes MAY cost less than the Triple chairlift.

#### Scenario: Triple chairlift is the first research
- **WHEN** a new game starts
- **THEN** `research.lifts.triple-chair` is Available and no other Major node that is not planned costs less

#### Scenario: Small projects cost less than the first lift
- **WHEN** the costs of `research.hospitality.village-dining` and `research.lifts.triple-chair` are read
- **THEN** Village dining costs 25 points and the Triple chairlift 60 points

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

### Requirement: Lift upgrade nodes

A node SHALL be able to unlock lift upgrade ids from the lift upgrade catalogue, in the same `unlocks` list as catalogue items. The tree check MUST treat every lift upgrade id like a catalogue item: each MUST be unlocked by exactly one node or be in the start set. The shipped tree MUST hold these nodes (the size costs are tunable):

| Node id | Branch | Unlocks | Needs | Size |
| --- | --- | --- | --- | --- |
| `research.lifts.extra-carriers` | Lifts | `upgrade.lift.extra-carriers` | – | Small |
| `research.lifts.weather-covers` | Lifts | `upgrade.lift.weather-covers` | `lifts.detachable-quad` | Medium |
| `research.lifts.heated-seats` | Lifts | `upgrade.lift.heated-seats` | `lifts.weather-covers` | Medium |
| `research.operations.stronger-drive` | Operations | `upgrade.lift.stronger-drive` | `operations.lift-maintenance` | Small |
| `research.operations.heavy-duty-sheaves` | Operations | `upgrade.lift.heavy-duty-sheaves` | `operations.lift-maintenance` | Small |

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
