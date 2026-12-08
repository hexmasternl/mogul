# Tasks

## 1. Catalogue and unlocks

- [x] 1.1 Add `GondolaLiftCatalogue` with Gondola 8 and Gondola 10 (ids, seats, 6.0 m/s, 72 m spacing, gauges 6.4 / 7.0 m, station speed ÷ 20, section and total limits, max one mid-station, 45°, 400 m span, comfort 90, exposure 0.1, wind limit 80 km/h, both-way riding, research ids) and the line figures, including ride times per station pair (design §1). Verify with edit-mode tests for every scenario in `specs/gondola-catalogue`, and that both gondola maxima exceed every other lift type's.
  - Note: ids follow the repo convention `lift.gondola.8` / `lift.gondola.10` (not `gondola-8`); both carry the existing research node `research.lifts.gondola`. Station speed factor 1/20, towers 8–40 m, cable 4.6 m above the station ground with the cabin floor 1.0 m up (platform height). The per-line figures (ride time per station pair, repeatable figures) need the track and the lift, so `GondolaLineFigures` and its tests land with 2.2; 1.1 covers the catalogue, capacity/interval/station speed and the section/total length rule (4,200 m without a mid-station is invalid).
- [x] 1.2 Add the `ILiftUnlocks` query with a default that unlocks everything, and use it in the lift type choice. Verify with an edit-mode test that a new game has both gondola types unlocked, and a UI test with a fake that locks Gondola 10 that it shows "Needs research" and does nothing when chosen.
  - Note: the research tree already exists; its gondola node is still `planned` and gondolas are not in `ResearchItems.CatalogueIds`, so research never locks them. `GameSession.LiftUnlocks` (default `AllLiftsUnlocked`) plus research decide via `IsLiftUnlocked`. The gondola cards were added to the type choice here (needed for the lock test; 4.1 wires them to the gondola tool). The UI test is edit-mode on the picker built from its UXML.

## 2. Track and operation

- [x] 2.1 Generalise the detachable station track to a sequence of station segments and add the through-station segment (design §2). Verify that all existing detachable edit-mode tests pass unchanged, and add tests: a cabin through a mid-station leaves the cable at line speed, passes the platform at station speed and rejoins the same side without a jump in position or speed.
  - Note: `DetachableTrack` now takes a list of slow stretches (base turnaround first, wrapping) with its own station factor and ramp length; the old constructor builds the two detachable terminals through it, so all 174 lift edit-mode tests pass unchanged. A through station is just a slow stretch on one side.
- [x] 2.2 Add `GondolaLift` running state: cable loop, bullwheel rate, cabin count and spacing, starting and stopping at ≤ 0.5 m/s², swing (≤ 8°), door poses, cabin colour, repeatable motion. Verify with edit-mode tests for each scenario in `specs/gondola-operation` (wheel rate 16.4 rpm, 12 s interval, door poses, stop in ≥ 12 s, 30 vs 144 fps within 1 cm).
  - Note: `GondolaLiftLine` (towers 8–40 m, optional mid-station), `GondolaCablePath` (level 26 m terminals and a level 52 m mid-station hall), `GondolaLift` on the generalised track (8 m slow zones, 18 m ramps: 6 → 0.3 m/s at 1.0 m/s²) and `GondolaLineFigures` (from 1.1). Ride time per pair is measured from the cabin entering the origin's platform to leaving the destination's platform, so the through ride is shorter than the two sections by one mid-station passage. Swing is one damped pendulum per lift (all cabins on the cable share the cable's acceleration), clamped to 8°, weighted to 0 on the station rails. Shares its commit with 2.3: the lift's step unloads riders, so the two do not compile apart.
- [x] 2.3 Add riders per cabin with a destination station, boarding in both directions at every station and unloading at the destination, capped by seats (design §3). Verify with edit-mode tests: riding down from the top through the mid-station; two of six getting off at the mid-station; no more riders than seats.
  - Note: riders are (visitor id, destination station, direction) per cabin; boarding needs open doors in a station's boarding zone and a later station on the cabin's way; riders who got off are queued as `GondolaAlighting` for the visitor system to take.

## 3. Models

- [ ] 3.1 Model the base, top and mid-stations in Blender through the MCP server (enclosed hall, cabin rail with tyres, parking rail at the base, bullwheel, machine room, tensioning carriage, operator cabins, level platforms), export FBX and build prefabs with two LODs. Verify by viewing each station at close range and from the default camera distance (parts in `specs/gondola-models` visible, stations told apart, floor level with the platform within 0.05 m) and by counting triangles against the budgets.
- [ ] 3.2 Model the towers (8–40 m, support and compression heads) and the Gondola 8 and Gondola 10 cabins (grip, hanger, windows, benches with sitting points, ski holder, sliding doors open and closed) with two LODs, and the six cabin colours through the palette atlas. Verify sitting point counts, door opening ≥ 0.9 m, passing gap ≥ 1.5 m, the material list and triangle budgets.
- [ ] 3.3 Add `GondolaLiftView` (stations, towers, cable through the mid-station, instanced cabins with swing, doors and colour) and a `GondolaSandbox.unity` dev scene with one line per type, one with a mid-station. Verify in the sandbox: closed cable loop, cabins detach and slow in all three stations, colour change applies to every cabin at once, snow collects on the roofs, and a 5,000 m Gondola 10 stays within 200,000 triangles.

## 4. Build tool

- [ ] 4.1 Extend the lift type choice with Gondola 8 and Gondola 10 (riders, capacity, length range, locked state) and start the gondola build tool from it (`specs/tow-lift-build-tool`, `specs/gondola-build-tool` "Start from the lift type choice"). Verify with edit-mode UI tests: four types shown, choosing a gondola starts its step 1, Cancel ends the tool.
- [ ] 4.2 Add the gondola line checker (station spots, spans, gradient, cabin clearance, section and total lengths, obstacles, trees, crossings, play area) and the Fill in towers solver (design §4). Verify with edit-mode tests on a fake terrain: 460 m span invalid with the right message, 200 m section invalid, 4,200 m single section invalid, Fill in towers fixes a 620 m span with the fewest towers.
- [ ] 4.3 Add `GondolaBuildTool` steps 1–3 with previews, rotate, Confirm tower, Undo tower, Mid-station here, Next, Back, Cancel, live figures and price, and Confirm building the lift (design §4). Verify with edit-mode UI tests for each scenario in `specs/gondola-build-tool`, including that Cancel leaves every tree and no lift, and that every button is at least 44×44 reference pixels.
- [ ] 4.4 Check touch and keyboard: build a gondola with a mid-station with taps and drags only, and with submit/cancel on the keyboard. Verify in a play-mode test using simulated touch input, and that Escape goes Back in steps 2 and 3.

## 5. Economy, maintenance, speed and panel

- [x] 5.1 Add gondola entries to `DefaultPrices` above the detachable Eight and price lifts by station count (`specs/build-costs`). Verify with edit-mode tests: every type priced, tier ordering including Eight < Gondola 8 < Gondola 10, a mid-station adds exactly one station price.
  - Note: done before the build tool, which needs the price. Placeholder prices: Gondola 8 Tl 4.2 M per station, Tl 6,400/m, Tl 950/h; Gondola 10 Tl 4.8 M, Tl 7,200/m, Tl 1,100/h. `CostCalculator.QuoteLine` takes a station count (2 by default). The speed spec's "Tl 300 per hour" is an illustration; the factor is tested in 5.3.
- [ ] 5.2 Add gondola wear (1.4 %/h) to `LiftWearTable` and gondolas to the maintained lifts (`specs/lift-condition`). Verify with edit-mode tests: a new gondola is 100 % Good, 10 hours at full speed gives 86 %, breakdowns and mechanic repairs work for gondolas.
- [ ] 5.3 Put the speed rules behind a shared interface for detachables and gondolas, and show − / + in the gondola panel (`specs/lift-speed-control`). Verify with edit-mode tests: + disabled at 6.0 m/s, Tl 300 → Tl 240 at 3.0 m/s, capacity 1,500 p/h at 3.0 m/s, detachable tests unchanged.
- [ ] 5.4 Add the gondola panel rows and cabin colour swatches (`specs/object-details-panel`). Verify with edit-mode UI tests: swatches ≥ 44×44 px with names, current one marked with a check mark, tapping recolours every cabin, mid-station and both-way text shown.

## 6. Visitors

- [ ] 6.1 Add gondola edges in both directions to the visitor network, connect mid-stations to start and end zones, let the "way down" check accept a running gondola, and remove its edges while it is stopped (design §6). Verify with edit-mode tests for each scenario in `specs/visitor-movement` (beginner may queue for a gondola to a red-only top, riding down at 16:00, getting off at the mid-station for a blue slope, stuck at the top while the gondola is broken down).

## 7. Saving

- [ ] 7.1 Save and load gondolas (type, stations, mid-station, towers, running state, speed, colour, condition, riders) and bump the save format by one (design §7). Verify with a round-trip test (Gondola 10 with a mid-station at 4.5 m/s and colour 3 loads identically, including cabin positions), that an older save loads with no gondolas, and that the `[NotSaved]` reflection test passes.

## 8. Docs and integration

- [ ] 8.1 Update `docs/lifts.md` §2 (gondola row: Gondola 8 / 10, 6 m/s, 72 m spacing, 2,400 / 3,000 p/h, section and total lengths, 400 m spans), §3 (station speed ÷ 20) and §4 (tower step and mid-station). Verify the text matches `specs/gondola-catalogue` and `specs/gondola-build-tool` and the links resolve.
- [ ] 8.2 In a play-mode scenario, build a Gondola 8 with a mid-station from the valley to a top station whose only slope is red, with a blue slope from the mid-station, then run a day. Verify: the price is charged, cabins run through all three stations, intermediates get off at the mid-station, beginners ride up and down, visitors at the top ride down at 16:00, and the lift wears and can be recoloured and slowed from its panel.
