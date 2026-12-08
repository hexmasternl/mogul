## Context

- `docs/weather.md` describes the full weather service; §12 lists the MVP part. `docs/engine.md` §7 puts it in the simulation as `WeatherService`, with particles near the camera, fog settings and cloud layers, and wind zones for trees in presentation; §10 gives weather effects and sky 1 ms per frame.
- Snow today: `Mogul.Simulation.Snow.ISnowfallSource` with `PlaceholderSnowfallSource` (rate set by the Debug controls); `Presentation/Weather/SnowPresenter` and `SnowGlobals` turn the rate into falling snow and build-up; `SaveSnapshot.Snow.NewSnowCm` saves the build-up.
- The HUD weather pill (`UI/Hud/WeatherPillController`) shows temperature and Top/Valley snow from `PlaceholderResortStatusSource` (−4 °C, 114 cm, 64 cm) through `SessionResortStatusSource`. The top-right row is Resort, Time, Weather, Visitors.
- The game clock runs days from 08:00 to 21:00 and fast-forwards the night; the simulation advances only in `GameSession.Step()` (paused at speed 0 after `game-hud-time-controls`).
- There is no game-wide seed; maintenance uses a fixed breakdown seed. Saves are at format version 12.
- `game-play-snowmaking` (#42, proposed in the same triage run) introduces `ITemperatureSource` with a placeholder and says the weather service replaces it.

## Goals / Non-Goals

**Goals:**
- A deterministic weather service that is a pure function of seed, date, hour and altitude for its weather values, and a small saved state for the snow depths.
- The MVP pattern set, climate curve with altitude, daily cycle, wind, cloud, precipitation type and visibility.
- Snow cover and the Top/Valley snow depths driven by the weather.
- The weather pill with sky icon and wind, the weather panel with current conditions and a 3-day forecast with confidence.
- Rain, overcast light, fog and tree sway within 1 ms per frame.

**Non-Goals:** season characters, foehn, inversions, fog and storm patterns, spring convection and thunder; snow surfaces, settling, melting and rain removing snow; conditions scores; lift wind holds; weather warnings; avalanche danger (#44); snowmaking (#42); overlays (#59); weather-driven demand; flags; the daily report; per-location exposure (ridge, forest) beyond height.

## Decisions

### 1. Weather as a function, snow as state

Weather values are computed, not stored: `WeatherService.At(date, hour, altitude)` derives them from the climate table, the day's pattern and seeded noise. Only the snow depths (Top, Valley) and the snow-cover build-up are state, updated once per game hour from the computed precipitation. This makes reload, replay and "the forecast doesn't change the weather" hold by construction, and keeps the save small (seed plus two floats).

Alternative considered: simulating hour by hour with a stored state (pressure, air mass). Rejected: harder to keep deterministic across load and fast-forward, and nothing in the MVP needs it.

### 2. Seeds and the pattern sequence

The save stores a 64-bit weather seed, randomly picked for a new game. A season seed is hashed from the weather seed and the season's start year; a day seed from the season seed and the day index. The season's pattern sequence is generated once from the season seed, walking the month-weighted transition table from 1 November (high pressure start), and cached; it is cheap (at most 181 days). Hourly variation comes from a hash of the day seed and hour, so any hour can be computed in any order. Older saves get the fixed seed `0x77656174` ("weat").

### 3. Climate, altitude and the day

- Daily climate values (high, low, precipitation chance, freezing level) interpolate the §3 table between mid-month anchors, so no month boundary jumps.
- The pattern sets offsets: temperature offset, cloud cover and base, precipitation amount and timing within the day, wind mean and direction. Front approaching always leads to frontal snow; the other transitions are weighted by month.
- Temperature at a height: village value − 0.6 °C per 100 m (no inversions in this version). The daily curve is a cosine from the low just before sunrise (sun times from the daylight cycle's sun calculation) to the high at 14:30, its amplitude scaled down by cloud cover.
- Precipitation at a height scales from 1.0 at the village to 1.75 at 2,400 m and above; type from the snow line (freezing level − 300 m) with the ±200 m sleet band; snow from water with the temperature-dependent ratio (0.7 to 1.5 cm per mm).
- Wind: pattern mean at the village, × 1.5 at 2,400 m, × 2 at 2,800 m and above (linear between); gusts × 1.3 to 1.8 by seeded noise; feels-like from the standard wind-chill formula.
- Visibility: worst of clear air, falling snow by intensity, rain and inside-cloud (height above cloud base), mapped to Good / Moderate / Poor / Whiteout.

### 4. Heights used by the HUD and panel

The service works for any height. The pill and panel use named heights from the map: Village (the valley floor height at the village, 1,200 m on the base map), Mid-mountain (1,800 m), Top (the highest lift top, or the summit of the base map's ski area until a lift exists), Summit (the map's summit). The Top and Valley snow depths live at Top and Village height.

### 5. Hourly step and the night

`GameSession.Step()` checks whether the game hour changed and, for each hour crossed (several during the night fast-forward), adds that hour's fresh snow to the Top and Valley depths. The snow cover's rate (village snowfall) is read from the current hour by `WeatherSnowfallSource : ISnowfallSource`, which replaces `PlaceholderSnowfallSource` in the game scene. The snow-cover presenter integrates the rate over game time as today, so it also builds up during the fast-forward. A paused game crosses no hours.

The Debug snowfall controls wrap the weather source in an override: a set rate or stop wins until "Weather" is chosen again.

### 6. Forecast

At 08:00 each day (and on load) the forecast for the next three days is built from the true weather of those half days plus seeded error from a hash of (weather seed, issue date, target date). Error grows with lead time: day 1 small temperature noise (±1 °C) and snow ×0.8–1.2; day 2 ±2 °C, snow ×0.6–1.4 and a 20% chance of shifting a pattern change by half a day; day 3 ±3 °C, snow ×0.4–1.6 and a 40% shift chance. Confidence is fixed per lead day (High, Medium, Low). Since the forecast is a function of seed and issue date, it is never saved and reloads identically.

### 7. HUD and panel

- `ResortStatus` gets the sky condition and mid-mountain wind; `SessionResortStatusSource` takes temperature, wind, sky and snow depths from the session's weather instead of the placeholder.
- The weather pill becomes a button (min 44×44) adding a sky icon and `NN km/h`; pill text uses tabular digits so its width only changes with digit count. The HUD fit is checked with the widest values (`−12 °C`, `65 km/h`, `999 cm`).
- The weather panel is a UI Toolkit panel under `UI/Hud`, anchored top-right below the HUD row, using the same open/close rules as the other top popups (one open at a time; Close, tap outside, Escape). Sections: Now (current conditions) and Forecast (three day rows, each with confidence and morning/afternoon cells). Sky icons always have a text label.
- Sky condition is derived: precipitation type when precipitating (snow, rain; sleet shows snow), fog when visibility at the village is Whiteout from cloud, else sun / partly cloudy / cloudy by cloud cover (< 30%, 30–70%, > 70%).

### 8. Visuals

- Rain: a particle system near the camera, like the existing falling snow, rate from the precipitation intensity at the camera's focus height; sleet and snow use the existing snow effect.
- Overcast: a multiplier on the daylight cycle's sun intensity (down to 0.3 at full cover), lower shadow strength, and a grey blend of the sky and ambient colours. The daylight cycle stays the owner of sun direction and day/night levels.
- Fog: URP distance fog density from visibility at the camera's focus point; a few flat cloud layer meshes at the cloud base so the upper mountain disappears into cloud from below.
- Wind: one `WindZone` driven by the mean wind at forest height, plus a global wind strength shader value read by the tree material, so instanced trees (drawn by `TerrainTreeRenderer`) sway without per-tree work.
- All values are interpolated between hours with the clock's `Alpha` so nothing steps.

### 9. Saving

A new `WeatherSnapshot` holds the weather seed and the Top and Valley depths. `SaveFormat.Current` goes up by one (the next free version when this change is applied); the migration from the previous version writes the fixed seed and 114 cm / 64 cm. The `[NotSaved]` reflection test covers the new fields. Snow-cover build-up keeps its existing snapshot.

### 10. Snowmaking temperature

The weather service implements `ITemperatureSource` if `game-play-snowmaking` has landed (wet-bulb as air temperature − 1 °C until humidity exists); otherwise it exposes the same air temperature by height for snowmaking to use when it lands.

## Risks / Trade-offs

- [Climate tuning by hand may drift from the table] → a batch test generates 200 seasons and checks monthly averages and precipitation days against the table within tolerance.
- [Snow depths only grow, unrealistic by April] → stated as an assumption; settling and melting come with the snow conditions work. The pill still behaves sensibly within one season.
- [Snow cover has one rate, fed from the village] → snow only higher up raises the Top depth but not the visual build-up; recorded as an open question.
- [Wider pill may crowd the top-right row at 4:3, largest scale] → fit test with widest values; if needed the pill drops the unit spacing or uses a compact wind icon.
- [Fog and cloud layers cost GPU on integrated graphics] → measured against the 1 ms budget; cloud layers are a few transparent quads, fog uses built-in URP fog.
- [Existing games change: snow may start falling on load] → expected; older saves get the fixed seed, so a given old save always gets the same weather.

## Migration Plan

Save format goes up by one with a migration adding the fixed seed and placeholder depths. `PlaceholderSnowfallSource` stays as the Debug override's base in tests. No rollback beyond reverting the change; older builds cannot load the new save version, as with every format bump.

## Open Questions

- Should snow cover get a snowfall rate per altitude, so rain in the village and snow higher up both show?
- Should the forecast range be a research unlock or upgrade later (`docs/weather.md` §13)?
- Should weather warnings (strong wind, heavy snow) arrive as notifications in this change or with lift wind holds?
- Is 1,800 m the right height for the pill's wind, or should it be the wind at the highest lift?
