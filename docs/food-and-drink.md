# Food and drink buildings

> Where visitors eat and drink: the restaurants, bars, clubs and mountain venues the player can build, where each may stand, when it opens, what it earns and how the slopeside parties work.
> Builds on [game-plan.md](game-plan.md) §8 (buildings and services), [accomodations.md](accomodations.md) (services in accommodation) and [slopes.md](slopes.md) (terrain and steepness).
> Specs: [food-and-drink-catalogue](../openspec/changes/assets-restaurants-and-bars/specs/food-and-drink-catalogue/spec.md), [food-and-drink-placement](../openspec/changes/assets-restaurants-and-bars/specs/food-and-drink-placement/spec.md), [food-and-drink-models](../openspec/changes/assets-restaurants-and-bars/specs/food-and-drink-models/spec.md), and the change [game-play-food-drink-catalogue-expansion](../openspec/changes/game-play-food-drink-catalogue-expansion/proposal.md).

## 1. Overview

The **Food & drink** tile in the build menu opens a picker with three tabs: **Restaurants** (10), **Bars & clubs** (10) and **Mountain** (5). That makes 25 buildable designs. Every design has a fixed size, a fixed look and fixed seats. Each design has a **placement class**:

- **Valley** designs stand only in the valley, on nearly flat ground, on a stone plinth.
- **Mountain** designs stand anywhere on the map, including steep slopes. They have a terrace in front of the building, and the building and terrace rest level on support poles.
- **Slopeside** designs (the Mountain Party Alm and the Snow Lounge) are mountain designs with a terrace all the way round the building. They may only stand next to a slope that runs all the way to the valley (§3).

Each card shows the design's size and seats, its opening hours and its placement rule. Designs that aren't researched yet show a lock and "Requires research: <project>". Placement uses a preview with **Confirm / Cancel**, and works by touch alone.

The old Après-ski dancing is a **legacy** design: it stays in old saves and keeps working, but it is no longer offered for building.

## 2. Designs

Sizes are width × depth in metres, without roof overhangs. **Spend** is what one visit costs a visitor (Taler). **Upkeep** is the running cost per game hour. Prices come from `game/Assets/Mogul/Content/Resources/Economy/balance.json`.

### Restaurants (valley)

| Design | Size | Seats | Build | Upkeep / h | Spend | Look |
| --- | --- | --- | --- | --- | --- | --- |
| Pizzeria Bella Neve | 16 × 12 m | 90 | Tl 220,000 | Tl 3 | Tl 18 | Pizza oven chimney |
| Bierstube | 18 × 12 m | 120 | Tl 260,000 | Tl 4 | Tl 22 | Beer-barrel sign |
| Schnitzel Paradise | 20 × 14 m | 120 | Tl 300,000 | Tl 5 | Tl 24 | Broad timber chalet, schnitzel sign |
| Käsestube | 14 × 10 m | 60 | Tl 240,000 | Tl 4 | Tl 30 | Cheese sign |
| Burger Shack | 12 × 10 m | 60 | Tl 150,000 | Tl 2 | Tl 12 | Burger sign |
| Gasthof zur Post | 16 × 12 m | 80 | Tl 200,000 | Tl 3 | Tl 20 | Posthorn sign, yellow shutters (the old Regular restaurant) |
| Steakhouse Grill | 18 × 14 m | 90 | Tl 450,000 | Tl 7 | Tl 45 | Grill smoke stack |
| Asia Noodle Bar | 12 × 10 m | 50 | Tl 180,000 | Tl 3 | Tl 16 | Red lanterns |
| Gourmet Restaurant "Edelweiss" | 16 × 12 m | 40 | Tl 700,000 | Tl 10 | Tl 90 | Edelweiss sign with a canopy |
| Crêperie & Café | 10 × 8 m | 40 | Tl 140,000 | Tl 2 | Tl 15 | Striped awning |

### Bars & clubs (valley)

| Design | Size | Seats | Build | Upkeep / h | Spend | Look |
| --- | --- | --- | --- | --- | --- | --- |
| Village Pub | 10 × 8 m | 40 | Tl 120,000 | Tl 2 | Tl 12 | Narrow house with a hanging sign |
| Lounge Bar | 12 × 10 m | 50 | Tl 220,000 | Tl 3 | Tl 20 | Glass front, warm light |
| Après-ski Bar | 14 × 10 m | 80 | Tl 180,000 | Tl 3 | Tl 16 | Timber barn with string lights |
| Schnapps Hütte | 6 × 5 m | 20 | Tl 60,000 | Tl 1 | Tl 8 | Tiny log hut |
| Wine Bar "Vinothek" | 12 × 8 m | 40 | Tl 260,000 | Tl 4 | Tl 26 | Wine-barrel front |
| Irish Pub | 14 × 10 m | 70 | Tl 200,000 | Tl 3 | Tl 15 | Green front with a harp sign |
| Igloo Bar | 12 × 12 m | 40 | Tl 160,000 | Tl 2 | Tl 14 | Ice dome; open only in season |
| Karaoke Bar | 12 × 10 m | 60 | Tl 180,000 | Tl 3 | Tl 15 | Microphone sign |
| Disco | 18 × 14 m | 200 | Tl 400,000 | Tl 6 | Tl 18 | Dark building, lit canopy |
| Nightclub | 24 × 18 m | 400 | Tl 800,000 | Tl 12 | Tl 25 | Large dark building, lit marquee |

### Mountain

| Design | Class | Building | Terrace | Seats (in + terrace) | Build | Upkeep / h | Spend |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Alpine hut | Mountain | 12 × 10 m | 12 × 8 m front | 40 + 60 | Tl 250,000 | Tl 4 | Tl 18 |
| Panorama restaurant | Mountain | 20 × 14 m | 20 × 10 m front | 120 + 120 | Tl 900,000 | Tl 14 | Tl 28 |
| Mountain lodge | Mountain | 28 × 16 m | 28 × 12 m front | 200 + 200 | Tl 1,300,000 | Tl 20 | Tl 24 |
| Mountain Party Alm | Slopeside | 24 × 16 m | 8 m all round (40 × 32 m) | 160 + 400 | Tl 1,600,000 | Tl 24 | Tl 22 |
| Snow Lounge | Slopeside | 20 × 14 m | 6 m all round (32 × 26 m) | 120 + 300 | Tl 1,400,000 | Tl 21 | Tl 26 |

The Party Alm has a raised DJ stage under a lighting truss on the downhill side of its terrace. The Snow Lounge has a DJ booth there.

**Research** (Hospitality branch): Two restaurants and two bars are in the start set: Gasthof zur Post, the Burger Shack, the Village Pub and the Schnapps Hütte. *Village dining* unlocks Schnitzel Paradise, Lounge Bar, Pizzeria and Crêperie. *Regional cuisine* unlocks Bierstube, Käsestube, Asia Noodle Bar and Irish Pub. *Fine dining* unlocks Steakhouse, Gourmet "Edelweiss" and Vinothek. *Après-ski* unlocks the Après-ski Bar, Disco, Karaoke Bar and Igloo Bar. *Après-ski dancing* unlocks the Nightclub, Party Alm and Snow Lounge. *Mountain huts* unlocks the Alpine hut, and *Mountain restaurants* the lodge and the Panorama.

## 3. Placement limits

Placement checks the **full footprint**: the building and its terrace together. The ground under it is sampled every metre, and the steepness of each sample is measured over 2 m.

| | Valley designs | Mountain and slopeside designs |
| --- | --- | --- |
| Where | Whole footprint in the valley region | Anywhere on the map, but not on a slope |
| Maximum steepness | 5° | 35° |
| Maximum drop (highest to lowest ground under the footprint) | 1.5 m | 15 m |
| Floor | At the highest ground point | At the highest ground point; the terrace deck at the same level |
| Support | Stone plinth along the outline, down into the ground | Vertical poles, braced when long |

A refused placement gives one reason, in this order: **outside the map**, **on a slope**, **outside the valley** (valley designs only), **too steep**, **too uneven**, **no slope to the valley nearby** (slopeside only).

**Slopeside rule.** A slopeside venue must stand within 30 m of a slope that runs, directly or through connected slopes, all the way down to the valley. The slopes that pass it are its **party slopes**. If the last such slope is later removed, the venue stays open as a day restaurant, but its party is closed until a new slope to the valley passes it.

**Mountain poles.** Poles stand in a grid under the building and the terrace, at most 4 m apart, with a pole at every corner. A pole with more than 4 m showing is cross-braced to its downhill neighbour.

## 4. Opening hours

| Venues | Open | Notes |
| --- | --- | --- |
| Valley | 16:30–21:00 | Last admission 20:30; every visit ends by 20:45, and everyone has left by 21:00. The Igloo Bar opens only on season days. |
| Mountain | Lift opening–16:00 | Lunch stops 11:30–14:00. |
| Slopeside | Lift opening–16:00 as a restaurant, then a **party** 16:00–19:00 | The party needs a party slope (§3). Last new partygoer 18:30; the last guests ski down by 19:00. |

The details panel of a venue shows its hours, its status now (Open, Full, Party, Party closed, or "Closed · opens 16:30"), the guests today and its seats. A slopeside venue also shows its party hours. While it has no slope to the valley, it shows **"Party closed: no slope to the valley"**.

## 5. Visits and income

A visit costs the visitor the design's spend, paid on arrival. The visitor needs a holiday budget that covers it, and there must be a free seat; a full venue turns guests away to another venue or home. The income goes to the **Food & drink** line of the finance panel, and to the venue's revenue today and this season.

- **Evenings.** Stay guests go out after 16:30. The chance to go out grows with the number of bars within 600 m of their accommodation: min(60% + 5% per venue, 85%). They visit up to 2 + (venues ÷ 2, at most 2) venues, a restaurant first when one is in reach, choosing nearer venues more often.
- **Day visitors.** When a day group leaves after 16:30, it may first visit one venue within 600 m of its parking lot for 45–90 minutes: min(30% + 5% per venue, 60%).
- **Lunch.** Skiers passing a mountain venue beside their slope between 11:30 and 14:00 may stop for lunch (35%) for 30–60 minutes, once a day, then ski on.
- **Parties.** Skiers passing a connected slopeside venue between 16:00 and 18:30 may stop to party (35%). They stay at least 45 minutes, leave between 17:00 and 19:00, and ski down their slope to the valley; day visitors then drive home.

Bars and clubs make visitors stay longer and spend more before they go home. All visits are deterministic and saved.

## 6. The party show

From 16:00 to 19:00, while a slopeside venue has a party slope, its terrace becomes an outdoor disco:

- **DJ and lights.** An animated DJ stands at the stage or booth, and the disco lamps cycle colour to the beat. The lamps are emissive meshes driven by one global shader time value, with no real-time lights and no per-venue work each frame.
- **Partygoers.** Partygoers are drawn on the terrace deck, each on their own spot, dancing or with a drink, without skis or boards. Up to the terrace places are drawn; the rest are indoors.
- **Far away.** From a distance, a coloured glow over the terrace pulses with the same beat.

## 7. Open questions

- Night lights (#131) close valley venues later than 21:00; whether they should read the closing time from the venue hours is still open.
- Whether valley venues should open at lift closing when the lifts run to 17:30 (#130).
- Whether the valley Après-ski bar counts as loud for nearby accommodation ([accomodations.md](accomodations.md) §4).
