# Design

## Context

See proposal.md for the motivation. The pieces this change needs already exist:

- **Lift hours gate** (`GameSession.LiftHours.cs`): each step it starts, stops or empties every lift that `IsAbleToRun`; `OperatingStateOf` returns `Fault`, `Open`, `Emptying` or `ClosedForHours`, and the visitors read it through `VisitorSystem.LiftOperatingStateOf`.
- **Lift works** (`GameSession.LiftWorks.cs`, `VisitorSystem.Works.cs`): `VisitorSystem.CloseQueue` clears a queue and makes each visitor decide again; `VisitorSystem.LiftClosed` makes a lift unusable for route choice and boarding; works use an `Emptying` phase that waits for `RidersOn(lift) == 0` and then calls `lift.Stop()`.
- **Running cost** is accrued only while the cable runs; **wear** is tied to the cable running too.
- **Lift panel** (`LiftDetailsContent`): the status row is `WorksText ?? HoursStatusText(StatusText(...), OperatingStateOf, LiftHours)`.

## Goals / Non-Goals

**Goals:**
- One player-closure flag per lift that the hours gate, the visitors, the panel and saving all read.
- Reuse the works queue-closing and emptying paths instead of a second implementation.
- Shape the state so `game-play-avalanche-control` can later add more closure reasons without rewriting it.

**Non-Goals:**
- A general closure-reason model for slopes and lifts (that is #44's `Closures`).
- Any change to how faults, works or the hours behave for lifts that are not closed by the player.

## Decisions

### 1. A player-closure set in the session, not a lift-hours tweak
`GameSession` gets `SortedSet<int> _closedByPlayer` (saved) with `CloseLift(id)`, `OpenLift(id)` and `IsClosedByPlayer(id)`. `IsAbleToRun` gains `&& !IsClosedByPlayer(id)`, so the morning opening, the late restart and the end of a repair or works never start a closed lift: they all go through the gate's "able to run" check. *Alternative:* a separate per-lift hours override. Rejected: it would duplicate the gate and miss the repair and works restarts.

### 2. Two new operating states
`LiftOperatingState` gains `ClosingByPlayer` (closed, riders still on it, cable running) and `ClosedByPlayer` (closed and stopped). `OperatingStateOf` checks, in order: works or condition fault → `Fault`; closed by the player → `ClosingByPlayer` while `RidersOn(id) > 0` and the drive is on, else `ClosedByPlayer`; then the existing hours states. Because `IsAbleToRun` is now false for a closed lift, `OperatingStateOf` must test the fault causes directly rather than through `IsAbleToRun`, so a broken-down closed lift still reads `Fault`.
*Alternative:* reuse `Emptying`. Rejected: emptying lets queued visitors board, a closing lift must not.

### 3. Closing reuses the works path
`CloseLift` adds the id, calls `Visitors.CloseQueue` for every network lift id (gondola legs), and, if the drive is on with no riders, stops it at once. `VisitorSystem.LiftClosed` is set to "under works **or** closed by the player", so routing, joining and boarding all skip the lift with no new visitor code. The gate step handles a lift in `_closedByPlayer`: while riders remain it keeps the drive on and boards nobody (the queue is closed); when riders reach zero it calls `lift.Stop()` (normal smooth stop). It is skipped by the hours logic (`_emptyingLifts` and `_stoppedForHours` are cleared for it).

### 4. Opening
`OpenLift` removes the id and raises the closures-changed event so visitors re-plan at their next decision. The next gate step then treats the lift as any able lift: inside the hours a stopped lift is started (it is put in `_stoppedForHours` on close so the gate's existing "stopped for hours → start" path applies), a still-running closing lift just keeps running and boarding resumes; outside the hours the gate stops or empties it as usual. Closing and opening are `GameSession` commands so they run while paused.

### 5. Panel and read-outs
The panel adds a full-width **Close lift** / **Open lift** button from `DetailsRows.WideButton` (44×44 minimum, the same style as the structure actions), disabled with "Not available during works" while `LiftWorks.HasWorks(id)`. The status chain becomes `WorksText ?? ClosureText ?? HoursStatusText(...)`, where `ClosureText` returns null when a fault status applies and otherwise "Closing" or "Closed". The wait read-outs (`LiftQueueStats`, badge, queue overlay) treat both new states like `ClosedForHours`: wait Closed, not counted in the peak or the long-queue warning.

### 6. Saving
A `closedLifts` list of lift ids in the snapshot; `SaveFormat.Current` goes up to the next free version, and the migration fills an empty list. On load a closed lift with riders is `ClosingByPlayer` (the riders are restored with the visitors) and stops once they are off; one without riders loads stopped. Unknown ids are dropped, and demolishing a lift removes its id.

### 7. Relation to `game-play-avalanche-control`
That change plans a `Closures` component with reasons (`Player`, `AvalancheDanger`, ...). When it is applied after this one, `_closedByPlayer` becomes its `Player` reason for lifts and the "any closure reason" test replaces `IsClosedByPlayer` in `IsAbleToRun`; its "A closing lift winds down" requirement matches this change's behaviour. The two `object-details-panel` additions must then be merged into one Open/Close button. This is recorded as an open question in the proposal.

## Risks / Trade-offs

- [Closing a lift can strand visitors above it with no other way down] → they are handled as stuck visitors by the existing `visitor-movement` rules; the player can reopen with one tap.
- [`IsAbleToRun` now also means "not player-closed", and other callers may read it as "not faulty"] → audit its callers in task 1.2; any that mean "no fault" switch to a new `HasFault` helper.
- [The `game-ui-details-panel-design` worktree restyles the lift panel at the same time] → use the shared `DetailsRows` button helpers so the restyle applies; rebase onto it if it lands first.
- [A gondola carries riders both up and down] → "riders" counts every leg, as `RidersOn` already does, so the gondola stops only when both directions are empty.

## Migration Plan

Save format up one version; older saves load with no lift closed. No rollback concerns beyond the usual save-format bump.
