# Design

## Context

See proposal.md (Why). `game-play-research-panel` (#34) provides the research mechanism: a monthly budget turned into research points (RP), one active project and a queue of up to three, inventing a project unlocks its items in the build menu, locked items show "Requires research: …", and the research state (budget, active project, queue, progress, invented ids) is saved. It has one item, the T-bar. This change replaces that single item with a tree and its rules.

Catalogues today are static C# tables with stable ids (`lift.tow.button`, `lift.chair.double`, `lift.detachable.six`, `hotel.<size>.<variant>`, `apartment.<size>.<variant>`, `venue.*`, `service.*`) plus the parking lot. `LiftWearTable` holds the wear rate per lift kind, `MaintenanceSystem` the service and repair times. `Mogul.Simulation` references Unity but its systems are tested in EditMode without scenes.

## Goals / Non-Goals

**Goals:** one data-driven tree that #34's research flow runs on; rules for prerequisites and states that the simulation, the view and tests share; upgrade effects as a small, general mechanism; a view that works by touch alone.

**Non-Goals:** budget, RP accrual, queue handling and the build-menu lock display (all #34); the features behind planned nodes; balancing beyond first values.

## Decisions

### 1. The tree is a JSON file, parsed into plain records

`game/Assets/Mogul/Content/Research/research-tree.json` is loaded once at start (as a `TextAsset` handed to the simulation) and parsed with Newtonsoft into immutable `ResearchTree` / `ResearchNode` records in `Mogul.Simulation.Research`. Tests load the same file from disk.

- *Alternative:* a ScriptableObject. Rejected: harder to diff and review, and the simulation would need Unity serialization to read it in tests. JSON is already the save and data format (`docs/engine.md` packages table).
- *Alternative:* a static C# table like the catalogues. Rejected: the issue asks for one data asset, and the tree is tuning data that changes often.

Shape (illustrative):

```json
{
  "version": 1,
  "startSet": ["lift.tow.button", "lift.chair.double", "..."],
  "nodes": [
    { "id": "research.lifts.tbar", "branch": "lifts", "name": "T-bar",
      "description": "...", "costMonths": 1, "prerequisites": [],
      "unlocks": ["lift.tow.tbar"], "effects": [], "planned": false }
  ]
}
```

Node ids are stable (`research.<branch>.<name>`) and are what saves store. A node has at least one unlock or one effect, unless it is planned.

### 2. Validation as a test and at load

`ResearchTreeValidator` checks: unique node ids; every prerequisite exists; no cycles; branch is one of the five; every non-planned unlock id resolves to a known catalogue id; every known catalogue item is in the start set or unlocked by exactly one node; every effect key is known; costs are positive. An EditMode test runs it on the shipped file. At load in a development build a failure logs an error; release builds trust the tested file.

### 3. First content

Start set: `lift.tow.button`, `lift.chair.double`, `apartment.{small,medium,double,large}.regular`, `venue.restaurant.regular`, `service.maintenance-garage`, `service.rescue-station`, `service.medical-centre`, `service.ski-garden`, `service.ski-school`, the parking lot.

| Branch | Node id (`research.` prefix) | Unlocks / effect | Needs | Cost (months at Medium) | Planned |
| --- | --- | --- | --- | --- | --- |
| Lifts | `lifts.tbar` | `lift.tow.tbar` | – | 1 | |
| Lifts | `lifts.triple-chair` | `lift.chair.triple` | tbar | 2 | |
| Lifts | `lifts.quad-chair` | `lift.chair.quad` | triple-chair | 3 | |
| Lifts | `lifts.detachable-quad` | `lift.detachable.quad` | quad-chair | 4 | |
| Lifts | `lifts.detachable-six` | `lift.detachable.six` | detachable-quad | 6 | |
| Lifts | `lifts.detachable-eight` | `lift.detachable.eight` | detachable-six | 8 | |
| Lifts | `lifts.gondola` | (#38) | detachable-six | 8 | yes |
| Lifts | `lifts.cable-car` | (#39) | gondola | 12 | yes |
| Pistes & Snow | `snow.grooming-basics` | grooming upgrade | – | 1 | yes |
| Pistes & Snow | `snow.winch-groomer` | winch groomer | grooming-basics | 3 | yes |
| Pistes & Snow | `snow.snowmaking` | (#42) | grooming-basics | 4 | yes |
| Pistes & Snow | `snow.terrain-park` | (#56) | snowmaking | 3 | yes |
| Pistes & Snow | `snow.night-lighting` | night skiing | terrain-park | 5 | yes |
| Hospitality | `hospitality.luxury-apartments` | `apartment.*.luxurious` | – | 1 | |
| Hospitality | `hospitality.village-dining` | `venue.restaurant.schnitzel-paradise`, `venue.bar.village-pub`, `venue.bar.lounge` | – | 1 | |
| Hospitality | `hospitality.mountain-huts` | `venue.restaurant.alpine-hut` | – | 1 | |
| Hospitality | `hospitality.mountain-restaurants` | `venue.restaurant.mountain-lodge`, `venue.restaurant.panorama` | mountain-huts | 2 | |
| Hospitality | `hospitality.hotels` | `hotel.*.regular` | – | 2 | |
| Hospitality | `hospitality.luxury-hotels` | `hotel.*.luxurious` | hotels, luxury-apartments | 4 | |
| Hospitality | `hospitality.spa` | (#52) | luxury-hotels | 4 | yes |
| Hospitality | `hospitality.apres-ski` | `venue.bar.apres-ski`, `venue.dancing.disco` | village-dining | 2 | |
| Hospitality | `hospitality.apres-ski-dancing` | `venue.dancing.apres-ski`, `venue.dancing.nightclub` | apres-ski | 3 | |
| Infrastructure | `infrastructure.shuttle-bus` | (#50) | – | 2 | yes |
| Infrastructure | `infrastructure.roads` | (#50) | shuttle-bus | 3 | yes |
| Infrastructure | `infrastructure.village-connection` | connection lift | roads, lifts.gondola | 8 | yes |
| Operations | `operations.lift-maintenance` | `lift.wear-rate` × 0.9 | – | 2 | |
| Operations | `operations.staff-training` | `mechanic.work-time` × 0.8 | lift-maintenance | 3 | |
| Operations | `operations.ticket-gates` | (#40) | – | 2 | yes |

Prerequisites across branches are allowed (village connection needs the gondola).

### 4. Costs in months at the Medium budget

The file stores `costMonths`; the loader converts it to RP with #34's rate (RP per day at the Medium budget × 30). #34 sets the T-bar at 60 RP (about five weeks at Medium); the T-bar node keeps exactly that value through an explicit `costPoints` override, so the MVP path doesn't change. This keeps the content readable while #34's RP rate is still being tuned, and a single rate change rebalances the tree. If #34 settles on storing RP directly, the loader conversion is the only place that changes.

### 5. Node state is derived, not stored

Nodes are #34's research projects: the tree file fills `research-projects`' catalogue, and node ids are project ids. #34 refuses to queue a locked project; this change relaxes that to allow queueing behind a prerequisite that is active or earlier in the queue, and #34's "older saves load with nothing invented" is extended by §8. Both are reconciled with #34's specs when they are synced.

`ResearchState` (from #34) stores invented ids, the active id and the queue. A node's state is computed: Invented if in the invented set; In progress if active; Queued if in the queue; Coming soon if planned; Available if every prerequisite is invented; Locked otherwise. "Can start" = not planned, not invented, and every prerequisite is invented. "Can queue" = not planned, not invented, not active or queued already, and every prerequisite is invented, active or earlier in the queue. #34's start and queue commands call these checks and refuse otherwise. Removing a node from the queue also removes queued nodes that depend on it.

### 6. Effects are named multipliers

`ResearchEffects` holds a multiplier per known key (`lift.wear-rate`, `mechanic.work-time`), 1.0 by default, rebuilt from the invented set at load and updated when a node is invented. Several effects on the same key multiply. Systems read the multiplier when they compute (wear per running hour, work duration when a job starts), so no per-lift state changes and nothing extra is saved. A job already under way keeps its duration.

- *Alternative:* effect nodes write directly into the catalogue tables. Rejected: catalogues are static and shared; derived multipliers keep loads deterministic.

### 7. Tree view layout

The view is a UI Toolkit element inside the Research panel's body. Layout is computed, not hand-placed: each branch is a horizontal lane (in branch order), a node's column is its depth (longest prerequisite chain within the tree), and nodes in the same lane and column stack. Lines are drawn with `Painter2D` from each prerequisite to the node. Content sits in a transformed container; pan and zoom change its translation and scale, clamped so the tree stays partly visible and nodes stay at least 44×44 reference pixels at the smallest zoom (zoom range 1.0–2.0 of the base node size). Pinch uses two active pointers; one-pointer drag pans; a tap (pointer up within 10 px and 300 ms of down) selects. On-screen buttons: pan arrows, +, −, Fit.

Node colours use the design tokens (`valid` for invented, `ember` for in progress, `surface-*` for locked); each state also has its own icon and a short text, so state never depends on colour alone.

### 8. Older saves

Saves written before research data exists get, in the migration step: the invented set = nodes for which any unlocked item is already built in the snapshot (by catalogue id); no active project, empty queue, budget None (#34's default). Built structures are restored as usual, whatever their lock state. Saves from #34 with only the T-bar item map `lift.tow.tbar`'s project id to `research.lifts.tbar`.

## Risks / Trade-offs

- [#34 changes its data model while this change is open] → this change only depends on the invented set, active id, queue and a "can start / can queue" hook; tasks start by reconciling with what #34 actually shipped.
- [Locking most catalogues makes the early game narrow] → the start set keeps every service a resort needs to open; Hospitality and Lifts roots are cheap (1 month); costs are data and easy to tune.
- [Planned nodes linger as "Coming soon" for a long time] → acceptable; it shows the player where the game goes. Each feature issue gets a note to fill its node.
- [Pinch and drag conflict with the panel's own scrolling] → the tree view captures pointers it starts on and the panel body does not scroll.
- [Grandfathered nodes in older saves skip prerequisites] → only affects migrated saves; state rules treat them as invented, which is harmless.

## Migration Plan

The save format version goes up by one (or shares #34's bump if both land together). The migration in §8 runs for older versions. Rollback: older game builds refuse newer saves, as today.
