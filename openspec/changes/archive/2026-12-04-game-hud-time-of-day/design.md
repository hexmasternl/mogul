# Design

## Context

- **Simulation:** `GameSession` owns a `FixedStepClock` with 0.1 s steps. `SimulationRunner` advances the session every frame by `Time.deltaTime × GameSpeed`, where `GameSpeed` is simulation seconds per real second and defaults to 1. Lifts, cabins and tows move in these simulation seconds at their real speeds. There is no calendar, time of day or sun model.
- **Scene:** the Game scene has one directional `Sun` light, set up by `GameSceneSetup` at a fixed south-west 25° afternoon angle. The scene also has a gradient (trilight) ambient, a sky and distance fog. `SnowPresenter` has its own placeholder clock of 1 game hour per 6 real seconds.
- **HUD:** `GameHud.uxml` has a `hud-top-right` group holding `resort-pill`, `weather-pill` and `visitors-pill`, built by `game-player-hud` and `game-hud-resort-menu`. `HudController.Tick(unscaledTime)` polls the views about every 0.25 s.
- **Saving:** `game-save-game` defines `SaveFormat.Current = 1`, a `SaveSnapshot` with a `ClockSnapshot` (steps, step seconds, remainder) and a `Migrations.Run` chain.
- **Docs:** `docs/seasons.md` §2–§3 describes the calendar, the clock speed, the night fast-forward and the NOAA sun calculation at 46°N with the +30/+90 min clock convention. `docs/simulator.md` §3 puts the clock in the simulator.

Constraints:
- Assembly rules (`docs/engine.md` §5): the simulation is pure C#, deterministic, and knows nothing of Unity scenes or the UI. Presentation reads the simulation, and the UI reads read-only views.
- UI budget: 1 ms per frame. The pill text changes at most once a second at normal speed.

## Goals / Non-Goals

**Goals:**
- One authoritative calendar in the simulation, deterministic in fixed steps and fully covered by edit-mode tests.
- A sun model that matches the seasons.md §3 table and can later feed snow melt and lift hours.
- Lighting that reads clearly as night, dawn, day and dusk, and stays playable at night.

**Non-Goals:**
- Speed and pause buttons, a calendar panel, season phases and the end of the season.
- Changing how fast lifts, cabins or snow move (see decision 2).
- Theme switching at dusk, moonlight and night skiing.

## Decisions

### 1. `GameCalendar` counts whole game seconds from an epoch

`Mogul.Simulation/Time/GameCalendar` holds a `long GameSeconds` counted from 1 November 2026 00:00 standard time. It derives the following from it:
- the local date and time (with summer time applied)
- the weekday
- `IsNight`, true from 21:00 to 08:00
- day-of-year values for the sun model

The epoch is fixed in code. Later maps or scenarios can pass another start moment. A new game sets `GameSeconds` to 8 × 3600 (08:00 on 1 November).

*Why whole seconds:* a `long` is exact and cheap to compare, and the day and night rates are chosen so that every step adds a whole number of seconds (decision 3). There is no floating-point drift over a 181-day season.

*Why derive the date instead of storing `DateTime`:* the simulation stays culture-free and deterministic. `System.DateTime` is used only to turn a day number into year, month and day, and that conversion is exact.

### 2. Calendar time is decoupled from physical motion

The calendar advances by `stepSeconds × rate` game seconds on every fixed step. `stepSeconds` is the 0.1 s simulation step, and the rate is 60 by day. Lifts and other physical motion keep using the simulation seconds of the step. `SimulationRunner.GameSpeed` stays the overall speed factor: it multiplies both, so 2× doubles the calendar and the lifts.

*Why:* at 60×, lifts moving in calendar time would run visibly 60 times too fast (a 5 m/s cable at 300 m/s). The simulator's full game-time model (simulator.md §3) can unify the two later, when visitors ride lifts for a set number of game minutes.

*Alternative considered:* running the whole simulation at 60 game seconds per real second. This was rejected for now because it breaks the lift and tow visuals that are already built.

### 3. Day rate and night fast-forward

- **Day (08:00 to 21:00):** the rate is 60, so each 0.1 s step adds 6 game seconds.
- **Night (21:00 to 08:00, 39,600 s):** the rate is chosen so that the night passes in `NightRealSeconds = 10`, which gives 3,960 or 396 game seconds per step. On nights that change summer time (decision 4), the wall-clock night is one hour shorter or longer. The rate is fixed and the duration follows, so it stays about 10 s (9 to 11 s).
- **Boundaries:** a step that crosses 21:00 or 08:00 is split. The part before the boundary uses the old rate, and the remainder of the step uses the new rate, so the clock lands on 08:00:00 exactly.
- **Tuning:** `DayRate` and `NightRealSeconds` are constants in `GameClockSettings`, so playtesting can tune them in one place.

The game day starts at 08:00 and ends at 21:00 because the issue asks for that. Lift opening hours (seasons.md §5) are a later change and will fall inside this window.

### 4. Summer time

Summer time runs from the last Sunday of March, 02:00, to the last Sunday of October, 03:00, as in the European rule. `GameCalendar` keeps `GameSeconds` in standard time and adds one hour when it shows local time during summer time. The 21:00 and 08:00 boundaries are local times, so after the change the morning starts at 08:00 summer time. The change always falls inside the night fast-forward, so the player never sees the clock jump.

### 5. `SunPosition`: NOAA approximation at 46°N

`Mogul.Simulation/Time/SunPosition` is a pure static class: `(dayOfYear, year, minutesOfDayLocal, utcOffsetMinutes, latitude) → (elevationDeg, azimuthDeg)`.
- The method follows the NOAA general solar position: the fractional year gives the equation of time and the declination, then the true solar time gives the hour angle, the elevation and the azimuth (clockwise from north).
- The clock convention is that local clock time = local solar time + 30 min, or + 90 min in summer time (seasons.md §3). The longitude is folded into that offset, so the model needs only the latitude.
- `SunTimes(date)` finds sunrise and sunset at −0.833° and civil dawn and dusk at −6° by bisection over the day. These feed the HUD icon, the tests and later lift hours.
- The constants `Latitude = 46` and `ClockOffsetMinutes = 30` live in `GameClockSettings`. Raising the offset (decision 9) shifts every sun time later.

### 6. `DaylightPresenter` drives the light

`Mogul.Presentation/Lighting/DaylightPresenter` runs every frame after the `SimulationRunner`. It reads the calendar, interpolates the game time with `Alpha` between steps so the light never steps, and computes the sun position. It then sets:
- **Sun light:** rotation from the elevation and azimuth. The intensity is 0 below −0.833°, ramps up to full by 10° (smoothstep), and keeps the existing day value of 1.6 as the maximum. The colour is lerped from the golden-hour tint below 10° to the current `SunColour` above 20°. Shadows are on only while the intensity is above zero.
- **Ambient (trilight) and fog colours:** blended between night, twilight and day palettes by elevation (night at −6° or lower, day at +6° or higher). The night palette is a dim blue that keeps terrain and lifts readable.
- **Sky:** the gradient sky's tint and exposure follow the same blend.

The palettes are values in a `DaylightSettings` ScriptableObject, so the art can be tuned without code changes. The `Sun` light and sky set up by `GameSceneSetup` stay. The presenter is added to the scene by `GameSceneSetup` and only overrides their values at runtime.

### 7. Time pill

- **Element:** `GameHud.uxml` gets a `time-pill` element (a `VisualElement`, not a `Button`, set to `picking-mode="Ignore"` for its children) between `resort-pill` and `weather-pill`. It has a sun/moon icon and a `figure` label using tabular digits.
- **Text:** `HudFormat.DateTime(weekday, day, month, hour, minute)` builds the text with invariant English abbreviations (`Sun 1 Nov · 08:00`). Localisation is out of scope.
- **Updates:** `TimePillController` reads an `IGameClockView` (date parts, `IsSunUp`) on the existing HUD poll of about 0.25 s. It sets the text only when the minute changes, which is about once a second at normal speed and every poll during the night fast-forward.
- **Night fast-forward:** the pill shows the clock racing to 08:00, which tells the player that the night is passing.
- **Width:** the pill reserves the width of the longest text (`Wed 30 Sep · 23:59`), so the top bar does not re-flow as the text changes.

### 8. Saving

- `SaveFormat.Current` goes to 2.
- `SaveSnapshot` gains a `CalendarSnapshot { long GameSeconds; }`. The partial step is already in `ClockSnapshot.Accumulated`.
- `GameSession.Capture()` and `GameSession.Restore()` include the calendar.
- The v1→v2 migration adds `Calendar.GameSeconds = 8 × 3600`, which gives 1 November 2026 at 08:00.
- The save-completeness test from `game-save-game` must pass with the new field.

### 9. Open: sunrise time versus the issue

The issue describes 08:00 as dark, with sunrise around 09:00 and sunset around 16:30. On 1 November, the astronomy in seasons.md gives a sunrise of 07:09 and a sunset of 17:18. This design follows seasons.md, because it is the authoritative design document and is date-correct all season. If the team prefers the issue's feel, there are two options:
- Raise `ClockOffsetMinutes`. At +120 min, sunrise on 1 November is about 08:40 and sunset about 18:50: the start is darker, but the evenings are lighter.
- Replace `SunPosition` with a stylised curve fitted to 09:00 and 16:30. This is simple, but it breaks the link to the seasons.md table and to later melt calculations.

Neither option changes the API, so the decision can be made during or after applying this change.

## Risks / Trade-offs

- **Two time scales (calendar versus physics)** can confuse later systems, for example "a lift ride takes 5 game minutes" against 5 real minutes. *Mitigation:* the name `GameCalendar` and the docs on `GameSession.Advance` make the split explicit, and simulator.md §3 is revisited when visitors arrive.
- **Night readability:** a dark scene can make building hard. *Mitigation:* the night palette keeps a floor brightness, and the night passes in about 10 s.
- **Fixed sun angle in existing play-mode tests or screenshots:** tests that depend on the old lighting may change. *Mitigation:* those tests set a fixed calendar time, or turn off the `DaylightPresenter`.
- **Snowfall placeholder clock** stays at 6 s per game hour, which is out of step with the calendar. This is accepted: it moves to the calendar when the weather service lands.

## Migration Plan

Version-1 saves are migrated on load (decision 8). There are no other data migrations.
