# Design

## Context

See proposal.md (Why). Relevant code today:

- Food and drink lives in `Mogul.Simulation.Services.FoodAndDrink`. `VenueCatalogue` holds 11 `VenueDesign` records (id, kind Restaurant / Bar / Dancing, placement class Valley / Mountain, name, building footprint, terrace footprint, indoor and terrace places). `VenuePlacement` runs the valley and mountain checks, and `VenueRegistry` keeps placed venues.
- There is **no venue build tool**: `GameSession.AddVenue` exists, but no tool or build-row option calls it. Venues are placed only by the overview profiler and the gallery.
- Venues have **no entries in `balance.json`**, so `BuildingRunningCost` returns 0 for them, and `GameSession.Revenue` is `NoRevenue`. `FinanceCategory.FoodAndDrink` exists, but nothing books to it. `IncomeCategories` lists Accommodation, Lift passes, Rental, Shops, Ski school and Lockers.
- `VisitorSystem.Agents`: from `HomewardHour` (16:00) a stay guest has `EveningVenueChance` (0.6) to plan `EveningVenuesMin`–`EveningVenuesMax` (1–2) venues. The guest walks to a **random** venue (`WalkToVenue`), is hidden inside for `VenueMinMinutes`–`VenueMaxMinutes`, and is home by `NightHour` (21:00). There is no capacity, no opening hours and no payment. Day visitors never visit venues and leave between 16:00 and 18:00.
- The slope network (`slope-network`) has slopes with a start zone, a path with a width, and an end zone. Zones may be shared between slopes. Map regions are valley, apron and mountain.
- `FeatureCatalogue` gates `venue.restaurant.*`, `venue.bar.*` and `venue.dancing.*`. `research-tree.json` unlocks venue ids per node.
- The service build tool (`Tools/Services/ServiceBuildTool` with `IServicePlacementMode`) is the placement pattern: picker, preview, move, rotate buttons, validity, tree marks, price, Place / Back / Cancel.
- Open changes touching the same areas: `game-play-lift-opening-hours` (one lift-hours source; visitors head home at 17:30; day visitors leave 17:30–19:00), `game-play-building-night-lights` (venue light-off times), `game-play-leisure-buildings` (evening destinations, composite `IRevenueSource`, `BuildCategory.Leisure`), `game-economy-early-game-balance` (balance values).

## Goals / Non-Goals

**Goals:** a buildable catalogue of 25 venue designs; venue prices and income; opening hours; paid visits with capacity; evenings that grow with the number of bars; day visitors and lunch stops; slopeside parties with a visible DJ show; all of it by touch alone, deterministic and saved; old saves keep working.

**Non-Goals:** staff, menus, per-venue prices, valley venues open past 21:00, evening-only visitors, slope lighting, changing the night-light rules (owned by `game-play-building-night-lights`), final balance tuning.

## Decisions

### 1. Catalogue: 26 designs, 25 buildable

`VenueDesign` gains three fields: a **build group** (Restaurants, Bars & clubs, Mountain), a **legacy** flag (in the catalogue and in saves, but not in the picker), and a third placement class, **Slopeside**. Terraces gain a shape: *front* (today) or *wrap-around* (a ring of equal width on all four sides).

| Id | Name | Kind | Class | Group | Building (m) | Terrace | Indoor | Terrace places |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `venue.restaurant.pizzeria` | Pizzeria Bella Neve | Restaurant | Valley | Restaurants | 16 × 12 | – | 90 | 0 |
| `venue.restaurant.bierstube` | Bierstube | Restaurant | Valley | Restaurants | 18 × 12 | – | 120 | 0 |
| `venue.restaurant.schnitzel-paradise` | Schnitzel Paradise | Restaurant | Valley | Restaurants | 20 × 14 | – | 120 | 0 |
| `venue.restaurant.kaesestube` | Käsestube | Restaurant | Valley | Restaurants | 14 × 10 | – | 60 | 0 |
| `venue.restaurant.burger-shack` | Burger Shack | Restaurant | Valley | Restaurants | 12 × 10 | – | 60 | 0 |
| `venue.restaurant.regular` | Gasthof zur Post | Restaurant | Valley | Restaurants | 16 × 12 | – | 80 | 0 |
| `venue.restaurant.steakhouse` | Steakhouse Grill | Restaurant | Valley | Restaurants | 18 × 14 | – | 90 | 0 |
| `venue.restaurant.noodle-bar` | Asia Noodle Bar | Restaurant | Valley | Restaurants | 12 × 10 | – | 50 | 0 |
| `venue.restaurant.gourmet-edelweiss` | Gourmet Restaurant "Edelweiss" | Restaurant | Valley | Restaurants | 16 × 12 | – | 40 | 0 |
| `venue.restaurant.creperie` | Crêperie & Café | Restaurant | Valley | Restaurants | 10 × 8 | – | 40 | 0 |
| `venue.bar.village-pub` | Village Pub | Bar | Valley | Bars & clubs | 10 × 8 | – | 40 | 0 |
| `venue.bar.lounge` | Lounge Bar | Bar | Valley | Bars & clubs | 12 × 10 | – | 50 | 0 |
| `venue.bar.apres-ski` | Après-ski Bar | Bar | Valley | Bars & clubs | 14 × 10 | – | 80 | 0 |
| `venue.bar.schnapps-huette` | Schnapps Hütte | Bar | Valley | Bars & clubs | 6 × 5 | – | 20 | 0 |
| `venue.bar.vinothek` | Wine Bar "Vinothek" | Bar | Valley | Bars & clubs | 12 × 8 | – | 40 | 0 |
| `venue.bar.irish-pub` | Irish Pub | Bar | Valley | Bars & clubs | 14 × 10 | – | 70 | 0 |
| `venue.bar.igloo` | Igloo Bar | Bar | Valley | Bars & clubs | 12 × 12 | – | 40 | 0 |
| `venue.bar.karaoke` | Karaoke Bar | Bar | Valley | Bars & clubs | 12 × 10 | – | 60 | 0 |
| `venue.dancing.disco` | Disco | Dancing | Valley | Bars & clubs | 18 × 14 | – | 200 | 0 |
| `venue.dancing.nightclub` | Nightclub | Dancing | Valley | Bars & clubs | 24 × 18 | – | 400 | 0 |
| `venue.restaurant.alpine-hut` | Alpine hut | Restaurant | Mountain | Mountain | 12 × 10 | front 12 × 8 | 40 | 60 |
| `venue.restaurant.panorama` | Panorama restaurant | Restaurant | Mountain | Mountain | 20 × 14 | front 20 × 10 | 120 | 120 |
| `venue.restaurant.mountain-lodge` | Mountain lodge | Restaurant | Mountain | Mountain | 28 × 16 | front 28 × 12 | 200 | 200 |
| `venue.dancing.party-alm` | Mountain Party Alm | Dancing | Slopeside | Mountain | 24 × 16 | wrap-around 8 m (full 40 × 32) | 160 | 400 |
| `venue.dancing.snow-lounge` | Snow Lounge | Dancing | Slopeside | Mountain | 20 × 14 | wrap-around 6 m (full 32 × 26) | 120 | 300 |
| `venue.dancing.apres-ski` | Après-ski dancing (legacy) | Dancing | Mountain | – | 16 × 12 | front 24 × 14 | 150 | 250 |

- The existing sizes and seats stay the same. The Regular restaurant only gets a new display name and a new look (§7).
- The slopeside venues use the Dancing kind, so the existing `venue.dancing.*` feature pattern covers them. *Alternative:* a new kind `ApresSki`. Rejected: it adds a feature, a resort-value mapping and a research gate for two designs that behave like a dancing in the evening.
- The legacy Après-ski dancing stays in the catalogue so old saves and the research validator resolve its id. The picker skips legacy designs.

### 2. Prices in the balance file (provisional)

Each design gets an entry under `buildings` (build cost and running cost per hour, read by the existing `BuildingRunningCost`) and a spend per visit under a new `venues` section: `{ "<id>": { "spendPerVisitTaler": n } }`.

| Design | Build (Tl) | Running / h | Spend / visit |
| --- | --- | --- | --- |
| Pizzeria Bella Neve | 220,000 | 3 | 18 |
| Bierstube | 260,000 | 4 | 22 |
| Schnitzel Paradise | 300,000 | 5 | 24 |
| Käsestube | 240,000 | 4 | 30 |
| Burger Shack | 150,000 | 2 | 12 |
| Gasthof zur Post | 200,000 | 3 | 20 |
| Steakhouse Grill | 450,000 | 7 | 45 |
| Asia Noodle Bar | 180,000 | 3 | 16 |
| Gourmet "Edelweiss" | 700,000 | 10 | 90 |
| Crêperie & Café | 140,000 | 2 | 15 |
| Village Pub | 120,000 | 2 | 12 |
| Lounge Bar | 220,000 | 3 | 20 |
| Après-ski Bar | 180,000 | 3 | 16 |
| Schnapps Hütte | 60,000 | 1 | 8 |
| Wine Bar "Vinothek" | 260,000 | 4 | 26 |
| Irish Pub | 200,000 | 3 | 15 |
| Igloo Bar | 160,000 | 2 | 14 |
| Karaoke Bar | 180,000 | 3 | 15 |
| Disco | 400,000 | 6 | 18 |
| Nightclub | 800,000 | 12 | 25 |
| Alpine hut | 250,000 | 4 | 18 |
| Panorama restaurant | 900,000 | 14 | 28 |
| Mountain lodge | 1,300,000 | 20 | 24 |
| Mountain Party Alm | 1,600,000 | 24 | 22 |
| Snow Lounge | 1,400,000 | 21 | 26 |
| Après-ski dancing (legacy) | 600,000 | 9 | 20 |

**"Fairly low running cost"** is pinned as a checked rule: every venue's running cost per hour is at most Tl 2 per Tl 100,000 of build cost. Every accommodation design in today's balance file is above Tl 2.5 per Tl 100,000 (the lowest is the Large Luxurious hotel at about 2.7), and lifts are far higher. A Pizzeria costs Tl 72 a day, so four visits a day cover it. The Burger Shack has the lowest spend of the restaurants and the Gourmet the highest of all designs. Values are provisional. `game-economy-early-game-balance` or a later pass tunes them.

### 3. Opening hours as one data table

A `VenueHours` table, tunable values in `VisitorTuning` style, not the balance file:

| Class | Opens | Closes | Notes |
| --- | --- | --- | --- |
| Valley | 16:30 | 21:00 | last admission 20:30; visits end by 20:45 |
| Mountain | lift opening | 16:00 | lunch stop 11:30–14:00 |
| Slopeside (day) | lift opening | 16:00 | as Mountain |
| Slopeside (party) | 16:00 | 19:00 | needs the valley connection; last stop 18:30 |
| Legacy Après-ski dancing | lift opening | 19:00 | plain bar from 16:00, no show |

"Lift opening" reads the lift-hours source of `game-play-lift-opening-hours` when that is in. Until then it reads today's `GameSession.LiftOpeningHour`. The Igloo Bar adds one condition: it is open only while the season runs (`resort-opening`). In practice that is always the case when visitors are present, but the rule keeps the design honest for a later summer season.

A venue's **status** is worked out from the clock, its class, its occupancy and (for slopeside) its connection: `Open`, `Closed` (with the next opening time), `Full`, `Party` or `PartyUnavailable`.

### 4. Paid visits and income

- On arrival at an open venue with room: if the visitor's group budget allows the spend, the spend is paid through `world.Receive`, booked as `FinanceCategory.FoodAndDrink`, and added to a new `VenueIncome` (today, season, per venue). Occupancy goes up. If the budget does not allow it, or the venue is full or closed, the visitor picks another open venue with room within reach. If there is none, the visitor goes home (or to the car).
- `IncomeCategories` adds **Food & drink**. `GameSession.Revenue` becomes a composite `IRevenueSource` that answers venues from `VenueIncome`. If `game-play-leisure-buildings` lands first, its composite is extended rather than replaced.
- Destination choice: among open venues with room within walking reach (600 m straight-line from the visitor's position, tunable), weighted by inverse distance, using the agent random stream so it stays deterministic. In the evening, the first stop prefers a restaurant (dinner) when one is in reach.

### 5. Evenings that grow with bars in reach

For each stay group, the evening plan is drawn once per day (as today), with `n` = the number of valley bars and dancings within 600 m of the group's accommodation:

- chance to go out = min(0.6 + 0.05 · n, 0.85)
- planned stops = random integer in [1, 2 + min(⌊n / 2⌋, 2)], so at most 4
- visit length 45–120 minutes, as today, but no new visit starts after 20:30 and every visit ends by 20:45, so guests are home at about 21:00. At 21:00 anyone still inside is sent out (fallback).

All coefficients are `VisitorTuning` values. More stops means more paid visits, so more bars raise the evening spend per guest without a separate multiplier.

**Day visitors:** when a day group's leaving time comes and it is 16:30 or later, the group has a chance of min(0.3 + 0.05 · m, 0.6) (m = open valley venues within 600 m of its parking lot) to visit one venue for 45–90 minutes first. Its leaving then starts when the visit ends, and in any case by 20:45. The car leaves the bay when the whole group is back, as today.

### 6. Slopeside parties

- **Valley connection.** A new query on the slope network: from slope S, follow slopes whose start zone is S's end zone (shared zone), breadth-first, without lift edges. S *reaches the valley* if some slope in that set has an end zone whose centre lies in the valley region. A venue's **party slopes** are the slopes whose path edge (centre line ± half width) lies within 30 m of the venue's full footprint and that reach the valley. The venue is *connected* if it has at least one party slope. The result is cached per venue and recomputed when a slope or venue is added or removed.
- **Placement.** Slopeside designs pass the mountain slope check (35°, 15 m) and additionally need at least one party slope; otherwise the reason is "no slope to the valley nearby". Reason order: outside the map, on a slope, too steep, too uneven, no slope to the valley nearby. No venue footprint (any class) may overlap a slope path ("on a slope"); this is new for all designs, and placed venues in old saves are left alone.
- **Stopping.** From 16:00 to 18:30, a skier who reaches the point of a party slope nearest a connected slopeside venue may stop, with `PartyChance` 0.35, if the terrace has room and the budget allows. The skier pays on arrival, takes off skis and stands on the terrace.
- **On the terrace.** Partygoers are drawn on the terrace deck at seeded spots, looping a *dancing* or *drinking* pose (new village poses, same looping and budget rules as other poses). Up to the terrace places are drawn; extra guests indoors are hidden.
- **Leaving.** Each partygoer's leaving time is drawn between max(arrival + 45 min, 17:00) and 19:00. At 19:00 everyone left goes. A leaving partygoer puts skis back on at the party slope, skis down the chain to the valley end zone that is nearest their accommodation or parking lot (as the homeward rule does), and walks home. A day visitor who parties leaves the resort after coming down.
- **Broken connection.** If the venue loses its last party slope, it keeps its daytime restaurant hours, does not open the party, and its status reads "Party closed: no slope to the valley". Partygoers already there finish and ski down if a route still exists. If no route exists, they walk down to the nearest valley point, as stuck visitors do today.
- **Lights and DJ.** `VenueView` turns on a party rig from 16:00 to 19:00 while the venue is connected: an animated DJ figure at the stage or booth, and disco lights as emissive meshes whose colour cycles in a shader driven by one global time value. The lights are not real-time lights, add no extra draw calls and do no per-frame CPU work per venue. The distant level shows a coloured glow quad that pulses with the same value. This follows the cost limits of `game-play-building-night-lights` and `docs/engine.md`.

### 7. Models

16 new models: 14 valley venues (8 restaurants, 5 bars, Gasthof reskin of the Regular restaurant) and 2 slopeside venues, built in `VenuePrefabBuilder` / the Blender kit from the shared palette, with three levels of detail and four snow levels, within today's triangle budgets. Slopeside venues get a budget of 36,000 triangles (larger terrace), with a DJ stage (Party Alm) or booth (Snow Lounge) on the downhill side of the terrace. Distinguishing features: a pizza oven chimney, a beer-barrel sign, a cheese sign, a burger sign, a posthorn sign and yellow shutters (Gasthof), a grill smoke stack, red lanterns (noodle bar), an edelweiss sign with a canopy (Gourmet), a striped awning (Crêperie), a tiny log hut (Schnapps Hütte), a wine-barrel front (Vinothek), a green front with a harp sign (Irish Pub), an ice dome (Igloo Bar) and a microphone sign (Karaoke). The Igloo Bar has no snow-level roof change (it is snow).

### 8. Build tool

`BuildCategory.FoodAndDrink`, placed directly after `Services` (after `Leisure` if that lands first). It opens a `VenueBuildTool` on the service tool pattern: a picker with the three groups as tabs, build cards (name, size, seats, hours, price, class: "Valley only", "Anywhere on the map" or "Next to a slope that runs to the valley"), the preview with plinth or poles, a move by mouse or touch drag, Rotate left / Rotate right buttons, validity reason and affordability in the step bar, tree marks, Place / Back / Cancel, and optional Enter / Q / E / Escape. For slopeside designs, the preview highlights the party slopes it would use. The `BuildVenueCommand` quotes through the cost calculator (building plus clearing), charges on Place, removes trees, records the build date and calls `AddVenue`. Locked designs show the usual research lock.

### 9. Research

| Node | Unlocks (after this change) | Needs |
| --- | --- | --- |
| start set | Gasthof zur Post (`venue.restaurant.regular`) | – |
| `research.hospitality.village-dining` | Schnitzel Paradise, Village Pub, Lounge Bar, Pizzeria, Burger Shack, Crêperie | – |
| `research.hospitality.regional-cuisine` (new) | Bierstube, Käsestube, Asia Noodle Bar, Irish Pub | `village-dining` |
| `research.hospitality.fine-dining` (new) | Steakhouse Grill, Gourmet "Edelweiss", Wine Bar "Vinothek" | `regional-cuisine` |
| `research.hospitality.mountain-huts` | Alpine hut | – |
| `research.hospitality.mountain-restaurants` | Mountain lodge, Panorama restaurant | `mountain-huts` |
| `research.hospitality.apres-ski` | Après-ski Bar, Disco, Schnapps Hütte, Karaoke Bar, Igloo Bar | `village-dining` |
| `research.hospitality.apres-ski-dancing` | Après-ski dancing (legacy), Nightclub, Mountain Party Alm, Snow Lounge | `apres-ski` |

New node costs: Regional cuisine 1.5 months, Fine dining 3 months (tunable).

### 10. Saving

Save format bump. Venues gain rotation, floor height and build date (if not saved yet), occupancy and income today and this season. Visitors gain the venue-related state that is new: the party state, the leaving time and the day-visitor venue stop. Migration: older saves load their venues unchanged, with zero income. Legacy designs load as legacy.

## Risks / Trade-offs

- **Scope.** This change is large: build tool, economy, behaviour and 16 models. → The tasks are ordered so that the simulation and tool can ship before the art, with placeholder blocks, and the team can split the change along the task groups.
- **Conflicts with open changes.** `visitor-day-routine` "Evening at bars, restaurants and dancings" is also modified by `game-play-leisure-buildings`, and "Heading home" plus `visitor-arrivals` "Day visitors leave in the late afternoon" by `game-play-lift-opening-hours`. → Whichever change archives later must merge the requirement text. The deltas here are written against today's main specs and mention leisure buildings and lift closing only where needed.
- **Night lights mismatch** (#131 closes valley venues at 23:00 / 03:00). → Proposed: night lights read the venue closing time from `VenueHours`. Left as an open question, and not changed here.
- **Skiing after dark.** Partygoers ski down until 19:00 with no slope lighting. → Accepted for now. Open question.
- **Simulation cost.** Counting bars in reach per group is O(groups × venues) once a day, and party slope lookups are cached. → Negligible.
- **Balance.** Venue income could swamp the early game. → Provisional values, and the checked running-cost rule only bounds costs. #132 tunes the values.

## Migration Plan

Ship behind no flag. Old saves: venues keep their design and position. The legacy Après-ski dancing keeps working. Venues start charging running costs and earning from the first hour after load.

## Open Questions

- Should venue night lights follow these hours, or do clubs get later hours (#131)?
- Do slopes used by partygoers need lighting or a dusk look?
- Keep valley opening at 16:30 when lifts run to 17:30 (#130), or open at lift closing?
- Should skiers leave the lifts early to join a party, rather than only stopping on a run they are already making?
- Split the build tool, prices and income into their own change first?
