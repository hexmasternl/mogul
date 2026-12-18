# Proposal

> GitHub issue: [#144 Visitors join the lift nearest the pass office or rental and ignore a shorter queue next door](https://github.com/hexmasternl/mogul/issues/144)

## Why

Two lifts with practically the same base and top end up with a 20-minute queue on one and no queue on the other. The `visitor-movement` spec already says visitors choose the lift with the lowest walk time plus wait (**Visitors prefer shorter waits**), and `VisitorSystem.BestStart` does that, but only when a visitor decides at a building, parking lot, zone or lift exit. A visitor coming out of a pass office or ticket window, rental, locker room, toilet, lesson or mountain stop is put on the nearest network node, which is usually the base station of the lift beside that building, and `Decide` at a lift base joins that queue straight away. Lift bases have no walk edges to each other, so the lift next door is never a candidate. The ticket window stands 4 m beside every lift entrance and pass offices are usually built beside the main lift, so almost every arriving visitor lands in the same queue. Building a second lift beside a busy one, the obvious fix a player reaches for, does not help, which makes queues and guest satisfaction (game plan §6 and §9) feel broken.

## What Changes

- **One lift choice everywhere:** whenever a visitor goes for a lift, the queue-aware choice (walk time + current wait, lifts at the long-queue wait or Stopped only when every one is) decides. This includes coming out of a sales point, rental, locker room, toilet, lesson or mountain stop, and being put back on the network after a lift or its queue goes away.
- **Neighbouring lifts at a base:** a visitor who is at a lift base without having chosen that lift compares it (walk 0) with the other allowed lift bases within the walk radius, using walk time + wait and the long-queue rule, and walks to the best one.
- **No second-guessing:** a visitor who picked a lift through the choice joins its queue on arrival without choosing again, so visitors never walk back and forth between two bases.
- **Docs:** `docs/visitors.md` §7 states that the lift choice also applies after passes, rentals and breaks.

Out of scope: leaving a queue already joined to switch lifts (`docs/lifts.md` §5 "Leaving the queue"), preference, weather or comfort scores in the lift choice (later `visitors.md` behaviour), the pass-line choice (already walk + wait), and any UI change. Within MVP scope (game plan §15: basic skier simulation).

## Assumptions & open questions

Carried over from the issue:

- This is a bug against the existing **Visitors prefer shorter waits** requirement, not a new feature: the rule exists but is skipped on these paths. The requirement is sharpened so it covers every way a visitor can go for a lift.
- Neighbouring lift bases are those within the existing walk radius (300 m straight line, the distance places and lift bases already walk within). The walk time is part of the cost, so a far lift wins only on a clearly shorter wait.
- Visitors already in a queue stay in it.
- No save format change is needed: whether a visitor chose their lift is derived from their walk state and does not need saving (see design D2); a loaded visitor at worst chooses once more on arrival.
- **Open:** should impatient visitors leave a long queue for a much shorter one nearby (`docs/lifts.md` §5 "Leaving the queue")? Suggested as a follow-up issue.
- **Open:** the `game-play-lift-opening-hours` change also touches the lift choice (expected wait before opening). The two changes touch the same code; whichever is applied second rebases onto the other.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `visitor-movement`: **Visitors prefer shorter waits** applies to every lift choice; new requirements **Lift choice after a stop** (sales point, rental, locker room, toilet, lesson or mountain stop), **Neighbouring lift bases** (a visitor at a base they did not choose compares it with lift bases within the walk radius; a chosen lift is joined without choosing again) and **Twin lifts share the load** (busy-morning regression and determinism).

## Impact

- `game/Assets/Mogul/Simulation/Visitors/VisitorSystem.Agents.cs`: `Decide` at a `LiftBase` node and `BestStart`; candidate lift bases near a position or base.
- `game/Assets/Mogul/Simulation/Visitors/VisitorSystem.Queues.cs`: the lift choice helpers (`WaitAt`, `HeadFor`).
- The places that put a visitor back with `NearestNode` and then call `Decide`: `VisitorSystem.Passes.cs` (`LeaveSalesPoint`), `VisitorSystem.Retail.cs` (`LeaveRetail`), `VisitorSystem.Comfort.cs` (`LeaveToilet`), `VisitorSystem.Lessons.cs`, `VisitorSystem.MountainStops.cs`, lockers.
- Tests: `game/Assets/Tests/Simulation.Tests/Visitors/LiftChoiceTests.cs` and a twin-lift busy-morning test.
- `docs/visitors.md` §7.
- No save format, UI or input change.
