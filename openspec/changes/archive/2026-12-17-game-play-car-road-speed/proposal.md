# Proposal

> GitHub issue: [#129 [Game] - Cars drive at a believable ~80 km/h at Play speed (15×), scaling up with faster game speeds](https://github.com/hexmasternl/mogul/issues/129)

## Why

Visitor cars move by game seconds at 50 km/h, but by day Play runs 15 game seconds per real second, so a car crosses the screen at about 750 km/h (about 15,000 km/h at Fastest). Visitors, skiers and lifts already move at their real-world speed at Play (`motion-time`); cars are the one moving thing that still looks absurd next to them, and the valley road and parking lots (#120, #123) make cars a prominent sight.

## What Changes

- **Real road speed at Play:** a visitor car on a road moves at about 80 km/h on screen at Play (about 22 m per real second), and at about 10 km/h inside a parking lot.
- **Derived from the clock rate:** the tunable values are the real-world road and lot speeds. The game-time speed a car uses is the real speed divided by the daytime clock rate (`GameClockSettings.DayRate`), so the on-screen speed stays right when the clock rate is tuned.
- **Cars stay on the calendar:** cars keep advancing by game time, so the arrival schedule and saves are unchanged, and a car still on the road during the night fast-forward advances with the faster clock.
- **Faster speeds scale it:** at Fast, Faster and Fastest cars move 4×, 8× and 20× their Play speed on screen, like all other movement.
- **Timing follows the speed:** the planned drive before arrival, the late-arrival correction, the drive-through estimate and when cars leave the map edge all use the new speed. A drive along the whole 11.2 km main road now takes about 2.1 game hours (8.4 real minutes at Play) instead of about 13 game minutes. Day visitors still reach their lot in the morning arrival window.
- **Docs:** `docs/visitors.md` §6 states the new speeds.

Out of scope: shuttle bus speed (`BusSpeed`) and service vehicles, traffic behaviour (queues, junctions, slowing behind other cars), parking layout (#127) and lift opening hours (#130). Roads and cars go beyond the MVP (game plan §15) but build on the applied road and parking changes.

## Assumptions & open questions

Carried over from the issue:

- Cars stay on game (calendar) time with a game-time speed of *real speed ÷ daytime clock rate*, instead of moving them to simulation seconds like visitors. That keeps spawn times, the night fast-forward behaviour and saves unchanged, and gives exactly 80 km/h on screen by day at Play.
- The speed rule goes into the existing `motion-time` capability, which already owns how fast things move at Play, because `visitor-cars` exists only in the not yet archived `game-play-main-road-cars` change.
- No save format change: car positions are saved as distance along the route, which stays valid.
- Cars stay on screen about 15× longer in game time, so a busy day has many more cars on the road at once. Drawing is instanced; the apply step checks the frame budget on a busy morning.
- **Open:** should the shuttle bus (30 km/h per game second, about 450 km/h on screen at Play) follow the same rule? Left out here; a follow-up issue is suggested.
- **Open:** should service vehicles (groomers, mechanics' vehicles) be checked for the same mismatch?

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `motion-time`: adds the rule that visitor cars drive at real-world road and lot speeds on screen at Play while their movement stays on the calendar, and that their drive times follow from that speed.

## Impact

- `game/Assets/Mogul/Simulation/Infrastructure/InfrastructureTuning.cs`: real-world `CarRoadSpeedReal` (80 km/h) and `CarLotSpeedReal` (10 km/h), with the game-time speeds derived from `GameClockSettings.DayRate`.
- `game/Assets/Mogul/Simulation/Infrastructure/Cars.cs`: `Advance`, `DriveSeconds` and the lot order's drive-through estimate use the derived speeds (no logic change beyond the constants).
- Tests: new speed tests; drive-time assumptions in `VisitorCarTests`, `MainRoadDayTests` and other car or parking tests may need new numbers.
- `docs/visitors.md` §6.
- No save format, UI or input change.
