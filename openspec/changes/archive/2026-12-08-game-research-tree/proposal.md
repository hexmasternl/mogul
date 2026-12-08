# Proposal

> GitHub issue: [#35 [Game] - Research tree: five branches, prerequisites and the first inventions](https://github.com/hexmasternl/mogul/issues/35)

## Why

Every built catalogue (tow lifts, chairlifts, detachables, hotels, apartments, food and drink, services) is open from the first day, so the game has no progression. Game plan §6, §8 and §11 say lift types and buildings unlock through a research tree with five branches. `game-play-research-panel` (#34) adds the research mechanism (budget, research points, active project and queue, build-menu locks), but no tree or content to research. This change gives it that content.

## What Changes

- **Research tree data:** one data file (`research-tree.json`) defines the five branches (*Lifts*, *Pistes & Snow*, *Hospitality*, *Infrastructure*, *Operations*), the **start set** of catalogue items available in a new game, and every node: stable id, branch, name, description, research cost, prerequisites, catalogue items it unlocks and upgrade effects it applies. It is loaded at start and checked by an EditMode test.
- **Planned nodes:** nodes for features that are not in the game yet (gondola, cable car, snowmaking, terrain park, night lighting, grooming, winch groomer, spa, shuttle bus, roads, village connection lift, faster ticket gates) are in the tree but flagged *planned*. They show as "Coming soon" and can't be researched. The change that adds each feature fills in its node.
- **First content:** the start set (Button lift, Double chair, Regular apartments, Regular restaurant, the three service buildings, ski garden, ski school, parking lot) and the nodes listed in design §3. The T-bar is the first, cheapest Lifts node, which keeps MVP item 8.
- **Prerequisites and node states:** Locked, Available, Queued, In progress, Invented, Coming soon. A node may be started or queued only when each prerequisite is invented, in progress or ahead of it in the queue.
- **Upgrade effects:** Operations nodes change simulation values once invented: *Lift maintenance* lowers lift wear by 10 %, *Staff training* cuts mechanic service and repair time by 20 %. Effects stack by multiplying and follow from the list of invented nodes.
- **Tree view:** the Research panel from #34 shows the tree as a graph with branch lanes and prerequisite lines. Drag/one-finger pan, scroll/pinch zoom, on-screen pan, zoom and Fit buttons, tap or click to open a node's details card. State is shown by icon and text, not colour alone.
- **Older saves:** a save without research data loads with the start set available, every node whose items are already built counted as invented, and all built structures kept.

## Capabilities

### New Capabilities

- `research-tree`: the tree's data, branches, start set, nodes and their first content, prerequisite rules and node states, planned nodes, upgrade effects, and how research data is filled in for older saves.
- `research-tree-view`: the graph view of the tree inside the Research panel: layout, node display, pan and zoom by mouse, touch and on-screen buttons, node selection and the details card.

### Modified Capabilities

- `lift-condition`: the wear rate per running hour is multiplied by the active research wear modifier.
- `maintenance-mechanics`: service and repair time at the station is multiplied by the active research work-time modifier.

## Impact

- **Depends on** `game-play-research-panel` (#34): research points, active project and queue, the build-menu lock ("Requires research: …"), the Research panel shell and the research section of the save. This change must be applied after it. #34's `research-projects` capability already defines projects as data with prerequisites and an available/locked state, and its single T-bar project (60 RP). This change fills that catalogue from the tree file and keeps the T-bar at 60 RP. Two rules here go further than #34's proposed specs and must be reconciled when both are synced (they can't be written as deltas yet because #34's specs are not in `openspec/specs/`): queueing a node behind its active or queued prerequisite (#34 refuses any locked project), and counting nodes for already built items as invented in older saves (#34 loads them with nothing invented).
- **Code:** new `Mogul.Simulation.Research` types for the tree definition, loader and validation (`ResearchTree`, `ResearchNode`, `ResearchEffects`), a JSON file under `game/Assets/Mogul/Content/`, `LiftWearTable` / `MaintenanceSystem` reading the effect multipliers, a tree view in `UI/` (uxml/uss/cs), and the save migration in `Simulation/Saving`.
- **Saving:** no new saved values beyond #34's invented-node list; a migration fills research data for saves that have none. Whichever of #34 and this change lands second takes the next free format version.
- **Related issues in flight:** #38 gondola, #39 cable car, #40 lift queues (ticket gates), #42 snowmaking, #50 parking, roads and shuttle bus, #52 spa, #56 terrain park each own a planned node and should fill it in when they land. #36 (area unlocks) and #37 (milestones) are separate progression systems and are not changed here.
- **Docs:** `docs/game-plan.md` §11 can link to the tree once it is accepted (done during apply).

## Assumptions & open questions

- **Assumption:** the research mechanism comes from #34 and this change only adds content, rules and the view.
- **Assumption:** the start set reads the issue's "Button lift, one fixed-grip chair, apartments, a restaurant and service basics" as Button lift, Double chair, the four Regular apartments, Regular restaurant, Maintenance garage, Rescue station, Medical centre, ski garden, ski school and parking lot. The parking lot stays available because day visitors and the resort-opening check rely on it, so the Infrastructure branch starts at the shuttle bus.
- **Assumption:** with the Double chair in the start set, the issue's "fixed-grip 2-seat → 4-seat" becomes Triple → Quad, and the detachables are split into Quad, Six and Eight.
- **Assumption:** the issue chains spa → après-ski dancing. Because the spa is planned, that would block dancing, so Après-ski dancing needs only Après-ski.
- **Assumption:** planned nodes stay in the tree as "Coming soon" rather than being left out, so the tree's shape is visible and each feature change only fills in its node.
- **Assumption:** costs are stored in research points. First values follow "months at the Medium budget" (design §4) and are converted with #34's rate.
- **Assumption:** in older saves, a node counts as invented when any item it unlocks is already built, so the player can keep building what they already have.
- **Open question:** should upgrade nodes have levels (Lift maintenance I/II/III) instead of single steps?
- **Open question:** should Luxurious apartments, mountain dining or Regular hotels be in the start set, to give early visitors more variety (`resort-value`)?
- **Open question:** final research costs, once #34's budget-to-points rate is settled.
