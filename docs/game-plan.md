# Mogul — Game Plan

> A 3D ski resort building and management simulator.

## 1. Vision

Mogul lets the player grow a quiet mountain village into a large, connected wintersports area. The player starts with one small drag lift at the foot of a mountain. They finish with a resort that spans several mountains and links multiple villages through lifts and pistes.

The fun comes from three things:

- **Building**: placing lifts, pistes and buildings on real 3D terrain.
- **Growing**: unlocking more of the mountain, new technology and bigger lifts.
- **Managing**: keeping guests happy and the books balanced while the resort expands.

## 2. Platform & Input Principles

| Topic | Decision |
|---|---|
| Target platform | Desktop (Windows / macOS / Linux) |
| Future platform | Mobile (tablets first, then phones) |
| Primary input | Mouse + keyboard |
| Input design rule | Every interaction must also work with touch alone |

The game is desktop-only at launch, but it is designed for touch from day one so a mobile port needs no redesign:

- **No hover-dependent interactions.** Hover can never be the only way to reveal information, open menus or show tooltips. Use tap/click to select and a details panel to inspect.
- **Click = tap.** All actions are click/tap, drag, or click/tap-and-hold. Right-click is never required; where a right-click shortcut exists, there is also an on-screen button or a long press that does the same.
- **Keyboard shortcuts are optional extras.** Every action can also be done through the UI.
- **Large hit targets.** Buttons and selectable objects have a minimum touch-friendly size (about 44×44 px at mobile scale). The UI scales with resolution.
- **Camera controls map to gestures.** Pan (drag / one-finger drag), rotate (right-drag or on-screen control / two-finger twist), zoom (scroll / pinch), tilt (on-screen control / two-finger vertical drag).
- **Confirm-based placement.** Placing an object shows a preview with explicit *Confirm* / *Cancel* buttons, instead of relying on cursor position under the pointer.
- **Responsive layout.** UI panels are anchored to screen edges and can collapse, so they also fit smaller and portrait screens.

## 3. The World

- A **mountain range** of several large mountains next to each other.
- Each mountain has **one or more villages** at its base. These are the entry points for guests.
- The terrain has varied slopes, ridges, valleys, forests, rocks and cliffs. Steepness decides what can be built where and how hard a piste is. Lift stations level slightly too steep ground themselves (up to 8 m of cut or fill, charged as Terrain work); the cable car top station keeps its rock plinth instead.
- **Altitude matters**: higher areas have more reliable snow but cost more to build on and are harder to reach.
- At the start, most of the world is **locked** (fogged or greyed out). The player unlocks areas as they progress.
- **Several maps.** A new game starts on one of the shipped mountain ranges, picked on the New game screen. Each map has its own altitudes, climate and difficulty: **Mogul Valley** (`base`, valley 1,200 m, summit 2,800 m, alpine climate, Normal), **Pinewood Hills** (`low-range`, 800 to 1,950 m, mild and wet: +1.5 °C and 15 % more precipitation, Easy) and **Glacier Crown** (`glacier-range`, 1,600 to 3,400 m, cold: −2 °C and 10 % more precipitation, Hard). The save remembers its map. See [engine.md](engine.md) §7 (Terrain).

## 4. Core Gameplay Loop

```
Build lifts & pistes ─► Skiers arrive ─► Earn money ─► Research & build facilities
        ▲                                                         │
        └──────────── Unlock new areas & lift types ◄─────────────┘
```

1. **Build** lifts and the pistes they serve. A lift station on ground that is a little too steep or bumpy is levelled automatically as part of the lift: the station and an 8 m approach apron are set flat at the average height and eased back into the slope like a terrain flatten. The preview shows the levelled area and the trees and rocks it clears, and the price shows it as a **Terrain work** part (flatten prices). A levelling that would raise or lower ground by more than 8 m, or touch a lift, building, the road, a built slope or the edge of the land, is refused with its reason; the line's own steepness limits never change.
2. **Skiers arrive** from the village, buy lift passes, ride lifts and ski down.
3. **Earn money** from lift passes, lodging, food and other services.
4. **Spend** it on research, new lifts, accommodation, restaurants and services.
5. **Progress** unlocks new mountain areas and better technology, and the loop repeats on a bigger scale.

## 5. Tutorial & Early Game

The game opens at the base of the first mountain, next to the first village. A guided tutorial teaches the basics:

1. **Build a base station** — choose a valid spot at the bottom of the slope.
2. **Place support poles** — set the lift line up the slope. The game shows valid and invalid placements (too steep, too far apart, obstacles). For the tow lifts (Button lift and T-bar) the game places the poles automatically about every 30 m, so the player places only the base and top station ([lifts.md](lifts.md) §4).
3. **Build the end station** — finish the line at the top.
4. **Open the lift** — the first skiers arrive and start riding.
5. **Create a piste** — mark a run back down to the base station.
6. **Earn your first income** — introduce the money and lift-pass price UI.
7. **First research** — spend money on the first upgrade or new building.

At the start, the two drag lifts (**Button lift** and **T-bar**) and the **Double chairlift** are available. Every other lift type is unlocked through research.

## 6. Lifts

Lift building always follows the same steps: **base station → support poles → end station**; for tow lifts the poles are placed automatically about every 30 m, keeping the cable 3.5–8 m above the track. Lift types unlock through research:

| Tier | Lift type | Notes |
|---|---|---|
| 1 | Rope tow / small drag lift | Cheap, short, low capacity; beginners only |
| 2 | T-bar lift | Longer, moderate capacity |
| 3 | Fixed-grip chairlift (2–4 seats) | Longer distances, more expensive |
| 4 | Detachable chairlift (4–8 seats) | Fast, high capacity, optional covers/heated seats |
| 5 | Gondola | All-weather, can carry pedestrians, links villages |
| 6 | Cable car / aerial tramway | Very long spans; links peaks and neighbouring mountains |
| 7 | Funicular / mountain railway | Prestige transport through tunnels or up steep faces |

Lift properties include length, vertical rise, capacity (people per hour), speed, build cost, upkeep, reliability and noise/visual impact. Lifts can be upgraded, repaired and replaced. See [lifts.md](lifts.md) for lift types, capacity, building, queues and operations.

**Upgrades and replacement.** From the lift's details panel the player buys researched upgrades for one lift: Extra carriers (a quarter more carriers and capacity), Stronger drive (top speed +15 %), Heavy-duty sheaves (wear −25 %), and for detachables Weather covers and Heated seats (comfort +10, needs covers). Each costs a share of the lift's line price. **Replace** swaps the lift for a larger variant or a higher tier on the same stations, priced as the new line minus 20 % salvage for the old one; it keeps the lift's id, name and slope connections and drops its upgrades. Both close the lift for **works** of a few game days: the queue closes, the lift empties and stops, and it reopens inside opening hours when the work is done. See [lifts.md](lifts.md) §8.

## 7. Pistes & Terrain

- **Pistes** are drawn by the player between lift exits and lift entrances or the village. See [slopes.md](slopes.md) for terrain, difficulty, zones and the slope creator.
- Difficulty comes from slope steepness: **green / blue / red / black** (plus off-piste and freeride zones later). A lift station's levelling never reaches over a built slope, so it never changes a slope's difficulty.
- Pistes need **grooming** (snow groomers) and **snowmaking** (snow cannons) to stay in good condition.
- Optional terrain features later: snow parks, cross-country trails, sledging runs, kids' areas.
- Balance matters: a resort needs a good mix of difficulty levels for its guests.
- Pistes must connect in a logical skill pattern (a green piste should not run into a red one). See [simulator.md](simulator.md) for how visitors are routed by skill and how the game warns about dead ends and difficulty traps.

## 8. Buildings & Services

Buildings are unlocked through research and progression:

| Category | Examples |
|---|---|
| Accommodation | Apartments, chalets, hotels (1–5 stars), hostels |
| Food & drink | Snack bars, mountain huts, restaurants, après-ski bars |
| Services | Ski rental, ski school, lift pass office, first aid, lockers |
| Infrastructure | Parking, roads, bus stops, snow groomer garage, snowmaking reservoir |
| Leisure | Shops, spa/wellness, ice rink, events |

Buildings can go in the villages and, for some types, on the mountain (huts and restaurants at lift stations, for example). See [accomodations.md](accomodations.md) for accommodation types, services and the star rating.

**Food and drink.** 25 designs in three tabs of the Food & drink build menu: 10 valley restaurants (Pizzeria, Bierstube, Schnitzel Paradise and more), 10 valley bars and clubs, and 5 mountain venues. Valley designs stand in the valley on a plinth (up to 5° and 1.5 m drop) and open 16:30–21:00, when the first visitors come off the mountain. Bars and clubs make visitors stay longer and spend more: the more bars near their accommodation, the more evenings out and the more stops per evening. Mountain venues (Alpine hut, Panorama restaurant, Mountain lodge) stand anywhere with a terrace on braced poles (up to 35° and 15 m drop) and serve lunch until 16:00. The two large slopeside venues, the Mountain Party Alm and the Snow Lounge, may only stand next to a slope that runs all the way to the valley. They are restaurants by day; from 16:00 to 19:00 their wrap-around terrace becomes an outdoor disco with a DJ and disco lights, skiers stop to party, and the last guests ski down by 19:00. Upkeep is low; each visit pays the design's spend into the Food & drink income line. See [food-and-drink.md](food-and-drink.md) for the designs, prices, hours and limits.

**Ski rental and shops.** Four retail designs: the Ski rental (16 × 12 m) and Sports shop (14 × 10 m) stand in the valley, the Slope-side rental (10 × 8 m) and Slope-side shop (8 × 6 m) anywhere, with the service building placement rules. Beginners who need gear rent it before their first lift at the nearest rental (90 or 45 visitors per game hour) for one price per ski day; some visitors visit the nearest shop after skiing (20 or 8 shoppers at once). A rental near the ski school or ski garden raises Services for beginners and novices. Rental and shop income are their own income categories. See [financial.md](financial.md) for prices and the [ski-rental](../openspec/changes/game-play-ski-rental-and-shop/specs/ski-rental/spec.md) and [sports-shop](../openspec/changes/game-play-ski-rental-and-shop/specs/sports-shop/spec.md) specs.

**Ski school.** The ski school comes as two items in the Services build menu:

| Item | Size | Placement | Notes |
|---|---|---|---|
| Ski garden | 40 × 20 m, netted, entrance at the bottom | On slopes up to 30 % (about 16.7°); it follows the terrain, no flattening | 30 m conveyor (magic carpet) along one long side, ski-through boards |
| Ski school | 16 × 10 m, 2 storeys | Up to 10° and 2 m relief, like apartments | Locked until the resort has a ski garden; 3 to 10 instructors, hired one at a time |

Instructors wear a bright orange suit with a white waist stripe and a white back panel, and stand in the ski garden nearest to their school. Staff uniforms (orange instructors, red mechanics and workers, white medics with a red cross on the back) are in [look-and-feel.md](look-and-feel.md) §7.1.

**Lessons (game-play-ski-school-lessons).** Every visitor has 0–100 skill points that set their level. Beginners and some Novices want a lesson: a kids or adult group (up to 8 pupils per instructor) or a private lesson, more often private with a bigger budget. On a morning they walk to the nearest ski school and book the next session (10:00–12:30 or 13:30–15:30) if the price is within the lesson's value (Tl 50 / 60 / 180) times their tolerance and an instructor is free; otherwise they are turned away for the day and remember why. Groups below 10 points stay in the ski garden; others ride the nearest lift with an easy enough way down and ski it together at the slowest pupil's pace, the instructor in front. A session gives 4 points (7 private) and a good thought; from 40 points there are no more lessons. One price per lesson type for every school (default Tl 45 / 55 / 160, step Tl 5); instructors cost Tl 190 per season day each. The ski school panel hires and dismisses instructors, sets the prices and shows today's sessions, pupils, refusals and income; many refusals for price or for lack of instructors raise a warning.

Specs: [ski-school-catalogue](../openspec/changes/assets-ski-school/specs/ski-school-catalogue/spec.md), [ski-school-placement](../openspec/changes/assets-ski-school/specs/ski-school-placement/spec.md), [ski-school-models](../openspec/changes/assets-ski-school/specs/ski-school-models/spec.md), [ski-school-instructors](../openspec/changes/assets-ski-school/specs/ski-school-instructors/spec.md), [ski-school-build-tool](../openspec/changes/assets-ski-school/specs/ski-school-build-tool/spec.md).

## 9. Guests (Skiers)

- Guests are simulated agents with a **skill level** (beginner → expert), **budget** and **preferences**.
- They arrive in the village, stay in accommodation, buy passes, ride lifts, ski pistes that match their ability, eat and relax.
- **Guest satisfaction** depends on queue times, piste quality and variety, prices, food and lodging, and snow conditions.
- Satisfaction drives **resort reputation**, which drives how many (and which) guests arrive.
- See [visitors.md](visitors.md) for the visitor profile, the daily visitor generator, stay guests and day visitors.
- See [resort-value.md](resort-value.md) for how visitors value the resort (factors, segments, stars, reasons) and how reputation follows that value.

## 10. Economy

**Income**

- Lift passes (day / week / season; the player sets prices)
- Accommodation
- Food & drink, rentals, ski school, shops

**Expenses**

- Construction
- Upkeep and staff for lifts and buildings
- Grooming and snowmaking
- Research

The player can see income, expenses and trends in a simple finance panel. See [financial.md](financial.md) for the game currency (Taler), costs, staff, income and how visitors judge value for money.

## 11. Research & Progression

- **Research tree** with five branches, in this order: *Lifts*, *Pistes & Snow*, *Hospitality*, *Infrastructure* and *Operations*. The whole tree (start set, nodes, costs, prerequisites, unlocks and effects) is one data file, [research-tree.json](../game/Assets/Mogul/Content/Resources/Research/research-tree.json), checked by a test; the rules are in the `research-tree` and `research-projects` specs.
  - **Start set** (available in a new game): Button lift, T-bar, Double chairlift, the four Regular apartments, Regular restaurant (Gasthof zur Post), Burger Shack, Village Pub, Schnapps Hütte, Maintenance garage, Rescue station, Medical centre, ski garden, ski school and parking lot. Everything else is locked until a node that unlocks it is invented.
  - **Lifts:** Triple chair → Quad chair → Detachable Quad → Detachable Six → Detachable Eight; Gondola (after the Detachable Six) → Cable car.
  - **Pistes & Snow:** grooming basics → winch groomer, snowmaking → terrain park → night lighting.
  - **Hospitality:** Luxury apartments; Village dining → Après-ski → Après-ski dancing; Mountain huts → Mountain restaurants; Hotels; Luxury hotels (needs Hotels and Luxury apartments) → Spa & wellness.
  - **Infrastructure:** ski shuttle bus → road extension → village connection lift (also needs the Gondola).
  - **Lift upgrades** (Lifts branch): Extra carriers (no prerequisite), Weather covers (after the Detachable Quad) → Heated seats.
  - **Operations:** Lift maintenance (lift wear −10 %) → Staff training (mechanic work time −20 %), Stronger drive and Heavy-duty sheaves (both after Lift maintenance); faster ticket gates. Upgrade effects multiply and follow only from what is invented.
  - Nodes for features that are not in the game yet are **planned**: they are never listed and can't be researched; the change that adds each feature fills in its node. A node can be switched on when it is not planned and all its prerequisites are invented.
  - Costs are in months at the Medium budget (50 RP a month) and follow each node's **size**: *Small* 0.5 month (25 RP: upgrades, efficiency boosts and small building groups), *Medium* 1 month (50 RP), *Large* 2 months (100 RP), all from one size table in the tree file; *Major* nodes carry their own cost, and every node that unlocks a lift type is Major (Quad chair 3 months up to Cable car 12 months). The Triple chairlift (the Lifts root) costs 60 RP and is the cheapest lift node (the cheapest Major node); Small and Medium projects may cost less, so at Medium a Small project finishes in about two weeks. A save whose project already holds its (lowered) cost invents it at load, its extra points held as unassigned points.
  - The tree is **not shown** to the player, to keep the surprise of what comes next: it stays in the data file and decides availability through prerequisites. The Research panel lists only the **available** projects (every prerequisite invented), in catalogue order, each with its name, a short description, what it unlocks, a progress bar and percentage, its estimated finish date ("Switched off" or "No estimate" otherwise) and an on/off switch. When an invention makes projects available, one Info notification "New research available: <names>" offers Open Research; a newly available project starts switched off.
  - Every save loads with every node whose items it already built counted as invented, and ids of nodes that no longer exist (such as the old T-bar node) are ignored.
- Research costs money (and possibly time) and unlocks new lift types, buildings, upgrades and efficiencies.
- **Research budget:** the player sets a monthly budget in the Research panel (Resort menu ▸ Research) with the presets None, Low, Medium and High (Tl 0, 20,000, 50,000 and 120,000 per month). A new game starts at None. The budget is paid in daily instalments at each day change (the budget ÷ the days in the month, the rounding remainder on the last day), booked as a Research expense ([financial.md](financial.md) §4). Research never puts the resort into debt: when the balance can't pay the instalment, nothing is paid, research pauses with one warning, and it resumes by itself.
- **Research points:** every Tl 1,000 paid gives 1 research point (RP). Any number of available projects can be **switched on**; at each day change the day's points, plus any points held while nothing was switched on, are split **evenly** over the switched-on projects. Switching a project off keeps its points. A finished project is **invented**: its item unlocks at once, an Info notification offers Show in build menu, and its extra points are split over the other switched-on projects (with none left they are held until the next day change). With nothing switched on the points are saved, the status reads Idle (no project) and the panel says "No research selected: points are being saved". The estimated finish date follows the even split, including the share a project gets once others finish.
- **Locks:** an item that isn't invented yet stays visible in the build menu with a lock, "Requires research: <project>" and an Open Research button. The first lift invention is the **Triple chairlift** (project *Triple chairlift*, branch *Lifts*, 60 RP: about five weeks at Medium). The Button lift, the T-bar and the Double chairlift are available from the start; gondolas and cable cars are real research nodes after the Detachable Six.
- **Area unlocks**: new parts of the mountain open as the player reaches milestones (reputation, guest count, number of lifts) or buys land and permits.
  - The **Land panel** explains each requirement in plain words: tapping a row shows what counts and how to raise it, with a button to the Build menu or Statistics, and the text under Buy land names what is still missing.
- **Progression arc:**
  1. Bunny hill at the village base
  2. Lower mountain
  3. Mid-mountain and the first peak
  4. Full mountain
  5. Connections to other villages on the same mountain
  6. Connections to neighbouring mountains, forming one large linked ski area

## 12. Seasons, Time & Weather

- Time runs in days within a **winter season** (1 November – 30 April). Between seasons there is a summary and an off-season build phase. See [seasons.md](seasons.md) for the calendar, daylight and season phases.
- **Weather** (snowfall, sun, storms, wind, temperature) affects snow quality, guest numbers and lift operations. Strong wind can close exposed lifts. See [weather.md](weather.md) for the weather service, snow conditions and skiing conditions.
- Later option: summer season with hiking, mountain biking and summer lift operation.

## 13. Win Conditions & Goals

- Mogul is mainly a **sandbox with goals**. There is no hard end.
- Milestones and objectives guide the player: "Reach 1,000 daily skiers", "Connect to the neighbouring village", "Build a gondola to the summit". The milestones, their rewards and the Goals panel are described in [milestones.md](milestones.md).
- **Achievements** are feats the player keeps across every game (first lift, a gondola, 10,000 visitors in a season, a profitable season, …), shown on the main menu and raised as a notification when unlocked. Sandbox games and debug cheats do not count. The catalogue, metrics, eligibility, profile file and platform hook are described in [achievements.md](achievements.md).
- The long-term goal is to develop the **whole region** into one large, connected ski resort.

### Game modes and difficulty

The New game screen starts with a **mode** step, then the setup (map, resort name, difficulty) or the scenario list. The mode, difficulty and scenario state are saved with the game ([engine.md](engine.md) §7) and fixed for the whole game.

- **Career** (the default): the sandbox with goals above, on a chosen difficulty.
- **Scenario**: a finite challenge with a start state, goals and a deadline that is won or lost (below).
- **Sandbox**: unlimited money (every booking still recorded, the balance never moves), every feature available, every research project invented and every area unlocked, no debt rules or loans, no achievements. Visitors, reputation, weather and wear run as in Career on Normal.

**Difficulty** is five values, each Easy, Normal or Hard (presets Easy, Normal, Hard, or Custom to mix them), applied as multipliers on top of the balance file. Normal changes nothing. The table lives in `Content/Resources/Game/difficulty.json`:

| Value | Easy | Normal | Hard |
|---|---|---|---|
| Starting money | × 1.5 | × 1 | × 0.6 |
| Construction prices | × 0.8 | × 1 | × 1.25 |
| Visitor demand | × 1.2 | × 1 | × 0.85 |
| Weather harshness (snowfall, temperature, wind) | × 1.15, −0.5 °C, × 0.85 | unchanged | × 0.85, +1 °C, × 1.2 |
| Lift breakdown rate | × 0.5 | × 1 | × 1.5 |

### Scenarios

Scenarios are data: `Content/Resources/Game/scenarios.json` lists each scenario's id, name, description, map, difficulty, start state (the map's empty start or a committed start save in `Content/Scenarios/`), goals and deadline; a catalogue test checks it. Goals use the milestone metrics plus **balance** and **reputation**, are evaluated at the same moments as milestones (nightly and after builds) and are not latched: the scenario is **won** at the first evaluation where every goal is met at once, on or before the deadline, and **lost** at the day change after the deadline or when the resort goes into administration. The game then pauses on a win or lose screen: a win offers Keep playing (no deadline from then on), Try again and Main menu; a loss Try again and Main menu, and a lost save reopens on the lose screen. In a scenario the Goals panel shows the scenario's goals and days left above the milestones. The game ships two:

- **Rescue a failing resort**: base map, Normal; a prebuilt resort in debt (−Tl 40,000) with a reputation of 32; reach reputation 50 and a balance of at least Tl 0 by 30 April 2028 (the end of the second season).
- **Five thousand skiers**: base map, Normal; an empty start; reach 5,000 daily visitors by 30 April 2029 (the end of the third season).

## 14. Camera & UI

- Free 3D camera: orbit, pan, zoom and tilt, with touch-friendly equivalents (see §2).
- **Build menu** in a bottom or side bar with large, tappable icons.
- **Selection model**: tap/click an object to open its details panel (stats, upgrades, demolish).
- **Overlays** you can toggle with buttons (not hover): slope steepness, snow depth, guest density, queue times, locked areas. One is on at a time, each with a legend; see the [map-overlays spec](../openspec/specs/map-overlays/spec.md).
- Notifications for important events (lift breakdown, weather warning, milestone reached). They gather in the **notification pill** in the top bar, which fills the space between the money and Goals pills and the Resort pill. The pill is hidden until the first notification of the session, then grows in from its centre and stays. Normally it shows the unread count ("No new notifications", "1 Unread notification", "3 Unread notifications"). A new notification **takes over** the pill for 10 seconds of real time (also while paused): snow fill with brand text, its severity icon, its title cut off with an ellipsis and an **OK** button that marks it read. The latest notification always wins; one that is pushed off or times out stays unread. The handle at the pill's centre pulls down the **notification drawer**: the 25 latest notifications of the session, newest first, unread ones marked with a dot and a bold title, with Mark all read and Close. A row opens the notification's details (severity with a label, title, message, game time, Show me and an action such as Show in build menu where present, and Back). Tapping the takeover title opens its details directly. The history is not saved.
- **Resort pill and menu**: a Resort pill in the top-right group of the HUD (left of the weather pill) opens a drop-down Resort menu by tap or click, never on hover. Its first entry, **Settings**, opens the Resort settings panel where the player names the resort; the save file name (`<slug>.mgl`) is previewed live. Later entries (Save, Finances, …) plug into the same menu. Only one top popup (Resort menu, notification drawer, build row) is open at a time.

## 15. MVP Scope (First Playable)

1. One mountain with one village and simple terrain
2. Touch-compatible camera controls
3. Drag lift building flow: base station → poles → end station
4. Simple piste drawing
5. Basic skier simulation (arrive, ride, ski down, leave)
6. Money: lift pass income and lift upkeep
7. Tutorial for the first lift
8. One area unlock and one research item (for example the Triple chairlift)

## 16. Open Questions

- ~~Engine / technology choice~~ Decided: Unity 6.6. See [engine.md](engine.md).
- ~~Art style~~ Decided: grounded realism with a soft edge, believable but performance-first: real shapes, materials and proportions with a tidy finish, never cartoon and never hyper-real. See the [design system](../design-system/mogul-design.md) and [look-and-feel.md](look-and-feel.md) (the detail standard and recipe for every 3D element).
- ~~Terrain: hand-crafted mountains, procedurally generated, or based on real elevation data?~~ Decided: procedurally generated once, from a fixed seed, by an editor tool; the output is committed and every map ships like that (the base map: valley 1,200 m, treeline 2,200 m, summit 2,800 m). See [slopes.md](slopes.md) §2 and [engine.md](engine.md) §7.
- ~~Fixed map or multiple maps/scenarios?~~ Decided: multiple maps. A map catalogue ships three mountain ranges (Mogul Valley, Pinewood Hills, Glacier Crown) with their own altitude profile and climate preset, chosen on the New game screen (§3).
- ~~Scenarios~~ Decided: Career, Scenario and Sandbox modes with five-value difficulty; scenarios are catalogue data with a start state, goals and a deadline, won or lost; two ship (*Rescue a failing resort*, *Five thousand skiers*). See §13. Their targets may still be tuned with the starter-resort simulation.
- ~~Save system~~ Decided: one compressed, versioned `<slug>.mgl` per resort in the player's data folder, with a `.bak` of the previous save; saved from Resort ▸ Save, on Home ▸ Main menu and quit, and every 5 minutes; Continue loads the newest. See [engine.md](engine.md) §7 (Saving) and §12 (Versioning).
- Cloud saves (Steam Cloud or similar): still open. The single-file format with its header is ready for it.
- Monetisation model (premium, demo, etc.).
