# Visitors

> Who comes to the resort, how the game creates them, and how they decide each day whether to ski, stay in, or come at all.
> Builds on [seasons.md](seasons.md) (calendar, phases, lift hours), [weather.md](weather.md) (weather, snow and piste conditions) and §9 of the [game plan](game-plan.md).

## 1. Overview

A **visitor** is one person who visits the resort. Every skier on the slopes, every guest in a hotel and every family eating at a mountain hut is a visitor.

There are two kinds of visitor:

| Kind | Who | Arrives | Main driver |
| --- | --- | --- | --- |
| **Stay guests** | People staying in the resort's accommodation for several nights | On their arrival day, booked in advance | Accommodation, season phase, reputation, prices |
| **Day visitors** | People from the surrounding region who come for one day and drive or travel home in the evening | Each morning, decided the evening before or that morning | Forecast and conditions, weekend, season phase, reputation |

The **visitor generator** creates both kinds. It runs every day:

1. **Bookings:** new stay guests are created when they book, days or weeks before they arrive (§5).
2. **Morning:** the generator decides how many day visitors come today and creates them (§6).
3. **During the day:** all visitors in the resort decide what to do hour by hour, based on the weather and their own state (§7).
4. **Evening:** day visitors leave, stay guests return to their accommodation, and everyone's satisfaction for the day is recorded (§8).

## 2. The visitor profile

Each visitor is a record with these fields. Some are fixed for the visit and some change during it.

### Who they are (fixed)

| Field | Values | Notes |
| --- | --- | --- |
| `id` | Unique number | Stable for the save game |
| `name` | First name and surname initial, e.g. "Lena K." | **Now in the game:** 40 first names per sex and a surname initial, taken from the visitor's seed (not stored), shown in the details panel. Names make visitors feel like real people. |
| `age` | 2–85 | Drawn per group (§3) |
| `sex` | Female, male | Picks the body model and name list. Neither changes behaviour. |
| `origin` | Local (< 30 min), regional (< 2 h), national, international | Decides day visitor or stay guest, and how far they plan ahead |
| `group` | Group id and role (parent, child, partner, friend, solo) | Most visitors come in groups (§3) |
| `returning` | Number of earlier visits | Returning visitors know the resort and expect what they liked last time |

### What they do (fixed for the visit, skill can grow)

| Field | Values | Notes |
| --- | --- | --- |
| `sport` | Ski, snowboard, none | "None" means a non-skiing companion: walking, sledging, spa, restaurants |
| `skill` | 0–100 points, shown as a level | Drawn in the level's band on arrival (game-play-ski-school-lessons). A lesson session adds 4 points (7 for a private lesson), so a visitor can move up a level during the stay. |
| `equipment` | Own or rental | Rental visitors pay the rental shop every day |
| `pass` | Day, multi-day, season, none | Season-pass holders are mostly locals |
| `ski school` | None, kids group, adult group, private | Drawn on arrival: every Beginner below 40 points and 40 % of Novices want lessons (children the kids group); the private share is 5 % (economy), 15 % (standard) or 40 % (premium, luxury) |

| Level | Skill | Pistes they choose | Pistes they can handle | Typical share |
| --- | --- | --- | --- | --- |
| Beginner | 0–19 | Nursery slope, drag lift | Green | 10% |
| Novice | 20–39 | Green, easy blue | Blue | 20% |
| Intermediate | 40–64 | Blue, easy red | Red | 40% |
| Advanced | 65–84 | Red, black | Black | 22% |
| Expert | 85–100 | Black, ungroomed, off-piste | Everything | 8% |

**Lessons as built.** A visitor who wants a lesson walks to the nearest ski school before skiing and books the next session with a free instructor: morning 10:00–12:30 or afternoon 13:30–15:30. They refuse when the price is above the lesson's value (kids group Tl 50, adult group Tl 60, private Tl 180) times their tolerance, or are turned away when every instructor is busy; either way they ski on without a lesson that day and lose a little mood ("Lessons are too expensive." or "The ski school was full."). A group of up to 8 pupils of one type (private: one) waits at the school, walks to the nearest ski garden and does laps there while its slowest pupil has fewer than 10 points; otherwise it rides the nearest lift with a way down no harder than the pupils can handle and skis it together, at the slowest pupil's pace, following the instructor. At the session's end each pupil gains 4 points (7 private), thinks "Learned a lot at ski school." and goes on with their day. From 40 points a visitor takes no more lessons. Lessons are saved (format 26); an older save gives each visitor the middle of their level's band.

A visitor who ends up on a piste above their level (for example after a lift took them to the wrong place) skis slowly, falls more and loses satisfaction.

### What they want (fixed)

| Field | Values | Notes |
| --- | --- | --- |
| `budget` | Economy, standard, premium, luxury | How much they spend per day, and which accommodation they book |
| `preferences` | Weights for: groomed pistes, powder, moguls, snow park, long runs, scenery, food, après-ski, quiet | Two or three strong preferences per visitor, the rest neutral |
| `patience` | 0–100 | How long a queue they accept before getting annoyed (§8) |
| `cold tolerance` | 0–100 | How cold it can feel before they head indoors |
| `motivation` | 0–100 | How keen they are to get out whatever the weather. Stay guests start higher than day visitors (§7). |
| `early bird` | First lift, normal, late start | When they like to start the day |

### How they are now (changes during the day)

| Field | Range | Changes with |
| --- | --- | --- |
| `energy` | 0–100 | Falls with skiing (faster for beginners and on hard snow), recovers with breaks and a night's sleep |
| `hunger` | 0–100 | Rises through the day; a meal resets it |
| `warmth` | 0–100 | Falls in cold, wind and wet; recovers indoors |
| `comfort` | 0–100 | **Now in the game** (game-play-guest-amenities): 100 when going out, falls 9–15 points per game hour (seeded per visitor) only while out between lift opening and the way home, never at home or inside a venue. A visit to a toilet block or a venue's toilets sets it back to 100; at 0 the ski day ends as at 16:00. Saved. |
| `mood` | 0–100 | Reacts to everything that happens: good runs, queues, falls, weather, prices. **Now in the game** for the events in §8 (starts at 65 for stay guests, 60 for day visitors). |
| `activity` | Current action | In accommodation, walking, queueing, riding, skiing, eating, in ski school, après-ski, leaving |
| `location` | Position in the world | Updated by the agent simulation |
| `spent today` | € | Pass, rental, food, lessons, shops. **Now in the game:** nights and passes split equally over a group's members, rental and shop purchases to the visitor who paid; today's counter starts over at the 21:00 night step, the stay total is kept. |
| `thoughts` | Last few events | Short lines for the details panel, e.g. "Waited 20 minutes at Dorfbahn." **Now in the game:** the five latest, saved. |
| `patience` | 0–100 | **Now in the game:** 20–90 from the visitor's seed (+10 when travelling alone, at most 100). The wait a visitor accepts in a lift queue is 5 + 0.15 × patience minutes, so 5–20 minutes. |
| `budget` | Economy, standard, premium, luxury | **Now in the game**, per group: a stay group draws it from its accommodation's budget mix (§5), day visitors are standard. |

### What they look like (fixed)

| Field | Values |
| --- | --- |
| `height` and `build` | From age and sex, with variation |
| `colour set` | Jacket, trousers, helmet or hat, accent (gloves and backpack), skis or board. See below. |
| `outfit style` | Two-piece, one-piece suit (mostly children and some retro fans), baggy (mostly snowboarders), rental (matching ski-school or rental colours) |

**Colour sets** are picked from a small number of palettes, so groups and ages look believable:

| Palette | Used by | Example colours |
| --- | --- | --- |
| Classic | Adults, often older visitors | Navy, black, red, white, grey |
| Bright | Young adults and teenagers | Lemon yellow, turquoise, pink, orange, lime |
| Earth | Snowboarders, freeriders | Olive, sand, rust, brown, black |
| Kids | Children | Bright primaries, patterns; helmets always |
| Rental | Visitors with rental clothing | Uniform resort colours: rental blue jacket, slate trousers |

**Staff are not visitors and do not use these palettes.** They share the visitor figure and rig but wear fixed uniforms, so the player spots them in any crowd; only their skin and hair vary ([look-and-feel](look-and-feel.md) §7.1 and §8.8, [design system](../design-system/mogul-design.md#uniform-colours)):

| Staff | Uniform |
| --- | --- |
| Ski instructors | Bright orange two-piece suit with a white waist stripe and a white panel across the back for the school's name; white helmet with goggles |
| Mechanics and other workers | Bright red one-piece work suit with silver reflective bands on chest, arms and shins, a black belt with a tool pouch, black beanie |
| Medical staff (ski patrol, rescuers, medical centre) | White ski suit with a large red cross on the back of the jacket; red helmet, mittens and skis |

Orange is reserved for instructors and red for workers. A visitor may wear an orange or red jacket, but never a full uniform, because a visitor's trousers are never the jacket colour.

Ski school instructors are staff, not visitors. Each ski school has 3 to 10 of them, and they stand in the ski garden nearest to their school: a 40 × 20 m netted area with a 30 m conveyor, on slopes up to 30 %. See the [ski-school-instructors](../openspec/specs/ski-school-instructors/spec.md) and [ski-school-models](../openspec/specs/ski-school-models/spec.md) specs and [game plan §8](game-plan.md#8-buildings--services).

Rules:

- Jackets are usually bright or strongly coloured, so skiers stay easy to follow on white snow (see art direction in the [design system](../design-system/mogul-design.md)).
- About 1 in 5 families match: children in the same colours, or parents with the same jacket.
- Helmets: almost all children and most adults wear one. Older visitors sometimes wear a hat.
- Colours are stored as small indices into a shared palette texture, not as separate materials, so thousands of visitors stay cheap to render.

#### Visitor characters

Adult visitors are drawn from **20 base characters**: per sex 7 skiers and 3 snowboarders. Each has a fixed id (`visitor.{sex}.{sport}.{nn}`, e.g. `visitor.female.snowboard.02`, stable for saves), an outfit style (two-piece, one-piece or baggy; most snowboarders baggy, at least one one-piece suit per sex) and headwear (helmet, beanie, cap or hood). No two characters of one sex share both style and headwear. Children are not part of this set yet.

Every character has the same **seven colour regions**: jacket, trousers, headwear, accent (gloves and backpack), equipment (skis or board), skin and hair. A look holds one palette swatch index per region plus a height scale of 0.94–1.06. Goggles, boots, bindings and poles have fixed colours.

**How they look.** The 20 characters are built at the level of [look-and-feel](look-and-feel.md) §7.1 (game-art-detail-visitors, December 2026): real winter clothing in separate shapes, so the colours land on recognisable parts. A jacket wider than the body with a stand-up collar, a shoulder yoke in the accent colour, a zip and pocket flaps (some designs in quilted down); trousers that bunch over the ski boots (baggy for most snowboarders); accent-coloured mittens with a thumb; ski boots with buckles; a helmet with goggles, a beanie with a turn-up and bobble, a cap or an open hood; hair, beards, sunglasses or a backpack per design; shaped skis with bindings, poles with grips and baskets, and boards with highbacks and straps. Faces get no modelled features. The design of each character (cut, headwear, hair, extras) and the measures are in look-and-feel §8.8; the colours still come from the look, so the same design never looks the same twice. Reference: [one design in eight random looks](look-and-feel/visitors_variety.png), [a crowd from the closest game camera](look-and-feel/visitors_crowd_40m_x4.png). Equipment, helmets and lenses are glossy and the fabric matte, from a gloss value per vertex in the one shared visitor material. With gear a character has at most 3,000 / 900 / 250 triangles at LOD0 / LOD1 / LOD2 (now 2,384–2,968 / 711–871 / 96–136); LOD0 is drawn below 40 m, LOD1 below 120 m, LOD2 below 600 m, and beyond that a visitor is a **card**: one shared two-triangle quad facing the camera, in the jacket colour and scaled to the visitor's height, without gear or shadow (LOD2 casts no shadow either). Review pictures of the built figures, next to the figures they replaced in the same colours and poses: `art/blender/characters/visitors/review/` (`build_visitors.py`, `animate_visitors.py`, `export_visitors.py`, `review_visitors.py` in that folder rebuild them).

The look is made from sex, sport, a rental flag and a seed, with its own seeded generator so the same inputs give the same look everywhere:

| Step | Rule |
| --- | --- |
| Character | Uniform among the characters of that sex and sport |
| Palette | Rental clothing → Rental. Snowboarders: Earth 45 %, Bright 35 %, Classic 20 %. Skiers: Classic 45 %, Bright 40 %, Earth 15 % |
| Jacket | From the palette's bright or strong colours, never white |
| Trousers | From the palette, never the jacket colour |
| Headwear, accent | Half from the palette, half from Classic neutrals (black, grey, white) |
| Equipment | Bright or Classic |
| Skin, hair | Uniform from 6 skin tones and 6 hair colours |

The Kids palette waits for child characters. See the [visitor-character-catalogue](../openspec/specs/visitor-character-catalogue/spec.md), [visitor-character-models](../openspec/specs/visitor-character-models/spec.md) and [visitor-character-animation](../openspec/specs/visitor-character-animation/spec.md) specs.

## 3. Groups

Most visitors come with others. The generator always creates a **group** first and then its members.

| Group | Share of groups | Members | Behaviour |
| --- | --- | --- | --- |
| **Family** | 35% | 1–2 adults (30–55) and 1–3 children (3–16) | Starts later, takes long lunches. Young children go to ski school in the morning. Parents split by skill and meet again for lunch. |
| **Couple** | 25% | 2 adults, any age from 20 | Ski together, usually at the level of the weaker skier. |
| **Friends** | 25% | 3–8 adults, often 18–40 | Ski together in sub-groups by level. More après-ski and nightlife. Snowboard share is high. |
| **Solo** | 10% | 1 adult | Keen skiers and locals. Often first lift, few breaks. |
| **Club or school group** | 5% (later than MVP) | 10–40 with 1–4 leaders | Arrive by coach, book group lessons, eat at set times. |

Group members share a lot: the same origin, budget, accommodation, arrival and departure. Members do not share skill, sport or energy, which is why groups split up during the day and meet again at set times (lunch, end of day).

### Age and sport

The generator draws ages from the group type. Across all visitors, the shares come out at roughly:

| Age | Share | Snowboard share among skiers and boarders | Notes |
| --- | --- | --- | --- |
| 2–5 | 3% | 0% | Mostly ski kindergarten or not skiing |
| 6–12 | 12% | 15% | Mostly in families, many in ski school |
| 13–17 | 9% | 40% | Teenagers, mostly with families or school groups |
| 18–29 | 20% | 40% | Friends groups and couples |
| 30–44 | 25% | 20% | Families and couples |
| 45–59 | 20% | 7% | Families, couples, solo |
| 60+ | 11% | 2% | Couples, more often in quieter weeks such as January and March |

About 6% of visitors are non-skiers. Most are adults travelling with a family or partner, or very young children.

Skill depends on age and origin. Locals and returning visitors are more skilled on average. Children and visitors from far away are more often beginners.

## 4. How many visitors?

The total number of visitors on a day is the sum of stay guests in the resort and today's day visitors. Both are driven by the same base factors, and then they differ in how they react to weather.

| Factor | Stay guests | Day visitors |
| --- | --- | --- |
| Season phase demand ([seasons.md](seasons.md) §6) | Yes, at booking time | Yes, on the day |
| Weekend and holidays | Saturday change-over, holiday weeks | Strong: weekends roughly +40% to +100% |
| Reputation (game plan §9) | Yes | Yes |
| Prices (passes, accommodation) | Yes | Yes (pass price only) |
| Accommodation capacity | Hard limit | No |
| Access capacity (parking, road, bus or train) | No | Hard limit |
| Forecast and conditions | Weak (only the snow situation in the weeks before arrival) | **Strong** (§6) |

## 5. Stay guests

### What the game does now

There are no advance bookings yet. Each morning at 06:00, while the player has the resort **open to the public**, the generator decides who arrives **today**. It runs at most once a day, and a closed resort gets no new arrivals (guests already there finish their stay):

- **Who comes:** for each apartment and hotel, in id order, `floor(free beds × 0.24 × season phase demand × reputation factor × weekday factor + r)` candidates (the arrival share, `ArrivalShare` in the visitor settings; doubled from 0.12 for #132 and kept by the starter resort balance pass, game-economy-early-game-balance), with `r` uniform in [0, 1). Saturday arrivals count ×2.5. Candidates form groups of 1–4 (15 / 35 / 20 / 30%) that fit the free beds on every night of the stay.
- **Length of stay:** 3 to 14 days, `3 + round(11 × Beta(a, b))` with `a = 1 + 3 × reputation/100` and `b = 1 + 3 × (1 − reputation/100)`. A better reputation makes longer stays more likely: the mean is about 6 days at reputation 10 and about 11 at reputation 90.
- **Price:** each group has a tolerance between 0.85 and 1.25 and accepts when the nightly price is at most the nightly value × the reputation factor × its tolerance ([financial.md](financial.md) §7 is the fuller model for later). A group that refuses does not come, and three refusals in 7 days at one place raise a Warning.
- **Arrival:** the same day, between 10:00 and 20:00. Guests appear inside their accommodation and pay the nightly price × guests × nights, and each buys the cheapest set of 1-, 3-, 5- and 7-day passes covering exactly the stay (pass prices: [financial.md](financial.md) §12).
- **Departure:** at 07:00 on the day after the last day of the stay, before lifts open. The beds are free again.
- **Opening day:** nobody comes before the player opens the resort with the Open to public switch ([seasons.md](seasons.md) §6); the first open day of a season is its opening day. An open resort without a ski loop and an apartment, hotel or parking lot gets nobody only because these rules give nobody. When the resort opens during the day and no run was made yet that day, the day's arrivals are drawn at that moment instead of the next 06:00: stay guests arrive between the opening moment and 20:00, day visitors only when it opens before 10:00 and there is a parking lot. Opening at or after 20:00 leaves the first arrivals to the next morning. After the first opening of a season, the first group to arrive raises one Info notification that the resort is open (reopening later in the season raises none), with Show me at its accommodation (or parking lot).
- **First-week guarantee:** on each open day of the first 7 days from the opening day (days closed in that week are not made up), when the day's run created no stay-guest group, one extra group is drawn for the apartment or hotel with the most free beds. It follows the normal rules for group size, stay length and price: guests who refuse the price do not come, and the refusal counts like any other. See the [resort-opening](../openspec/changes/game-play-open-to-public/specs/resort-opening/spec.md) spec.
- **New-resort boost:** in the first season of the game (1 November 2026 to 30 April 2027), the number of stay-guest candidates and day visitors per day is multiplied by a new-resort factor on top of the season phase, the reputation factor and the day of the week. It is 3.0 on 1 November 2026 and falls linearly to 1.0 on 30 April 2027 (about 2.0 at the end of January); from the second season on it is 1.0. It is a tuning value (`NewResortBoostStart`). The price check still uses the real reputation, so overpricing is refused as often as without it. See the [visitor-arrivals](../openspec/changes/game-play-first-season-demand/specs/visitor-arrivals/spec.md) spec.

### Later, with advance bookings

Stay guests will be created when they **book**, not when they arrive. Each day, the generator will create bookings for future dates:

- **Lead time:** most bookings are made 2 to 12 weeks ahead. Christmas, February holidays and Easter fill up earliest. Last-minute bookings (within a week) are common in January and March.
- **Length of stay:**

| Stay | Share | Arrival |
| --- | --- | --- |
| Week (7 nights) | 55% | Saturday (change-over day) |
| Short break (3–4 nights) | 25% | Any day, often Thursday or Sunday |
| Weekend (2 nights) | 15% | Friday |
| Long stay (10–14 nights) | 5% | Saturday |

- **Accommodation:** each booking picks accommodation that matches its budget and group size and has room on every night of the stay. If nothing fits, the booking is lost. The finance panel can show this as "missed bookings", which tells the player to build more accommodation.
- **Snow situation:** when the snow is bad in the weeks before (a mild season, a thin base, many pistes closed), fewer people book and some cancel, mostly short breaks. Week guests have usually paid and come anyway.

### Arrival and departure

- Arriving guests appear in the afternoon and evening of their arrival day: by car at the village parking, or by bus or train at the station once that exists.
- On their departure day, they usually ski in the morning and leave from early afternoon. Some leave in the morning without skiing.
- A booking can stay unfilled if the guests cancel; that night's accommodation is lost income.

### Motivation

Stay guests have paid for their holiday and have limited days. They go out in worse weather than day visitors, and their motivation rises as their stay runs out: on the last full day, almost everyone skis unless the weather is truly bad.

## 6. Day visitors

The reputation factor below (0.3 to 1.5) and the per-segment arrival weights are defined in [resort-value.md](resort-value.md) §7.

Day visitors come from a **catchment**: the towns and cities within about 2 hours of the resort. The catchment has a fixed potential size per map. Each morning, the generator works out how many of them come.

### What the game does now

- Day visitors come whenever the resort has a **lift and slope loop** (§7) during the season, whether or not it has parking. `count = round(600 × season phase demand × weekday factor × reputation factor)` (600 is the catchment, `Catchment` in the visitor settings; doubled from 300 for #132 and kept by the starter resort balance pass); parking no longer caps it in advance, but a resort with one default lot parks 150 of them and turns the rest away. There is no conditions or price factor yet.
- They come in **day groups of 1 to 8** (weights 15, 35, 20, 30, 4, 3, 2, 1 for sizes 1 to 8, `dayGroupSizeWeights` in `balance.json`; stay groups keep 1 to 4). Each group comes in **one car**: a Hatchback or an Estate for up to 4 people, a Van for 5 to 8. The car gets one of eight colours from the design system's car palette. Model, colour and the end of the road it enters and leaves by are drawn from the group, so a car looks the same from arrival to departure and after loading.
- Cars come along the **main road**, a two-way road that every map has and that is free to run. It enters at the left map edge, climbs to the valley floor, runs along the foot of the mountain through the start area (along z 465 m) and turns back to the bottom map edge. Each car enters at one of the two ends at random and drives at **80 km/h** on roads and **10 km/h** inside a lot as seen on screen by day at Play, scaled by the game speed like all other movement. Cars move by game time, so their game-time speed is the on-screen speed divided by the daytime clock rate (15): about 5.3 km/h of game time, which makes the whole 11.2 km main road about 2.1 game hours (8.4 real minutes at Play) and a lot entry about 5 game minutes. At night the clock runs faster, so cars on the road during the night fast-forward move faster on screen (`motion-time` "Cars drive at real road speed at Play").
- A car **chooses its lot when it enters**: among the lots connected to a road with a free bay and room for the whole group under the day's visitor capacity, the one nearest by road from its entry end, and it reserves a bay there at once. There are two **lot types** (game-play-parking-lot-upgrade): a **Parking lot**, 20 to 60 m a side (40 × 25 m to start), and a **Large parking lot**, 50 to 150 m a side (80 × 50 m to start), both sized by the player in 5 m steps. Both hold `floor(area × 0.06)` car spaces and `floor(spaces × 2.5)` visitors a day (a 40 × 25 m lot: 60 spaces, 150 visitors; an 80 × 50 m lot: 240 spaces, 600 visitors). The lot surface stands at least 0.5 m above the ground, with a kerb down to it and a 4 m ramp at the front. Every lot has an 8 m **entry road** in front of its ramp, placed and checked with the lot (no trees, buildings, stops, lift stations or steep ground under it; a road may cross it later). A lot is **connected** when the end of its entry road lies within 5 m of a road that leads by road to the main road; the preview always says "Connects to road" or "Not connected to a road". Cars drive along the entry road and up the ramp and stand in their bays at surface height. The lot's bays lie in rows of 2.5 m wide spaces across the lot, filled from the entrance side; the drawn bays and the bays cars park in come from one layout. Inside the lot a car drives in **straight legs** parallel to the lot's edges (game-play-parked-car-bays): from the entrance along the lot's centre line to the front line of its bay's row (straight along the front edge for the front row), along that line to its bay, then straight into the bay. It parks **nose-in, square in its bay**, centred on it and facing the lot's back edge, so every car in a row faces the same way whatever the lot's rotation. Leaving, it drives the same legs in reverse to the entrance. The lot has no drive aisles, so a car on its way to a back row drives over the front rows (cars do not collide). Parked cars in a loaded save stand in their bays the same way.
- The car parks, and the group steps out at the lot entrance at its arrival time between **08:00 and 10:00** (the car leaves the map edge the drive time earlier, never before 06:00, when the day's arrivals are drawn; a car that needs longer to reach a far lot, such as one from the far end of the whole main road for an 08:00 arrival, makes its group a little late). They buy a 1-day pass, ski, and leave between **16:00 and 18:00** by walking back to the lot; once the whole group is back, the car drives out to a map edge and is removed.
- **Parking fee** (game-play-parking-lot-upgrade): the resort has one fee per car per day (Tl 2 to start, Tl 0 to 50, set in the Parking section of the Lift passes panel). A car that finds a lot with room checks the fee against what its visitors will pay: the base willingness for the number of built lifts (Tl 3 at 1 lift, Tl 6 at 11, Tl 10 at 26, linear in between and flat outside, `parking.willingness` in `balance.json`) times the group's price tolerance. When the fee is higher, the car reserves no bay: it drives to the end of that lot's entry road, turns there and leaves by one of the two main road ends at random. Its group never arrives and is counted as turned away, and the car is a **fee drive-on** for that lot and the resort today. Cars that park pay the fee once (season-pass holders too); groups that already have a lot (older saves) park as before. When more than 10 cars drive on because of the fee on one day, one **"Parking too expensive"** Warning is raised that day, naming the fee, with Show me at the lot with most fee drive-ons and a **Set parking fee** action that opens the Parking section. A lot's details show its type, its fee income today and its fee drive-ons today, with a Parking fee button.
- A car that finds **no lot** drives on to the other end of the main road and leaves the map. Its visitors are **turned away**: they never arrive, pay nothing and are counted in the day's turned-away number. The player gets one Warning per game day for each cause: **"No parking lot"** when no lot is connected (two messages: no lot at all, or none connected; Show me goes to the main road in the start area) and **"Parking full"** when every connected lot is full (Show me goes to the full lot nearest the car's entry end).
- **Local season-pass holders** (game-play-lift-pass-types-periods): once per season, in the arrivals of the first open day on which day visitors can come (until 31 December), local skiers buy season passes: `round(40 × reputation factor × price acceptance)`, where acceptance is 1 up to 8 × the standard 1-day price and 0 from 16 × (30 at Tl 450 vs Tl 45). From the next day, `round(holders × 0.1)` of them come on weekdays and `round(holders × 0.35)` on Saturday and Sunday, only on open days on which day visitors can come. They come by car like other day visitors and take a lot in the order their cars arrive, without priority over the paying visitors (game-play-main-road-cars), arrive and leave like other day visitors, hold a pass until 30 April and never buy one. They are extra visitors, not a share of the paying ones; the conditions sensitivity described below is later.

### Daily number (full model)

```
day visitors = catchment potential
             × season phase demand        (seasons.md §6)
             × day-of-week factor         (Mon–Fri 1.0, Sat 2.0, Sun 1.8; holiday weeks 1.5 every day)
             × conditions factor          (table below)
             × reputation factor          (0.3 for an unknown resort up to 1.5 for a famous one)
             × price factor               (pass price compared to the region)
             → cars that find no free bay drive through (connected parking lots)
```

### Conditions factor

Day visitors decide based on the **forecast** from the evening before and the **morning conditions**. The better the conditions, the more of them come:

| Day | Example | Conditions factor |
| --- | --- | --- |
| **Bluebird powder day** | 20+ cm fresh snow overnight, then sun | 1.8 |
| **Bluebird** | Sun, good groomed snow | 1.4 |
| **Good** | Mixed cloud and sun, good snow | 1.1 |
| **Average** | Overcast, flat light, or snow showers | 0.9 |
| **Poor** | Steady snow, poor visibility, strong wind, or very cold (feels like below −20 °C) | 0.5 |
| **Bad** | Rain in the village, or most of the upper mountain closed | 0.2 |
| **Storm** | Storm warning, most lifts closed | 0.05 |

On top of this:

- Snow on the ground in the catchment matters: early and late in the season, fewer people think about skiing when there is no snow at home.
- The forecast can be wrong ([weather.md](weather.md) §9). If a bluebird day was forecast and it rains, the visitors still came. They are disappointed and lose more satisfaction.
- Local season-pass holders behave the same way, but are more sensitive to conditions. They come mostly on powder days and on good weekends.

### Arrival and departure

- Day visitors arrive in a wave between about **07:45 and 10:30**, peaking around 09:00. On powder days, the wave starts earlier and comes faster.
- Parking fills in the order of arrival. When it is full, late cars drive through and their visitors are turned away (see above); later, they may park further down the valley and lose satisfaction instead.
- They leave between about **15:00 and 16:30**, and earlier when the weather turns or they are tired. That gives a traffic peak just after lift closing.

## 7. A day in the resort

### What the game does now

- **The loop rule.** Visitors only go out while some lift's end station lies in a slope's start zone and some slope's end zone holds a lift's base-station entrance. Without that loop, stay guests stay in and no day visitors come.
- **Going out.** Stay guests leave at start times spread from lift opening (08:30) to 11:00; day visitors go out when they arrive. Guests arriving at 16:00 or later stay in that day. They walk to the nearest lift base or start zone they may use, carrying their skis or board.
- **Skill.** Nobody skis a slope above their level or queues for a lift whose top has no way down they can ski.
- **Lift choice.** Whenever a visitor goes for a lift, they pick the allowed lift with the lowest walking time plus current wait (the queue and those already walking to it); a lift at 20 min or more, or stopped, is only picked when every other one is too, and ties go to the shorter walk. This holds everywhere: from home or a car park, at a slope's end zone or a lift top, and when coming out of a pass office or ticket window, a rental, a locker room, a toilet, a lesson or a mountain stop. A visitor who finds themselves at a lift's base station without having chosen it (out of such a stop, put down after a lift was removed, or when its queue closes) compares it, with no walk, with every other allowed lift whose base-station entrance lies within 300 m (straight line) and walks to the best one. A visitor who chose a lift joins its queue on arrival without choosing again, so nobody walks back and forth between bases. Lifts whose bases stand close together therefore share the load. Leaving a queue already joined for a shorter one comes later ([lifts.md](lifts.md) §5).
- **Riding.** At the lift, visitors board the carrier passing the loading point (a Button lift takes one, a T-bar two, a chair its seats) and ride on it to the unloading point at the lift's line speed. Movement runs in real time at Play while the clock runs 15 times faster, so a 640 m T-bar ride takes about 53 game minutes and a visitor gets several runs a day ([lifts.md](lifts.md) §6, [seasons.md](seasons.md) §2).
- **16:00 home.** From 16:00 nobody joins a queue; those in a queue or on a lift finish the ride. Visitors still out at 21:00 are sent home by the night. Everyone skis to the reachable end zone nearest home and walks back.
- **Evening.** Back home, each stay guest has a 60% chance to visit 1–2 open bars, restaurants or dancings for 45–120 minutes each, hidden while inside, and is home by 21:00.
- **Buying a pass.** Passes are no longer paid on arrival: on the way to the first lift of a day without a valid pass (after the rental), a visitor walks to the sales point with the lowest walk-plus-wait time: a lift pass office (120 per game hour) or the ticket window beside every lift's base station (30 per hour, 4 m to the side of the entrance). Lines are served between lift opening and 16:00 at the sales point's rate, at the effective price of the moment they are served: the base price × the percentage of that day's price period (game-play-lift-pass-types-periods; a 5-day guest served on day 2 pays for the 4 remaining days, a 7-day guest served on 26 December with peak at 120 % pays Tl 300). **Season-pass holders** have a pass until 30 April, never join a pass line and pay nothing; each pass sold is counted under its type, today and this season. After 45 minutes in line a day visitor goes home without paying; a stay guest skips today and tries again the next morning. Both get the thought "Gave up queueing for a lift pass." (mood −12). A line of 15 or more raises one "Long queue for lift passes" warning per sales point per day, with Show me; at a window it adds "Build a lift pass office nearby."
- **Lockers.** Day visitors, and stay guests living more than 300 m from every lift base, want a locker. After buying their pass they rent one in the nearest locker room with a free locker within 200 m of the lift base they head for, when the resort-wide price (default Tl 5, 0–99) is at most Tl 8 × the group's tolerance (thought "Handy to leave my bag in a locker.", mood +2). The locker is freed when they head home.
- **Toilets.** At a lift top or a slope's end zone, a visitor whose comfort is below 35 walks to the nearest toilet block or venue (restaurants, bars and dancings count, 4 places each) within 300 m, waits in line if it is full (giving up after 15 minutes), stays 3–5 minutes and comes out at comfort 100. Visits per toilet block are counted per day. A visitor who reaches comfort 0 with no toilet near heads home ("No toilet anywhere near.", mood −10).
- **Stuck.** A visitor with no way on or home for 5 game minutes is stuck, tries again whenever the network changes, raises one Urgent notification per place (with the count and Show me), and is moved home at 18:00.

The fuller behaviour below (weather, moods, needs, choice scores) comes later.

### Morning: going out or staying in

When lifts open ([seasons.md](seasons.md) §5), each stay guest decides whether to go out and when. Day visitors have already decided to come, so they almost always go out, unless the weather turned worse than forecast.

For each visitor, the decision compares **how attractive skiing is right now** with **how much they want to ski**:

- **Attractiveness** comes from the conditions score for their sport and skill ([weather.md](weather.md) §7), the feels-like temperature against their cold tolerance, visibility, precipitation, and whether the lifts and pistes they want are open.
- **Willingness** comes from motivation, energy, days left of their stay, and their group (families follow the parents; friends follow the keenest).

The more willing a visitor is, the worse the conditions they accept. If the attractiveness falls short of what they need, they do something else today or start later. Typical results:

| Morning weather | Stay guests who go out by noon |
| --- | --- |
| Bluebird | 95% |
| Good | 90% |
| Light snow or overcast | 80% |
| Heavy snow, poor visibility | 50% (beginners and families stay in; experts go for powder) |
| Rain in the village | 25% |
| Storm, most lifts closed | 10% |

Start times spread out: early birds and experts at the first lift, most around 09:30, families and late starters around 10:00 to 10:30.

### During the day

Visitors re-think their plans regularly: at every lift top, every piste end and every hour. They keep skiing while their state and the conditions are good enough. Otherwise they change plan:

| Trigger | What they do |
| --- | --- |
| Weather gets worse (heavy snow, whiteout, strong wind) | Ski down to lower, sheltered pistes or among the trees. If it stays bad, go to a mountain restaurant or back to their accommodation. |
| Rain starts | Most head down and indoors within an hour. |
| Lightning nearby | Lifts stop ([weather.md](weather.md) §8). Everyone heads for the nearest shelter. |
| Their lift closes (wind, breakdown) | Take another route down or around. If there is none, wait or ski down, losing satisfaction. |
| Weather improves | Visitors who stayed in may still go out, if enough of the day is left. |
| Low energy | Take a break at a restaurant, ski easier pistes, or stop for the day. |
| Hunger | Eat. Most lunch between 12:00 and 14:00, which makes mountain restaurants busy. |
| Cold | Warm up indoors (restaurant, hut). Cold, windy days mean more breaks and more food and drink income. |
| Group meeting time | Go to the meeting place (lunch spot, base station). |

On their way, visitors choose pistes by matching their skill, preferences and the conditions score, and choose lifts by queue length and where the lift leads. This is the agent behaviour described in game plan §9.

### Not skiing

Visitors who stay in, or come back early, still do things, and many of them still spend money:

- Restaurants, cafés and bars in the village.
- Spa and swimming pool (later buildings).
- Shopping and the rental shop.
- Walking, sledging or watching from the terrace (non-skiers do this all day).
- Staying in their room, which earns nothing extra.

This gives the player a reason to build non-skiing facilities: they keep income going on bad-weather days.

### Evening

- Lifts close. Visitors ski down to the village; the last ones are swept by ski patrol.
- Après-ski from about 16:00 to 19:00. Friends groups go most often.
- Dinner in the village or in their accommodation.
- Day visitors leave.
- Overnight, energy recovers. Visitors who skied very hard start the next day a little tired.

## 8. Satisfaction

Each visitor keeps a **mood** during the day. At the end of the day, their mood becomes a **day rating**. At the end of their visit, all their day ratings become a **visit rating** that feeds into reputation (game plan §9). The reputation update and the early-leave rule (mood below 20, or three nights of low segment appeal) are in [resort-value.md](resort-value.md) §6–§7.

| Raises mood | Lowers mood |
| --- | --- |
| Good conditions on pistes that suit them | Queues longer than their patience |
| Short queues | Pistes too hard or too easy for them, or closed |
| Powder (for those who like it) | Being too cold or wet |
| Sun and views | Expensive passes, food or lessons compared to their budget |
| Good food and a free table | Full restaurants, nowhere to sit |
| Ski school progress (beginners) | Falls, ice, slush, thin snow |
| Après-ski and a nice accommodation | A forecast that promised more than the day delivered |
|  | Lifts closing while they are up the mountain |
|  | No parking (day visitors) |

### What the game does now

Mood is shown and explained, and through the **day rating** it now feeds reputation (below and [resort-value.md](resort-value.md) §6). It does not change arrivals directly, and the only behaviour it drives is the early-leave rule (mood below 20). Mood changes only on these simulation events (all amounts are tunable in `VisitorTuning`):

| Event | Change | Thought |
| --- | --- | --- |
| Boards a lift after a wait longer than the accepted wait | −(2 + minutes over ÷ 2), at most −12 | "Waited 18 minutes at Dorfbahn." |
| Boards after a wait of 2 minutes or less (once per lift per day) | +1 | "Walked straight onto Dorfbahn." |
| Finishes a run on a slope colour they enjoy | +3 | "Great run on Slope 2." |
| Finishes a run they can ski but do not enjoy | −1 | "Slope 2 is too easy for me." |
| Becomes stuck | −15 | "I can't find a way on from …" |
| The lift they queue for or ride stops (breakdown or switched off; works closing the queue count for queuers only) | −6 | "Dorfbahn broke down while I was on it." |
| Leaves a bar, restaurant or dancing | +5 | "Lovely evening at …" |
| Arrives at the accommodation | +3 when the nightly price is at most its value, −3 when above | "Nice place, …" / "… is pricey." |

A stay guest's mood moves halfway back towards 65 each night. A thought of the same kind about the same place within 60 game minutes replaces the earlier one, so a visitor lapping one lift does not fill the list. Text is made when it is shown, from the place's current name. Slopes have no names yet and read "Slope <id>". Hunger, warmth, energy, preferences and the price of single purchases are not modelled.

The visitor's `thoughts` record the moments that mattered most, so the player can tap a skier and read why they are happy or not ("Perfect corduroy on the Wiese this morning.", "No free table at the hut.").

### Day ratings, visit ratings and reviews (now in the game)

- **Day rating.** When a visitor's day ends, their mood (rounded to 0.1) becomes that day's rating: a day visitor going home in the evening, a stay guest going to the accommodation for the night, or anyone leaving early (mood below 20). A visitor gives at most one rating per day (`LastRatedDay`), so leaving early and then the evening sweep count once. Every rating is passed to `ResortValueService.RecordDayRating` for tonight's reputation update.
- **Visit rating.** The mean of a visitor's day ratings over the visit (a three-day stay with 80, 60 and 40 gives 60). It sets the stars of their review: below 20 → 1 star, 20–39 → 2, 40–59 → 3, 60–79 → 4, 80 and up → 5.
- **Visit tally.** Every mood change that writes a thought also adds to the visitor's tally under one of seven topics: Lifts & queues (waits, lift stops), Pistes (runs, getting stuck), Snow, Food & drink (venues), Lodging (accommodation arrival), Prices (lesson prices) and Services (lessons, toilets, lockers, the pass office). Per topic it keeps the summed gains and losses, the number of moments and the place of the single largest change. Snow has no mood event yet. A removed place is cleared from the tallies; the sums stay.
- **Review.** When a group leaves the resort for good (day visitors going home, a stay ending, normally or early), one member writes a review; a group that leaves without any day rating writes none. The writer is chosen from the group's seeds, so the same save and commands give the same writer and sentence at any speed. Reviews of 1–3 stars lead with the topic that hurt most, 4–5 stars with the topic that pleased most, and name its place ("Waited ages at the Dorfbahn, 3 times. Not coming back."); an empty tally gives a neutral sentence for the star band. Sentences come from the `ReviewTemplates` asset (3–4 per topic and polarity, with `{place}`, `{count}` and `{days}` placeholders). A review keeps the writer's name, skill, budget, stay guest or day visitor, days, stars, sentence, topic, the place's name as written and the date.
- **Feed.** The latest 200 reviews are kept and saved (save format 28; older saves load with none). Reviews are a window on the ratings, not a second reputation input.

Satisfied visitors:

- Raise the resort's reputation.
- Come back next season (returning visitors) and recommend the resort, which raises bookings from their region.

Unhappy visitors lower reputation and are unlikely to return. Stay guests can leave early in extreme cases (most pistes closed for days).

## 9. Scale and performance

A big resort can have tens of thousands of visitors on a busy day. Not all of them need full simulation:

- **Visitor records** (the profile in §2) are small and exist for everyone in the resort.
- **Full agents** with movement and decisions are simulated for visitors near the camera and in places the player is watching.
- **Off-screen visitors** are simulated in a simpler way: counts per lift, piste and building, moving between them by statistics. A visitor switches between full and simple simulation without the player noticing.
- **Rendering** is capped. Distant skiers use simple models and impostors ([design system](../design-system/mogul-design.md), art direction).
- Stay-guest records are deleted (or archived as statistics) after departure, except for what is needed for returning visitors.

| Stage | Visitors per day |
| --- | --- |
| MVP | Up to about 500 |
| Mid-game resort | 2,000–5,000 |
| Large linked ski area | 10,000+ (most simulated in the simpler way) |

## 10. Determinism

Like the weather ([weather.md](weather.md) §11), the generator is **seeded** from the save game. Reloading a save gives the same visitors with the same names, looks and plans. Visitors' decisions still change when the player changes the resort, because they react to what is there.

## 11. Player information

- **Tap a visitor** in the 3D world to open their details panel: name, age, group, sport and level, mood, current activity, today's spending and their latest thoughts. There is no hover-only information.
  - **Now in the game:** with no build tool open, a tap within a 44 × 44 px target (scaled with the UI) around a drawn visitor selects them; the nearest to the tap wins and a visitor wins over a structure under the same tap. A drag selects nothing. Visitors are GPU-instanced without colliders, so the picker projects the drawn visitors to the screen on a tap. Visitors indoors are not drawn and cannot be tapped.
  - The right-edge panel shows the name, sport and level, stay guest or day visitor, the mood band with a bar and an icon, the group's budget, the activity ("Queueing at Dorfbahn"), the day plan (where they sleep or park, "Day 3 of 7, leaves 14 Jan", today's remaining steps), spending this stay and today, the five latest thoughts, and the other group members as buttons. It updates while open and closes when the visitor leaves the resort.
  - **Follow:** the panel's Follow button makes the camera's focus track the visitor (smooth and frame-rate independent; zoom, rotate and tilt keep working). A chip "Following Lena K." with a Stop button shows at the top centre, also when the panel is closed. Indoors the camera holds at the building and the chip reads "Lena K. is in Hotel Alpenrose". Following ends on Stop, a pan, Escape with no panel open, opening a build tool, selecting something else, the visitor leaving the resort or a new game.
- **What visitors say:** the Resort menu entry opens a left-anchored panel that groups the thoughts written in the last 24 game hours by visitors still in the resort by kind and place, split into negative and positive (at most 8 each, most visitors first), with the number of visitors, the average wait for waits and a Show me button that moves the camera to the lift's base station, the slope's start or the building. It refreshes at most twice a second.
- **Guest reviews:** the Resort menu entry (after What visitors say) opens a left-anchored panel with the average stars (one decimal) and the number of reviews, then the review cards newest first: stars, sentence, writer line ("Lena K. · Intermediate · Standard · Stay guest · 4 days") and date. Four filter buttons (Stars, Skill, Budget, Topic) each open a list of 48 px options by tap; filters combine, the average and count follow them, and when nothing matches the panel says so and offers Clear filters. Filters are not saved. A card whose place still exists has a Show me button that closes the panel, selects the lift or building (opening its details panel) and moves the camera to the lift's base station, the slope's start or the building; a review of a place that is gone keeps its name and has no Show me. The panel closes with its Close button, a tap outside or Escape and refreshes at most twice a second while open.
- **Visitors panel:** today's numbers (stay guests out, staying in, day visitors), arrivals and departures, occupancy, missed bookings, parking.
- **Charts:** visitors per day through the season, split into stay guests and day visitors, with the weather each day. This shows the player how strongly day visitors follow the conditions.
  - **Now in the game:** the **Statistics** panel (Resort menu, after Finances; game-play-statistics-panel) has Visitors, Satisfaction, Lifts and Slopes tabs over This week, This season or All seasons: arrivals per day as stacked stay-guest (striped) and day-visitor bars, the most visitors present at once, the skill mix of the arrivals, reputation and resort value lines, the average day rating when there are ratings, the top five complaints, and sortable lift (rides, waits, uptime, complaints) and slope (runs, complaints) tables whose rows open the structure. Values show on a tap, click or Left/Right, never on hover. Complaints are counted per kind and place: **long wait** (a visitor boards after more than 15 game minutes in the queue) and **lift stopped** (every visitor queueing at or riding a lift when it breaks down or closes for safety). The weather per day is not shown yet.
- **Distributions:** skill levels, ages, sports, budgets. These help the player build the right pistes and facilities.
- **Overlay** (game plan §14): guest density.

## 12. MVP scope

The first playable version (game plan §15) needs a small part of this:

- **In:**
  - Stay guests in the apartments and hotels the player builds (same-day arrival, 3–14 day stays, the nightly price and refusals; §5), and day visitors at parking lots (§6), generated each morning from the season phase, weekday and reputation.
  - Groups of 1–4 with age, sex, sport, skill and a colour set.
  - Energy and mood.
  - Arrive, ride, ski down, leave (game plan §15).
  - Go home early in bad weather.
  - A simple day rating.
  - The tap-a-visitor details panel with mood, thoughts, budget and day plan, the Follow camera and the What visitors say panel (§11); mood does not feed reputation yet (§8).
- **Later:**
  - Advance bookings and the stay-type table (§5), the conditions factor.
  - Full preferences, hunger, warmth, thoughts.
  - Ski school.
  - Non-skiing activities beyond the evening venue visit.
  - Returning visitors.
  - Club and school groups.
  - The simpler off-screen simulation for large resorts.

## 13. Open questions

- Should visitors have more of an identity, such as nationality or language, or would that add little?
- ~~Should the player be able to follow one visitor?~~ Decided: a Follow camera on the selected visitor (§11). Open: should following continue overnight and into the next day with a journal, or stop when the visitor goes home?
- Should end-of-day mood become a day rating that feeds reputation (§8), and should tapping the Visitors pill open What visitors say?
- How visible should individual dissatisfaction be? Thoughts per visitor are fun, but large resorts will need summaries.
- Should children grow up and return as adult visitors over many seasons?
