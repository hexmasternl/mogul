# Proposal

> GitHub issue: [#98 [Game] - T-bar and Double chairlift available from the start; every other lift through research](https://github.com/hexmasternl/mogul/issues/98)

## Why

A new game starts with the Button lift and the Double chairlift. The T-bar is the first research. The reporter wants three start lifts, the two tow lifts and the Double chairlift, so a beginner area can be built from day one, and every other lift should come through research. Today gondolas and cable cars escape research completely. Their nodes are "planned" and unlock nothing, and the tree check doesn't know their ids, so the picker offers them in a new game. That breaks the progression of game plan §6 and §11.

## What Changes

- **Start set**: add the T-bar (`lift.tow.tbar`). The start lifts become the Button lift, the T-bar and the Double chairlift.
- **Lifts branch**:
  - Remove the node `research.lifts.tbar`. **BREAKING** for saves that refer to it; these are handled on load.
  - `research.lifts.triple-chair` becomes the root of the Lifts branch, with no prerequisites. It takes over the T-bar node's cost (1 month, 60 RP) and its "cheapest non-planned node" rule.
  - `research.lifts.gondola` and `research.lifts.cable-car` become real nodes, no longer planned. They unlock the two gondola types and the three cable car types and keep their place and cost.
- **Catalogue check**: the gondola and cable car type ids join the catalogue items the research tree must reach, so the tree check reports a lift type that no node unlocks.
- **Gating**: the gondola and cable car types are locked until their node is invented. The lift picker already shows them locked, with the research name and Open Research.
- **Saves**:
  - The removed node id is ignored wherever a save lists it: invented, active or queued.
  - On every load, each non-planned node that unlocks an item built in the save counts as invented, so gondolas and cable cars built before this change stay buildable.
- **Code and docs**: remove `ResearchCatalogue.TBarLiftId` / `TBarLift` and the profiler's T-bar invention, and update the tests that invent the T-bar. Update `docs/game-plan.md` (§6, §11, §15) and `docs/lifts.md`.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `research-tree`: start set, node state and prerequisite scenarios, the planned-node scenario, and built-item grants on every load. "First content" is replaced by "Shipped tree content" (new Lifts branch). Adds requirements for every lift type being gated and for removed node ids in saves.
- `research-tree-view`: scenarios that name the T-bar node or the planned Gondola node.
- `gondola-catalogue`: "Research id" is replaced by "Research node unlocks the type": a gondola type is locked until `research.lifts.gondola` is invented.
- `cable-car-catalogue`: "Research id" is replaced by "Research node unlocks the type": a cable car type is locked until `research.lifts.cable-car` is invented.
- `tow-lift-build-tool`: adds "New game lift line-up" (Button lift and T-bar choosable, gondolas and cable cars locked, cards unlock on invention). "Start from the build menu": the "T-bar not invented" scenario now expects an unlocked T-bar.
- `research-locks`: removes "T-bar starts locked" and adds "T-bar is a start lift". The lock examples use Cable car 80 instead of the T-bar.
- `research-projects`: the first project is the Triple chairlift (60 points, no prerequisites). The examples use the Triple chairlift. "Finishing a project invents its item" is replaced by "A finished project invents its item" with a Triple chairlift example.
- `research-panel`: the card, locked-card and invented-list examples use the Triple chairlift.
- `player-notifications`: the action button example reads "Triple chairlift invented".

## Impact

- Data: `game/Assets/Mogul/Content/Resources/Research/research-tree.json`.
- Code:
  - `Simulation/Research/ResearchCatalogue.cs` and `ResearchTreeValidator.cs` (`ResearchItems.CatalogueIds`)
  - `ResearchSystem.Saving.cs` (unknown ids, grant on every load)
  - the save loader that calls `GrantBuilt`
  - `Presentation/Diagnostics/VisitorSimulationProfiler.cs`
  - the `gondola-catalogue` and `cable-car-catalogue` "no research system" code paths, if any
- Tests: edit-mode research tests (`ShippedResearchTreeTests`, `ResearchLockTests`, `ResearchSaveTests`, `ResearchScenarioTests`, and others) and play-mode tests that invent the T-bar or build gondolas or cable cars in a new game.
- Docs: `docs/game-plan.md`, `docs/lifts.md`.
- Related open changes:
  - `game-ui-build-cards` (#97) restyles the locked card but doesn't change which lifts are locked. Both changes modify `tow-lift-build-tool` "Start from the build menu". Its delta leaves out the "T-bar not invented" scenario, which this change rewrites. Whichever change is archived second merges the two versions (see tasks).

## Assumptions & open questions

- Assumption: the three start lift types are the Button lift, the T-bar and the Double chairlift. The reporter asked for this in a follow-up on the issue.
- Assumption: the Triple chairlift root costs 1 month (60 RP), the old T-bar cost. Its old 2 months would be more than the 1.5-month Hospitality roots, and the Lifts root must stay the cheapest node.
- Decision: gondola and cable car nodes become real research now (recommended in triage). Both lifts exist in the game and the picker already supports their locked state. Keeping the nodes planned would leave the two lifts either ungated or locked for good.
- Assumption: a save whose active project was `research.lifts.tbar` loads with no active project, and its points are dropped (at most 60 RP).
- Assumption: the built-item grant now runs on every load. An item that is built was available, so the grant never unlocks something the player couldn't already build.
- Open: does balancing want a different Triple chairlift cost, as long as it stays the cheapest non-planned node?
- Open: merging `tow-lift-build-tool` "Start from the build menu" with `game-ui-build-cards` (see Impact).
