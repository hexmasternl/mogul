# Tasks

## 0. Dependency

- [x] 0.1 Check that `game-play-main-road-cars` (#120) is applied (main road with two ends, cars choosing a lot on entering, `DrivingThrough`, `TurnedAwayToday`, `ParkingWarnings`). If it is not, stop and apply it first. Verify by finding `MainRoad`, `DrivingThrough` and `ParkingWarnings` in the code on `development`.
  - Notes: confirmed on this branch; `MainRoad` (RoadNetwork, InfrastructureTuning), `DrivingThrough` (Cars.cs) and `ParkingWarnings` (ParkingWarnings.cs) are present.

## 1. Lot types and balance

- [x] 1.1 Add the `parking` section to `balance.json`: per type (`parking-lot`, `parking-lot-large`) base price, price per space and running cost per space per hour, and the fee values (default 2, limits 0–50, anchors 1→3, 11→6, 26→10, warning threshold 10, period 1 day). Read them in the balance catalogue, remove the code constants, and add the checks of `balance-parameters` *Parking values in the balance file*. Verify with tests for *Willingness from the file*, *Broken anchors*, *Large lot cheaper* and *Shipped file is clean*.
  - Notes: new `parking` section (types, fee, willingness, tooExpensiveWarning); the parking fields left the `infrastructure` section and `InfrastructurePrices`. `ParkingBalance` is on `BalanceParameters.Parking` and `PriceList.Parking`. The lot type catalogue (`ParkingLotTypes`) came with this commit because the price order check needs the default sizes. Tests in `ParkingBalanceTests`, written, run in final session pass.
- [x] 1.2 Turn `ParkingLotDesign` into lot types (id, name, side range, default size) and give `BuiltParkingLot` a `TypeId`. Clamp sizes per type and price lots as base + per space × spaces. Verify with tests for *Default size*, *Default large size*, *Size limits*, *Large size limits*, *Charged on confirm*, *Large lot price* and *Bigger lot costs more to run*.
  - Notes: `ParkingLotType` / `ParkingLotTypes` (Small 20–60 m, Large 50–150 m); `BuiltParkingLot.TypeId`; quotes are base + per space × spaces; running cost per lot by type. Tests in `ParkingLotTypeTests` (and `SizedLotTests` updated for the 60 m limit), written, run in final session pass.

## 2. Entry road and connection

- [x] 2.1 Add the 8 m entry road to `BuiltParkingLot` (`EntryRoadEnd` replacing `RoadEnd`), include its rectangle in the placement check against buildings, lift stations, slopes and bus stops but not roads, compute the connection from `EntryRoadEnd`, and route cars from the road network to the entry road end and on to the bay. Verify with tests for *Entry road onto a road*, *Built away from the roads*, *Connecting later*, *Free road* and *Cannot connect*.
  - Notes: `EntryRoadEnd` replaces `RoadEnd`; connection, the free road on load and car routes use it. The entry road is checked only when the lot is placed (it is not added to the building footprints, so roads may still be laid across it). *Free road* and *Cannot connect* are covered by the updated `InfrastructureSaveTests`; the rest by `EntryRoadTests`, written, run in final session pass.
- [x] 2.2 In `ServiceBuildTool`, offer the two lot cards, use the type's handles and range, draw the entry road in the preview, tint it valid with "Connects to road" when connected, and show "Not connected to a road" otherwise. Verify with PlayMode tests for *Place by touch*, *Two cards*, *Resize by touch*, *Rotate by touch*, *Connects in the preview*, *Wrong side* and *Cancel*, by mouse and by touch alone.
  - Notes: the step bar shows "Connects to road" or "Not connected to a road" in the figures and as the state line. The rebuilt `ParkingLotView` (entry road, ramp, raised surface; task 3.1) came with this commit because the preview draws and tints the entry road through it. Card facts: spaces and visitors at the default size, side range, region (the card holds three facts). PlayMode tests in `ServiceBuildToolLotTypeTests.cs` (partial `ServiceBuildToolTests`) and updated card counts in `ServiceBuildToolTests`, `ServicePickerCardTests`, `BuildThumbnailCoverageTests`; written, run in final session pass.

## 3. Raised surface and ramp

- [x] 3.1 Rebuild `ParkingLotView`: a grid of at most 5 m cells raised at least 0.5 m above the highest ground around each vertex, a kerb skirt down to the ground, the entry road in the road look, a 4 m ramp from the ground to the surface, and snow on surface, kerb and ramp. Cars stand at surface height and drive over the ramp. Verify with a view test for *No terrain through the surface* (1 m samples on a 5° bumpy test terrain) and *Over the ramp*, and in Play mode that a lot on uneven valley ground shows no terrain through it in Day and Night, with and without snow.
  - Notes: the heights live in `ParkingLotSurface` (simulation, presentation-only use); `InfrastructurePresenter.CarPosition` draws cars on the ramp and surface. The 3 × 3 smoothing pass of D3 is not needed: each vertex already takes the highest ground of every cell around it. Substitution: the Play-mode look check (Day / Night, with and without snow) is replaced by `RaisedLotViewTests` (1 m samples on a bumpy 5° test terrain at three rotations, and the ramp profile); the surface, kerb and ramp share the lot snow material as before. Tests written, run in final session pass.
- [x] 3.2 Bake the Large parking lot thumbnail with `BuildThumbnailBaker` and add its card facts. Verify with the build-thumbnails missing-picture test and the *Two cards* scenario.
  - Notes: baked in batch mode with the new `BuildThumbnailBaker.RenderMissing` entry point (`-executeMethod`, with graphics), which renders only pictures without a file, so the other thumbnails are untouched; the Parking lot picture keeps its older look (no entry road). Card facts in 2.2. The missing-picture check (`BuildThumbnailCoverageTests`) now includes the Large card; run in final session pass.

## 4. Parking fee

- [x] 4.1 Add `ParkingFees` (fee, clamping, willingness from the anchors × tolerance, lift count) and `FinanceCategory.Parking` (appended, income). Book the fee with the lot when a car reaches its bay. Verify with tests for *New game*, *Out of range*, *Start*, *Gradual increase*, *Large resort*, *Tolerance*, *One payment per car*, *Season-pass holders pay*, *Every category is classified*, *Older save keeps its categories* and *Lot income*.
  - Notes: `ParkingFees` on `GameSession.ParkingFees` (and `SetParkingFee`); `FinanceCategory.Parking = 16` is income and listed before Other income; a new `StructureKind.ParkingLot` (appended) carries the lot's fee income. `CarSystem.Parked` books the fee when a car reaches its bay. A group tolerance of 0 (never drawn) counts as 1. The fee check of 4.2 is in the same `CarSystem.Step` change. Tests in `ParkingFeeTests`, written, run in final session pass.
- [x] 4.2 Add the fee check to the car spawn of #120 after the lot choice: the `TurningAway` state with its route to the entry road end and back to a random main road end, no bay reserved, the group removed, turned-away and per-lot and resort fee drive-on counts. Verify with tests for *Too expensive*, *Fair fee* and *Full first*, and determinism after a reload.
  - Notes: the check only applies to cars that choose their lot on entering (groups with a lot already set, from older saves or development spawns, park as before). Drive-ons are reported through `CarSystem.DroveThrough` with reason `Fee`, so the group is removed and counted as turned away like a drive-through. The reload case in `FeeDriveOnTests` relies on the saving of 6.1. Tests written, run in final session pass.
- [x] 4.3 Add the *Parking too expensive* warning to `ParkingWarnings` (threshold and period from the balance file, once a day, Show me at the lot with most fee drive-ons, Set parking fee action). Verify with tests for *Eleventh car*, *Not yet*, *Once a day* and *Set parking fee*.
  - Notes: `ParkingWarnings.LastTooExpensiveDay` and `TryRaiseTooExpensive` (threshold and period from the balance file); the warning carries the new `NotificationActions.OpenParkingFee` action, run through `ResearchLinks.OpenParkingFee` (wired to the Lift passes panel in 5.1). Tests in `ParkingTooExpensiveTests`, written, run in final session pass.

## 5. UI

- [ ] 5.1 Add the Parking section to the Lift passes panel (field, − / +, hint, shared Apply / Cancel, shortcut suspension) and a way to open the panel scrolled to it. Verify with PlayMode tests for *Touch only*, *Hint follows the lifts* and *Cancel*, and that the panel still fits at 1280 × 720 at the largest UI scale.
- [ ] 5.2 Extend the lot details panel with type, fee income today, fee drive-ons today and the Parking fee button. Verify with tests for *Open by tap*, *Fee figures* and *Parking fee button*, and that the Parking row shows in the finance panel when fees were booked.

## 6. Saving

- [ ] 6.1 Bump the save format version. Save the lot type, per-lot and resort fee drive-ons today, the fee, the warning day and the `TurningAway` car state. Older lots get their type from their size and the default fee. Verify with round-trip tests for `parking-lots` *Round trip*, *Older save*, *Older big lot*, *Older small lot* and `parking-fees` *Round trip*, *Load after a warning*, *Older save*, and add the new format fixture.

## 7. Docs and integration

- [ ] 7.1 Update `docs/visitors.md` §6 (lot types, entry road, fee drive-on) and `docs/financial.md` (parking fee, willingness, Parking category). Verify that both match the specs.
- [ ] 7.2 Play a season day in a new game by touch alone: place a Large parking lot, rotate it until the preview says "Connects to road", confirm, set the fee to Tl 5 and let a day run with one lift. Verify that cars turn at the entry road, that one "Parking too expensive" warning appears with working Show me and Set parking fee, that lowering the fee to Tl 2 lets cars park over the ramp, that the Parking line appears in the finance panel, and that saving and loading keeps the fee and the lot type.
