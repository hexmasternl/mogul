# Design

## Context

See proposal.md for the motivation. Current state (with `game-play-main-road-cars` and `game-play-parking-lot-upgrade` implemented):

- `BuiltParkingLot.BayPosition(index)` (`Simulation/Visitors/ParkingLots.cs`) places bays in rows of `perRow = max(1, floor(width / 2.5))` across the lot's local X, `rows = ceil(spaces / perRow)` spread evenly over local Z, bay 0 at the front (+Z, entrance side). `ParkingLotView.BuildLines` repeats this maths and draws side lines `min(5, cellZ × 0.8)` deep centred on each bay centre.
- `CarSystem.RouteIn` builds `roads → EntryRoadEnd → Entrance → BayPosition(bay)`; `RouteOut` is `RouteIn` reversed. `Car.Heading` is the direction between the route points 1 m behind and ahead of `Along`; at the route end it is the direction of the last segment, the diagonal entrance → bay.
- `Restore` re-lays a saved car's route and keeps its saved `Along`; `Park` (older saves) sets `Along` to the route end.
- `LotOrder` estimates the in-lot length as `|EntryRoadEnd − Entrance| + |Entrance − BayPosition(0)|`; a preset lot's planned drive uses `RouteIn(..., bay 0)`.
- Because spaces = area × 0.06 and perRow ≈ width / 2.5, rows ≈ depth × 0.15, so a row cell is about 6.7 m deep for every lot size; a bay is at most 5 m deep.

## Goals / Non-Goals

**Goals:**
- Parked cars square in their bays, all facing the same way, for any lot yaw.
- No diagonal in-lot legs.
- One bay layout for view and simulation.
- No save format change.

**Non-Goals:**
- Drive aisles, a new layout, or changed space counts.
- Car-to-car collision or queuing inside the lot.
- Turning arcs: corners stay sharp polyline corners, as on the roads.

## Decisions

### D1. A shared `BayLayout` in `ParkingLotDesign`

Add `ParkingLotDesign.BayLayout` (a small readonly struct built from `SizeM`): `PerRow`, `Rows`, `CellX`, `CellZ`, `BayDepth = min(5, CellZ × 0.8)`, and local-frame helpers `BayCentre(index)`, `RowOf(index)`, `ColumnOf(index)`, `RowFrontZ(row) = SizeM.y / 2 − row × CellZ` (the front boundary of the row's cell; row 0's is the lot's front edge). `BuiltParkingLot.BayPosition` and `ParkingLotView.BuildLines` both use it; the view's `BayDepth` constant moves into the layout.

*Alternative:* keep the duplicated maths and add a test that they agree. Rejected: the issue asks for one source of truth, and a test only catches drift after the fact.

### D2. Nose-in facing along the lot's −Z

`BuiltParkingLot.BayFacing` returns the unit vector of the lot's local −Z rotated by its yaw (the same for every bay, because every row faces the back edge). Cars face it when parked. Nose-in is chosen because a car arrives from the front edge and drives forward into the bay; nose-out would need a reversing leg.

### D3. The in-lot route as straight legs

`RouteIn` keeps `roads → EntryRoadEnd → Entrance` and replaces the last point with these lot-local points, converted with `ServiceBuildingPlacement.ToWorld`:

1. `(0, RowFrontZ(row))`: along the centre line to the row's front line (skipped for row 0, where it equals the entrance).
2. `(BayCentre.x, RowFrontZ(row))`: along the row's front line to the bay's column (skipped when it coincides with the previous point within 0.05 m).
3. `BayCentre`: straight into the bay along −Z.

The last leg is `CellZ / 2` ≈ 3.3 m, at least 2 m for every allowed lot size (checked by a test over the size range), so `Car.Heading` at the route end is the bay facing (D2) without a special case. A route to bay −1 (lot full, standing at the entrance) is unchanged. `RouteOut` stays the reversed `RouteIn`, so leaving uses the same legs, and the heading while backing out is reversed travel direction, which the presenter already shows as driving forward; this matches today's behaviour.

A helper `BuiltParkingLot.InLotRoute(bay)` returns the in-lot points (entrance to bay), so `RouteIn` and `LotOrder` share it.

*Alternative:* keep the diagonal and set the heading of parked cars from `BayFacing` in `Car.Heading`. Rejected: the car would snap round on arrival and still cut across other bays, which the issue rules out.

### D4. Saves and older lots

No save format change: the saved state is the lot, bay, car state and `Along`. On `Restore`, a `Parked` car's `Along` is set to the new route's length; `DrivingIn` and `DrivingOut` cars clamp `Along` to `[0, RouteLength]`. For `DrivingOut`, `RoadLength` (the lot part at the start) comes from the new route, as now. `Park` already puts the car at the route end.

### D5. Arrival timing

`LotOrder` computes the in-lot length from `InLotRoute(0)` plus the entry road, and the preset-lot path keeps using `RouteIn(..., bay 0)`, which now includes the legs. Bay 0 sits at the front, so the estimate barely changes; the real bay may be further, as today.

## Risks / Trade-offs

- [Cars to back rows drive over front-row paint and parked cars] → accepted; the layout has no aisles and collisions are out of scope. Noted as an open question for a later layout change.
- [Longer in-lot routes at 10 km/h make drive-in and drive-out a few seconds longer] → negligible against a day; arrival is still scheduled from the planned drive time.
- [`Cars.cs` is also touched by #129 (car speed)] → this change only edits the route and restore code, not the speed constants or stepping; whichever lands second rebases.
- [Existing tests assert the old entrance → bay segment] → update them in the same task as the route change.

## Assumptions & open questions

- **Assumption:** nose-in parking (D2).
- **Assumption:** no drive aisles; the centre line and row front lines are the lanes (D3).
- **Assumption:** no save version bump (D4).
- **Open:** should a later lot layout add drive aisles between pairs of rows?
