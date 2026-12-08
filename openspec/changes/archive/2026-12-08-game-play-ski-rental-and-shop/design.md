# Design

## Context

See proposal.md for the motivation. What exists today (observed in `game/Assets/Mogul`):

- Service buildings live in `Simulation/Services` (`ServiceBuildingCatalogue`, `ServiceBuildingPlacement`, `ServiceBuildingRegistry`, `BuildServiceBuildingCommand`); food venues and the ski school items have their own sub-folders. The Services picker in `UI/Build` already shows cards for service buildings and ski school items.
- Visitors (`Simulation/Visitors/VisitorSystem*`) carry `Rental` (true for about half of the beginners, `NewMember`), and `VisitorState` has `InVenue`, used while a visitor is hidden inside a bar, restaurant or dancing in the evening.
- `VisitorIncome` (`Pricing.cs`) keeps accommodation and lift-pass income today and this season, and accommodation per structure. Money goes through `Ledger.Receive`.
- `PriceBook` and `PriceRules` implement the accommodation accept rule with a group tolerance of 0.85–1.25.
- `ServiceChecklist` already has `RentalExists` / `Rental`, and `ServicesProvider` returns one score for every segment.
- `DefaultPrices` keys building prices by catalogue id, and a test names a catalogue type that has no entry. `SaveFormat.Current` is 12; several open changes will also bump it.

## Goals / Non-Goals

**Goals:**
- Retail buildings that reuse the service building placement and build flow instead of a new tool.
- Rental and shop visits that fit the existing day routine and stay deterministic and saved.
- Income categories the finance panel (#46) can read without knowing about retail internals.

**Non-Goals:**
- Hotel rental desks, gear condition and stock, staff, per-item or per-period prices, visitor mood.

## Decisions

### 1. A retail catalogue next to the service buildings

`Simulation/Services/Retail/RetailCatalogue.cs` holds the four designs (id, name, kind Rental/Shop, footprint, region, service rate or capacity, entrance point in the building frame). A `RetailRegistry` keeps built retail buildings with design, position, rotation and floor height, and `StructureKind` gains `Retail` so selection, notifications (Show me) and income per structure work through `StructureRef`.

Alternative: add the four designs to `ServiceBuildingCatalogue`. Rejected: that spec says "exactly 3 service buildings", and retail has behaviour (lines, sales) that service buildings do not.

### 2. Placement reuses `ServiceBuildingPlacement`

The map, region, flatness (8°, 1.5 m), floor-at-highest-point, plinth and tree rules are the same as for service buildings, so the placement check is refactored to take a footprint + allowed region rather than a service design, and retail calls it. The overlap check gets one shared "built footprints" query over every building registry (apartments, hotels, service buildings, ski school items, food venues, parking lots, retail), and every tool uses it, so "keep clear of each other" holds in both directions.

The build tool is the service build tool with a retail card source: same preview, rotation, validity bar, price and affordability line, Place/Back/Cancel and shortcuts. Building runs a `BuildRetailCommand` that charges through `Ledger.Charge`, like other build commands.

### 3. Rental visit as a step before the first lift

In the morning routine, when a visitor with `Rental` and no `RentedUntilDay ≥ today` sets out, the route target becomes the nearest rental entrance (walking distance on the existing walk graph; ties by id). On arrival the visitor joins that rental's `RentalLine` (ordered list of visitor ids with `JoinedAt`). Each simulation step the rental serves `rate / 3600 × dt` visitors using a serving credit, like `Board` does for lifts. Served visitors are `InVenue` for a fixed 3 game minutes (gear fitting), then continue to a lift.

On serving: `PriceRules`-style accept check `price ≤ 30 × tolerance`. Accept → pay `price × skiDaysLeft`, set `RentedUntilDay` to the last day of the stay. Refuse → `RentedUntilDay` is set too (they go without for the stay) and a refusal is recorded. Leaving after 30 minutes or at 16:00 sets "went without" for today only, so the visitor tries again next morning.

Line positions: places 1.0 m apart in a single line from the entrance outwards along the front direction, set on the visitor's position each step, so the renderer's interpolation shows them shuffling forward.

### 4. Shop visit as an optional stop after skiing

When a visitor finishes skiing (reaches the end zone after 16:00 or decides to go home), a seeded roll (30 % stay guest, 15 % day visitor) decides a shop visit. The target is the nearest open shop by walking distance. Arriving at a full shop records a "full" refusal and the visitor carries on. Inside, the visitor is `InVenue` for a seeded 15–30 minutes; the sale (60 %, Tl 10–80, margin 25 %) is rolled at entry and booked at exit, so a save in between keeps the outcome. Stay guests who did not shop on the way home may roll again before their evening venue visit, but at most one shop visit per day.

### 5. Income categories

`VisitorIncome` gains `RentalToday/Season`, `ShopToday/Season` and per-structure dictionaries like the accommodation ones. A small read-only `IncomeCategories` view lists (category, today, season) so the finance panel (#46) and the details panels read figures without touching visitor internals. Season figures reset where the existing season reset happens.

### 6. Resort value: per-skill Services

`ServiceChecklist` gets a `RentalScore` (100 / 50 / 0) computed from the retail registry and the ski school registry positions (300 m, straight-line in the horizontal plane). `ServicesProvider` computes two means in `Prepare`: one with the rental item (beginner, novice) and one without; `Score(segment)` returns the one for the segment's skill. With no rental item available yet (the old `RentalExists` flag) this collapses to the current behaviour. `Describe` adds the rental line and the reason text mentions a missing or distant rental when the rental item is the lowest beginner item. This is an ADDED requirement rather than a change to "Factor scores", so it does not clash with other open changes that modify resort-value (lift queues, park evaluation).

### 7. Rental price and warning

`RentalPricing` holds the one price (0–999, default 25) and a 5-day rolling count of served / refused-for-price visitors, plus the refusal count per rental for the Show me target. The warning follows the accommodation warning pattern (one Warning, raised again after a price change or 5 days).

### 8. Saving

New snapshot sections: retail buildings; rental price; per-visitor `RentedUntilDay` and today's "went without" flag and shop-visit decision; rental lines with `JoinedAt` and serving credit; shoppers with exit time and sale value; retail income today/season and per structure; the warning's rolling counts. `SaveFormat.Current` takes the next free version at implementation time; older saves load with defaults (no retail, price 25, no rented gear).

## Risks / Trade-offs

- **Morning bottleneck changes skiing numbers:** rental visitors start later. Mitigation: rates sized so 50 % of beginners (10 % of visitors) rarely wait long at a village rental; the 30-minute give-up bounds the delay.
- **Walk graph reach:** a slope-side building on the mountain must be reachable on foot from where visitors set out; if not reachable, it is skipped in "nearest" (no stuck visitors).
- **Save-format churn:** several open changes bump the version; whichever lands later takes the next number.

## Open Questions

- Should slope-side designs be required to stand near a lift base station?
- Should the shop move to a Leisure build category once leisure buildings (#52) exist?
- Should gear condition and a rental stock running cost (`docs/financial.md` §3) follow in a later change?
