# Proposal

> GitHub issue: [#94 Visitors move at clock speed (60x) while lifts run in real time; riders must move with their carrier](https://github.com/hexmasternl/mogul/issues/94)

## Why

The game runs two clocks: the calendar advances 60 game seconds per simulation second (a day of 08:00 to 21:00 in about 13 real minutes at Play), while physical motion should run in simulation seconds. Today only the lifts do. `GameSession.Step` moves the tow, chair and detachable lifts by `Clock.StepSeconds` (0.1 s per step) but hands the visitor system calendar seconds (6 game seconds per step), and `VisitorSystem.Move` advances walking, skiing and riding by those. Visitors therefore move 60× too fast at every game speed. Boarding credits a lift's real-world capacity (people per hour) per *game* hour, so a 1,080 p/h T-bar boards 1,080 riders per real minute, and riders are not on any carrier: they slide in a straight line from entrance to exit while every carrier stays empty.

The player wants days to fly by so money comes in and they can build, while everything that moves looks real: visitors sit on a T-bar or a chair and go up at the lift's speed.

## What Changes

- **One motion time base:** walking, skiing, riding and the lift cables all advance in simulation seconds (real time at Play). The calendar stays at 60 game seconds per simulation second. The game speed factor (Pause, Play, Fast forward, Hyper speed) scales both alike, so results stay the same at every speed.
- **Calendar time for schedules:** fixed hours (arrivals, lifts opening, heading home, stuck return, night), venue stays, the stuck wait and retry timers stay in game time.
- **Carrier boarding:** a lift boards riders from the front of its queue onto the carrier that passes the loading point, up to that carrier's places (Button lift 1, T-bar 2, chairs by seat count), only while the lift runs and is open. Throughput is the lift's real capacity at its current line speed.
- **Riding on the carrier:** a rider's position is their carrier's position, every step and every drawn frame; they get off at the unloading point and continue from the lift's top. Carriers show their ridden pose (tow) or lower their bar (chairs) because they actually carry the riders. A stopped lift holds its riders where they are.
- **Drawing:** riders are drawn at their carrier's riding point with the lift's interpolation, so they never drift off the bar or seat.
- **Saving:** each rider's lift and carrier are saved; older saves move riders onto the nearest free carrier on the up side, or set them down at the top.
- **Docs:** `docs/seasons.md` §2 (what speeds up and what runs in real time), `docs/simulator.md` §4 (step table), `docs/lifts.md` ride times stated as real seconds at Play.

Out of scope: changing the 60× calendar rate or the day hours, queue lanes and wait display (`game-play-lift-queues`), misloads and evacuations, riders on gondolas and cable cars (not built yet), rebalancing arrivals or prices.

## Assumptions & open questions

Carried over from the issue:

- **Assumption:** "real-time speed" means real time at Play. At Fast forward and Hyper speed every movement speeds up with the calendar, keeping the `time-controls` requirement "Same result at every speed". Movement fixed at 1× while only the calendar speeds up would make a day's rides depend on the chosen speed and break determinism.
- **Assumption:** only movement and boarding move to real time; schedules and waiting durations stay in game time.
- **Knock-on (accepted):** between lifts opening (08:30) and heading home (16:00) there are about 7.5 real minutes at Play. A visitor gets about 1 to 3 runs a day; a 1,080 p/h T-bar carries about 135 riders a day instead of about 8,100; a 150 m walk takes about 2 game hours. Income per day is unchanged (passes and stays are paid on arrival; `lift-pass-sales`). Queues grow and fewer visitors reach the slopes before 16:00; visitors still outside at 21:00 are sent home, as today. This change measures these numbers with a reference resort and records them.
- **Open question:** should the calendar rate be lowered or the day lengthened later, to give visitors more runs per day?
- **Open question:** should `game-play-lift-queues` state waits in real (motion) minutes or convert them to game time? This change assumes real minutes and leaves the display to that change.
- **Open question:** should visitors walk faster than 1.2 m/s to soften long walks?

## Capabilities

### New Capabilities

- `motion-time`: which parts of the simulation run in motion time (simulation seconds, real time at Play) and which in calendar time, and how the game speed scales both.
- `lift-riding`: how visitors board a lift's carriers from the queue, ride on and with their carrier, get off at the top, are drawn on the carrier, and are saved.

### Modified Capabilities

- `tow-lift-operation`: carriers on the up side show the ridden pose when they carry a rider (riders now exist).
- `chair-lift-operation`: chairs carry the riders who boarded them, so their bar follows real riders.

## Impact

- `game/Assets/Mogul/Simulation/Session/GameSession.cs` and `GameSession.Visitors.cs`: pass the step's motion seconds to the visitor system alongside the calendar interval.
- `game/Assets/Mogul/Simulation/Visitors/VisitorSystem*.cs`: `Move`, `Board` and `StepVisitor` in motion seconds; riders bound to a lift carrier; queue, stuck and venue timers unchanged in game seconds; save snapshot gains the rider's carrier.
- `game/Assets/Mogul/Simulation/Lifts/` (tow, chair, detachable): a way to find the carrier at the loading point, read a carrier's position and seats, and set riders per carrier (the chair lifts already have `SetRiders`; tow carriers need a rider count).
- `game/Assets/Mogul/Presentation/Visitors/VisitorRenderSource.cs` and `Presentation/Lifts/*`: draw riders at their carrier's riding point with the lift's alpha; tow carriers show the ridden pose from real riders.
- Save format version bump with a loader for older saves.
- Edit-mode and play-mode tests of the visitor system that assumed calendar-second movement.
- Docs: `docs/seasons.md`, `docs/simulator.md`, `docs/lifts.md`.
