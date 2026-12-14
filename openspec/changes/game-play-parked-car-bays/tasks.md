# Tasks

## 1. Shared bay layout

- [x] 1.1 Add `ParkingLotDesign.BayLayout` (per row, rows, cell size, bay depth, bay centre, row and column of a bay, row front line) and `BuiltParkingLot.BayFacing`, and make `BuiltParkingLot.BayPosition` use the layout. Verify with EditMode tests that bay positions are unchanged for the default Parking lot and Large lot, that `BayFacing` is the lot's −Z for yaws 0°, 15°, 45° and 90°, and that every bay centre lies inside the lot.
- [x] 1.2 Make `ParkingLotView.BuildLines` draw from `BayLayout` and drop its own copy of the maths and `BayDepth`. Verify with a view test (in `RaisedLotViewTests` or a new one) that `BayCount` equals the lot's spaces and that each `BayPosition` lies midway between the two side lines drawn for that bay (scenario *Car on a drawn bay*).

## 2. In-lot route and parked heading

- [ ] 2.1 Add `BuiltParkingLot.InLotRoute(bay)` (entrance → row front line → bay column → bay centre, design D3) and use it in `CarSystem.RouteIn`, so `RouteOut` follows. Update existing route expectations in `CarTests`, `VisitorCarTests` and `EntryRoadTests`. Verify with tests for *Car parks in a back row*, *Car parks in the front row* and *Car leaves*: every in-lot leg is parallel to a lot edge and the last leg is at least 2 m, over the whole allowed size range of both lot types.
- [ ] 2.2 Verify the parked heading: an EditMode test fills a lot at yaws 0°, 15°, 45° and 90° and checks that each parked car's `Heading` equals `BayFacing` and its `Position` equals its `BayPosition` (scenarios *Full lot* and *Rotated lot*).
- [ ] 2.3 Use `InLotRoute(0)` for the planned in-lot length in `LotOrder`. Verify with a test that the planned drive seconds for a lot equal `DriveSeconds` of the actual `RouteIn` to bay 0.

## 3. Saves

- [ ] 3.1 In `CarSystem.Restore`, put `Parked` cars at the end of their rebuilt route and clamp `Along` for cars driving in or out. Verify with a save/load test (scenario *Loaded from a save*) that parked cars stand at their bay centre facing `BayFacing`, and that a car driving in when saved continues to its bay.

## 4. Check and docs

- [ ] 4.1 Update `docs/visitors.md` §6: cars drive along the row to their bay and park nose-in, square in their bays. Verify by reading the section.
- [ ] 4.2 Check in Play mode that a busy lot shows rows of aligned cars on a lot rotated at an odd angle (for example 15°) and that cars turn into and out of their bays; save a review capture under `Builds/Review/`. Verify by the capture.
