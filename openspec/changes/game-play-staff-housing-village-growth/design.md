# Design

## Context

See proposal.md for the motivation. What the change builds on:

- **Staff today.** Each staff system pays and counts its own people:
  - `MaintenanceSystem` hires mechanics per garage and pays `WageTalerPerDay = 230` through an `IWageSink`, at each day change (`PayWagesForNewDays`).
  - Ski schools keep an instructor count (3–10) with no wage.
  - The open change `game-play-ski-patrol-rescue` adds patrollers with a wage.
  - No resort-wide notion of "staff" exists, and the staff panel (#53) is not specced yet.
- **Service buildings.** `ServiceBuildingCatalogue`, `ServiceBuildingPlacement` and the Services build tool already handle the preview, rotation, validity reasons, tree marks and **Place / Back / Cancel**. The valley test (`IMapRegions.Classify == MapRegion.Valley`) is already used by the Medical centre and lodging.
- **Resort value.** `ResortValueCalculator` combines factor providers (`IResortFactorProvider`), with `PeakDemand` available. Factors can be "not available yet". The open Leisure change adds a factor the same way, as added requirements.
- **Notifications** support a world location (**Show me**) and one action.
- **Saving** is versioned. Each system has its own snapshot, and older saves are migrated by defaults.

## Goals / Non-Goals

**Goals:**
- One resort-wide staff count and bed count that every current and future staff system can use without knowing about housing.
- Village growth that is deterministic, cheap (one evaluation per day change) and easy to rebalance (all numbers in one tuning class).

**Non-Goals:**
- Simulating individual staff members, commutes or where each one sleeps.
- Visitors walking into private businesses. Private buildings are not visitor destinations in this change.
- A general zoning system (painted areas, residential or commercial zone types).

## Decisions

### 1. A `StaffRoster` aggregates headcounts from providers

A small `StaffRoster` service holds a list of `IStaffHeadcount` providers: maintenance (mechanics), ski schools (instructors) and, when it lands, ski patrol. The staff count is their sum, read on demand.

`StaffHousing` computes beds from:
- the constant 8 local beds
- the staff housing buildings in the service building registry
- the village houses from `VillageSystem`

It exposes `Beds`, `Unhoused`, `WageFactor` and `HasFreeBed`.

*Why:* staff systems stay independent. A new staff system only registers a provider and multiplies its wage.
*Alternative:* one central staff/payroll system now. Rejected, because that is the scope of #53. This change shouldn't pre-empt its design, and the roster is easy for #53 to absorb.

### 2. The premium is applied by each wage payer, at payment time

Each paying system multiplies its day total by `StaffHousing.WageFactor` and rounds once (`Math.Round`, away from zero). Factor 1 means the payment is unchanged, so saves and tests without housing behave exactly as before.

*Alternative:* pay the premium as a separate "housing premium" expense line. Rejected: the finance panel books wages per category, and one line per payer keeps the per-structure figures right.

### 3. The recruitment fee is checked before the hire

`HasFreeBed` is read before the headcount changes (staff before the hire ≥ beds means no free bed). The fee goes through the same sink as the wage. When the finance panel change lands, it is booked under *Wages*. The details panels' hire buttons read the same flag to show the fee caption, so the player sees the cost before tapping.

### 4. Staff housing is a fourth service building, without touching the catalogue spec

Staff housing reuses the service building catalogue entry type, placement and tool. It is listed in the Services picker after the existing three cards. It is specced in `staff-housing` rather than as a delta on `service-building-catalogue` ("exactly 3 service buildings"), so it doesn't collide with other open changes. The catalogue spec is updated at archive time through sync.

**Open item for the archive:** `service-building-catalogue` "Three service buildings" must be reworded when this change is synced.

### 5. Plots are building-like footprints

A plot is a 24 × 24 m footprint, stored in a `VillageSystem` list with a zoning sequence number.
- **Placement** uses `ServiceBuildingPlacement` with the valley check.
- **Overlap:** the overlap check of service buildings, apartments, lodging, hotels and the other valley placements must treat plots as taken space. This is done by registering plot footprints in the same occupancy query the placements already use for buildings.
- A private building occupies its plot's footprint. Like service buildings, it stands with its floor at the plot's highest point on a plinth down to the terrain. Nothing is levelled, so the grown building can appear at once without terrain edits at night. The flatness check at zoning time keeps that plinth small.

*Alternative:* painted zones that buildings fill. Rejected for now: it needs a zoning brush and lot subdivision, and fixed plots give the player the same control with existing tools.

### 6. Growth runs once per day change, in a fixed order

`VillageSystem.OnDayChanged` runs after visitor arrivals have closed the day, in this order:
1. record the day's distinct visitor count
2. recompute the level
3. grow at most one building
4. pay leases for buildings that stood before this day change
5. evaluate the housing notification latch

Everything is integer arithmetic over saved state, so it is deterministic and survives save and load exactly. The distinct visitor count comes from `VisitorSystem`: visitors that entered the resort during the day. They are counted on entry with a day stamp, so no per-visitor set is kept.

### 7. Village factor is its own provider

`VillageFactorProvider` returns the ratio curve of liveliness ÷ max(4, PeakDemand ÷ 100). The weights (0.04 for economy and standard, 0.06 for premium and luxury) go into the segment weight table, which is renormalised as before. The minimum expected liveliness of 4 keeps a tiny resort from scoring 100 with a single house.

### 8. Village panel in the Resort menu

The panel is a new entry after the existing ones. It follows the HUD panel pattern: edge-anchored, safe-area scroll view, 44 × 44 reference-pixel targets and live binding. Staff figures are shown here until #53 provides a staff panel.

### 9. Tuning in one place

All numbers live in one `VillageTuning` class and one `StaffHousingTuning` class: local beds, beds per building and per house, premium, fee, plot size, permit fee, thresholds, supported counts and leases. That makes them easy to rebalance in one place.

## Risks / Trade-offs

- **Existing resorts lose a little resort value** when the Village factor (score 0) is added. → The weight is low (0.04–0.06 before renormalising), and a few plots fix it quickly. This is documented in `docs/resort-value.md`.
- **Wage changes ripple into tests** that assert exact mechanic wages. → Factor 1 when everyone is housed, and 8 local beds cover the start of a game. The existing scenarios set up fewer than 8 staff.
- **Overlap with #53.** The staff panel may restructure staffing. → The roster and the provider interface are small, and the Village panel's staff section can move.
- **Overlap with ski patrol** (`game-play-ski-patrol-rescue`). Whichever lands second registers patrollers as a headcount provider and applies the wage factor. This is a task in this change, conditional on that change having landed.
- **Night growth looks like popping in.** → One building per night, announced with **Show me**, and growth happens while visitors are asleep.

## Migration Plan

The save format goes up one version. The new snapshot sections are:
- staff housing buildings (inside the service building list, by their id)
- village plots and buildings
- visitor day history and level
- the housing notification latch

Older saves load with empty sections and level 0. Rollback is not needed: the new sections are optional on load.

## Open Questions

- Final balance of the provisional numbers. This can change without touching the structure of the specs.
- Whether #53 later replaces the staff section of the Village panel.
