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

- **DJ and lights.** An animated DJ stands at the stage or booth, and the disco lamps cycle colour to the beat. The lamps are emissive meshes driven by one global shader time value, with no real-time lights and no per-venue work each frame. The DJ and lamps sit on the model's own anchors (`PartyAnchor_DJ`, `PartyAnchor_Lamp_<n>`), and the terrace string lights of the slopeside venues glow with the party from 16:00 (`PartyString_<n>` runs in the same rig).
- **Partygoers.** Partygoers are drawn in the open dance area of the model (`PartyArea_0`, mirrored in `VenuePartyAreas`), each on their own spot, dancing or with a drink, without skis or boards, clear of furniture, the stage, the booth and the walls. Up to the terrace places are drawn; the rest are indoors.
- **Far away.** From a distance, a coloured glow over the terrace pulses with the same beat.

## 7. Look and models

The venues are built at the look-and-feel detail level ([look-and-feel.md](look-and-feel.md) §7.6, §8) by `art/blender/buildings/food-and-drink/` (`build_food_and_drink.py`; `venue_kit.py` is the venue layer over the shared detail kit). Every venue has bevelled window frames with recessed glass and sills, fascias and gutters, a lantern with its light pool at the door, a hanging name board and at least three props that say what it is; colour comes from the palette, surface detail from the detail atlas, and ambient occlusion is baked into the vertex colour.

| Group | Designs | Look | LOD0 budget (Heavy snow, poles excluded) |
| --- | --- | --- | --- |
| Valley restaurants | the 10 restaurants | large window front, a shallow front terrace with tables, chairs, heaters (parasols on deeper terraces) and a menu stand by the door | 32,000 |
| Bars and pubs | Village Pub, Lounge Bar, Après-ski Bar, Schnapps Hütte, Vinothek, Irish Pub, Igloo Bar | hanging sign, barrels, crates and warm string lights; the Igloo Bar of snow blocks with an ice bar | 20,000 |
| Night venues | Disco, Nightclub (32,000), Karaoke Bar (20,000) | dark facades, neon strips, a lit marquee and rope barriers | see left |
| Mountain | Alpine hut, Panorama restaurant, Mountain lodge, Après-ski dancing | furnished terraces with parasols, deck chairs, a ski rack and a heater; terraces never take snow | 45,000 |
| Slopeside | Mountain Party Alm, Snow Lounge | wrap-around terrace with standing tables, string lights, umbrellas, an open dance area and the stage under a truss or the DJ booth | 55,000 |

The simplified level stays within 25 % of the budget and keeps the building, the terrace deck and the parasols; the distant level is a 12-triangle impostor. LOD0 hands over at about 120 m. Neon colours appear only on the three night venues and on the party lights. At Heavy snow the roofs get their snow lip and icicles, the sills snow rolls, and the valley venues snow banks on their back and side walls with gaps at the doors. The build report (`report.txt`, `--selftest`) checks every venue against these rules; the measured LOD0 counts run from 1.2k (Igloo Bar) to 30.9k (Party Alm).

**Night.** Windows show the busy interior cells (the dance floor on the dancings) and switch with the venue's light class: valley venues close at 23:00, mountain venues at 19:00, dancings at 03:00. Name boards, menu stands, string lights, heaters, marquees and lanterns are facade lights with the building's seed; neon strips glow in their own colour on the night venues only. Previews and build cards stay dark. A village of 200 venues on the Medium tier renders in 2.6 ms at 12:00 and 1.5 ms at 21:00 (GPU-synced, within the 4 ms buildings budget), with the same draw calls lit and unlit.

![Venues from the game camera at 150 m](look-and-feel/venues_game_camera_150m.png)

## 8. Open questions

- The valley venues fit their terraces inside today's footprint (the Burger Shack and Lounge Bar fronts are set back); whether the valley footprints should get a terrace strip is a gameplay question for its own change.
- The mountain venues do not yet have the stone ground floors and darker weathered timber of §7.6, and the bars' windows are not frosted (the glass must keep the glass swatch to light up at night).
- Night lights (#131) close valley venues later than 21:00; whether they should read the closing time from the venue hours is still open.
- Whether valley venues should open at lift closing when the lifts run to 17:30 (#130).
- Whether the valley Après-ski bar counts as loud for nearby accommodation ([accomodations.md](accomodations.md) §4).
