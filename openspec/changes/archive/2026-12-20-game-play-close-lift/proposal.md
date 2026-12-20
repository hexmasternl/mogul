# Proposal

> GitHub issue: [#173 Close a lift from its details panel](https://github.com/hexmasternl/mogul/issues/173)

## Why

The player can't take a single lift out of service today: lifts stop only for faults, works and the lift hours. `docs/lifts.md` §7 and §10 plan an **open or close** control in the lift panel ("visitors on it are unloaded at the top, and visitors in its queue look for another lift"). A manual close lets the player steer visitors to other lifts and stop paying running cost on a quiet lift. The only open change that adds it, `game-play-avalanche-control` (#44), bundles it with the whole avalanche system; this change ships the lift part on its own.

## What Changes

- **Close lift / Open lift** button in the lift details panel (44×44 px, no confirmation, works while paused). Close is disabled with its reason while the lift is under works.
- **Closing:** the queue closes at once and every queued visitor leaves and chooses again; nobody new boards; the riders already on the lift ride to the top; then the lift stops with its normal smooth stop. Nobody on it: it stops at once. Every leg of a gondola closes.
- **Stays closed:** a player-closed lift does not start at the morning opening, on a late restart, or after a repair, service or inspection, until the player presses Open lift. Visitors leave it out of their routes.
- **Opening:** clears the closure. Inside the lift hours the lift starts (or, while still emptying, resumes boarding); outside them the lift hours decide as for any lift.
- **Costs and condition:** follow from the existing rules: a stopped lift has no running cost and does not wear. Mechanics and inspections still work on it.
- **Read-outs:** status "Closing" while it empties and "Closed" once stopped, after fault and works statuses; wait reads Closed in the panel, the wait badge and the queue overlay, and does not count towards the peak wait or the long-queue warning.
- **Saving:** closed and closing lifts are saved; the save format goes up one version and older saves load with no lift closed.

Out of scope: closing slopes, avalanche, wind or snow closures, per-lift hours or scheduled closures, a close-all button, notifications and 3D closed signs. Not on the MVP list (game plan §15), but small and built on the existing lift-hours and works mechanics.

## Assumptions & open questions

Carried over from the issue:

- **Assumption:** a closed lift stays closed across days until the player reopens it.
- **Assumption:** Open lift on a lift that is still emptying cancels the close and resumes boarding.
- **Assumption:** only running cost stops. There is no daily lift upkeep in the game today; one added later keeps charging for a closed lift.
- **Assumption:** no confirmation step, since closing is undone with one tap.
- **Assumption:** Close is disabled during works (the lift is already closed for them); closing a broken-down lift is allowed and keeps it stopped after the repair.
- **Assumption:** status texts "Closing" (as at closing time) and "Closed" (no opening time, since it won't open by itself).
- **Assumption:** visitors who leave the queue get no extra mood penalty; they choose again, as for lift works.
- **Open question:** `game-play-avalanche-control` (#44) also specs player closure of lifts (`slope-lift-closures`). Should #44 drop its lift part, or extend `lift-closures` when it is applied? This change assumes the latter (see design.md).
- **Open question:** should a closed lift raise a notification or show a closed sign in the 3D world? Left out for now.

## Capabilities

### New Capabilities

- `lift-closures`: the player closing and opening a lift, how a closing lift winds down, staying closed, visitors avoiding closed lifts, and saving.

### Modified Capabilities

- `lift-opening-hours`: "Lifts open at opening time" counts a lift closed by the player as not able to run.
- `lift-queues`: "Closed wait" also covers a lift closed by the player, closing or closed.
- `object-details-panel`: added requirement for the Close lift / Open lift button and the "Closing" / "Closed" statuses of a player closure.

## Impact

- **Code:** a player-closure set in the session next to the lift hours gate (`GameSession.LiftHours`), a `ClosedByPlayer` / `ClosingByPlayer` operating state, the able-to-run check, `VisitorSystem.LiftClosed` and `CloseQueue` (reused from lift works), `GameSession` commands to close and open a lift, the lift panel button and status text (`UI/Details/LiftDetailsContent`), wait read-outs.
- **Saving:** a new closures section in the snapshot; `SaveFormat.Current` up by one with a migration.
- **Docs:** `docs/lifts.md` §10 "Built now" gains the close/open control.
- **Related:** #44 `game-play-avalanche-control` (overlap, see above); `game-ui-piste-map` reads "closed by the player" for its Status layer; the `game-ui-details-panel-design` worktree restyles the lift panel, so the button should use the shared details-panel button styles.
