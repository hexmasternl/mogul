# Proposal

> GitHub issue: [#135 [Game] - Wider food and drink catalogue: 10 restaurants, 10 bars/clubs (16:30–21:00) and 2 slopeside après-ski party restaurants](https://github.com/hexmasternl/mogul/issues/135)

## Why

The resort's evening is thin. The food and drink catalogue has 11 designs, and none of them can be built from the UI: there is no build tool, no price-list entry and no venue income. Visitors drop into a random venue in the evening and pay nothing, day visitors go straight home, and nobody stops for lunch on the mountain. `docs/food-and-drink.md` explicitly left prices, opening hours and visitor behaviour (lunch, après-ski) for a later change. This is that change. It turns food and drink into a real source of income and a reason for visitors to stay longer, and it adds a signature après-ski party on the slopes.

## What Changes

- **Wider catalogue.** 25 buildable designs: 10 valley restaurants, 10 valley bars and clubs, the 3 existing mountain restaurants and 2 new **slopeside après-ski venues** (Mountain Party Alm, Snow Lounge) with a wrap-around terrace. New designs get stable ids. Every existing id keeps loading: the Regular restaurant becomes **Gasthof zur Post** under its own id, and the **Après-ski dancing** is withdrawn from the build menu as a legacy design that keeps working in old saves.
- **Food & drink build tool (new).** A Food & drink option in the build row, a picker grouped as Restaurants, Bars & clubs and Mountain, and the usual preview with move, Rotate left / Rotate right, validity reason, tree marks, price and explicit Confirm / Cancel. Build cost is charged on Confirm, and built venues are saved.
- **Prices and running costs.** Every venue design gets a build cost, a running cost per game hour and a spend per visit in the balance file. Venue running costs are clearly lower than those of lifts and accommodation of a similar build cost.
- **Opening hours (new).** Valley venues are open from 16:30 to 21:00. Mountain restaurants are open from lift opening to 16:00. Slopeside venues serve as a restaurant from lift opening to 16:00 and as a party bar from 16:00 to 19:00. The Igloo Bar is open only while the season runs. Guests still inside at closing time leave.
- **Paid visits (new).** A visit costs the design's spend per visit. The money goes to the balance as Food & drink income and to the venue's revenue today and this season. A venue holds at most its seats, and a visitor who can't afford the spend doesn't go in.
- **Longer evenings.** Stay guests are more likely to go out, and visit more venues, the more open bars and clubs are within walking reach of their accommodation. Day visitors may visit one valley venue near their parking lot before driving home, and leave by 21:00 at the latest.
- **Mountain lunch.** Between 11:30 and 14:00, skiers may stop at a mountain or slopeside venue next to their slope, pay and ski on.
- **Slopeside après-ski parties (new).** A slopeside venue may stand only next to a slope that runs to the valley without a lift. From 16:00, skiers coming down that slope may stop to party, drawn dancing on the terrace with an animated DJ and disco lights. They leave by 19:00 at the latest and ski down to the valley. If the valley connection breaks, the party bar stays closed and the panel says why.
- **Details panel.** Venue panels show opening hours, status (Open, Closed, Party, Full, or "Party closed: no slope to the valley"), guests today, seats, and revenue today and this season.
- **Research.** The new designs are added to existing hospitality nodes, plus two new nodes: Regional cuisine and Fine dining.
- **BREAKING** (behaviour and balance): venues now cost money to build and run and earn money. Day visitors can stay until 21:00. Old saves load with their venues, which then follow the new hours.

## Capabilities

### New Capabilities
- `food-and-drink-build-tool`: the Food & drink build-row option, the grouped picker and build cards, the placement preview with Confirm / Cancel by mouse, touch and keyboard, charging on Confirm, and saving built venues.
- `venue-opening-hours`: the opening hours of each placement class and of the slopeside party bar, the Igloo Bar's season rule, a venue's status, and guests leaving at closing time.
- `venue-visits`: paid visits with spend per visit and capacity, Food & drink income and venue revenue, the evening plan that grows with bars in reach, day visitors' venue visit before leaving, the mountain lunch stop, and saving visits and revenue.
- `apres-ski-parties`: the slopeside venue's valley-connection rule, the party from 16:00 to 19:00, partygoers drawn on the terrace, the DJ and light show at every distance, leaving by 19:00 and skiing down, and the broken-connection state.

### Modified Capabilities
- `food-and-drink-catalogue`: from 11 to 26 designs (25 buildable plus the legacy Après-ski dancing), the slopeside placement class, wrap-around terraces, the renamed Regular restaurant, and the build menu group of each design.
- `food-and-drink-placement`: the slopeside designs use the mountain slope check plus the valley-connection rule, and no venue footprint may overlap a slope.
- `food-and-drink-models`: a model for every design, designs told apart at the default camera distance, the wrap-around terraces and the DJ stage and booth.
- `visitor-day-routine`: the evening routine follows opening hours, capacity, spending and bars in reach. Partygoers come home later. The lunch stop is added.
- `visitor-arrivals`: day visitors who visit a venue leave later, by 21:00 at the latest.
- `structure-details`: food and drink facts gain hours, status and guests today.
- `build-costs`: the price list covers every buildable food and drink design.
- `balance-parameters`: the balance file holds venue prices, running costs and spend per visit.
- `research-tree`: the shipped hospitality nodes unlock the new designs, and Regional cuisine and Fine dining are added.

## Assumptions & open questions

- **Assumption:** the Regular restaurant (start set) becomes Gasthof zur Post under `venue.restaurant.regular`, which keeps the valley restaurant count at 10 and keeps saves working.
- **Assumption:** the Après-ski dancing is withdrawn from the build menu. Placed ones keep their model and act as a mountain restaurant by day and a plain bar from 16:00 to 19:00, without the DJ show or the valley rule.
- **Assumption:** the slopeside venues use the existing Dancing kind (`venue.dancing.party-alm`, `venue.dancing.snow-lounge`) with a new slopeside placement class, so the Dancing feature gate needs no change.
- **Assumption:** seat counts stay in the catalogue next to the footprints, because they are tied to the model geometry. Build cost, running cost and spend per visit go in the balance file. All values are provisional and are tuned with `game-economy-early-game-balance` (#132).
- **Assumption:** the missing build tool, prices and venue income are part of this change, because without them the catalogue cannot be built and cannot earn. The team may prefer to split them off first.
- **Assumption:** the Igloo Bar is open whenever the season runs, because the game only plays the winter season.
- **Assumption:** the Crêperie & Café keeps the valley hours. A daytime valley lunch is out of scope, because skiers are on the mountain at lunchtime.
- **Assumption:** "next to a slope" means the full footprint lies within 30 m of the slope's edge without overlapping it. "Runs to the valley" means a chain of slopes joined by shared zones that ends in an end zone inside the valley region, with no lift ride.
- **Open question (closing vs #131):** `game-play-building-night-lights` keeps valley restaurants and bars lit until 23:00 and dancings until 03:00. This change proposes that venue lights follow these opening hours: valley venues dark from 21:00, mountain and slopeside venues from 19:00. Should clubs get later hours instead?
- **Open question:** partygoers ski down until 19:00, which is after sunset for most of the season and after the 17:30 lift closing of #130. Is a dusk look enough, or do these slopes need lighting (the planned Night lighting research)?
- **Open question:** with #130, visitors ski until 17:30, so valley venues that open at 16:30 get few guests in their first hour. Keep 16:30, or open at lift closing?
- **Open question:** the slopeside party starts at 16:00 while lifts run until 17:30 (#130). Should skiers leave the lifts early for the party? This change lets them stop only on a run they are already making.

## Impact

- **Code (simulation):** `Services/FoodAndDrink` (`VenueCatalogue` with 26 designs, `VenueDesign` with slopeside class, build group and legacy flag, `VenuePlacement` with the slope rules, `VenueRegistry` with occupancy and party state), a new venue hours source, a valley-connection query on the slope network, `GameSession` build command and save section, `DefaultPrices` / `PriceList` / `balance.json`, `VisitorSystem.Agents` (evening plan, day-visitor venue stop, lunch stop, party), `VisitorTuning`, `VisitorIncome` / `IncomeCategories` (Food & drink), a revenue source for venues composed into `GameSession.Revenue`, `research-tree.json`.
- **Code (UI and tools):** `BuildCategory.FoodAndDrink`, a new `Tools/FoodAndDrink` venue build tool on the service tool pattern, a picker with groups, `FoodAndDrinkDetailsContent`.
- **Art and presentation:** 16 new venue models (14 valley, 2 slopeside) with detail levels, impostors and snow levels in `VenuePrefabBuilder` / the Blender kit; the renamed Gasthof look; DJ figure and disco-light rig on the slopeside terraces; dancing pose for terrace partygoers; `VenueView` driving the party show.
- **Saves:** new venue build data, occupancy, revenue and party state; save format bump with a migration that keeps existing venues.
- **Related changes:** `game-play-lift-opening-hours` (#130), `game-play-building-night-lights` (#131), `game-play-leisure-buildings` (also modifies the evening requirement of `visitor-day-routine` and adds a revenue source), and `game-economy-early-game-balance` (#132).
