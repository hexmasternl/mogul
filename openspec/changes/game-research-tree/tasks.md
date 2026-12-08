# Tasks

## 0. Before starting

- [ ] 0.1 Check that `game-play-research-panel` (#34) is applied, and reconcile design §4–§5 with what it shipped: how research state stores invented ids, the active project and the queue, its RP rate at the Medium budget, its start and queue commands, its build-menu lock, and its save format version. Note any differences in this file before going on.

## 1. Tree data and checks

- [ ] 1.1 Add `ResearchTree`, `ResearchNode`, `ResearchBranch` and the JSON loader in `Mogul.Simulation.Research` (design §1, §4). Verify with edit-mode tests: a small test tree loads with its nodes, branches in order, prerequisites and unlocks; `costMonths` is converted to RP with #34's rate.
- [ ] 1.2 Add `ResearchTreeValidator` with all rules from design §2. Verify with edit-mode tests on small bad trees: duplicate id, unknown prerequisite, a cycle (A ↔ B), an unknown unlock id on a non-planned node, an orphan catalogue item, an item unlocked twice, an unknown effect key, a zero cost; each is reported by name.
- [ ] 1.3 Write `Content/Research/research-tree.json` with the start set and the nodes from design §3, and load it at game start. Verify with an edit-mode test that the shipped file passes the validator, that the T-bar is the cheapest non-planned node, and that the node table in `specs/research-tree` matches the file.

## 2. Rules, locks and effects

- [ ] 2.1 Derive node states and the can-start / can-queue checks (design §5) and hook them into #34's start and queue commands, including removing dependants from the queue. Verify with edit-mode tests: new-game states (T-bar Available, Quad Locked, Gondola Coming soon); queueing Triple behind an active T-bar works; starting Quad in a new game is refused; cancelling T-bar removes a queued Triple; planned nodes can't be started or queued.
- [ ] 2.2 Make the build-menu availability come from the start set plus the unlocks of invented nodes, replacing #34's single T-bar item. Verify with edit-mode tests: in a new game the Button lift and Double chair are available and the T-bar, Triple, Quad, detachables and hotels are locked; inventing `research.hospitality.hotels` unlocks the three Regular hotels only.
- [ ] 2.3 Add `ResearchEffects` (design §6), rebuilt from the invented set at load and updated on invention, and apply `lift.wear-rate` in the lift wear step and `mechanic.work-time` when a mechanic starts work. Verify with edit-mode tests: the scenarios in `specs/lift-condition` and `specs/maintenance-mechanics` (detachable 89.2 % after 10 h; T-bar repair 60 min); both effects multiply when stacked on one key in a test tree; work already under way keeps its time; effects match after a save round trip.

## 3. Saving

- [ ] 3.1 Add the migration for saves without research data (design §8), bump the save format (or share #34's bump), and map #34's T-bar project id if it differs. Verify with tests: an old save with a Detachable Six and a Button lift loads with both running and `research.lifts.detachable-six` invented; an old save with only Button lifts and Regular apartments keeps the T-bar and hotels locked; the `[NotSaved]` reflection test passes.

## 4. Tree view

- [ ] 4.1 Build the tree view element in the Research panel: computed lane/column layout, node boxes (name, kind icon, state icon and text, cost or progress), and prerequisite lines (design §7), styled only with design tokens. Verify with edit-mode UI tests: five labelled lanes in order; every node right of its prerequisites; the Gondola node reads "Coming soon"; each state has its own icon and text in both themes.
- [ ] 4.2 Add pan and zoom: mouse drag and one-finger drag pan, scroll wheel and two-finger pinch zoom around the centre point, on-screen arrows, +, − and Fit, clamped so part of the tree stays visible. Verify with edit-mode UI tests using simulated pointer events: a drag pans; a two-pointer pinch zooms; + and − step the zoom; Fit frames the tree; at the smallest zoom every node box and button is at least 44×44 reference pixels.
- [ ] 4.3 Add node selection and the details card (description, prerequisites with states, unlocks or effect, cost, finish estimate, Research and Queue from #34), and keyboard focus between nodes. Verify with edit-mode UI tests: tapping the Quad node in a new game lists Triple as missing and shows no Research action; Research on the T-bar card makes it In progress; a drag starting on a node does not open a card; Enter opens and Escape closes the focused node's card.

## 5. Integration check and docs

- [ ] 5.1 In a play-mode scenario, start a new game, check the Lifts build row offers only the Button lift and Double chair, open Resort ▸ Research, pan and zoom the tree with the on-screen buttons, research the T-bar at the Medium budget, and run time until it is invented. Verify: a notification fires, the T-bar can be built, and the Triple chair node is now Available.
- [ ] 5.2 Update `docs/game-plan.md` §11 (and `docs/lifts.md` §2 where lift tiers are named) to point to the research tree and its start set. Verify the text matches `specs/research-tree` and the links resolve.

## Workflow follow-up

- Tell the owners of #38, #39, #40, #42, #50, #52 and #56 that their feature has a planned node in `research-tree.json` to fill in when it lands.
- Archive the change after review and implementation, and sync the specs to `openspec/specs/`.
