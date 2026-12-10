# Tasks

## 1. Walkway network (simulation)

- [ ] 1.1 Add `Mogul.Simulation.Infrastructure.WalkwayNetwork` (nodes, 3 m edges, snapping within 5 m with edge split, at-grade joins with walkways and roads, connections to building, parking lot and lift entrances within 10 m and to slope zones). Verify with EditMode tests for snap, split, join and each connection kind.
- [ ] 1.2 Add walkway placement checks (play area, 12° along the length, no building, lot, bus stop, lift station, tower or tow track) with the reason texts from the `walkways` spec. Verify with one test per reason and a test that crossing a road stays valid.
- [ ] 1.3 Add walkway prices and running costs (D8) to `DefaultPrices` and `PriceList`, a `BuildWalkwayCommand` that re-checks, quotes, charges and builds walkway and crossings together, and register walkways as a running-cost source. Verify with tests for the quote, the charge, not enough money and hourly booking.

## 2. Crossings (simulation)

- [ ] 2.1 Add `CrossingFinder` (outline intersections for walkway, slope and road previews against built outlines; angle; span) and the type table with defaults. Verify with tests for each row of the table, a 30° crossing ("Cross the slope more squarely"), a 74 m span ("Too long for a crossing") and a 34 m valid span.
- [ ] 2.2 Add `CrossingRegistry` with crossing prices and running costs, and the rule that crossings change no ground, slope colour or way length. Verify with tests that a footbridge of 34 m quotes Tl 51,000 and that a slope with a ski bridge keeps its colour and heights.
- [ ] 2.3 Keep chosen crossing types stable across preview edits (match by position). Verify with a test that moving a point a few metres keeps a Walkway tunnel choice.

## 3. Walkway and crossing tools (UI and presentation)

- [ ] 3.1 Add the Walkway card to the Services picker and the walkway tool: tap-per-point drawing, per-segment validity with reasons, connection icons, Undo last point, cost panel, Confirm / Cancel at 44 × 44 reference pixels, optional Enter / Esc / Backspace. Verify in Play mode with touch simulation only that a walkway can be drawn, undone, confirmed and cancelled.
- [ ] 3.2 Add crossing markers and the type chooser in the step bar (44 × 44 buttons with prices) to the walkway tool and the slope creator, the "Slopes cross" warning, and crossing parts in the slope creator's cost panel. Verify against the `slope-crossings` and `slope-creator` scenarios in Play mode.
- [ ] 3.3 Draw walkways (packed surface following the ground) and instanced lamp posts every ~25 m that light from sunset to sunrise via the daylight cycle. Verify in Play mode across sunset and with the frame-rate check on the Medium tier with 2 km of walkway.
- [ ] 3.4 Add crossing models (footbridge with railings and ramps, tunnel portals, ski bridge deck) sized to the span, drawing visitors on the upper way and hiding them in tunnels. Verify in Play mode for each type.
- [ ] 3.5 Add walkway and crossing details panels (length, build date, running cost, connections, walkers now; type, span, joined ways). Verify by tapping each with touch only.

## 4. Routing and walking (simulation)

- [ ] 4.1 Switch walk edge cost to seconds with the climb term (D2), or extend #50's seconds cost if it has landed. Verify with a regression test that route choices in a resort without walkways are unchanged.
- [ ] 4.2 Add walkway nodes and edges to `ResortNetworkBuilder` (1.5 m/s, 50 m off-path access, beyond the walk radius, green in `ComputeEasiestWayDown`). Verify with tests for the `visitor-movement` scenarios: walkway beats the short cut, far lift reached on foot, end zone walked out, ski home.
- [ ] 4.3 Make walking visitors follow walkway polylines with a sideways offset, and keep them off slopes at footbridges and tunnels. Verify in Play mode and with a test that no walker's position lies on a slope at a crossing.
- [ ] 4.4 Update the slope creator's Dead end check to accept a walkway from the end zone to a lift base, building or parking lot. Verify with the "Walkway to a lift" scenario.
- [ ] 4.5 Update `docs/simulator.md` §4 and §6 (walkway edges, speeds, climb, access radius, crossings) and verify it matches the `visitor-movement` and `slope-crossings` deltas.

## 5. Ski-in/ski-out and mood

- [ ] 5.1 Add the ski-in/ski-out computation (D6), its recomputation triggers and the 1.15 nightly value multiplier. Verify with tests for the three `ski-in-ski-out` status scenarios and the Tl 100 → Tl 115 value scenario, with the price unchanged.
- [ ] 5.2 Add the Ski-in/ski-out row to accommodation details panels and the badge to accommodation placement previews. Verify in Play mode for a qualifying and a non-qualifying spot, and update `docs/accomodations.md` (location: ski-in/ski-out rule and bonus).
- [ ] 5.3 Once `game-play-visitor-inspect` has landed, add the Long walk mood event (over 8 game minutes, once per walk) with its thought. Verify with tests for the long and short walk scenarios at 1× and the fastest speed with identical results.

## 6. Roads, saving and docs

- [ ] 6.1 If `game-play-parking-roads-shuttle` has been archived, add a MODIFIED delta for *Road placement rules* in `specs/roads/spec.md` (a road may cross a slope through a Ski bridge or Ski tunnel), and wire the crossing chooser into the road tool. Verify with `openspec validate game-play-walkways-bridges-tunnels` and a Play mode road-over-slope build. Otherwise leave a note in this task and skip it.
- [ ] 6.2 Save walkways and crossings, bump the save format version, and load older saves with none. Verify with round-trip tests (joined walkways with connections; walkway with a tunnel) and an older-save test with an unchanged balance.
- [ ] 6.3 Update `docs/financial.md` (walkway and crossing prices and running costs) and verify the values match `DefaultPrices`.
