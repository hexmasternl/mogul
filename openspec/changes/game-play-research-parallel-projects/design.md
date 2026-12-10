# Design

## Context

See proposal.md (Why). Today `ResearchSystem` keeps `ActiveId`, a `_queue` of up to `MaxQueue = 3`, per-project `_points`, `UnassignedPoints` and `_invented`. `AddPoints` (called from the daily step in `GameSession.Research.cs` after an instalment is paid) adds to the active project and `CompleteActive` carries the rest to the next queued project. `EstimatedFinish` walks the active project and the queue. `ResearchSnapshot` saves `Active` and `Queue` (format 15 onward; `SaveFormat.Current` is 21 today). `ResearchPanel` builds cards in `CardOrder` (active, queued, available, locked) and hosts `ResearchTreeView` with `ResearchTreeLayout` and `ResearchTreeCamera`.

## Goals / Non-Goals

Goals: one deterministic rule for splitting points; a list UI with switches; a lossless move of older saves.

Non-goals: priority weights, hints about future projects, any change to the tree data, the budget, or `research-locks`.

## Decisions

### 1. Switched-on set replaces active project and queue

`ResearchSystem` gets `_on` (a `HashSet<string>` for lookups plus iteration in catalogue order) and `IsOn(id)`, `SwitchedOn` (catalogue order) and `SetOn(id, bool)`. `SetOn(id, true)` succeeds only when `IsAvailable(id)` and the project is not already on; `SetOn(id, false)` only when it is on. Both raise `Changed`. `ActiveId`, `Queue`, `MaxQueue`, `QueueFull`, `Start`, `Enqueue`, `Stop`, `MoveQueued`, `RemoveQueued`, `CanQueue`, `QueueInOrder` and `RemoveDependants` are deleted. `GameSession` exposes `SetResearchOn(id, on)` (stamped like the other commands) and drops the five queue commands.

*Alternative:* keep the queue and add "parallel" as a mode. Rejected: two models to test and explain, and the issue asks to remove the queue.

`ResearchNodeState` becomes `Locked, Off, On, Invented, ComingSoon` (`Available` is "On or Off"). `Status` reads Idle when `_on` is empty.

### 2. Distribution at the day change

`AddPoints(points)` becomes `Distribute(points)`, called once per day change by the daily step, also on days when nothing was paid (points 0), so unassigned points reach newly switched-on projects at the next day change even at budget None or while paused for money:

1. `pool = points + UnassignedPoints; UnassignedPoints = 0`.
2. If `_on` is empty: `UnassignedPoints = pool`; done.
3. Loop: `share = pool / _on.Count`; add `share` to each switched-on project in catalogue order; `pool = 0`. Then, in catalogue order, every switched-on project whose points reach its need (within `Epsilon`) is clamped to its need, invented, removed from `_on`, and its extra added to `pool`. If `pool > Epsilon` and `_on` is not empty, repeat; otherwise `UnassignedPoints += pool`.

The loop ends because every repeat invents at least one project. Iterating in catalogue order and doing all inventions of one round before the next split keeps the result independent of hash order and of frame timing. Doubles are kept as today (no rounding).

*Alternative:* give unassigned points immediately to the first project switched on, as `Activate` does today. Rejected: switching three projects on in a row would hand everything to the first one.

`Invent(id)` (debug) removes the project from `_on` and raises the same notifications.

### 3. New research notification

After each round of inventions, compute the projects that are available now but were not available before the round (the set before is taken at the start of `Distribute`/`Invent`). If any, raise one Info notification: title "New research available: <names joined with ', '>", message naming them, action `OpenResearchLabel` / `NotificationActions.OpenResearch`. It is raised after the "<name> invented" notifications of that day. `GrantBuilt` and `Restore` raise nothing.

### 4. Estimate

`EstimatedFinish(id, today)` returns null at budget None or when `id` is not on. Otherwise it simulates on a copy: remaining points per switched-on project, the unassigned points added to the first day's pool, then day by day the same split as decision 2 with the budget's daily points (`InstalmentTaler(day)`), until `id` finishes or `EstimateHorizonDays` passes. With N switched-on projects that is O(days × N) per row; with at most ~25 projects and the panel refreshing only on `Changed`, this is cheap enough. If profiling says otherwise, compute all switched-on estimates in one pass (`EstimatedFinishAll`) and cache them until the next `Changed`. `EstimatedFinishIfStarted` is deleted with the tree view.

### 5. Saving

`ResearchSnapshot` gets `On` (list of ids, catalogue order). `Active` and `Queue` stay as read-only legacy fields: written empty, read only when the save's format is older than this change's version. `SaveFormat.Current` moves to the next free version at implementation time.

`Restore`: points, invented and unassigned as today (removed ids dropped). Then for a new-format save, `_on` = ids in `On` that are available. For an older save, `_on` = `Active` plus each `Queue` id, keeping those that are available after loading (so the T-bar id and still-locked queued ids are dropped). `GrantBuilt` runs after `Restore` and also removes any project it invents from `_on`.

### 6. Research panel

`CardOrder` becomes `ListOrder`: every available project in catalogue order. Each row: name, description (`ResearchProject.Description`, already in the tree data), "Unlocks: …", a progress bar plus "NN %" (floor of points ÷ need × 100), the estimate text ("Done by 7 Dec 2026", "Switched off", or "No estimate"), and a switch. The switch is a `Toggle` styled as a pill (`radius-pill` per the design system) with a visible "On"/"Off" label next to the knob, 44×44 reference pixels minimum including the label, focusable, toggled by Submit. The hint row shows when `SwitchedOn` is empty. The Invented list stays as it is. `ResearchTreeView`, `ResearchTreeLayout`, `ResearchTreeCamera` and their UXML/USS parts and tests are deleted.

Locked build cards keep "Requires research: <project>" and Open Research (`research-locks` is unchanged).

## Risks / Trade-offs

- [Even split slows each project down; players may switch on everything and wait longer for the one they want] → The estimate on every row shows the cost of switching more on; weights are a possible follow-up.
- [Older saves change behaviour: queued projects now progress in parallel instead of one after another] → Total points are the same; the player can switch them off. Recorded as an open question.
- [Hiding locked projects hides the path to an item the build menu says is locked] → The build card still names the project; the list shows it once its prerequisites are invented.
- [Other open changes reference the active project, e.g. tests or tutorials] → Grep for `StartResearch`, `QueueResearch` and `ActiveId` when applying; at triage time only `ResearchPanel` and `ResearchTreeView` use them.
- [Save format clash with other open changes] → Take the next free version when applying.

## Migration Plan

Old saves convert on load (decision 5); nothing to roll back in data. `docs/game-plan.md` §11 is rewritten for the list and the split.

## Open Questions

- Should a newly available project start switched on? (Spec says off; flipping it changes one default and one scenario.)
- Should queued projects in older saves come back off instead of on?
