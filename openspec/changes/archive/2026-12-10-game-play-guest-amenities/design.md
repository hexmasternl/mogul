# Design

## Context

See proposal.md (Why). Relevant code today:

- Group arrival in `VisitorSystem.cs` books lift passes at once: day visitors one 1-day pass, stay guests `PassPlanner.Cheapest(StayDays, prices)`, through `Income.LiftPass(total)`. `Visitor.Passes` and `PassesPaidTaler` hold the result and are saved (`VisitorSnapshots`).
- The ski rental (`VisitorSystem.Retail.cs`) is the model for a detour before the first lift: `TryWalkToRental` picks the nearest rental, `RentalLine` holds visitors in order, `StepRentals` serves them at the design rate, gives up after 30 minutes or at the homeward hour, and books `Income.Rental` per `StructureRef`.
- Retail buildings (`Services/Retail`: `RetailCatalogue`, `RetailRegistry`, `BuildRetailCommand`) use the service building placement rules and appear as cards in the one Services picker of `ServiceBuildTool`.
- `IncomeCategories` keeps income per category, today and this season, per structure. `RunningCosts` books hourly costs per built asset. The resort value's Services checklist is computed in its provider with items that exist.
- Food and drink venues (`Services/FoodAndDrink`) have positions and seat counts; lift base stations and slope end zones are known to `ResortNetwork`.

## Goals / Non-Goals

**Goals:** three placeable amenities; pass purchase at sales points with lines; a comfort need met by toilets and venues; lockers with a price and income; coverage feedback; Services checklist items; all of it touch-ready, deterministic and saved.

**Non-Goals:** online sales, staff and wages, cleanliness, paid toilets, mood and thoughts (until #60 lands), new research nodes.

## Decisions

### 1. One amenity namespace beside retail

`Mogul.Simulation.Services.Amenities` with `AmenityKind` (PassOffice, Lockers, Toilets), `AmenityDesign` (id, name, kind, footprint, capacity), `AmenityCatalogue`, `AmenityRegistry` (id, design, position, rotation, floor height, build date) and `BuildAmenityCommand`.

- *Alternative:* add the three to the service building catalogue. Rejected: that catalogue's spec fixes exactly three buildings with vehicles, and amenities have visitors, lines and prices instead.
- *Alternative:* add them as retail kinds. Rejected: retail has its own rate/price semantics and income categories, and the "exactly 4 designs" requirement would break.

### 2. Placement reuses the slope-side retail rules

`AmenityPlacement` calls the same map, flatness (8°, 1.5 m), overlap and plinth helpers as the slope-side retail designs. All amenities count as built buildings for every other placement's "space taken" check. If the helpers are private to the retail placement, they are extracted into a shared helper; retail behaviour doesn't change.

### 3. Sales points

A **sales point** is either a built pass office (rate 120 per game hour, entrance on the front edge) or the ticket window of a built lift's base station (rate 30 per game hour, at the base-station entrance). Sales points are rebuilt from the registries when the network changes; ids are stable (`StructureRef` of the office or of the lift).

A visitor *needs a pass today* when today's date is not covered by their passes. When going out (after a rental visit, before walking to a lift), such a visitor scores every sales point they can reach: walking time to it at walking speed plus expected wait (line length ÷ rate), and walks to the lowest score (ties by sales point id). Lines and service work exactly like rental lines (`PassLine` with ordered visitor ids, served in arrival order, 1 m spacing in front of the entrance), serving only between lift opening and 16:00, with 1 game minute per sale.

On being served: day visitors buy a 1-day pass; stay guests buy `PassPlanner.Cheapest(skiDaysLeft, prices)` where ski days left counts today up to the last day of the stay. The amount is booked through `Income.LiftPass(salesPoint, taler)`. Giving up (45 minutes or 16:00): no payment; day visitors walk home (leave), stay guests walk home and are marked "went without pass" for today, so they try again the next morning.

- *Alternative:* no windows, so a resort without an office sells nothing. Rejected: every existing save and the MVP would stop earning until the player builds an office, and the first-lift tutorial would need an extra step.
- *Alternative:* keep paying on arrival and only model the line. Rejected: the issue wants limited sales without an office, and the price at purchase is what the value-for-money rules in `docs/financial.md` §7 describe.

### 4. Queue warning

Each sales point keeps a rolling expected wait (line length ÷ rate). When it passes 20 minutes, a Warning "Long queue for lift passes" with Show me on that sales point is raised, at most once per sales point per game day. When the sales point is a base-station window, the text adds "Build a lift pass office nearby."

### 5. Comfort

`Visitor.Comfort` (0–100, float) is set to 100 when the visitor goes out and falls by `ComfortDropPerHour` (9–15, drawn once per visitor from its seed) per game hour while out. At each lift top and slope end, a visitor below 35 looks for the nearest **toilet** within 300 m straight-line: a toilet block (6 places) or a food and drink venue (4 places). They walk there, wait in a line if all places are taken, stay 3–5 minutes (seeded), and comfort returns to 100; then they resume at the nearest lift base or slope start zone they may use. Toilet lines give up after 15 minutes (the visitor moves on and tries the next toilet at the next decision point). At comfort 0, a visitor who is not already heading to or using a toilet ends their ski day: they ski to the nearest end zone toward home and walk home, as at 16:00.

- *Alternative:* visitors walk anywhere to a toilet. Rejected: they would cross the map on foot; the 300 m reach is what makes coverage matter.

### 6. Lockers

A visitor *wants a locker* when they are a day visitor, or a stay guest whose accommodation entrance is more than 300 m walking from the nearest lift base-station entrance. When going out, after the pass, such a visitor rents a locker if a locker room with a free locker stands within 200 m straight-line of the lift base they set out for (nearest first). They compare the locker price with Tl 8 × their group tolerance (0.85–1.25): above it, they refuse for the day. Renting is instant (no line), books `Income.Lockers(room, price)` and holds one locker until the visitor goes home (end of ski day, 16:00 or later). The locker price is resort-wide, Tl 0–99, default Tl 5, set in any locker room's details panel.

### 7. Coverage

`AmenityCoverage` computes, per kind, whether a point is within 300 m straight-line of a built amenity of that kind (toilets also count food and drink venues). Covered points of interest are lift base stations and slope end zones. The coverage view draws one ring per built amenity of the kind on the terrain (decal or line renderer in the `ui` palette colour of the kind) and a marker on every uncovered point of interest. It is on while an amenity preview is shown (for the previewed kind, the preview's ring included) and while the Show coverage toggle in an amenity's panel is on (for that kind; closing the panel turns it off). If `game-ui-map-overlays` has landed, an Amenities overlay entry shows all three kinds at once with a legend; otherwise that task is noted as pending in the PR.

### 8. Resort value

Two new Services checklist items, counted for every skill segment: **toilets** = 100 × covered points ÷ all points of interest (0 when there are none), and **lockers** = ratio curve(lockers ÷ (day-visitor peak × 30 %)); while the day-visitor peak is 0 the lockers item is left out of the checklist. Reason texts: "No toilets near the slopes" and "Not enough lockers" when the item is the segment's lowest Services item and Services is among its top reasons.

### 9. Saving

A new amenities save section: built amenities (design, position, rotation, floor height, build date), pass lines and toilet lines in order with waiting times, the locker price, locker rentals, the daily warning marks and locker income. New visitor fields: comfort, comfort drop rate, went-without-pass day, locker id. `SaveFormat.Current` goes up by one; the migration adds an empty section and marks every visitor already in the resort as having passes for their stay (their `Passes` are already filled by the old arrival booking).

## Risks / Trade-offs

- **Fewer passes sold in existing saves** → windows at every base station keep sales going; the warning tells the player what to build. Tuning lives in `VisitorTuning`.
- **Morning rush of pathfinding to sales points** → sales points are few; scoring is a straight list, no new pathfinding beyond the walking already done for rentals.
- **Toilet trips stretch the ski day** → only one or two per visitor per day with the chosen rates.
- **Conflicts with open changes touching `VisitorSystem` and the Services picker** (#46, #60, #97, #50) → each integration is a small, isolated task; the change that lands second adapts.

## Migration Plan

Save format bump with an empty amenities section; no data is removed. Rollback is not supported for saves written after the bump, as with earlier format changes.

## Open Questions

- Online pass sales as a research node next to "Faster ticket gates"?
- Staff (ticket sellers, cleaners) once staff is modelled?
- Toilet cleanliness that drops with use?
