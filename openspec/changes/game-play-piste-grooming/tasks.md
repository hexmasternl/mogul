# Tasks

## 1. Simulation: slope grooming state

- [x] 1.1 Record the build date on `Slope` (and in `structure-details` facts) and add `Mogul.Simulation.Grooming` with a `SlopeGrooming` record per slope (`BuiltOn`, `GroomingOn` = true, `LastGroomed` = `BuiltOn`) owned by a `GroomingSystem` on the game session (design §1). Verify with edit-mode tests: a slope built on 3 December 2026 has that build date, grooming on and last groomed 3 December 2026.
- [x] 1.2 Derive days ungroomed, mogul level (5 / 8 / 11 days) and current colour (one step harder from level 1, black stays black as "Black (moguls)") (design §2). Verify with edit-mode tests for each scenario of *Mogul level from days ungroomed* and *Current colour*, including a slope built in the day counting 1 day the next morning.
- [x] 1.3 Add `GameSession.SetSlopeGrooming(slopeId, on)`, working while paused. Verify with edit-mode tests: the switch toggles at once and a switched-off slope is left out of the next run.

## 2. Groomers and the night run

- [x] 2.1 Give each Maintenance garage 2 groomers with a kind (standard 3 ha/h for green, blue and red; winch 1.5 ha/h for all colours), pooled into one fleet (design §3). Verify with edit-mode tests: 2 garages give 4 standard groomers; a standard groomer can groom a red slope at mogul level 1 but not a black slope.
- [x] 2.2 Implement `NightGroomingPlanner` at 19:00: candidate order, earliest-finish groomer, straight-line travel at 15 km/h, home by 08:00, skipping slopes that don't fit (design §4). Verify with edit-mode tests for each scenario of *Night grooming run*: oldest first, small slope fills the gap, too big for one garage over several nights, no garage; the same plan for the same state.
- [x] 2.3 Step the run through the fast-forwarded night: set `LastGroomed` to the night's date when a slope's grooming ends. Verify with edit-mode tests: a slope finished at 01:30 has last groomed equal to the evening's date; results are the same at every game speed and step size.
- [x] 2.4 Add the groomer speed effect (`research.snow.grooming-basics`, × 1.25), un-plan `research.snow.grooming-basics` and `research.snow.winch-groomer`, and move the planned-node test to `research.snow.snowmaking` (keep grooming-basics costlier than the Triple chairlift). Verify with edit-mode tests: the effect gives 3.75 ha/h; winch-groomer is Available after grooming-basics; the shipped-tree tests pass.
- [x] 2.5 Add `GameSession.ConvertToWinchGroomer(garageId, index)`: needs the invention, Tl 40,000 and a groomer at home; one-way. Verify with edit-mode tests: conversion succeeds and charges; it is refused before the invention, without money or during a run.

## 3. Visitors and notifications

- [x] 3.1 Make `ResortNetwork` use the current colour for slope and lift choice. Verify with edit-mode tests on the fake world: a blue-skill visitor avoids a lift whose only way down is blue at mogul level 1 and uses it again after grooming.
- [x] 3.2 Raise the morning mogul warning: one Warning per morning for slopes with grooming on that just reached level 1, with the reason (missed, no garage, winch needed), the count of other slopes and Show me (design §5). Verify with edit-mode tests: one missed slope gives one notification; a switched-off slope gives none; 3 slopes give one notification naming "2 other slopes"; a slope does not warn twice before being groomed.

## 4. Slope selection and details panel

- [x] 4.1 Make built slopes selectable by tap or click on their surface (not during a camera drag or with a build tool open) with a highlighted outline; reuse the avalanche-control slope panel if it already exists (design §6). Verify with edit-mode UI tests for tap, drag and build-tool cases.
- [x] 4.2 Build the slope details panel: name, colour and current colour, mogul level and days ungroomed, snow level, build date and age, last groomed date ("Never"), and the Grooming switch (≥ 44×44, text state), updating live. Verify with edit-mode UI tests for the *Panel values* and *Freshly groomed* scenarios and a touch-only run.
- [x] 4.3 Extend the Maintenance garage panel with groomer rows (kind and activity) and the "Make winch groomer" button with price and Confirm / Cancel after the invention. Verify with edit-mode UI tests for the *Groomers in the garage panel* and *Make winch groomer* scenarios.

## 5. Visuals

- [x] 5.1 Add the winch groomer model variant (cable drum and boom arm, ≤ 3,500 triangles, simplified LOD) and the winch groomer vehicle kind. Verify with the gallery and an edit-mode triangle-count test.
- [x] 5.2 Replay each groomer's legs at night: draped on the terrain, facing travel, interpolated, back on the forecourt by 08:00; headlights and beacon while away (design §7). Verify in play mode: groomers leave at 19:00 and are seen driving at normal speed until 21:00, drive their slopes, pass through visitors still on a slope without stopping, collision or injury, and are parked at 08:00 at normal and fast speed.
- [x] 5.3 Add corduroy (from the end of grooming until 19:00 the next day) and mogul bump looks (levels 1–3) as variants of the slope material. Verify in play mode and with screenshots of levels 0, 1 and 3 side by side.

## 6. Saving

- [ ] 6.1 Save and restore build date, grooming switch and last groomed date per slope, groomer kinds and the current night run; raise `SaveFormat.Current` by one with a migration (grooming on, unknown build date, last groomed = loaded date, standard groomers) (design §8). Verify with edit-mode tests for the round trip and the older save scenarios.

## 7. Wrap-up

- [ ] 7.1 Run the full edit-mode and play-mode test suites and fix failures; update `docs/emergency-services.md` §4 to match the decided rules (on/off switch, 5 / 8 / 11 days, groomers per garage).
