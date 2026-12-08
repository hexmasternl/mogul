# Tasks

## 1. Catalogue, placement and prices

- [ ] 1.1 Add `Mogul.Simulation.Leisure` with `LeisureDesign` and `LeisureCatalogue` (`leisure.spa` 24 × 18 m, 50 guests, 14:00–21:00, Tl 25; `leisure.ice-rink` 36 × 22 m, 60 skaters, 10:00–21:00, Tl 8; entry value = default fee; valley class) (design §1). Verify with edit-mode tests: two designs in order with stable ids; capacities and fees above zero; close after open.
- [ ] 1.2 Implement `LeisurePlacement` with the valley venue rules and the "space taken" check, extracting a shared helper from `VenuePlacement` if needed (design §2). Verify with edit-mode tests: valid on flat valley ground; "outside the valley" on the apron; "too uneven" at 2 m relief; "space taken" over a hotel; same result on a repeat check; existing venue placement tests still pass.
- [ ] 1.3 Add spa (Tl 2,500,000, Tl 150 per hour) and ice rink (Tl 600,000, Tl 80 per hour) to `DefaultPrices`, and include built leisure buildings in `RunningCosts`. Verify with edit-mode tests: the price-list completeness check covers both designs; the rink is cheaper than the spa; an ice rink standing one hour books Tl 80.

## 2. Registry, build command and saving

- [ ] 2.1 Add `LeisureRegistry` on `GameSession` (buildings with design, position, rotation, floor height, build date, fee, occupancy, visits today, refusal ring) and `BuildLeisureCommand` (quote, charge, remove trees, record build date, default fee). Verify with edit-mode tests: building an ice rink with Tl 1,000,000 leaves Tl 400,000 and a rink at Tl 8; an invalid spot or too little money changes nothing.
- [ ] 2.2 Add the `LeisureSnapshot` save section, bump `SaveFormat.Current` and migrate older saves with an empty section (design §8). Verify with edit-mode tests: save, load and save again gives identical content; an older save loads with no leisure buildings.

## 3. Build tool

- [ ] 3.1 Add `BuildCategory.Leisure` after `Services` in the build row with icon and label. Verify with edit-mode UI tests: the option is directly after Services at the shared size and spacing; choosing it hides the Build button and shows the picker.
- [ ] 3.2 Implement `LeisureBuildTool` on the service tool pattern: picker cards (name, footprint, capacity, hours, price, "Valley only", Cancel), preview with plinth, mouse and touch moving, rotate buttons, validity and affordability in the step bar, tree marks, Place, Back, Cancel, optional Enter/Q/E/Escape. Verify with edit-mode tests: a touch-only build of a spa; tap never places; Cancel in a forest leaves every tree and the balance; Escape twice ends the tool; every control is at least 44×44 reference pixels.

## 4. Models and floodlights

- [ ] 4.1 Build the Spa & wellness and Ice rink prefabs (editor prefab builder like `VenuePrefabBuilder`) in the alpine style from the shared palette, with levels of detail and the four snow levels; the ice stays clear. Verify in the gallery scene and with an edit-mode test for the triangle budgets and shared materials.
- [ ] 4.2 Add `LeisureView` with the floodlights and window glow from sunset to closing (design §7). Verify with edit-mode tests on a fixed clock: lit at 17:00 with sunset 16:45, off at 12:00 and after 21:00.

## 5. Visits, fees and income

- [ ] 5.1 Add `IDayOutlookSource` with a default `NormalOutlook`, and outlook go-out shares (1.0 / 0.5 / 0.1) in `VisitorTuning`; apply them to stay guests' morning decision (design §5). Verify with edit-mode tests on the fake world: Normal sends everyone out; Storm sends about 10 of 100; without a source the outlook is Normal.
- [ ] 5.2 Add leisure buildings to the visitor world and to evening destination picking with the luxurious/spa and beginner-novice/rink preferences. Verify with edit-mode tests: guests visit an ice rink in the evening when there are no venues; the luxurious share of spa visits is clearly higher than the regular share; everyone is home by 21:00.
- [ ] 5.3 Implement arrival at a leisure building: opening hours, capacity, fee acceptance (entry value × reputation factor × tolerance 0.85–1.25), refusal count, paying, hiding while inside, leaving at closing (design §4, §5). Verify with edit-mode tests: a spa is not chosen at 11:00; the 61st skater is turned away and pays nothing; a fee of Tl 100 against a value of Tl 25 at reputation 50 lets nobody in; a fair fee lets most in; guests leave the rink at 21:00.
- [ ] 5.4 Implement the stay-in daytime plan (1–3 leisure stops of 60–150 minutes, home between stops and by 21:00) for guests who don't ski that day. Verify with edit-mode tests: on a Storm day with a spa, stay-in guests visit it between 14:00 and 21:00 and pay; without leisure buildings they stay in.
- [ ] 5.5 Add `LeisureIncome` (today, season, per building), book paid fees through the ledger as leisure income, make `GameSession.Revenue` a composite that answers leisure buildings, and save income and refusals. Verify with edit-mode tests: 10 skaters at Tl 8 raise the balance and the rink's revenue today by Tl 80; figures survive save and load; two runs of the same day from one save give the same income.

## 6. Details panel

- [ ] 6.1 Make leisure buildings selectable (`SelectionKind.Leisure`) and add `LeisureDetailsContent`: common facts, capacity, hours, open now, guests inside, visits today, refusals, and the entry fee row (− / + by Tl 1, field 0–999, entry value beside it, shortcuts suppressed while the field has focus). Verify with edit-mode UI tests: tapping a rink opens its panel; + twice at Tl 8 gives Tl 10; values update while the panel is open; every control is at least 44×44 reference pixels.

## 7. Resort value and integrations

- [ ] 7.1 Add `ResortFactor.Leisure`, `LeisureProvider` and the Leisure weights in `SegmentTable` (0.04 base, ×2 for premium and luxury) (design §6). Verify with edit-mode tests: no leisure built gives 0; an ice rink raises Leisure and the resort value doesn't fall; a spa raises luxury appeal more than economy appeal; scores stay within 0–100.
- [ ] 7.2 If `game-visitor-park-evaluation` has landed: add both leisure designs to `feature-availability` and make Leisure "not available yet" while both are locked. Otherwise, note in the PR that this is pending. Verify with the factor availability tests.
- [ ] 7.3 If `game-research-tree` has landed: set `research.hospitality.spa` to unlock `leisure.spa` (no longer planned) and add a Hospitality root node `research.hospitality.ice-rink` (1 month) that unlocks `leisure.ice-rink`. Verify with the tree consistency test. Otherwise both designs are available from the start.
- [ ] 7.4 If `game-play-finance-panel` has landed, show leisure income as its own line. Otherwise, note it in the PR.

## 8. Docs

- [ ] 8.1 Update `docs/resort-value.md` §3 (Leisure factor, formula, weights), `docs/visitors.md` §7 (leisure buildings in the evening and on stay-in days, day outlook) and `docs/financial.md` §6 (leisure income from entry fees), and add the leisure buildings to game plan §8.
