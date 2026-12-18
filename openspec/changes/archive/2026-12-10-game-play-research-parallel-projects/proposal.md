# Proposal

> GitHub issue: [#107 [Game] - Research panel: hide the research tree, list available projects, and spread points over every project that is switched on](https://github.com/hexmasternl/mogul/issues/107)

## Why

The Research panel shows the whole research tree, so the player sees everything the game will ever offer and loses the surprise of discovering what comes next. All research points go into one active project with a small queue, so the player has to keep coming back to restart or reorder research. A list of what can be researched now, with an on/off switch per project and points spread over every project that is switched on, keeps the surprise and makes research something the player sets and leaves running.

## What Changes

- **BREAKING (UI):** the research tree graph (lanes, links, pan, zoom, node details card) is removed from the Research panel. Locked and Coming soon projects are no longer shown. The tree stays in `research-tree.json` and still decides availability through prerequisites.
- The Research panel lists the **available** projects (not planned, not invented, every prerequisite invented), in catalogue order. Each row shows name, description, what it unlocks, a progress bar and percentage, the estimated finish date (or "Switched off" / "No estimate"), and an on/off switch of at least 44×44 reference pixels.
- **BREAKING (simulation):** the active project and the queue are replaced by a **switched-on set**. Any number of available projects can be on. At each day change, the day's points plus any unassigned points are split evenly over the switched-on projects. A project that reaches its need is invented and its extra points are split over the remaining switched-on projects; with none left they are held as unassigned points.
- Switching off keeps progress. With nothing switched on, points are held as unassigned points, the status reads **Idle (no project)** and the panel shows "No research selected: points are being saved".
- A newly available project starts switched off. When an invention makes projects available, one Info notification "New research available: <names>" with **Open Research** is raised.
- The Start, Queue, Stop, Move up, Move down and Remove commands and controls are removed; one **Set switched on** command replaces them.
- The estimated finish date follows the even split, including redistribution as other switched-on projects finish.
- Saves store the switched-on set instead of the active project and queue (next free save format version). Older saves: the active project and the available queued projects come back switched on; points, invented projects and unassigned points are kept.
- `docs/game-plan.md` §11 is updated to describe the list and the even split.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `research-panel`: project cards become a list of available projects with switches; the active-project-and-queue ordering, the Start/Queue/… controls and the locked cards go; status and live updates follow the switched-on set; a hint when nothing is switched on.
- `research-projects`: the active project and queue are replaced by the switched-on set; points are split evenly; carry-over goes to the remaining switched-on projects; a new-research notification; the estimate, saving and older-save rules follow.
- `research-tree`: node states lose In progress and Queued (gaining On and Off for available nodes); prerequisites gate switching on instead of starting and queueing; planned nodes are no longer shown; older-save and removed-id rules follow the switched-on set.
- `research-tree-view`: every requirement is removed; the tree is no longer shown to the player.
- `research-budget`: the "Budget None pauses research" scenario no longer names an active project.

## Impact

- Code: `Simulation/Research/ResearchSystem.cs`, `ResearchSystem.Estimate.cs`, `ResearchSystem.Saving.cs`, `ResearchSystem.Notifications.cs`; `Simulation/Saving/ResearchSnapshot.cs` and `SaveFormat.Current`; `Simulation/Session/GameSession.Research.cs`; `UI/Hud/ResearchPanel.cs/.uxml/.uss`; `UI/Hud/ResearchTreeView.cs`, `ResearchTreeLayout.cs` and `ResearchTreeCamera.cs` are deleted; their tests are rewritten or removed.
- Docs: `docs/game-plan.md` §11.
- Other open changes: `game-play-lift-upgrades` and `game-play-heli-skiing` add research-tree nodes (unaffected: they are data); `game-play-first-lift-tutorial` points the player to Resort menu ▸ Research (unaffected). Other open changes also bump the save format; whichever lands second takes the next free version.

## Assumptions & open questions

- **Assumption:** points are split evenly; per-project weights (low / normal / high) are left for later.
- **Assumption:** a newly available project starts switched off (as the issue suggests). *Open:* should it start switched on?
- **Assumption:** in older saves, queued projects that are available come back switched on, keeping the player's intent; a queued project that is still locked comes back off, as it can't be switched on. *Open:* should queued projects come back off instead?
- **Assumption:** unassigned points are spread at the next day change together with that day's points, not given at once to the first project switched on, so switching several on in a row is fair.
- **Assumption:** projects invented on the same day are handled in catalogue order, which keeps the result deterministic.
- **Assumption:** a switched-off project shows "Switched off" instead of a date; the list is in catalogue (branch) order and can't be reordered.
- **Assumption:** the build menu's locked cards keep "Requires research: <project>" and Open Research (`research-locks` unchanged), even though the named project may not be listed yet.
- *Open:* should the list ever hint at future projects (for example "?" placeholders)? This change says no.
