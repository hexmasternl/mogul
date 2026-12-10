# Design

## Context

See proposal.md for the motivation. Today:

- `Content/Resources/Research/research-tree.json` holds the start set (`lift.tow.button`, `lift.chair.double`, and the rest) and the nodes. `research.lifts.tbar` (1 month, `costPoints` 60) is the Lifts root, and `research.lifts.triple-chair` (2 months) needs it. `research.lifts.gondola` (8 months) and `research.lifts.cable-car` (12 months) are `planned` with empty `unlocks`.
- `ResearchItems.CatalogueIds()` (in `ResearchTreeValidator.cs`) lists the tow, chair and detachable lift ids but **not** the gondola and cable car ids. `ResearchSystem.LockingProject(itemId)` returns null for an id that no node unlocks, so `IsUnlocked` answers true for gondolas and cable cars.
- `GameSession.IsLiftUnlocked` = `LiftUnlocks.IsUnlocked` (default `AllLiftsUnlocked`) && `Research.IsUnlocked`. `TowLiftBuildTool` locks tow cards through `Research.LockingProject`, and `TowLiftTypePicker.ApplyUnlocks` locks gondola and cable car cards through the `ILiftUnlocks` it receives. Gondola types carry `ResearchId = research.lifts.gondola`; cable car types carry `ResearchId = research.lifts.cable-car`.
- `ResearchSystem.Restore` copies the saved invented, active and queued ids as they are, so an unknown active id would stay active. `GameSession.Saving` calls `Research.GrantBuilt(BuiltItemIds(snapshot))` only when the save has no research data. `BuiltItemIds` already covers tow, chair, detachable, gondola and cable car lifts.
- `ResearchCatalogue.TBarLiftId` / `TBarLift` are used by `VisitorSimulationProfiler` and by many tests (`DebugInvent(TBarLiftId)` before building a T-bar).

## Goals / Non-Goals

**Goals:**
- Three start lifts: Button lift, T-bar and Double chairlift. Every other lift type is locked until its node is invented.
- The tree check guarantees this for every lift catalogue, gondolas and cable cars included.
- Every existing save keeps loading, with its lifts running and its built lift types still buildable.

**Non-Goals:**
- New lift types, prices, stats or build pickers (chairlifts and detachables still have no picker).
- Changes to the research panel UI or the lock card look (`game-ui-build-cards`).
- Rebalancing the tree beyond the Triple chairlift root cost.

## Decisions

### 1. Remove the T-bar node instead of keeping it as an empty node

A non-planned node must unlock something or apply an effect (research-tree "One data file defines the tree"), and making it planned would show a "Coming soon" node for a lift the player already has. The node is removed and its id is no longer valid. Stable ids are about ids that exist; a removed id is handled on load (§4).

### 2. Triple chairlift becomes the Lifts root at 1 month / 60 RP

`research.lifts.triple-chair` gets `"prerequisites": []`, `"costMonths": 1`, `"costPoints": 60` (the T-bar's numbers). With 2 months it would cost more than the 1.5-month Hospitality roots. The "cheapest non-planned node" rule moves from the T-bar node to the Triple node, so the first research is still a lift (game plan §15 "one research item"). The rest of the chain is unchanged.

### 3. Gondola and cable car nodes become real

`research.lifts.gondola` → `"unlocks": ["lift.gondola.8", "lift.gondola.10"]`, `"unlocksText": "Gondola 8 and Gondola 10"`, no `planned`. `research.lifts.cable-car` → `"unlocks": ["lift.cablecar.80", "lift.cablecar.100", "lift.cablecar.150"]`, `"unlocksText": "Cable car 80, 100 and 150"`, no `planned`. Their place and costs stay. Use the id constants of `GondolaLiftCatalogue` / `CableCarCatalogue` in tests and add the ids to `ResearchItems.CatalogueIds()`, so the validator's "every item reachable exactly once" rule covers them.

Gating then follows from the existing code: `Research.IsUnlocked` is false until the node is invented, so `GameSession.IsLiftUnlocked` and the picker's `ApplyUnlocks` lock the cards. No picker changes are needed beyond checking that the build tool passes a session-backed `ILiftUnlocks` (`SessionLiftUnlocks`) and re-applies it on invention. `research.infrastructure.village-connection` stays planned; its prerequisite on the gondola node is still valid.

*Alternative:* keep the nodes planned and lock gondolas and cable cars until they are worked out. Rejected: planned nodes can never be invented, so both finished lifts would be unbuildable for good.

### 4. Loading: ignore unknown node ids, grant built items on every load

- In `ResearchSystem.Restore`, drop any invented, active, queued or points entry whose id is not a node of the catalogue (`Find(id) == null`). This covers `research.lifts.tbar` and any future removal. The active project falls back to none; its points are dropped.
- In `GameSession.Saving`, call `Research.GrantBuilt(BuiltItemIds(snapshot))` on every load, not only when research data is missing. `GrantBuilt` already skips planned and invented nodes and raises no notifications. A save with a gondola built before this change therefore loads with `research.lifts.gondola` invented. That also satisfies the gondola → cable car prerequisite chain in the panel: if a cable car is built, the cable car node is granted, while the gondola node is granted only when a gondola is built. A granted node whose prerequisites are not all invented is fine, because Invented is decided before prerequisites (research-tree "Node states").
- Built structures are restored before research, so they keep running whatever their lock state (existing rule).

### 5. Code that named the T-bar node

Remove `ResearchCatalogue.TBarLiftId` and `TBarLift`. Tests and tools that invented the T-bar before building one no longer need to; tests that used the T-bar as "the first, cheap node" switch to `research.lifts.triple-chair` (add a `TripleChairLiftId` constant if more than one place needs it). `VisitorSimulationProfiler` drops its `DebugInvent` line.

## Risks / Trade-offs

- **Older saves with a T-bar in progress lose up to 60 RP.** That's acceptable: the amount is small and the T-bar is free now.
- **Granting on every load could hide a bug that builds locked items.** Build commands already refuse locked types (`research-locks`), so a built item was available when it was built.
- **The research panel specs** (`research-locks`, `research-projects`, `research-panel`, `player-notifications`, archived from `game-play-research-panel`) used the T-bar as their example of a locked item and of the first project. Their deltas switch the examples to Cable car 80 (lock) and the Triple chairlift (first project), and "T-bar starts locked" is removed.
- **`game-ui-build-cards`** restyles locked cards. Gondola and cable car locks now show in a new game, so its "Locked cable car" scenarios become the default case. Both changes modify `tow-lift-build-tool` "Start from the build menu", so whichever is archived second merges the build-card wording with the reworded "T-bar not invented" scenario.

## Open questions

- Should balancing use a Triple chairlift cost other than 60 RP, as long as it stays the cheapest non-planned node?
