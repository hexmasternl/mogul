# Design

## Context

See proposal.md (Why). Relevant code today:

- Food and drink venues live in `Mogul.Simulation.Services.FoodAndDrink` (`VenueCatalogue`, `VenuePlacement`, `VenueRegistry`). There is no venue build tool yet (`GameSession.AddVenue` only), and `GameSession.Revenue` is `NoRevenue` (Tl 0 for every structure).
- The service build tool (`Tools/Services/ServiceBuildTool`) is the placement pattern: picker, preview, move, rotate, validity, tree marks, Place / Back / Cancel. It registers under `BuildCategory.Services`.
- Visitors (`VisitorSystem.Agents`): from 16:00 a stay guest has `EveningVenueChance` (60 %) to visit 1–2 venues for 45–120 minutes (`VisitorTuning`) and is home by `NightHour` (21:00). The visitor world exposes `Venues`. `VisitorIncome` keeps accommodation and lift-pass income (today, season, per accommodation) and is saved.
- The resort value has one `IResortFactorProvider` per factor (`ResortValue/*Provider.cs`), with tuning in `ResortValueTuning` and segment weights in `SegmentTable`.
- `IGameClockView` gives `SunsetMinutes` for the day.

## Goals / Non-Goals

**Goals:** two placeable leisure buildings with fees and income; visitors using them in the evening and on days they don't ski; a Leisure factor; all of it by touch alone, deterministic and saved.

**Non-Goals:** shops, events, pools, staff, day-visitor use, the weather simulation, the finance panel, the research tree, mountain placement.

## Decisions

### 1. A separate `Mogul.Simulation.Leisure` namespace

`LeisureCatalogue` (two `LeisureDesign` records: id, name, footprint, capacity, open and close minutes, default fee, entry value), `LeisurePlacement`, `LeisureRegistry` (built buildings: id, design id, position, rotation, floor height, fee, build date, occupancy, visits today, refusals) and `LeisureIncome`.

- *Alternative:* add two more kinds to `VenueCatalogue`. Rejected: venues have no fees, no opening hours, no capacity rules and different seat semantics. Mixing them would make the Food & drink factor count leisure places as seats.
- *Alternative:* add them to the service building catalogue. Rejected: services have vehicles and no visitors. Leisure is its own §8 category.

### 2. Placement reuses the valley venue check

`LeisurePlacement` calls the same valley rules that `VenuePlacement` uses for valley designs (region, 5°, 1.5 m, plinth at the highest point), plus the "space taken" overlap check that the service placement uses. If the shared code is private to `VenuePlacement`, it is extracted into a small helper. Behaviour of venues doesn't change.

### 3. Build tool on the service-tool pattern

`Tools/Leisure/LeisureBuildTool` registers under a new `BuildCategory.Leisure`, placed directly after `Services` in `BuildMenuController.Order`. It reuses the service tool's input handling (mouse follows and clicks; touch taps move and never place; drag on preview moves; Q/E/Enter/Escape optional) through the same helper the ski-school mode uses. Placement goes through a `BuildLeisureCommand` that quotes via `CostCalculator`, charges through `Ledger.Charge` and removes trees. When research locking exists (#34/#35), the picker asks the same availability check as the other pickers.

### 4. Fees, refusals and income

The fee check mirrors accommodation pricing: `willing = entryValue × reputationFactor × tolerance`, with the tolerance drawn per visitor from 0.85–1.25 with the agent random stream, so it stays deterministic. Refusals are counted per building with a 7-day window (day index ring). No warning notification is raised in this change. Paid fees go through `world.Receive` and into `LeisureIncome` (today, season, per building). `GameSession.Revenue` becomes a composite `IRevenueSource` that answers leisure buildings from `LeisureIncome` and everything else as before, so the common "revenue" facts show real figures for leisure buildings.

### 5. Visits in the agent loop

- **Destinations:** the visitor world gains `LeisureBuildings` (open state from the clock). An evening outing now picks each stop from venues ∪ open leisure buildings. A leisure building's pick weight is 1, ×2 for the spa when the guest's home is luxurious, and ×2 for the ice rink when the guest is beginner or novice. Venues keep weight 1.
- **Arrival at a leisure building:** closed → next stop; full (occupancy = capacity) → next stop; fee refused → next stop; else pay, become `InLeisure` (hidden), stay `LeisureMinMinutes`–`LeisureMaxMinutes` (evening 45–120, daytime 60–150), then go on.
- **Closing:** at closing time every guest inside leaves (walks home or to the next stop if still open).
- **Stay-in day:** a guest who doesn't ski that day gets a daytime plan of 1–3 leisure stops, the first start spread between the earliest opening and 15:00. They go home between stops and are home by `NightHour`. Then the normal evening rule applies. To keep it simple, a stay-in guest's daytime plan replaces the evening chance on that day.
- **Day outlook:** `IDayOutlookSource` with `DayOutlook Get(long day)`. The default `NormalOutlook` always answers Normal. Each morning, for each stay guest, `go out` is drawn against `OutlookGoOutShare` (1.0 / 0.5 / 0.1 in `VisitorTuning`). The weather service (#43), or a later storm change, implements the interface. Tests use a fixed source.

### 6. Leisure factor

`ResortFactor.Leisure` with a `LeisureProvider`: spa item = ratio curve(spa capacity ÷ (stay demand × 0.10)), ice rink item = ratio curve(rink capacity ÷ (D × 0.05)), mean of the items whose design can be built. Provisional weight: 0.04 base, ×2 for premium and luxury budgets, renormalised with the others. Default expectation 50 like other factors, so a resort without leisure loses a little appeal once leisure can be built. That is acceptable at this weight and matches "shortfalls weigh more". If `game-visitor-park-evaluation` has landed, the factor is not available while both leisure features are locked, and the leisure designs are added to `feature-availability`. Otherwise Leisure is available from the start of this change. `docs/resort-value.md` §3 is updated with the formula and weights.

- *Alternative:* add the spa and ice rink to the Services checklist. Rejected: the checklist is about essentials per skill level (school, first aid, rental, parking). Leisure buildings matter by budget, not skill.

### 7. Floodlights

`LeisureView` for the ice rink turns its floodlight lights and emissive material on when `minutesNow ≥ SunsetMinutes` and before the closing time. It turns them off otherwise. The spa's window emissive follows the same rule with its own hours. Lights are a few baked emissive meshes plus at most one real-time light per rink (performance-first, design system).

### 8. Saving

A new `LeisureSnapshot` section: buildings (id, design id, position, rotation, floor height, build date, fee, refusal ring), income (day, today, season, per building today and season). Occupancy is not saved: visitors inside are already restored by the visitor snapshot (`VenueId` is reused with a kind flag, or a new `LeisureId`), and occupancy is rebuilt from them. `SaveFormat.Current` goes up by one, and older saves get an empty section.

## Risks / Trade-offs

- [Leisure income on stay-in days could make storms profitable] → fees and entry values are tunable, and a fee above value keeps guests out. The outlook stays Normal until a weather source exists.
- [The build row keeps growing] → recorded as an open question. Five or six 72 px tiles still fit at 1280 px wide.
- [Overlap with venue changes] → if a venue build tool or venue revenue lands first, leisure keeps its own catalogue and only shares placement helpers and the composite revenue source.
- [Research tree or feature-availability land in a different order] → tasks 7.x reconcile with whichever has landed. Without them, both designs are available from the start.

## Migration Plan

The save format version goes up by one with an empty leisure section for older saves. Rollback: older game builds refuse newer saves, as today.

## Open Questions

- Should the ice rink be allowed on the apron, or the spa get an outdoor pool?
- Should leisure buildings need staff and wages once staff exists?
- Should Leisure and food and drink share one "Village" build-row option later?
- Should repeated fee refusals raise a Warning, like accommodation prices?
