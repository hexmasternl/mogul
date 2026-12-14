# Proposal

> GitHub issue: [#127 [Game] - Park cars neatly in rows on the marked bays instead of in a fan](https://github.com/hexmasternl/mogul/issues/127)

## Why

Parked visitor cars stand in a fan: each one points back at the lot entrance at its own angle, so a full lot looks like a starburst instead of tidy rows. The cause is the car's way in, which ends with a straight diagonal from the entrance to the bay centre, and the car's facing, which comes from that last segment. The lot already draws neat rows of bays; the cars should stand in them.

## What Changes

- **Aligned parking.** A parked car stands centred in its bay with its long axis along the bay's depth, nose towards the bay's back line (nose-in), so every car in a row faces the same way. The facing follows the lot's yaw.
- **In-lot route in straight legs.** Inside the lot a car drives from the entrance along the lot's centre line to the front line of its row, along that row to its bay's column, then straight into the bay. Leaving is the same path reversed. No in-lot leg is diagonal to the lot.
- **One bay layout.** A shared bay layout (bays per row, rows, cell size, bay depth, bay centre, bay facing, row front line) in `ParkingLotDesign` feeds both `BuiltParkingLot.BayPosition` and `ParkingLotView.BuildLines`, so a car always lands on a drawn bay.
- **Saves.** No save format change: routes are rebuilt from the lot and bay on load, as now. A restored parked car is put at the end of its new route; cars driving in or out keep their place, clamped to the new route.
- **Arrival timing.** The expected drive time used to schedule a car's spawn uses the new in-lot route length.

Out of scope: the number of spaces, bay size or a lot layout with drive aisles; collision between moving cars; car speeds (#129). Parking is already in the game, so this is polish beyond the MVP list (game plan §15).

## Assumptions & open questions

Carried over from the issue:

- **Assumption:** nose-in parking. Nose-out would need a reversing manoeuvre the route model does not have.
- **Assumption:** the layout has no drive aisles (out of scope), so the in-lot legs run along the lot's centre line and each row's front line; a car going to a back row passes over the front rows' paint. Accepted, since cars do not collide.
- **Assumption:** no save version bump; routes are rebuilt from the lot and bay on load.
- **Open:** should a later lot layout add real drive aisles between pairs of rows (fewer spaces, more realistic)?

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `parking-lots`: parked cars stand aligned in their bays, cars drive to their bay along the row instead of diagonally, and the drawn bays and car bays share one layout.

## Impact

- Simulation: `Simulation/Visitors/ParkingLots.cs` (`ParkingLotDesign` bay layout, `BuiltParkingLot.BayPosition`, new `BayFacing` and row front line), `Simulation/Infrastructure/Cars.cs` (`RouteIn` / `RouteOut` in-lot legs, `Restore` and `Park` put parked cars at the route end, `LotOrder` planned in-lot length).
- Presentation: `Presentation/Buildings/Services/ParkingLotView.cs` (`BuildLines` reads the shared layout). `InfrastructurePresenter` keeps using `Car.Heading`.
- Tests: `Tests/Simulation.Tests/Infrastructure/CarTests.cs`, `VisitorCarTests.cs`, `EntryRoadTests.cs`, `RaisedLotViewTests.cs` (expectations about the in-lot route), plus new tests for the parked heading and the shared layout.
- Docs: `docs/visitors.md` §6 (cars park nose-in, square in their bays).
- Related: #120 `game-play-main-road-cars` and #123 `game-play-parking-lot-upgrade` (both implemented, not yet archived; this change builds on their code), #129 (car speed, also in `Cars.cs`; separate concern).
