# Weather

> How weather works in Mogul: the weather service, typical mountain weather through the season, and how weather becomes snow, visibility and skiing conditions.
> Builds on [seasons.md](seasons.md) (calendar, daylight, sun position) and §12 of the [game plan](game-plan.md).

## 1. The weather service

The **weather service** is the single source of weather in the game. Every other system (snow, lifts, guests, lighting, UI) asks it what the weather is. Nothing else invents weather.

It does three things:

1. **Generates** believable mountain weather for every hour of the season: temperature, wind, cloud, precipitation, thunder, fog.
2. **Derives** what the weather means on the ground: snow conditions, visibility, and skiing and snowboarding conditions per piste.
3. **Forecasts** the coming days for the player, with growing uncertainty.

### Inputs

| Input | From |
| --- | --- |
| Date and clock time | Season calendar ([seasons.md](seasons.md) §1–2) |
| Sun elevation and azimuth | Sun calculation ([seasons.md](seasons.md) §3) |
| Altitude, slope aspect, slope angle, exposure (ridge, open slope, forest, valley) | Terrain at the point being asked about |
| Grooming, snowmaking, skier traffic | Resort operations |
| Season seed | The save game (§11) |

### Outputs

| Output | Resolution |
| --- | --- |
| Weather state (temperature, wind, cloud, precipitation, thunder, visibility) | Every game hour, per altitude band, adjusted per location |
| Snow state (depth, surface type, quality) | Every game hour, per piste segment and terrain cell |
| Skiing and snowboarding conditions | Per piste, on request and in the daily report |
| Forecast | 5 days ahead, by half day |
| Warnings | Storm, strong wind, heavy snow, thunder, avalanche danger, thaw |

## 2. Reference mountain

Weather depends heavily on altitude. Numbers in this document use this reference mountain:

| Level | Altitude | Example |
| --- | --- | --- |
| Valley and village | 1,200 m | Village, base stations, first drag lift |
| Mid-mountain | 1,800 m | Treeline is around 2,200 m |
| Upper mountain | 2,400 m | Above the treeline; high lift tops |
| Summit | 2,800 m | Top of the base map; higher peaks and glaciers on later maps |

Maps can have other altitudes; the service works for any height. Each map's profile gives the four weather heights the HUD and the snow report use (village, mid, top, summit):

| Map | Village | Mid | Top | Summit | Climate preset |
| --- | --- | --- | --- | --- | --- |
| Mogul Valley (`base`) | 1,200 m | 1,800 m | 2,400 m | 2,800 m | neutral (0 °C, × 1.0) |
| Pinewood Hills (`low-range`) | 800 m | 1,200 m | 1,700 m | 1,950 m | +1.5 °C, × 1.15 |
| Glacier Crown (`glacier-range`) | 1,600 m | 2,400 m | 3,000 m | 3,400 m | −2 °C, × 1.1 |

### Climate presets

A map's **climate preset** (part of its `MapProfile`) shifts the climate table of §3 for that map: the temperature offset is added to every average high and low, and the precipitation factor multiplies the amount of precipitation (and so the fresh snow). The table itself stays defined at 1,200 m above sea level, and temperatures still lapse from there, so a village lower than 1,200 m is also warmer by about 0.6 °C per 100 m: Pinewood Hills' village at 800 m is about 2.4 °C + 1.5 °C warmer than Mogul Valley's, and sees more rain and less certain snow. Glacier Crown is 2 °C colder than the table and its village is 400 m higher, so snow is sure. The base map's preset is neutral, so its weather is exactly as before the presets.

## 3. Seasonal climate

### The seasonal curve

The service starts from a **climate curve**: the typical weather for each day of the season. The coldest point is **mid-season, around 30 January**, the middle of the 1 November to 30 April season. Conditions are milder at both ends.

The ends are not the same:

- **November** is mild but dark. The low sun gives little warmth, ground and air are still cooling down, and precipitation often falls as rain in the valley.
- **April** is mild and bright. The high sun makes days warm, nights still freeze, and the snow base is at its deepest at altitude but melting fast below.

### Climate table (village, 1,200 m)

Typical values per month. The service interpolates smoothly between them day by day, so there is no jump on the first of a month.

| Month | Avg. high | Avg. low | Days with precipitation | Fresh snow at 1,200 m | Fresh snow at 2,400 m | Typical freezing level | Days with thunder |
| --- | --- | --- | --- | --- | --- | --- | --- |
| November | 7 °C | −2 °C | 11 | 25 cm | 90 cm | 1,600 m | 0.2 |
| December | 2 °C | −6 °C | 12 | 50 cm | 120 cm | 1,000 m | 0.1 |
| January | 0 °C | −9 °C | 11 | 55 cm | 120 cm | 800 m | < 0.1 |
| February | 2 °C | −8 °C | 10 | 50 cm | 110 cm | 900 m | < 0.1 |
| March | 7 °C | −4 °C | 11 | 35 cm | 120 cm | 1,400 m | 0.3 |
| April | 11 °C | 0 °C | 12 | 15 cm | 90 cm | 2,000 m | 1.0 |

Over a season, the village gets about 2.3 m of fresh snow and the upper mountain about 6.5 m. The snow lying on the ground is far less, because snow settles, melts and gets packed (§6).

### Altitude

- **Temperature** drops about **0.6 °C per 100 m** in normal conditions. That makes 2,400 m about 7 °C colder than the village.
- **Inversions:** in calm, clear high-pressure weather, cold air pools in the valley. The village can then be −12 °C while 2,000 m is −3 °C and sunny. Valley fog often forms under the inversion (§5).
- **Precipitation** increases with height. The upper mountain gets roughly 1.5 to 2 times the valley's precipitation, and much more of it falls as snow.

### Daily temperature cycle

- The lowest temperature is just before **sunrise** and the highest around **14:00–15:00** on the game clock. Sun times come from the season calendar.
- Clear skies make the daily range larger (cold nights, warm afternoons). Cloud makes it smaller.
- In spring, the daily range is large: about −6 °C at dawn and +10 °C in the afternoon in the village. This drives the freeze-thaw cycle of spring snow.

### Season character

Real winters vary a lot. At the start of each season, the service picks a **season character** that shifts the climate table for that whole season:

| Character | Chance | Effect |
| --- | --- | --- |
| Normal | 45% | Climate table as above |
| Snowy | 20% | +40% precipitation, −1 °C |
| Dry and sunny | 15% | −40% precipitation, more high pressure, strong inversions |
| Mild | 15% | +2.5 °C, freezing level +400 m. Rain in the village is common, and snowmaking is critical. |
| Cold | 5% | −3 °C, lighter but drier snow, more lift icing, guests mind the cold |

The character is not shown directly. The player discovers it as the season goes on, and the season summary names it ("A mild winter: 31 rain days in the village").

## 4. Weather patterns

Weather in the mountains comes in spells that last several days. It is not random from hour to hour. The service models this with **weather patterns**. Each day belongs to one pattern, and patterns follow each other in believable orders.

| Pattern | Typical length | What it looks like |
| --- | --- | --- |
| **High pressure** | 2–7 days | Clear skies, light wind, cold nights. Inversions and valley fog in midwinter. "Bluebird" days. |
| **Front approaching** | 0.5–1 day | High cloud thickening, rising south-westerly wind, falling pressure. Sometimes foehn (below). |
| **Frontal snow** | 1–2 days | Steady snow or rain for many hours, low cloud, poor visibility, moderate to strong wind on ridges. |
| **Storm** | 1–2 days | Heavy snow, gale-force wind at altitude, blowing snow, upper lifts closed. Rare, more likely December to February. |
| **Showers after the front** | 1–2 days | North-westerly flow, cold, sunny spells between heavy snow showers. Sometimes graupel. |
| **Foehn** | 1–2 days | Warm, dry, gusty wind blowing down the mountain on the lee side. Very clear air, rapid warming, wind-crusted snow. Snow and cloud pile up on the other side of the range. |
| **Low cloud and fog** | 1–3 days | Grey and still. Flat light, mountain tops may poke out above the cloud. |
| **Spring convection** | 1–3 days | Mostly March and April. Clear morning, clouds building after noon, afternoon showers, thunder possible. |
| **Warm spell with rain** | 1–2 days | A mild, moist air mass. Rain up to 1,800–2,200 m, wet heavy snow above. Damaging to the snow base below the rain line. |

### Pattern order

After a pattern ends, the next one is picked from a **transition table**. Its weights depend on the current pattern, the month and the season character. Typical sequences:

- High pressure → front approaching → frontal snow → showers after the front → high pressure.
- High pressure → foehn → frontal snow (foehn often comes before a front).
- Midwinter high pressure → low cloud and fog (a stuck inversion).
- In spring: high pressure → spring convection → spring convection → front.

The table makes some things more likely at certain times:

- High pressure and fog are most common in January.
- Storms cluster in December to February.
- Warm spells with rain are most likely in November, early December and April, or in a mild season.
- Spring convection and thunder are mostly April, sometimes late March.

### Within a day

Each pattern defines how the hours of a day develop. Examples: a front arrives in the afternoon; spring showers start after 13:00; foehn gusts are strongest in the afternoon; fog clears from the slopes by late morning but stays in the valley. Hourly values then get small random variation, so two days in the same pattern never look identical.

## 5. Weather elements

### Temperature

The temperature at a location is the climate curve value for that date and hour, plus the pattern's offset (a foehn adds warmth, a cold front removes it). It is then corrected for altitude, using either the normal lapse rate or an inversion. Sunny south slopes feel warmer than the air temperature; the snow model takes this into account (§6).

**Wind chill** ("feels like") combines temperature and wind. For example, −10 °C with 40 km/h wind feels like −20 °C. Guests react to the feels-like temperature.

### Wind

- **Direction** comes from the pattern: south-west ahead of fronts, west or north-west behind them, and south or north for foehn (depending on which side of the range is lee).
- **Speed** increases with altitude and exposure. Ridges and summits get about twice the valley speed, open upper slopes about 1.5 times, and forest about half.
- **Gusts** are 1.3 to 1.8 times the mean wind, gustier in foehn and showers.
- **Effects:**
  - Lift slowing and closures (§8).
  - Blowing and drifting snow: fresh snow is stripped from windward slopes and piled up on lee slopes and in gullies.
  - Wind crust on exposed snow.
  - Wind chill.

| Category | Mean wind | In the game |
| --- | --- | --- |
| Calm to light | < 20 km/h | No effect |
| Moderate | 20–40 km/h | Drifting of fresh snow; wind chill noticeable |
| Strong | 40–60 km/h | Blowing snow lowers visibility; exposed chairlifts run slower |
| Gale | 60–90 km/h | Exposed lifts close; guests leave the upper mountain |
| Storm | > 90 km/h | Most lifts close; the resort may close entirely |

### Cloud

The service tracks **cloud cover** (0–100%) and **cloud base** (the altitude of the bottom of the cloud). Anything above the cloud base is inside the cloud and gets fog-level visibility. A low cloud base with clear upper slopes is common in winter. So is the reverse, a "sea of cloud" with the village in fog and the peaks in sun.

### Precipitation

- **Intensity** in mm of water per hour: light (< 1), moderate (1–4), heavy (> 4).
- **Type** follows from the freezing level at that moment and the altitude of the location:

| Location relative to the snow line* | Type |
| --- | --- |
| More than 200 m above | Snow |
| Within 200 m | Wet snow or sleet |
| Below | Rain |
| Cold air in the valley with warm air above it (rare: a warm front arriving over an inversion) | Freezing rain: glaze ice on everything |
| Showers in cold air | Graupel (soft hail) |

\* The snow line is about 300 m below the freezing level.

- **Snow depth from water:** 1 mm of water gives about 1 cm of snow at around −2 °C, up to 1.5 cm in very cold air (light powder) and about 0.7 cm near 0 °C (heavy, wet snow).

### Thunder and lightning

Thunder is uncommon in winter, but it happens:

- **Spring convection** (late March to April): afternoon thunderstorms with graupel or hail, sometimes rain up to mid-mountain.
- **Thundersnow:** a rare sharp cold front or storm in midwinter can bring thunder during heavy snow.

The service marks each hour with a thunder chance and generates lightning strikes within a radius. Lightning closes lifts (§8) and drives guests indoors. Thunder is heard and lightning is seen in the 3D world.

### Visibility

Visibility in metres is the worst of these:

| Cause | Visibility |
| --- | --- |
| Clear air | > 10 km (foehn: > 50 km) |
| Light snow | 1–3 km |
| Moderate snow | 300 m – 1 km |
| Heavy snow | 50–300 m |
| Blowing snow (strong wind and loose fresh snow) | 50–500 m, worst on ridges |
| Inside cloud or fog | 20–200 m |
| Rain | 2–5 km |

On top of distance, the service tracks **contrast**, because skiing depends on seeing the snow surface:

- **Flat light:** under thick overcast, bumps and edges disappear even when you can see far. Trees and piste markers help, so forested runs ski much better than open slopes in flat light.
- **Whiteout:** inside cloud or heavy snow on open terrain, nothing can be distinguished at all.

Visibility is reported as **Good**, **Moderate**, **Poor** or **Whiteout**.

## 6. Snow conditions

The snow model keeps a snowpack per terrain cell and per piste segment. It updates every game hour from the weather and the resort's actions.

### What is tracked

| Value | Meaning |
| --- | --- |
| Base depth | Settled snow on the ground (cm). Decides whether a piste can open. |
| New snow 24 h / 72 h | Recent snowfall (cm), for powder and avalanche danger. |
| Surface type | What the skier actually rides on (table below). |
| Moisture | Dry, moist or wet. Comes from temperature and sun. |
| Machine-made share | How much of the base is machine-made. Machine snow is denser and lasts longer, but makes harder pistes. |
| Wear | How much the surface is scraped or mogulled by skier traffic since the last grooming. |

### Surface types

| Surface | How it forms | Feels like |
| --- | --- | --- |
| **Powder** | Fresh dry snow, untouched or lightly skied | The best for good skiers and snowboarders; hard work for beginners |
| **Packed powder** | Fresh or dry snow after grooming | The ideal groomed piste |
| **Groomed corduroy** | Any snow freshly groomed overnight | Excellent in the first hours, then wears down |
| **Hardpack** | Older groomed snow, cold, heavy traffic | Fast and firm, fine for most |
| **Icy** | Hardpack scraped by traffic, refrozen wet snow or rain | Poor edge grip; beginners struggle and fall |
| **Moguls** | Ungroomed piste with heavy traffic | Fun for experts, exhausting for others |
| **Wind-packed / crust** | Wind or a thin melt layer that refroze on fresh snow | Unpredictable; poor off-piste |
| **Spring snow (corn)** | Melt-freeze cycles; softens to an ideal state for an hour or two | Excellent at the right time of day |
| **Slush** | Wet snow in warm afternoons or after rain | Slow and heavy, tiring, risk of falls |
| **Thin / patchy** | Base too thin; stones and grass show through | Damage to skis, injuries; piste should close |

### How the snow changes

- **Snowfall** adds new snow. Powder stays powder for about 1 to 3 days, then settles, or sooner with wind, sun or traffic.
- **Grooming** at night turns most surfaces into groomed corduroy and repairs wear. It cannot fix thin snow, and grooming wet snow that will freeze overnight makes ice.
- **Skier traffic** wears groomed snow into hardpack, then ice on steep or busy pistes. Ungroomed pistes get moguls.
- **Sun and warmth** melt snow, which settles the base. Melt is strongest on south-facing slopes, at low altitude, in the afternoon and late in the season, because the sun is higher ([seasons.md](seasons.md) §3–4). North faces and shaded valleys hardly melt in December and January.
- **Melt-freeze:** wet snow that freezes at night becomes ice in the morning and softens to corn by late morning. On a warm afternoon it turns to slush. This is the spring rhythm, and timing matters: south slopes ski best around 10:00–12:00, west slopes in the afternoon.
- **Rain** soaks the snow, removes base and leaves ice when it freezes. One warm rainy spell can ruin the lower mountain.
- **Wind** moves new snow from exposed slopes to sheltered ones and crusts exposed surfaces.
- **Snowmaking** adds base when the **wet-bulb temperature** is below about −2 °C. That is a mix of air temperature and humidity: dry cold air is best. Snow cannons work best at night and in midwinter. In November it can be too warm for days.

### Avalanche danger

The service rates avalanche danger for the ski area on the standard European **1 to 5 scale** (low, moderate, considerable, high, very high). The rating rises with heavy new snow, strong wind loading and sudden warming. It falls as the snow settles over a few days. At level 4 and above, exposed pistes and lifts should stay closed until avalanche control has been done. Avalanche control is an operations action that costs time and money and comes later than the MVP.

## 7. Skiing and snowboarding conditions

For each open piste, the service combines snow and weather into a **conditions score** from 0 to 100, shown as **Excellent**, **Good**, **Fair** or **Poor**. A piste can also show **Closed**, with the reason.

| Factor | Effect on the score |
| --- | --- |
| Surface type | The biggest factor (table in §6) |
| Base depth | Below about 30 cm the score drops; below about 15 cm the piste should close (thin / patchy) |
| Visibility and contrast | Poor visibility and flat light lower the score, more on open terrain than among trees |
| Feels-like temperature | Below −15 °C, or above +10 °C with slush, lowers the score |
| Wind | Strong wind on the piste lowers the score |
| Precipitation | Light snow is fine, even pleasant. Rain lowers the score a lot. |
| Time of day | Spring snow scores best when it has softened but is not yet slush |

The score is calculated separately for **skiers** and **snowboarders**, because they like different things:

| Situation | Skiers | Snowboarders |
| --- | --- | --- |
| Deep powder | Very good (experts) | Excellent; floats easily |
| Flat sections in deep or fresh snow | Fine (poles to push) | Poor; they get stuck and have to unstrap |
| Icy hardpack | Poor | Worse; less edge grip |
| Moguls | Good for experts | Mostly disliked |
| Slush | Poor | Slightly less bad |
| Drag lifts (T-bar, button) | No problem | Awkward; beginners fall off, especially on icy tracks |

Guests' skill level (beginner to expert, game plan §9) changes the score too. Beginners need groomed, soft snow and good visibility. Experts enjoy powder, moguls and steep icy pistes much more than beginners do.

Guests feel the score directly: it drives their satisfaction, which piste they choose, and when they quit for the day.

## 8. Effects on the resort

### Lift operations

| Condition | Effect |
| --- | --- |
| **Wind** | Each lift type has wind limits. Exposed lifts at altitude reach them first. See the table below. |
| **Lightning** within about 10 km | All lifts stop and riders are unloaded. Lifts reopen 30 minutes after the last strike in range. |
| **Freezing rain or rime ice** | Lifts need de-icing before opening, which delays the morning start. Ice can also damage cables and drag-lift tracks. |
| **Whiteout** on the upper mountain | Upper lifts close or run only for staff. |
| **Avalanche danger 4–5** | Exposed lifts and pistes stay closed until avalanche control is done. |
| **Heavy snow overnight** | Lift tracks and stations need clearing. Opening may be late, but powder brings guests. |

Default wind limits (mean wind at the lift line; gusts count at about 80% of their speed):

| Lift type | Runs slower from | Closes at |
| --- | --- | --- |
| Drag lift (T-bar, button) | — | 70 km/h |
| Fixed-grip chairlift | 45 km/h | 60 km/h |
| Detachable chairlift (with bubble) | 55 km/h | 75 km/h |
| Gondola | 55 km/h | 75 km/h |
| Cable car | 65 km/h | 90 km/h |

Research can raise these limits a little, for example with wind-resistant cabins or sheltered stations.

### Guests

- **Bluebird powder days** (fresh snow and then sun) give the biggest boost in demand and satisfaction. They also give the longest queues.
- **Steady light snow** is fine for most guests; heavy snow and whiteout send beginners indoors.
- **Rain** sends most guests to restaurants and accommodation and lowers day-guest arrivals.
- **Severe cold** (feels like below −20 °C) shortens skiing days and raises restaurant income.
- **Forecasts change demand:** day skiers decide based on the forecast. A good forecast for the weekend raises Saturday arrivals.

### Operations and money

- Snowmaking costs depend on how cold it is: snow is cheapest in cold, dry nights.
- Grooming plans should follow the weather: no grooming during a storm, and grooming slush before a frost makes ice.
- Storms and heavy snow raise operating costs (clearing, patrol, avalanche control).

## 9. Forecast and player information

- **Forecast panel:** 5 days ahead, by morning and afternoon. It shows sky, temperature range at village and summit, wind, fresh snow and thunder risk. Each day carries a **confidence** level: high for tomorrow, low for days 4 and 5. Forecasts can be wrong in believable ways: a front arrives half a day early, or more snow falls than expected. The first version (game-play-weather, weather-forecast spec) covers **3 days** (tomorrow and the two after) by morning (08:00–13:00) and afternoon (13:00–21:00), with confidence High, Medium and Low; it is issued at 08:00 each game day from the weather seed plus seeded error that grows with lead time, and it never changes the weather.
- **Current conditions:** the HUD weather pill (top right, [game-hud spec](../openspec/specs/game-hud/spec.md)) shows the village air temperature in whole degrees Celsius and the snow depth at the Top and in the Valley in whole centimetres, Top first, each with a visible label so they are told apart without hover. It also shows a sky condition icon (sun, partly cloudy, cloudy, fog, snow, rain) and the mean wind at mid-mountain (1,800 m) in whole km/h, and a tap or click on the pill opens the weather panel: Now (sky with its name, village and summit temperature with feels-like, both winds with compass direction, visibility, Top and Valley depth, fresh snow in 24 h) and the 3-day Forecast. Nothing is hover-only.
- **Overlays** (game plan §14), toggled with buttons: snow depth, snow surface, wind, visibility and avalanche danger.
- **Warnings** appear as notifications: storm, strong wind, heavy snow, thunder, avalanche danger 3 or higher, and thaw (rain or heavy melt on the lower mountain).
- **Daily report:** the day's weather, fresh snow and the conditions per piste, in the voice of a resort manager ("Fresh 25 cm above 1,800 m. Upper lifts on wind hold until 10:30.").

## 10. Look and sound

The 3D world shows the weather. Keep it cheap to render ([design system](../design-system/mogul-design.md), art direction):

- Sky colour and light come from the sun position and cloud cover, with the golden-hour tint when the sun is low.
- Falling snow and rain are particle effects near the camera only, not over the whole map.
- Fog and cloud use distance fog and a few cloud layers at the right altitudes, so the "sea of cloud" can be seen from above.
- Wind shows as moving trees, flags at lift stations and blowing snow plumes on ridges.
- Lightning briefly brightens the scene, followed by delayed thunder.
- Snow on the ground changes visually: fresh powder is bright and smooth, groomed corduroy is striped, ice is shiny and grey-blue, slush is darker, and thin snow shows patches of ground.

## 11. Determinism

Weather is **seeded**: the save game stores a seed, and the service derives a seed for each season and each day from it.

- Reloading a save gives the same weather, so the player cannot reroll a bad storm.
- The forecast is generated from the same seeds plus forecast error. The real weather does not change because the player looked at the forecast.
- Any part of the season can be generated again for testing, by date.

## 12. MVP scope

The first playable version (game plan §15) needs a small part of this:

- **In:**
  - The seasonal climate curve with altitude.
  - A simple pattern sequence: high pressure, front with snow, showers.
  - Temperature, wind, cloud, snow and rain.
  - Base depth and a simplified surface (powder, groomed, hardpack, icy, slush).
  - One conditions score shared by skiers and snowboarders.
  - Drag-lift closure in strong wind.
  - A 3-day forecast with confidence, and the HUD weather pill with sky icon and wind that opens the weather panel.
  - Top and Valley snow depths, stepped every game hour: fresh snow adds to them, they melt by a fixed amount per degree above 0 °C at that height, and on dry hours below freezing they settle by a small fraction. Both rates are in the `snow` section of `balance.json`. Melt by sun exposure, slope aspect and surface types come with the snow conditions work.
- **Later:**
  - Season characters, foehn, inversions and fog, thunder.
  - The separate skier and snowboarder scores.
  - Avalanche danger and control, freezing rain and icing.
  - The full five-day forecast.
  - Snowmaking by wet-bulb temperature.

## 13. Open questions

- Should the player be able to see the season character early, for example through a long-range forecast bought as research?
- Should weather vary across a large map with several mountains, for example one side of a range under foehn and the other under snow, or is one weather per map enough?
- Should global warming or long-term climate trends play a part over many seasons, or should each season stand alone?
- How punishing should a bad season be? A mild, snowless winter is realistic, but it should not end a new player's game.
