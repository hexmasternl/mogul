# Tasks

## 1. Park model and validity

- [ ] 1.1 Add `Mogul.Simulation.Parks` with the park (slope id, side, stretch, width, open state) and the lane polygon computed from the slope's centre line and outline; verify with EditMode tests that a lane lies inside the slope outline on both sides
- [ ] 1.2 Implement lane validity (20–40 m wide, at least 100 m long, at least 15 m of slope left free, no 30 m stretch over 25°, one park per slope) with reasons; verify with EditMode tests for each scenario of "A park is a lane on a slope"
- [ ] 1.3 Add the feature table (kind, minimum level, footprint, gap) and feature validity (inside the lane, gaps, halfpipe width and steepness, one halfpipe per park); verify with EditMode tests for "Features and their levels"
- [ ] 1.4 Remove a slope's park with the slope and add `GameSession` commands to build and demolish a park, add and remove features and open or close a park; verify with EditMode tests for "Parks follow their slope" and the Demolish scenario

## 2. Shape, shaping and rating

- [ ] 2.1 Implement shape decay (8 per day, 1 per 25 feature uses, not below 0); verify with an EditMode test for "A day without shaping"
- [ ] 2.2 Implement the shaping plans (Every night, Every other night, Never) at 02:00 with the shaping cost booked once through running costs, and no shaping for closed parks; verify with EditMode tests for "Park shaping plan" that also check the result is the same at every game speed
- [ ] 2.3 Implement the park rating and its recomputation on feature, shape and open-state changes; verify with EditMode tests for the full, worn and empty park scenarios
- [ ] 2.4 Add the lane and feature prices and the shaping cost to `DefaultPrices`; verify with an EditMode test that a 300 m lane quotes Tl 110,000

## 3. Visitors in the park

- [ ] 3.1 Draw once per slope descent whether a visitor rides the park (by sport and level, seeded) and clamp the lateral offset to the lane or to the free part of the slope; verify with EditMode tests for "Which visitors ride the park", including the 1,000-run share and the closed-park scenario
- [ ] 3.2 Trigger feature use events for features at or below the visitor's level, count park runs and feature uses per day; verify with an EditMode test for the novice snowboarder scenario and that counts feed shape decay
- [ ] 3.3 Change the generator's snowboard share to follow the Terrain park factor; verify with EditMode tests for both "Snowboard share follows the terrain park" scenarios and update `docs/visitors.md`

## 4. Resort value

- [ ] 4.1 Add the Terrain park factor (best open park rating, 0 without one) to `ResortValue`; verify with an EditMode test for "Best park counts"
- [ ] 4.2 Add the freestyle profile (6 %, shares taken from intermediate, advanced and expert), its weights, the reason texts and the tie order; verify with EditMode tests for "Shares sum to one", "A park raises freestyle appeal only" and "Reason without a park", update existing resort-value tests for the new shares, and update `docs/resort-value.md` §2–§5 and §9

## 5. Build tool

- [ ] 5.1 Add the Terrain park option to the Slopes category with the disabled state; verify in Play mode that it is disabled with "Build a slope first" until a slope exists
- [ ] 5.2 Build the slope step (suitable slopes highlighted, dimmed slopes say why) and the lane step (drag handles along the centre line, Left / Right, Smaller / Larger, wheel and `[` / `]`, valid and invalid preview with reasons, price, Confirm / Cancel / Back); verify in Play mode with mouse and with touch simulation that a lane can be built and that Cancel leaves nothing
- [ ] 5.3 Build the feature step (picker with levels and prices, preview on the centre line pointing downhill, pointer and screen-centre placement, reasons, Confirm / Cancel / Done) and reach it from Add feature; verify in Play mode with touch simulation that three features can be placed and a second halfpipe is refused
- [ ] 5.4 Check hit targets (handles and buttons at least 44 × 44 px at mobile scale) and that no step needs hover or right-click; verify with the UI scale set to mobile in Play mode

## 6. Details panel

- [ ] 6.1 Make park lanes and features selectable and add the park details panel (facts, features with levels, rating and parts, shape, plan, runs and uses today, Add feature, Remove feature, Open / Close, Demolish with confirmation); verify in Play mode by tapping a kicker and checking the panel and its highlighted feature

## 7. Look and animation

- [ ] 7.1 Model the kicker (S, M, L), box, rail and halfpipe and the lane markers in the design system's low-poly style, with a closed-park look; verify in the editor that each model sits on sloped terrain without gaps and previews cast no shadows
- [ ] 7.2 Add the freestyle clips (air with grab or tuck, slide, land, halfpipe hit) to the visitor rig and wire them to feature use events along flight and slide paths; verify in Play mode that each of the 20 characters plays every freestyle pose without clipping and snowboarders show no poles, and that the frame budget of `visitor-character-animation` still holds with a busy park

## 8. Saving and docs

- [ ] 8.1 Add the park snapshot section, raise `SaveFormat.Current` to the next free version and add the migration with an empty park list; verify with EditMode tests for the round trip and the old-save scenario
- [ ] 8.2 Describe terrain parks (lane, features, levels, shaping, rating) in `docs/slopes.md` and move snow parks out of its "later" list; verify the doc matches the `terrain-park` spec values

## 9. Integration

- [ ] 9.1 Play a session from a new game: build a slope, a park lane with five features, open the resort and watch snowboarders use the features; verify that the rating, the Terrain park factor and the snowboard share of the next day's arrivals change as specified and that saving and loading keeps the park
