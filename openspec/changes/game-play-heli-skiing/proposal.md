# Proposal

> GitHub issue: [#91 [Game] - Heli-skiing: helipad, drop zones and premium freeride descents](https://github.com/hexmasternl/mogul/issues/91)

## Why

Terrain that no lift reaches is of no use in the game, and nothing in it is aimed at wealthy expert visitors. Game plan §7 plans freeride terrain later. `docs/resort-value.md` §2 already values the resort per skill × budget segment and has a freerider profile. `docs/weather.md` gives the wind, cloud and visibility by height that a helicopter operation depends on. Heli-skiing turns the high peaks into a premium product: a big build cost and running cost, high fees from a small group of visitors, and an operation that the weather can ground.

## What Changes

- **Helipad (new building):** a valley building in the Services picker. It is 30 × 20 m: a 20 × 20 m pad plus a 10 × 20 m hangar and lounge. It follows the valley placement rules (up to 5°, 1.5 m relief, plinth, trees under the footprint removed) and the service build tool flow (preview, rotate, validity, price, **Place / Back / Cancel**). It comes with one helicopter (4 guests plus a guide). Provisional prices: Tl 2,500,000 to build, Tl 400 per game hour to run, plus Tl 250 fuel per flight. It is locked until the new research node `research.infrastructure.heli-skiing` is invented; that node needs `research.hospitality.luxury-hotels`.
- **Drop zones (new):** **Mark drop zone** in the Helipad's details panel starts a two-tap placement (drop point, then return point) with a previewed descent line, its length and vertical drop, validity reasons and **Confirm / Cancel**. The drop point is at least 2,200 m high, on ground of 25° or less, in a revealed area and clear of slopes and structures. The return point is a slope zone or a lift base station at least 300 m lower and at most 4 km away horizontally. The descent has no stretch steeper than 45°. A helipad has at most 3 drop zones. Each drop zone has a flag marker, is selectable, and has Open/Close and Remove.
- **Bookings and flights (new):** each morning, an Expert visitor whose group has a Premium or Luxury budget books one drop with a 30% chance, provided a drop zone is open and flights are not grounded. The visitor refuses when the fee is above Tl 450 × their tolerance. They walk to the helipad and wait. A flight leaves with 4 guests, or 15 game minutes after the first guest arrived, between lift opening and 15:00. The fee is paid on boarding (resort-wide, default Tl 300, 0–2,000) and booked as the new **Heli-skiing** income category. The helicopter flies at 180 km/h along a straight line 150 m above the terrain, with 3 minutes for loading and 3 for unloading. Guests ski the descent at expert speed and rejoin the network at the return point.
- **Grounding:** no flight leaves while the wind at the drop point is 50 km/h or more, the visibility there is Poor or Whiteout, lightning is reported, or (once `game-play-avalanche-control` has landed) the drop zone's area has avalanche danger 4 or more. Guests who are waiting go skiing without paying. Each time flights become grounded, a Warning "Heli-skiing grounded: <reason>" with Show me is shown once.
- **Resort value:** while a helipad has at least one open drop zone, Terrain gets +10 for the expert segments and the freerider profile, and another +5 for the Premium and Luxury expert segments (capped at 100).
- **Details panels:** the Helipad shows its state (Ready / In flight / Grounded: <reason>), guests waiting, flights and guests today, income today, the fee row (− / +) and Mark drop zone. A drop zone shows its height, vertical drop, descent length, drops today, Open/Close and Remove.
- **Saving:** helipads, drop zones, the fee, waiting guests, flights in progress, today's counts and the grounding state are saved. The save format goes up by one version; older saves load with none.

Out of scope: the rescue helicopter (#54, `docs/emergency-services.md`), helicopter use by construction crews (#68), drawn freeride zones (#69), injuries on descents, more than one helicopter per pad, guides as hired staff, and visitor mood. Heli-skiing is **outside the MVP scope** (game plan §15); it is specced because it was asked for.

## Assumptions & open questions

Carried over from the issue:

- **Assumption:** "expert, high-budget visitors" means skill Expert with a Premium or Luxury group budget. Day visitors have no budget yet, so they count as Standard and don't book.
- **Assumption:** the helipad is unlocked by a new research node `research.infrastructure.heli-skiing` that needs `research.hospitality.luxury-hotels`.
- **Assumption:** a drop zone is a point with one descent line to a return point, not a drawn area. Drawn freeride areas are #69.
- **Assumption:** all footprints, prices, limits, speeds and chances are provisional and live in one tuning place (`HeliTuning`).
- **Assumption:** avalanche grounding is only active once `game-play-avalanche-control` (#44) has landed. Lightning grounds flights only once the weather service reports thunder; until then that check is always false.
- **Assumption:** the helicopter is a resource with a job queue, so rescue (#54) and construction (#68) can add job kinds later. Only heli-drop jobs exist in this change.
- **Open question:** should rescue flights take priority over heli drops and interrupt the queue once #54 adds the helicopter?
- **Open question:** should descents carry an injury risk tied to avalanche danger (#44, #54)?
- **Open question:** should a second or bigger helicopter be a later research item?
- **Open question:** should freeriders (a resort-value profile, not yet a visitor kind) book drops once visitors have that profile?

## Capabilities

### New Capabilities

- `helipad`: the Helipad building: footprint, placement, model, prices, the research lock, its helicopter and job queue, the details panel and saving.
- `heli-drop-zones`: marking drop zones and their descents, validity, the marker, Open/Close/Remove, the drop zone panel and saving.
- `heli-skiing-flights`: who books, the fee and refusal, waiting, flight departure and timing, descents back into the network, grounding and its notification, income and per-flight cost, and saving.

### Modified Capabilities

- `resort-value`: added requirement: open heli drop zones raise Terrain for the expert and freerider segments.
- `research-tree`: added requirement: the `research.infrastructure.heli-skiing` node.
- `structure-details`: added requirement: Helipad facts and controls.
- `running-costs`: added requirement: the helipad's hourly running cost and the fuel cost per flight.

## Impact

- **Code:** new `Mogul.Simulation.Services.Heli` (`HelipadDesign`, `HelipadRegistry`, `BuildHelipadCommand`, `DropZone`, `DropZoneValidator`, `HeliOperations` with the job queue and flights, `HeliGrounding`, `HeliTuning`). `VisitorSystem.Heli.cs` for bookings, waiting, the flight ride and the descent. `IncomeCategories` gets Heli-skiing, and `DefaultPrices`/`RunningCosts` get the helipad. The `ResortValue` Terrain provider gets the bonus. The research data file gets the new node, and `ServiceBuildTool` gets the Helipad card. A drop-zone placement tool goes in `Tools`, the Helipad and drop zone panels go in `UI/Details`, and the helipad, helicopter and flag marker models plus the flight animation go in Presentation. Notifications are added too.
- **Saving:** a new heli section; `SaveFormat.Current` up by one with a migration and a new fixture.
- **Docs:** `docs/game-plan.md` §8 (Helipad in the Services row), `docs/resort-value.md` §3 (Terrain bonus), `docs/financial.md` (fee and costs), `docs/weather.md` §8 (heli grounding row).
- **Related:** #54 / `game-play-ski-patrol-rescue` (future rescue jobs), #68 construction crews, #69 freeride zones, #44 / `game-play-avalanche-control` (danger input), `game-ui-build-cards` (#97, picker card), `game-ui-map-overlays` (#59).
