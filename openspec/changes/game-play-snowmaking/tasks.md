# Tasks

## 1. Simulation: temperature, water and production

- [ ] 1.1 Add `ITemperatureSource` and `PlaceholderTemperatureSource` (village −4 °C, 0.65 °C per 100 m, wet-bulb = air − 1 °C) (design §3). Verify with edit-mode tests: the wet-bulb temperature 400 m above the village at −4 °C is −7.6 °C; setting the village temperature changes it.
- [ ] 1.2 Add `Mogul.Simulation.Snowmaking` with `Reservoir` (capacity 30,000 m³, starts full, refill 150 m³ per game hour) and `CannonLine` (slope id, reservoir id, cannon positions, pipeline points, plan, made snow), owned by a `SnowmakingSystem` on the game session (design §1, §2). Verify with edit-mode tests: a new reservoir holds 30,000 m³; 10 idle hours from 10,000 m³ give 11,500 m³; the level never exceeds capacity.
- [ ] 1.3 Implement production on simulated time: output share by wet-bulb temperature, snow and water per cannon-hour, even sharing of short water, made snow per slope by volume over area (design §4). Verify with edit-mode tests: no output at −1 °C; 10 m³ at −2 °C and 40 m³ at −10 °C per cannon-hour; 12 cannons on 18,000 m² add about 2.7 cm per hour; an empty reservoir with 12 cannons gives 300 m³ of snow in an hour; other slopes don't change; the same result at different step sizes and game speeds.
- [ ] 1.4 Implement the plans Off, Base layer (default, below 60 cm) and Maintain (18:00–08:00, below 80 cm) and a `GameSession.SetSnowmakingPlan` command (design §5). Verify with edit-mode tests for each plan, including Maintain waiting until 18:00 and Base layer stopping at 60 cm.

## 2. Slope snow base and thin-snow closure

- [ ] 2.1 Compute each slope's snow base: natural snow at its lowest point (Valley/Top interpolation by height, clamped, plus `SnowAccumulator.NewSnowCm`) plus made snow (design §6). Verify with edit-mode tests: Valley 20 cm, Top 60 cm, lowest point at the village height and 15 cm made snow give 35 cm; a slope halfway up gives 40 cm natural snow.
- [ ] 2.2 Close slopes below 30 cm for thin snow: `ResortNetwork` skips them for new runs, visitors on them finish, they reopen at 30 cm, and each change raises a notification. Verify with edit-mode tests on the fake world: a slope at 20 cm is not chosen; made snow bringing it to 30 cm reopens it; two notifications are raised; with the placeholder depths (64 and 114 cm) no slope closes.
- [ ] 2.3 Add the development-only Debug controls for the village temperature (−20 to +10 °C) and the natural Valley and Top depths, working by click and tap. Verify that they change production and closure in a development build and are absent from a release build.

## 3. Costs

- [ ] 3.1 Add the reservoir (Tl 1,000,000, Tl 10 per hour), cannon (Tl 30,000, Tl 30 per hour at full output) and pipe (Tl 150 per metre) prices to `DefaultPrices` and price a line through `CostCalculator` (design §2, §7). Verify with edit-mode tests: 12 cannons and 400 m of pipe cost Tl 420,000.
- [ ] 3.2 Accrue snowmaking costs in their own `RunningCosts` and book them hourly as a separate amount; keep Snowmaking totals for today and this season (reset 1 November) (design §7). Verify with edit-mode tests: one reservoir and 10 full-output cannons book Tl 310 in an hour, separately from the other running costs; part hours and game speed give the same totals; the balance may go negative.

## 4. Build tool

- [ ] 4.1 Add the Snowmaking option to the build row and the picker with Reservoir and Snow cannons cards and Cancel. Verify with edit-mode UI tests: the option is last in the row at the shared size; the cards show name, price and description; Cancel brings the Build button back.
- [ ] 4.2 Implement reservoir placement on the `service-build-tool` pattern (preview, mouse and touch moving, rotate, validity reasons, tree marks, Place, Back, Cancel). Verify with edit-mode tests: a valid spot builds a full reservoir and charges Tl 1,000,000; a built slope gives "space taken"; ground steeper than 10° gives "too steep"; Cancel leaves no trace.
- [ ] 4.3 Implement slope choice and the automatic line layout: highlight slopes, "Build a reservoir first" without a reservoir, cannons every 50 m along the left edge, pipeline from the nearest reservoir, count, length and price in the step bar, the "already has snowmaking" and "too far from a reservoir" checks, Confirm, Back and Cancel (design §2). Verify with edit-mode tests: a 600 m slope gets 12 cannons; the pipeline starts at the nearest of two reservoirs; a pipeline over 3,000 m is refused; Confirm builds the line on Base layer and charges the price; Cancel leaves nothing.
- [ ] 4.4 Check every control of the tool for 44×44 px targets, tap and click alone, and the optional Enter, Q, E and Escape shortcuts. Verify with edit-mode UI tests for a touch-only build of a reservoir and a line.

## 5. Details panels

- [ ] 5.1 Add the reservoir details panel (common facts, water level, refill, cannons running of connected, Snowmaking today and this season) and draw its pipelines while it is selected (design §8). Verify with edit-mode UI tests: the values match the simulation and update while open; pipelines are drawn only while selected.
- [ ] 5.2 Make cannons selectable as their line and add the line details panel (slope, cannons, pipe length, reservoir, Off / Base layer / Maintain control, made, natural and base snow, Open or "Closed: too little snow" with an icon). Verify with edit-mode UI tests: tapping Maintain sets the plan at once; the thin-snow state shows text and icon; every control is at least 44×44 px.

## 6. Models and look

- [ ] 6.1 Build the reservoir (pond, pump house) and fan-gun cannon models in the design system's low-poly style, with the shared snow-collecting look on the pump house and cannons. Verify in the Game scene in daylight and at night that they read clearly at the default camera distance and collect snow like shack roofs.
- [ ] 6.2 Add the pooled, distance-culled snow plume that follows the output share and fades within 3 seconds, and the dashed pipeline line on the terrain. Verify in a development build with the Debug temperature control: plumes appear below −2 °C wet-bulb and fade when warmed up; frame time with 40 running cannons stays within the profiling budget in `docs/engine.md`.

## 7. Saving

- [ ] 7.1 Add `SnowmakingSnapshot` (reservoirs, lines, plans, made snow, accrued cost, totals), bump `SaveFormat.Current` to the next free version, and migrate older saves to an empty state (design §10). Verify with tests: a round trip of a reservoir at 12,000 m³ and a line on Maintain with 25 cm made snow; an older save loads with no snowmaking and 0 cm made snow; the `[NotSaved]` reflection test passes.

## 8. Docs and integration check

- [ ] 8.1 Update `docs/slopes.md` §6 (snow base, 30 cm threshold, snowmaking tool), `docs/weather.md` §6 and `docs/financial.md` §4 to match the specs, and link them to `specs/snowmaking`. Verify the text matches the specs and the links resolve.
- [ ] 8.2 In a play-mode scenario on 1 November, set the natural depths to 10 cm (Valley) and 30 cm (Top) and the village temperature to −6 °C, build a slope and a lift, a reservoir and a cannon line, open the resort and run two nights. Verify: the slope starts closed for thin snow; the cannons run and show plumes; Snowmaking bookings appear hourly; the slope reopens once its base reaches 30 cm and visitors ski it; saving and continuing gives the same state.
