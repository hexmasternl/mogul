# Proposal

> GitHub issue: [#90 [Game] - Staff housing and village growth: staff beds, village plots and lease income](https://github.com/hexmasternl/mogul/issues/90)

## Why

The village never changes during play. Staff are hired out of thin air with nowhere to live, and the village doesn't respond when the resort succeeds. Game plan §11 and §13 describe a quiet village growing into a large resort. `docs/accomodations.md` names staff housing as a non-visitor building that staff need "especially when the resort grows". `docs/financial.md` asks whether the player can lease out land and buildings. This change makes the village grow with visitor numbers, earns lease income from private businesses, and gives staff housing a real cost and benefit.

## What Changes

- **Staff housing (new):** a valley-only building `service.staff-housing` (20 × 14 m, 24 staff beds, provisional build cost Tl 900,000 and Tl 45 per hour running cost). It is a card in the Services picker and uses the service building placement rules (map, valley, 8° / 1.5 m flatness, overlap, trees). It is available from the start.
- **Staff beds and the housing premium:**
  - Staff are all employed mechanics, ski school instructors and ski patrollers (once that change lands).
  - Beds are 8 local beds, plus 24 per staff housing building, plus 2 per private house in the village.
  - Unhoused staff = staff − beds, never below 0.
  - Each paid daily wage is multiplied by `1 + 0.30 × unhoused ÷ staff`, rounded to whole Taler.
  - Hiring anyone while no bed is free costs a one-off recruitment fee of Tl 1,000.
  - A Warning notification "Staff need housing" is sent when staff first become unhoused. It is sent again only after a full game day with everyone housed.
- **Village plots (new):** a **Village plot** card in the Services picker zones a 24 × 24 m plot in the valley. It uses the same placement rules and flow (preview, rotate, **Place / Back / Cancel**) and charges a permit fee of Tl 10,000. An empty plot shows a dashed outline and a small sign, and can be un-zoned from its details panel (no refund).
- **Village level and growth (new):**
  - The game records the number of distinct visitors in the resort each game day.
  - Each night it computes the 7-day average and the village level: 0 below 100, then levels 1–6 at 100 / 250 / 500 / 1,000 / 2,000 / 4,000.
  - Each level supports a number of private buildings: 0 / 2 / 4 / 7 / 10 / 14 / 20.
  - While the village has fewer private buildings than its level supports and a plot is free, one private building appears per night on the oldest free plot.
  - The kind (house, café or shop) is chosen by a fixed rule: cafés from level 2, shops from level 3, keeping the mix close to half houses.
  - An Info notification with **Show me** announces each new building. Buildings never disappear when visitor numbers fall.
- **Private buildings (new):** three simple alpine-style models (Village house, Café, Shop) from the shared palette that take snow like other buildings. Each pays a daily lease (house Tl 60, café Tl 150, shop Tl 200), booked once at each day change as **lease income**. With the finance panel change, this goes under *Other income*, per structure.
- **Village factor in resort value (new):** liveliness = houses + 2 × (cafés + shops), scored on the ratio curve against an expected liveliness of `max(4, peak demand ÷ 100)`. Weight 0.04 for every segment and 0.06 for premium and luxury, renormalised like the other factors.
- **Village panel (new):** a **Village** entry in the Resort menu opens an edge-anchored, scrolling panel showing:
  - level and progress to the next level (7-day average against the next threshold)
  - plots zoned and free
  - private buildings by kind
  - lease income today and per day
  - staff, beds, unhoused staff and the current wage premium
- **Details panels:** staff housing (beds, staff in the resort, housed, unhoused, premium), plot (empty: "Waiting for village growth" and the level its next building needs, plus **Un-zone**), and private building (kind, lease per day, lease this season).
- **Mechanic wage:** the daily mechanic wage includes the housing premium, and hiring a mechanic with no free bed adds the recruitment fee.
- **Saving:** staff housing, plots, private buildings, the daily visitor history, the notification latch and lease totals are saved. The save format goes up one version, and older saves load with none of them.
- **Docs:** `docs/accomodations.md` (staff housing), `docs/financial.md` §5 and §6 (housing premium, recruitment fee, lease income) and `docs/resort-value.md` §3 (Village factor) are updated to describe what was built.

Out of scope: the general staff panel and new staff roles (#53), private hotels or chains running resort buildings, visitors walking into private cafés and shops, player-set lease or tax rates, the village shrinking or businesses closing, roads to plots (#50), demolishing private buildings or staff housing (#65), painted zoning areas, research locks for staff housing. This is beyond the MVP scope (game plan §15), and nothing in the MVP depends on it.

## Assumptions & open questions

Carried over from the issue:

- **Assumption:** "hiring is harder" means a one-off recruitment fee when no bed is free, not a delay or a refusal. Hiring is instant in Mogul, and a refusal would keep lifts closed.
- **Assumption:** "wages are higher" means a resort-wide premium of up to 30 % in proportion to the unhoused share. It applies only to wages that are actually paid (mechanics now, ski patrol when it lands). Instructors count for beds but have no wage yet.
- **Assumption:** the village has 8 local beds, so a small starting resort doesn't need staff housing.
- **Assumption:** growth follows the 7-day average of daily visitors and never shrinks.
- **Assumption:** "property tax or lease income" is one fixed daily lease per private building.
- **Assumption:** plots are fixed 24 × 24 m squares placed like a building, not painted zones.
- **Assumption:** private cafés and shops are scenery, income and resort value only. Visitors don't use them in this change.
- **Assumption:** staff housing is available from the start, not locked behind research.
- **Open:** all provisional numbers (beds, sizes, prices, lease rates, thresholds, premium, fee) need balancing.
- **Open:** should #53's staff panel later take over the staff part of the Village panel?

## Capabilities

### New Capabilities

- `staff-housing`: the staff housing building (catalogue entry, placement, build and running cost, model), staff and bed counting, the housing premium on paid wages, the recruitment fee, the housing notification, its details panel and saving.
- `village-growth`: village plots (zoning, un-zoning, placement), the daily visitor history and village level, private buildings (kinds, choice rule, appearance, models), lease income, the Village panel, details panels for plots and private buildings, and saving.

### Modified Capabilities

- `maintenance-mechanics`: the mechanic wage includes the housing premium, and hiring a mechanic with no free bed charges the recruitment fee.
- `resort-value`: a new Village factor with its formula and weights. These are added requirements: the existing factor list stays as it is, as in the Leisure factor change.

## Impact

- Simulation: a new `Village` area (plots, growth, leases) and staff housing under `Simulation/Services`; a resort-wide staff count over maintenance, ski school and (later) ski patrol; the wage payment in `MaintenanceSystem`; a new factor provider in `Economy/ResortValue`; the daily visitor count in `VisitorSystem`.
- Tools/UI: two new cards in the Services picker, details sections, a Resort menu entry and the Village panel.
- Presentation: models for staff housing, the plot marker and three private buildings.
- Saving: a save format version bump and migration.
- Docs: `docs/accomodations.md`, `docs/financial.md`, `docs/resort-value.md`.
