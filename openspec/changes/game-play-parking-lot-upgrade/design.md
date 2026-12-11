# Design

## Context

See proposal.md for the motivation. Current state, after `game-play-parking-roads-shuttle` (archived) and assuming `game-play-main-road-cars` (#120) is applied first:

- `ParkingLotDesign` is one design (`parking-lot`, `ServiceBuildingKind.ParkingLot`), sized by the player from 20 to 100 m per side in 5 m steps (`InfrastructureTuning.LotMinSideM`, `LotMaxSideM`, `LotSideStepM`), with 0.06 spaces per m² and 2.5 day visitors per space. `BuiltParkingLot` has `Entrance` (middle of the front edge, +Z in the lot's frame) and `RoadEnd` (3 m further out).
- `ServiceBuildTool` places lots through the shared service-building preview, with Rotate left / Rotate right buttons (15° a tap), Confirm / Cancel, and four 44 × 44 corner handles (`ServiceBuildTool.Lot.cs`). `ShowLot` checks `roads.IsReachable(entrance, InfrastructureTuning.LotConnectM)` and shows "Not connected to a road" in the step bar.
- `ParkingLotView` builds an 8 × 5 cell quad that follows the ground, lifted 0.08 m, with bay lines and an entrance sign.
- `balance.json` has `parking-lot` (`buildTaler`, `runningPerHourTaler`) and `parkingPerSpaceTaler` 670, `parkingRunningPerSpacePerHourTaler` 0.135. The visitor price tolerance is 0.85–1.25.
- From #120: `CarSystem.Step` spawns a car at the map edge, orders connected lots by road distance, reserves a bay in the first with room, or sets `DrivingThrough` with the route to the other main road end, removes the group and adds its size to `TurnedAwayToday`. `ParkingWarnings` raises *No parking lot* and *Parking full* once a day.
- `FinanceCategory` has no Parking entry; the lot's running cost is booked as Running costs.

## Goals / Non-Goals

**Goals:**
- Two lot types sharing one placement, view and simulation path, differing only in data (size range, prices, name, thumbnail).
- Make the connection side visible before Confirm.
- No terrain through any lot on allowed ground.
- A fee that is a real trade-off: money per car against cars lost, with feedback when it is too high.

**Non-Goals:**
- A fee per lot or per type, paid shuttles, reputation effects of drive-ons.
- Making the entry road part of the road network graph.
- Levelling ground or relaxing the 5° rule.

## Decisions

### D1. Lot types are data on one design

`ParkingLotDesign` becomes a small catalogue of `ParkingLotType` records: id (`parking-lot`, `parking-lot-large`), name, min / max side, default size, and the balance keys. `BuiltParkingLot` gets a `TypeId`. The size clamp, the corner handles and the card facts read the type. Spaces and visitor capacity keep one rule for both types (0.06 per m², 2.5 visitors per space), so a 55 × 55 m lot has the same spaces whichever type it is; the types differ in range and price.

| Type | Sides | Default | Build | Running |
|---|---|---|---|---|
| Parking lot | 20–60 m | 40 × 25 m (60 spaces) | Tl 670 / space | Tl 0.135 / space / h |
| Large parking lot | 50–150 m | 80 × 50 m (240 spaces) | Tl 60,000 + Tl 650 / space | Tl 0.15 / space / h |

A default Large lot costs Tl 60,000 + 240 × 650 = Tl 216,000 against Tl 40,200 for a default Parking lot. The quoted price goes through the existing price rounding.

*Alternative:* fixed sizes per type. Rejected: players already size lots, and the issue's point is a lot that reads as bigger, which a higher range and base price give.

### D2. Entry road is part of the lot

The entry road is 8 m long and 6 m wide (the road width), starting at the middle of the front edge and pointing out along +Z in the lot's frame. `BuiltParkingLot.EntryRoadEnd` replaces `RoadEnd` as the point that must lie within `LotConnectM` (5 m) of a reachable road. The entry road's rectangle is added to the lot's placement check against buildings, lift stations, slopes and bus stops, but not against roads (it is meant to touch them). It is not a `RoadNetwork` segment: cars route along the network to the nearest network point to `EntryRoadEnd`, then along the entry road and ramp to the bay. This keeps the road network, the Roads overlay (#117) and road saving unchanged.

The preview draws the entry road with the road look of #120. While placing, `ShowLot` computes the connection from `EntryRoadEnd`. When connected, the entry road gets the design system's valid tint and the step bar shows "Connects to road"; otherwise it stays in the road look and the step bar shows "Not connected to a road". The text always accompanies the tint, so colour is never the only signal.

### D3. Raised surface, kerb and ramp

`ParkingLotView` samples the ground on a grid of at most 5 m cells (at least 8 × 5). Each vertex height is the maximum ground height of the cells around it plus 0.5 m, then smoothed once with a 3 × 3 max-preserving pass so no vertex drops below its own `max + 0.5 m`. This guarantees the surface is above the ground everywhere on the grid, including between samples, as long as the ground's curvature inside a cell stays under 0.5 m, which ground of at most 5° meets. A kerb skirt runs along the edge from the surface down to 0.3 m below the ground. The ramp is a 4 m long strip inside the 8 m entry road, from ground at its outer end to the surface height at the front edge. Bays and car parking heights use the surface height at the bay centre (`BuiltParkingLot` exposes the height function; the simulation keeps heights only for presentation).

Snow uses the same snow material as the ground on the surface, kerb top and ramp, as the current lot does.

### D4. Fee and willingness to pay

`ParkingFees` holds `FeeTaler` (0–50, default 2, from `balance.json`). The willingness per car is

`willing = Interp(liftCount) × tolerance`

where `Interp` is piecewise linear through the balance anchors `[{lifts: 1, taler: 3}, {lifts: 11, taler: 6}, {lifts: 26, taler: 10}]`, flat before the first and after the last, and `tolerance` is the group's existing price tolerance (drawn at generation, 0.85–1.25). `liftCount` is every built lift of any type, including lifts closed for works or a replacement, counted at the moment the car enters. A car accepts when `fee ≤ willing`. At 1 lift and fee Tl 2, every car accepts; at fee Tl 3, cars with tolerance below 1 (37.5%) drive on.

### D5. Parking section in the Lift passes panel

The Lift passes panel gets a **Parking** heading below the passes with one row: "Parking fee per car per day", a price field, − and +, and a hint "Visitors pay up to about Tl X" (X = `Interp(liftCount)` rounded, the price at tolerance 1). It shares the panel's Apply / Cancel and the existing shortcut suspension while typing. Opening the panel at the Parking section (from a lot's **Parking fee** button or the warning's **Set parking fee** action) scrolls it so the row is visible.

*Alternative:* a separate Parking panel in the Resort menu. Rejected: one more menu entry for one number; prices belong together.

### D6. Fee drive-on in the car flow of #120

`CarSystem.Step` at spawn, after the #120 lot choice:

1. No connected lot or no room → #120 drive-through (unchanged, checked first).
2. Lot found and the car accepts the fee → reserve the bay as in #120; on parking, book the fee (D7).
3. Lot found and the car refuses → no bay is reserved. The car gets state `TurningAway` with the route: network to the lot's entry road end, a turn at that point, network back to a randomly chosen main road end. The group is removed at spawn as in drive-through, its size is added to `TurnedAwayToday`, and the lot's `FeeDriveOnsToday` and the resort's `FeeDriveOnsToday` go up by one car.

The refusal is drawn from the seeded generator stream at spawn (tolerance is already on the group), so it is deterministic after a reload.

### D7. Booking

When a car reaches its bay, `ParkingFees` books `FeeTaler` once in the new `FinanceCategory.Parking` (income) with the lot as its structure. A fee of Tl 0 books nothing. `FinanceCategory.Parking` is appended (value 16) so saved category indices do not shift. The lot's details panel reads the lot's Parking income for today from the finance records.

### D8. Warning

`ParkingWarnings` (from #120) gets `LastTooExpensiveDay`. When `FeeDriveOnsToday` passes 10 (the 11th car) and the day is not `LastTooExpensiveDay`, it raises a Warning "Parking too expensive": "Visitors are driving away because the parking fee of Tl F is more than they will pay. Lower the fee or build more lifts." Show me points at the lot with the most fee drive-ons today (lowest id on a tie). The action **Set parking fee** opens the Lift passes panel at the Parking section. The threshold (10) and the period (one game day) live in `balance.json`.

### D9. Saving and migration

Save version +1. New fields: lot `TypeId`, lot `FeeDriveOnsToday`, `ParkingFees.FeeTaler`, the resort's `FeeDriveOnsToday`, `LastTooExpensiveDay`, and the `TurningAway` car state. Older saves: each lot loads as `parking-lot-large` when a side exceeds 60 m, otherwise `parking-lot`, keeping its saved size even if it is outside the type's range (the range only limits resizing in the preview). The fee loads as the default. The connection is recomputed from the entry road end; the existing "Older lots are connected on load" free road now targets `EntryRoadEnd`. A lot whose entry road would overlap a building it was built next to keeps standing (overlap is checked only on placement).

## Risks / Trade-offs

- [Older lots built with the entrance right on a road now have an 8 m entry road crossing the road] → Allowed by D2 (the entry road may overlap roads). The end is then within 5 m of the road and the lot stays connected.
- [Older lots whose entrance faced a building now have an entry road into it] → Placement checks are not re-run on load; only the look overlaps. Moving the lot (`game-play-demolish-move-structures`) fixes it.
- [A raised surface on 5° ground can be several metres above the low side] → The kerb skirt covers the side; the 0.5 m rule is a minimum. Players see the lot as built up on a platform, which fits the look.
- [A too-high fee empties the resort of day visitors] → The warning appears after 11 drive-ons on a day, with a direct action to fix it, and the default is accepted by everyone at the start.
- [Depends on an unapplied change] → The tasks start by checking that `game-play-main-road-cars` is applied; if it is not, apply that first.

## Migration Plan

- Save format version +1 with the fields of D9 and a new format fixture.
- Older saves: lot types from size, the default fee, connections from the entry road end.
- Rollback: older builds refuse the newer save version, as with earlier bumps.

## Open Questions

- Should cars that drive on because of the fee lower reputation once a mood model covers access?
- Should the willingness to pay also grow with reputation or the number of slopes, not only lifts?
