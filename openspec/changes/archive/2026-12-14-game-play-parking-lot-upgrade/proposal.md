# Proposal

> GitHub issue: [#123 [Game] - Parking lot upgrade: a large lot, visible entry road, raised surface with ramp, and a daily parking fee](https://github.com/hexmasternl/mogul/issues/123)

## Why

Parking lots, added by the archived `game-play-parking-roads-shuttle` change, have three weak points. There is one lot type, so a busy resort has no lot that reads as a bigger investment. The lot connects when the middle of its front edge is within 5 m of a road, but nothing shows which side that is, so players place a lot, find it unconnected, and have to move or rotate it. And the lot is a quad 0.08 m above the ground that follows it, so on uneven ground the terrain pokes through. On top of that, lots earn nothing, while a parking fee is a normal source of ski-resort income and one more price for the player to balance.

## What Changes

- **Two lot types.** The Services build row gets a **Large parking lot** next to the **Parking lot**, each with its own card, thumbnail, facts, price and size range. Both stay player-sized with the corner handles: Parking lot 20–60 m per side (default 40 × 25 m), Large parking lot 50–150 m per side (default 80 × 50 m, 240 spaces). The Large lot has a fixed base price plus its price per space, and a higher running cost per space. **BREAKING** for the `parking-lots` size range (was 20–100 m for the one type).
- **Entry road.** Every lot has an 8 m entry road out of the middle of its front edge, drawn like a road, rotating with the lot. A lot is connected when the end of its entry road lies within 5 m of a reachable road. The preview colours the entry road green with "Connects to road" when it would connect, and shows "Not connected to a road" otherwise. **BREAKING** for the `parking-lots` connection point (was the entrance itself).
- **Raised surface and ramp.** The surface sits at least 0.5 m above the ground under it, with a kerb down to the ground, and a ramp joins the entry road to the surface. Cars drive over the ramp and park at surface height. The 5° placement rule stays, and snow lies on the surface and ramp.
- **Parking fee.** One resort-wide fee per car per day (Tl 0–50, default Tl 2), set in a new **Parking** section of the Lift passes panel, also reachable from a **Parking fee** button in each lot's details panel. A car pays it once when it parks.
- **Willingness to pay.** What a car's visitors will pay rises linearly with the number of built lifts: Tl 3 at 1 lift, Tl 6 at 11, Tl 10 at 26, flat outside, times the group's price tolerance. The anchors live in `balance.json`.
- **Fee drive-on.** A car whose visitors won't pay drives to the lot it would have used, turns at the end of its entry road without taking a bay, and leaves at a main road end. Its visitors are lost and count as turned away for the day. This reuses the drive-through of `game-play-main-road-cars`.
- **Warning.** More than 10 fee drive-ons on one game day raise one *Parking too expensive* Warning that day, with Show me and a **Set parking fee** action.
- **Finance.** A new **Parking** income category. Fees are booked with the lot the car parked at and appear in the finance panel and the per-structure list.
- **Saving.** Lot type, the fee, today's fee drive-ons per lot and the warning day are saved (save version bump). Older lots keep size and place; those with a side over 60 m load as Large lots.

Out of scope: a different fee per lot or per lot type, paid shuttle buses, a reputation or mood penalty for cars that drive on, multi-storey car parks, and levelling steep ground. This goes beyond the MVP (game plan §15).

## Dependency

This change **depends on `game-play-main-road-cars` (#120)** and must be applied after it. It uses that change's two-ended main road, cars that choose a lot when they enter the map, the `DrivingThrough` route to a main road end, the day's turned-away count, and the order in which a car checks for a lot with room. If #120 is changed before it is applied, the fee drive-on (design D6) has to follow.

## Assumptions & open questions

Carried over from the issue:

- **Size ranges (assumption):** both types stay player-sized. Parking lot 20–60 m per side, Large 50–150 m per side, overlapping at 50–60 m so the player can pick either there. Older lots with a side over 60 m load as Large lots and keep their size, even where a side is under 50 m; every other older lot loads as a Parking lot.
- **Large lot price (assumption):** a fixed base of Tl 60,000 plus Tl 650 per space to build, Tl 0.15 per space per hour to run. The Parking lot keeps Tl 670 per space and Tl 0.135 per space per hour. All tunable in `balance.json`.
- **Where the fee is set (decided):** a Parking section in the Lift passes panel, also opened from each lot's details panel and from the warning. No new Resort menu entry.
- **Fee range and default (assumption):** Tl 0 to 50, default Tl 2, so a new resort earns a little without sending cars away (the lowest willingness at the start is Tl 3 × 0.85 = Tl 2.55).
- **Willingness to pay (assumption):** linear between the anchors, flat outside them. "Lifts" means built lifts of any type, including lifts closed for works. It is multiplied by the group's existing price tolerance (0.85–1.25), not by reputation.
- **Where the drive-on happens (assumption):** the fee is the same at every lot, so the car decides when it enters the map, but it still drives to the lot it would have picked and turns at the entry road so the player sees it happen. It takes no bay. The #120 checks for no lot or no room come first.
- **Warning period (decided):** one game day, at most one warning a day.
- **Raised surface on 5° ground (assumption):** a 100 m lot at 5° rises about 8.7 m end to end, so the surface cannot be one flat plane. It follows a smoothed ground, at least 0.5 m above the highest ground in each cell, with a kerb down to the ground.
- **Fee booking (assumption):** booked with the lot the car parked at, so lots show income in the per-structure list.
- **Open:** should cars that drive on because of the fee lower reputation once a mood model covers access?
- **Open:** should the willingness to pay also grow with reputation or the number of slopes, not only lifts?

## Capabilities

### New Capabilities

- `parking-fees`: the resort-wide parking fee, its limits and default, the Parking section of the Lift passes panel, the willingness to pay by number of lifts, the fee drive-on, the *Parking too expensive* warning, booking and saving.

### Modified Capabilities

- `parking-lots`: two lot types with their own size ranges and prices, the entry road and its connection rule and preview feedback, the raised surface with kerb and ramp, the details panel (type, fee income, fee drive-ons, Parking fee button), and saving the lot type with older-save migration.
- `finance-records`: a new Parking income category; lots can have income in the per-structure totals.
- `balance-parameters`: the balance file holds the parking lot types' prices and the parking fee values.

## Impact

- Simulation: `Simulation/Visitors/ParkingLots.cs` (lot type, per-type size range, entry road end, connection point, bay heights), `Simulation/Infrastructure/InfrastructureTuning.cs`, `Simulation/Infrastructure/Cars.cs` (fee check on entering, turn at the entry road, ramp in the route), a new `ParkingFees` (fee, willingness, per-lot daily counts, warning), `Simulation/Economy/Finance/FinanceCategory.cs` (Parking), `Simulation/Economy/Balance/` (catalogue, parser, checks), `Simulation/Session/GameSession.Infrastructure.cs`, `GameSession.Economy.cs`, `Simulation/Saving/` (snapshot, format version, migration).
- Tools: `Tools/Services/ServiceBuildTool.cs` and `ServiceBuildTool.Lot.cs` (two cards, per-type handles and ranges, entry road preview and hint).
- Presentation: `Presentation/Buildings/Services/ParkingLotView.cs` (raised surface, kerb, ramp, entry road), `ServiceBuildingPreview.cs`, `Editor/Thumbnails/BuildThumbnailBaker.cs` (Large lot thumbnail).
- UI: `UI/Build/BuildPickerElements.cs` (Large lot card), the Lift passes panel (Parking section), `UI/Details/InfrastructureDetailsContent.cs` (lot details), the finance panel (Parking row).
- Data: `Content/Resources/Economy/balance.json` (`parking-lot-large` design, parking fee section).
- Docs: `docs/visitors.md` §6 and `docs/financial.md` (parking fee).
- Related: #50 / `game-play-parking-roads-shuttle` (archived), #120 / `game-play-main-road-cars` (dependency), #117 `game-ui-roads-overlay` (the entry road is part of the lot, not of the road network, so the overlay does not need to show it), `game-play-demolish-move-structures` (moving a lot keeps its type).
