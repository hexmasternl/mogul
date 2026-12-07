# Seasons

> How time passes in Mogul: the winter season, the calendar inside it, daylight, and what changes from week to week.
> Expands §12 of the [game plan](game-plan.md).

## 1. What a season is

A **season** is one winter of play. It always runs from **1 November to 30 April** inclusive:

| | |
| --- | --- |
| Start | 1 November, 00:00 |
| End | 30 April, 24:00 |
| Length | 181 days (182 when the season contains 29 February) |
| Name | Both calendar years, e.g. **Season 2026/27** |

The game always knows the real calendar date: weekday, month, holidays, and sunrise and sunset. Everything in this document follows from that date.

Between seasons is the **off-season** (1 May to 31 October). It is not played day by day. It is a build phase that ends when the next season starts (see §7).

The player's first season starts on **1 November 2026**. Later maps or scenarios may choose another start year; the rules stay the same.

## 2. Game time

### Clock and speed

The game keeps a clock in game seconds. Time runs only during play and stops when paused. A new game starts **paused** at Sunday 1 November 2026, 08:00, and so does a loaded save; the speed is not saved. While paused, nothing is simulated (no running costs, lifts or visitors move), but the camera, every build tool, menus, panels and saving keep working, so the first lift, slope and accommodation can be built before time runs.

| Speed | Factor | Daytime | Night (lifts closed) |
| --- | --- | --- | --- |
| Pause | 0 | stopped | stopped |
| Play | 1× | 1 real second = 60 game seconds (1 game minute) | about 10 real seconds |
| Fast forward | 3× | 1 real second = 3 game minutes | about 3.3 real seconds |
| Hyper speed | 10× | 1 real second = 10 game minutes | about 1 real second |

- A skiing day (08:00 to 21:00) takes about **13 real minutes** at Play, about 4.3 at Fast forward and about 78 seconds at Hyper speed.
- **Night fast-forward:** between lift closing and the next morning, nothing the player controls happens (grooming and snowmaking run automatically). The night runs faster than the day and scales with the speed like everything else (game-clock spec). It shows a short dusk-to-dawn sky transition rather than a cut.
- The speed scales the whole simulation: the same fixed steps run in the same order at every speed and none is ever skipped, so the result is the same whatever the speed.
- Once night skiing is researched (§5), floodlit lifts keep the evening at normal speed until they close.
- **Controls:** a group of four buttons (Pause, Play, Fast forward, Hyper speed) in the top-left corner, directly below the money pill, each at least 44×44 reference pixels; the selected one shows the `brand` fill and ring. Click or tap picks a speed (touch-ready). Keyboard shortcuts are optional extras: **Space** toggles Pause and the last running speed (Play on a new game), **1**, **2** and **3** pick Play, Fast forward and Hyper speed. They do nothing while a text field has focus. See `openspec/changes/game-hud-time-controls` (spec `time-controls`).
- A "skip to morning" button and auto-pause while a panel is open are not part of the game yet.

These values are starting points for playtesting, not fixed rules.

### The day loop

Each game day has the same steps:

1. **Night:** grooming, snowmaking and overnight snowfall. Guests arrive and leave on change-over days.
2. **Dawn:** the weather for the day is decided and shown (forecast panel).
3. **Lifts open:** see §5 for opening times.
4. **Skiing day:** guests ride, ski, eat and spend.
5. **Lifts close.**
6. **Daily report:** income, expenses, guests and satisfaction, shown as a short notification. The full report is in the finance panel.

## 3. Daylight

### Reference latitude

Mogul takes place at **46° north**. That is the latitude of the French and Swiss Alps, central Mongolia and Washington State. Sunrise, sunset and the sun's height are calculated for 46°N on the actual date.

### Game clock convention

Real places at 46°N run on different time zones, so the game uses one fixed convention:

- **Standard time (1 November to the last Saturday of March):** solar noon falls at about **12:15–12:45** on the clock, the same as in the French Alps. This is local solar time plus 30 minutes.
- **Summer time (from the last Sunday of March):** clocks go forward one hour, following the European rule. Sunrise and sunset then jump an hour later. In 2027 this is 28 March.

### Sun times through the season

These times are calculated for 46°N and use the game clock. Civil dawn and civil dusk are when the sun is 6° below the horizon. They are when the sky is light enough to work outside without lights.

| Date | Civil dawn | Sunrise | Solar noon | Sunset | Civil dusk | Day length | Sun height at noon | Sun rises in the |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 Nov | 06:38 | 07:09 | 12:14 | 17:18 | 17:49 | 10 h 09 | 30° | ESE (110°) |
| 15 Nov | 06:57 | 07:30 | 12:15 | 17:00 | 17:32 | 9 h 30 | 26° | ESE |
| 1 Dec | 07:17 | 07:51 | 12:19 | 16:48 | 17:21 | 8 h 57 | 22° | SE |
| 21 Dec (shortest day) | 07:34 | 08:09 | 12:28 | 16:47 | 17:22 | 8 h 38 | 21° | SE (125°) |
| 1 Jan | 07:37 | 08:12 | 12:33 | 16:54 | 17:29 | 8 h 42 | 21° | SE |
| 15 Jan | 07:35 | 08:08 | 12:39 | 17:09 | 17:43 | 9 h 01 | 23° | SE |
| 1 Feb | 07:21 | 07:53 | 12:43 | 17:33 | 18:05 | 9 h 40 | 27° | ESE |
| 15 Feb | 07:03 | 07:34 | 12:44 | 17:54 | 18:25 | 10 h 20 | 31° | ESE |
| 1 Mar | 06:41 | 07:11 | 12:43 | 18:15 | 18:45 | 11 h 04 | 36° | ESE |
| 15 Mar | 06:15 | 06:45 | 12:40 | 18:34 | 19:04 | 11 h 49 | 42° | E |
| 27 Mar (last day of standard time) | 05:52 | 06:22 | 12:36 | 18:50 | 19:20 | 12 h 29 | 46° | E |
| 28 Mar (summer time starts) | 06:50 | 07:20 | 13:36 | 19:52 | 20:22 | 12 h 32 | 47° | E |
| 1 Apr | 06:42 | 07:12 | 13:34 | 19:57 | 20:27 | 12 h 45 | 48° | E |
| 15 Apr | 06:14 | 06:45 | 13:30 | 20:15 | 20:46 | 13 h 30 | 53° | ENE |
| 30 Apr | 05:47 | 06:20 | 13:27 | 20:35 | 21:07 | 14 h 15 | 59° | ENE (68°) |

The season starts with 10 hours of daylight, drops to under 9 hours around Christmas and ends with more than 14 hours. The noon sun nearly triples in height, from 21° to 59°, which matters for snow (§4).

### How the game calculates it

The game does not store this table. It calculates the sun's position for any date and minute, so it stays correct across years and leap years:

- **Inputs:** day of year, clock time, latitude (46°N), the clock offset (+30 min, +90 min in summer time).
- **Method:** the standard NOAA solar position approximation. It gives the sun's declination and the equation of time from the day of year, then the hour angle, elevation and azimuth. It is accurate to about a minute, which is more than enough.
- **Sunrise and sunset** are when the sun's centre is 0.833° below the horizon (this accounts for the sun's radius and atmospheric refraction). Civil dawn and dusk use −6°.
- **Mountains block the sun.** These times are for a flat horizon. In the 3D world, the sun direction comes from the same calculation, and the terrain casts real shadows. A valley floor can therefore stay in shade for an hour after "sunrise", and north faces may get no direct sun in December. This is intended and drives gameplay (§4).

### Light and atmosphere

The sun position drives the lighting directly:

- **Golden hour:** while the sun is below about 10° elevation, the light warms up to the golden-hour tint. This matches the gold headings in the [design system](../design-system/mogul-design.md). In December the sun never climbs much above 20°, so the whole short day has low, warm, raking light. In April, golden hour is only at the start and end of the day.
- **Blue hour:** between sunset and civil dusk, the scene shifts to cool blue, and the UI can switch to the **Night skiing** theme.
- **Night:** moonlight is optional and out of scope for the MVP. Village lights and floodlit pistes are the main night light sources.

## 4. What daylight and the date change

| System | Effect |
| --- | --- |
| **Lift hours** | Opening and closing times follow daylight (§5). |
| **Snow** | Sun height and day length drive melt. South-facing slopes soften from February and turn slushy in the afternoon from March. North faces keep good snow longest. In December and January, shaded areas hardly melt at all. |
| **Temperature** | The coldest weeks are mid-December to mid-February. Spring days are warm in the sun and cold at night, which gives icy mornings and soft afternoons. |
| **Snowmaking** | Possible only when it is cold enough, usually at night. In November, this decides whether the resort can open on time. |
| **Guests** | Demand follows the season phases (§6), weekends and holidays. Spring guests value sunny terraces; midwinter guests value snow quality and short queues. |
| **Mood** | Lighting, sky colour, and how busy the village looks change with the date. A December evening should look different from an April afternoon. |

Weather (snowfall, storms, wind) adds day-to-day variation on top of these seasonal trends. See [weather.md](weather.md).

## 5. Lift operating hours

By default, lift hours follow daylight. The player can override them per lift.

- **Opening:** 08:30, or 15 minutes after sunrise if that is later.
- **Closing:** 30 minutes before sunset, rounded down to the quarter hour. It is never earlier than 16:00 and never later than 17:30.

| Period | Typical default hours |
| --- | --- |
| December–January | 08:30 – 16:15 |
| February | 08:30 – 17:00 / 17:15 |
| March | 08:30 – 17:30 |
| April (summer time) | 08:30 – 17:30 |

After closing, ski patrol sweeps the pistes. Lifts that stay open after sunset need floodlights (**night skiing**, a later research item), and the pistes they serve need lighting too.

## 6. Phases of the season

The season is a sequence of phases. Each sets base guest demand (as a share of the peak, before reputation, weather and prices) and has its own feel.

| Phase | Dates (typical) | Base demand | What happens |
| --- | --- | --- | --- |
| **Preparation** | 1 Nov → opening day | 0 | Lifts are closed. The player builds, makes snow and grooms. The phase ends early as soon as the resort is ready (see below). The first season's tutorial takes place here. |
| **Opening and early season** | Opening day (the first day the resort is ready, the first Saturday of December at the latest) → 19 Dec | 0.3 | Few guests and a thin snow base. Not every piste can open. |
| **Christmas and New Year** | 20 Dec → 6 Jan | 1.0 | The busiest weeks. Queues, full hotels and the highest prices. The shortest days of the year. |
| **January** | 7 Jan → end of January | 0.5 | Cold, quiet, usually the best snow. Good for discount weeks and groups. |
| **February holidays** | About 1 Feb → 10 Mar | 0.9 | School holidays in rolling waves. A long, high peak. |
| **Spring skiing** | About 10 Mar → end of April | 0.6 | Long sunny days, soft afternoon snow, busy terraces. Lower slopes start to struggle. |
| **Easter** | Good Friday → Easter Monday, plus the week around it | 0.8 | A short peak. Easter moves between 22 March and 25 April (2027: 28 March; 2028: 16 April; 2029: 1 April), so some seasons have Easter in deep spring snow and others in slush. |
| **Closing** | Last 2 weeks of April | 0.25 | Low runs close as the snow fails; high runs carry on. The season ends on 30 April at the latest. |

**What the game does now:** the resort opens by itself on the first game day it is **ready**: it has at least one ski loop (a lift whose top connects to a slope that leads back to a lift) and at least one apartment, hotel or parking lot. When that day comes before the first Saturday of December, it becomes the opening day, and from then until 19 December the early-season demand of 0.3 applies. A resort that is never ready in November opens on the first Saturday of December. Once open, it stays open for the rest of the season, also when the loop is broken later (guests then stay in). On the opening day the day's arrivals come at once, and for the first 7 days at least one stay-guest group arrives each day ([visitors.md](visitors.md) §5). The player gets one notification that the resort is open. There is no snow-base check yet. See the [resort-opening](../openspec/changes/game-play-resort-opening/specs/resort-opening/spec.md) spec.

**Later:** the player chooses the **opening day** and the **closing day**, and can keep a ready resort closed. The game shows whether the snow base allows them. Opening late loses income; opening on thin snow hurts reputation. The automatic opening above is the default such a control overrides.

### Weekly rhythm

- **Saturday is change-over day.** Week guests leave in the morning and new ones arrive in the afternoon. Accommodation and traffic peak on Saturday.
- **Weekends** add local day skiers: about +40% on Saturday and Sunday in non-holiday weeks. During holiday weeks every day is busy.
- **Weekdays** in January and late March are the quietest days of the season.

### Pricing by period

The player can set lift-pass prices for **peak** (Christmas, February holidays, Easter), **standard** and **low** periods. The calendar shows which period each week falls in.

## 7. End of season and off-season

On 30 April (or on the closing day the player chose), the season ends:

1. **Season summary:** guests, income, expenses, profit, reputation change, best and worst lifts, milestones reached. Shown as a full-screen report.
2. **Off-season build phase:** time stops. The player builds, upgrades, researches and plans with the money earned. Projects have build times measured in off-season weeks, so the off-season has a fixed budget of time (May to October, 26 weeks).
3. **New season:** when the player is ready, or when the off-season weeks run out, the next season starts on 1 November with preparation.

A later option (game plan §12) is a playable summer season with hiking and biking. The calendar already supports it because the date is always known.

## 8. Calendar data the game needs

| Data | Rule |
| --- | --- |
| Date and weekday | Gregorian calendar, including leap years. |
| Season and phase | From the date, plus the player's opening and closing days. |
| Easter Sunday | Calculated each year with the standard Gregorian Easter algorithm. |
| Summer time | Starts on the last Sunday of March (and ends on the last Sunday of October, outside the season). |
| Sun position | Calculated each game minute (§3). |
| Holiday windows | Fixed for Christmas and New Year; February holidays as rolling waves; Easter week from Easter Sunday. |

## 9. MVP scope

The first playable version (game plan §15) needs only part of this:

- **In:** calendar date and weekday, the 1 November to 30 April season, the day loop, pause and speed controls with night fast-forward, calculated sun position driving lighting and shadows, lift hours from daylight, phase-based demand, and a simple season-end summary.
- **Later:** weather, snow melt by sun exposure, snowmaking, Easter and holiday waves, per-period pricing, night skiing, the off-season build-time budget, and the summer season.

## 10. Open questions

- Is about 12 to 13 hours of play per season at 1× the right length, or should a season be shorter?
- Should the latitude vary per map (for example 44°N to 48°N), or stay fixed at 46°N?
- Should the clock use the European summer-time date (last Sunday of March) everywhere, or follow the map's region?
- Does a skipped or very short off-season need a penalty, or is it purely the player's choice?
