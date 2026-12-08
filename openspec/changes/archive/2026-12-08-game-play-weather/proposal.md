# Proposal

> GitHub issue: [#43 [Game] - Weather service, weather pill and 3-day forecast](https://github.com/hexmasternl/mogul/issues/43)

## Why

Every day of the season looks and plays the same: there is no weather simulation, the HUD weather pill shows fixed placeholder figures (−4 °C, 114 cm Top, 64 cm Valley) and snow only falls when a developer starts it from the Debug controls. Game plan §12 and `docs/weather.md` make the weather service the single source of weather that snow, lifts, visitors and lighting build on, and its MVP part (§12 of that document) is within the first playable target. Snowmaking (#42), avalanche danger (#44) and the map overlays (#59) all wait for it.

## What Changes

- **Weather service:** a seeded, deterministic simulation that gives, for any date, hour and altitude, the air and feels-like temperature, wind (mean, gusts, direction), cloud cover and cloud base, precipitation (intensity and type: snow, sleet, rain) and visibility (Good, Moderate, Poor, Whiteout). It follows the village climate table of `docs/weather.md` §3 with altitude lapse and a daily temperature cycle.
- **Weather patterns:** each day belongs to a multi-day pattern from the MVP set (high pressure, front approaching, frontal snow, showers after the front), chosen through a month-weighted transition table, with small seeded hourly variation.
- **Determinism and saving:** a new game picks a random weather seed; the save stores it with the accumulated snow depths. Reloading gives the same weather; looking at the forecast never changes it. Older saves load with a fixed seed.
- **Snow:** village snowfall feeds the existing `snow-cover` snowfall input instead of the placeholder; fresh snow at each height adds to the Top and Valley snow depths. Snow during the night fast-forward counts. The Debug snowfall controls stay as a development-only override.
- **Weather pill:** keeps temperature and the two snow depths, adds a sky condition icon and the wind in km/h, and opens the weather panel by tap or click.
- **Weather panel:** current conditions and a 3-day forecast by morning and afternoon, each day with a confidence (High, Medium, Low). The forecast is issued once per game day from the same seeds plus forecast error, so it can be wrong in believable ways.
- **Look:** rain near the camera, overcast light, distance fog from visibility and low cloud, and trees swaying with the wind.

Out of scope: season characters, foehn, inversions, fog patterns, storms, spring convection and thunder; snow surface types, settling, melting and rain eroding the base; per-piste conditions scores; lift wind holds; weather warnings as notifications; avalanche danger (#44); snowmaking (#42); weather overlays (#59); visitor demand reacting to weather or the forecast; flags at lift stations; the daily report.

## Assumptions & open questions

Carried over from the issue:

- **Assumption:** the forecast covers the next three days (tomorrow and the two after), by morning (08:00–13:00) and afternoon (13:00–21:00), with confidence High, Medium, Low; it is issued at 08:00 each game day. `docs/weather.md` §12 lists a two-day forecast for the MVP; the issue asks for three with confidence, and this change follows the issue.
- **Assumption:** the MVP pattern set is high pressure, front approaching, frontal snow and showers after the front; the other patterns of `docs/weather.md` §4 come later.
- **Assumption:** snow depths only grow from fresh snow in this change. Settling, melting and rain removing snow come with the snow conditions work. Starting depths stay at today's placeholder values (114 cm Top, 64 cm Valley).
- **Assumption:** `snow-cover` keeps its single input and is fed with the snowfall rate at village height; snow that falls only higher up raises the Top depth but not the visual build-up.
- **Assumption:** the pill's wind is the mean wind at mid-mountain height (1,800 m on the reference mountain); the panel shows village and summit wind.
- **Assumption:** the snowfall Debug controls stay in development builds and override the weather service while set.
- **Assumption:** if `game-play-snowmaking` (#42) lands first, the weather service replaces its placeholder temperature source behind the same `ITemperatureSource` interface; otherwise snowmaking reads the weather service directly.
- **Open question:** should snow cover get a snowfall rate per altitude, so rain in the village and snow higher up both show?
- **Open question:** should the forecast range be a research unlock or upgrade later (`docs/weather.md` §13)?
- **Open question:** should weather warnings (strong wind, heavy snow) arrive as notifications in this change or together with lift wind holds?

## Capabilities

### New Capabilities

- `weather-service`: the simulation of weather: climate curve, altitude, daily cycle, patterns and transitions, the weather elements and visibility, seeded determinism, the Top and Valley snow depths, feeding snow cover, and saving.
- `weather-forecast`: the 3-day forecast by half day with confidence, how it is issued and how its error behaves, and the weather panel that shows it with the current conditions.
- `weather-visuals`: how the weather looks in the 3D world: rain near the camera, overcast light, fog from visibility and cloud base, and wind in the trees.

### Modified Capabilities

- `game-hud`: the weather pill gains a sky condition icon and wind, reads its figures from the weather service, and opens the weather panel by tap or click.
- `snow-cover`: the single snowfall input is supplied by the weather service instead of a placeholder, so a new game no longer always starts without snowfall; the Debug controls become a development-only override.

## Impact

- **Code:** new `Mogul.Simulation.Weather` (climate table, pattern sequence, hourly weather by altitude, forecast, snow depths, `ISnowfallSource` implementation). `GameSession` owns the weather service and steps it hourly, including the night fast-forward. `UI/Hud/WeatherPillController` and the HUD's status source read the weather service; a new weather panel under `UI/Hud`. Presentation: rain particles, overcast light on top of `daylight-cycle`, distance fog, tree wind parameter.
- **Saving:** a new weather snapshot section (seed, snow depths); `SaveFormat.Current` goes up by one; the migration adds a fixed seed and the placeholder depths.
- **Docs:** `docs/weather.md` §9 and §12 updated to note the 3-day forecast with confidence in the first version.
- **Related issues:** #42 snowmaking consumes the temperature; #44 avalanche danger and #59 overlays build on the service; #16 calendar (game clock) supplies date and time.
