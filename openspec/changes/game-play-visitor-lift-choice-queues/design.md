# Design

## Context

The lift choice (`game-play-lift-queues` design §3, `visitor-movement` **Visitors prefer shorter waits**) lives in `VisitorSystem.BestStart`. From a node it looks at the outgoing walk and connect edges to lift bases, adds the walk time to the lift's wait (`WaitAt`: queue plus visitors already heading there, ÷ capacity), skips lifts at `LongQueueMinutes` (20) or Stopped while any other lift is shorter, and breaks ties on shorter walk, then lower lift id. `HeadFor` counts the chosen lift at once so a crowd deciding in one step spreads out.

The choice is skipped on one common path. Every venue a visitor leaves (`LeaveSalesPoint`, `LeaveRetail`, `LeaveToilet`, the end of a lesson, a mountain stop, lockers) sets `v.Node = NearestNode(v.Position)` and calls `Decide`. `NearestNode` ignores buildings and lots, so the nearest node is usually a lift base. `Decide` moves the visitor to that node and, in `case NetworkNodeKind.LiftBase`, joins that lift's queue if it is usable. The ticket window is 4 m from every lift entrance and pass offices, rentals and locker rooms are usually built beside the main lift, so the lift beside the sales point takes nearly everyone. The network has no walk edges between lift bases, so even `BestStart` from a lift base (used when a queue is closed) cannot see the lift next door.

## Goals / Non-Goals

**Goals**

- Every time a visitor goes for a lift, the queue-aware choice decides.
- Twin lifts (bases close together) share the load within a few minutes of wait.
- No ping-pong between bases; deterministic at every speed.

**Non-Goals**

- Leaving a joined queue to switch lifts.
- New choice factors (preference, weather, comfort, lift type).
- Changing the resort network (no new edges), the save format or the UI.

## Decisions

### D1. Venues hand over to the lift choice, not to the nearest node

When a visitor leaves a venue and goes on to the lifts, the game no longer lets `Decide` join the lift at the nearest node. Instead it runs the lift choice from the visitor's position: the candidates are the nearest node's own options (as today) plus every allowed lift base within `WalkRadius` (300 m straight line, the radius places and lift bases already walk within), with the walk time taken as straight-line distance ÷ walk speed. The chosen lift is counted with `HeadFor` and the visitor walks to its base with `WalkPurpose = ToNode`.

*Why not add walk edges between lift bases?* That would change `PlanHome` routes and the up-the-mountain rule in `CanWalk`. Computing the neighbour candidates in the choice keeps the network unchanged.

### D2. Chosen versus landed at a base

A visitor walking to a lift base with `WalkPurpose = ToNode` or `Glide` has chosen it (through `BestStart`, D1 or a planned shuttle route), so on arrival `Decide` joins the queue as today. The new comparison runs only when `Decide` finds the visitor at a lift base they did not walk to by choice: placed there by `NearestNode` (a lift removed, network rebuilt, a demolished building) or after a closed queue. In that case the choice from D1 runs with the base's own lift at walk 0.

This needs no new saved field. A loaded visitor whose walk state is restored as before follows the same rule; one landed at a base after loading chooses once, which at worst keeps the same lift.

*Alternative considered:* a `ChoseLift` flag on the visitor. Rejected because the walk purpose already says the same thing and a new field would need save handling.

### D3. Same cost, same rules

The neighbour comparison uses the existing cost (walk seconds + wait × 60, Stopped as `StoppedCostSeconds`), the existing long-queue rule and the existing tie-break (shorter walk, then lower lift id). Lifts the visitor may not use (`LiftUsable`: skill, way down, closed for works) are never candidates; down legs of gondolas only when nothing else is allowed, as in `BestStart`.

### D4. Busy-morning target

With two identical tow lifts whose bases are 20 m apart and one pass office beside lift A, a busy morning must end with the two peak waits today within 3 min of each other (the expected spread from the 1-minute wait rounding and arrivals in bursts). This is the regression test for the issue.

## Risks / Trade-offs

- **Cost of the choice:** scanning all lift bases within 300 m for each visitor leaving a venue is a loop over the lift list, not the visitor list; with tens of lifts this is negligible. If profiling shows otherwise, cache the lift bases per sales point or venue when the network is rebuilt.
- **Behaviour change in existing tests:** tests that expect a visitor to take the lift beside a sales point while a neighbour is emptier will change; these are the bug, and the tests are updated.
- **Overlap with `game-play-lift-opening-hours`:** that change adjusts `WaitAt` before opening. Both edit the same methods; whichever lands second rebases. The rules do not conflict.

## Open Questions

- Should visitors in a long queue switch to a much shorter neighbour (`docs/lifts.md` §5)? Left for a follow-up issue.
