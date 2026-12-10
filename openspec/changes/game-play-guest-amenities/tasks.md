# Tasks

## 1. Catalogue, placement and prices

- [x] 1.1 Add `Mogul.Simulation.Services.Amenities` with `AmenityKind`, `AmenityDesign` and `AmenityCatalogue` (pass office 10 × 8 m, 120 per hour; locker room 8 × 6 m, 80 lockers; toilet block 6 × 4 m, 6 at once; all map-wide) (design §1). Verify with edit-mode tests: three designs in order with stable ids, footprints and capacities as specified.
- [x] 1.2 Implement `AmenityPlacement` with the slope-side retail rules (map, 8°, 1.5 m, plinth at the highest point, trees, "space taken" both ways), extracting shared helpers from the retail placement if needed (design §2). Verify with edit-mode tests: valid on 5° mountain ground; "too steep" at 12°; "space taken" over a pass office; an apartment over a toilet block is "space taken"; repeat checks give the same result; existing retail and service placement tests still pass.
- [x] 1.3 Add the three amenities to `DefaultPrices` (Tl 80,000 / 8, Tl 60,000 / 4, Tl 40,000 / 5) and include built amenities in `RunningCosts`. Verify with edit-mode tests: the price-list completeness check covers them; a toilet block standing one hour books Tl 5; a lift's window costs nothing.

## 2. Registry, build command and saving

- [x] 2.1 Add `AmenityRegistry` on `GameSession` and `BuildAmenityCommand` (quote, charge, remove trees, record build date). Verify with edit-mode tests: building a pass office with Tl 100,000 leaves Tl 20,000 and one office; an invalid spot or too little money changes nothing.
- [x] 2.2 Add the amenities save section and the new visitor fields, bump `SaveFormat.Current`, add the migration (empty section; visitors already in the resort keep their passes) and ship the new fixture (design §9). Verify with edit-mode tests: save, load and save again gives identical content; the previous fixture loads with no amenities and no visitor goes to a sales point for days already paid.

## 3. Build tool and models

- [x] 3.1 Add the three amenity cards to the Services picker after the retail cards (name, footprint, capacity text, "Anywhere", price; on the shared build card if `game-ui-build-cards` has landed) and place them with the service build tool flow. Verify with edit-mode UI tests: cards in order; a touch-only build of a toilet block; a tap never places; Cancel in a forest leaves every tree and the balance; every control is at least 44×44 reference pixels. _Done: `AmenityBuildMode` on the shared service build flow, added to `Game.unity`; card order/keys tested. Pending for a human: the card thumbnails (the cards have no picture yet) and a touch-only playtest of the build._
- [x] 3.2 Build the Lift pass office, Locker room and Toilet block prefabs with the editor prefab builder pattern of the retail models: shared palette, levels of detail, four snow levels. Verify in the gallery scene and with an edit-mode test for footprint fit, triangle budget and shared materials. _Done as a procedural placeholder (`AmenityView`: shared palette, two LODs, four snow levels) with the edit-mode test. Pending for a human: the Blender models, prefabs and the gallery-scene check._

## 4. Lift pass sales

- [x] 4.1 Add `SalesPoint` (office or lift window, rate, entrance, stable id) rebuilt from the registries on network change, and `PassLine` (design §3). Verify with edit-mode tests: one lift gives one window at 30 per hour; adding an office gives two sales points; removing the lift removes its window.
- [x] 4.2 Stop booking passes on arrival; add `VisitorSystem.Passes.cs` with the going-out detour (after rental, before the lift), sales point scoring, lines, serving at the rate between lift opening and 16:00, the 45-minute give-up and the day-visitor/stay-guest outcomes. Verify with edit-mode tests on the fake world: a day visitor buys at the closer sales point and pays Tl 45; a busy office is avoided for an empty window; 60 visitors at a window shorten the line by about 30 per hour and late ones give up without paying; a stay guest who gave up tries again the next morning; a 5-day guest served on day 2 pays Tl 165; a price raised while in line is the price paid.
- [x] 4.3 Record sales per sales point (`Income.LiftPass(salesPoint, taler)`, served today, average wait, gave up today, season totals) and raise the "Long queue for lift passes" Warning with Show me, once per sales point per day, with the window text (design §4). Verify with edit-mode tests: totals per sales point add up to lift-pass income; one warning when a window's line reaches 15; none the second time that day.

## 5. Comfort and toilets

- [x] 5.1 Add `Visitor.Comfort` and the seeded rate (9–15 per hour) in `VisitorSystem.Comfort.cs`, falling only while out (design §5). Verify with edit-mode tests: rate 12 for 2 hours gives 76; no drop at home or inside a venue.
- [x] 5.2 Add toilet visits at lift tops and slope ends below 35 to the nearest toilet block or venue within 300 m, with places, lines, the 15-minute give-up, 3–5 minutes inside and comfort 100 after. Verify with edit-mode tests: a toilet 120 m from the top is used; a restaurant counts; nothing beyond 300 m; a full toilet block makes a line.
- [x] 5.3 End the ski day at comfort 0 the same way as at 16:00, and count visits per toilet block. Verify with edit-mode tests: with no toilets a visitor heads home after about 8.3 hours at rate 12; visits today reset at day change; two runs from one save give the same visits at different speeds.

## 6. Lockers

- [x] 6.1 Add `VisitorSystem.Lockers.cs`: who wants a locker, renting at the nearest locker room within 200 m of the chosen lift base, the resort-wide price (0–99, default Tl 5), acceptance against Tl 8 × tolerance, freeing at going home (design §6). Verify with edit-mode tests: a stay guest 150 m from a lift never rents; a full room turns visitors away; Tl 20 makes everyone refuse; lockers are free after 16:00.
- [x] 6.2 Add the Lockers income category to `IncomeCategories` (today, season, per locker room) and, if `game-play-finance-panel` has landed, map it to Other income. Verify with edit-mode tests: 40 rentals at Tl 5 book Tl 200; figures reset by day and season; they survive save and load.

## 7. Coverage

- [x] 7.1 Add `AmenityCoverage` (300 m, toilets counting venues; points of interest are lift base stations and slope end zones) (design §7). Verify with edit-mode tests: 250 m covers, 350 m doesn't; a restaurant covers for toilets.
- [x] 7.2 Add the coverage view (rings and uncovered markers) shown during amenity placement for the previewed kind, preview included. Verify with edit-mode tests: moving a preview within 300 m of an uncovered base station removes its marker; the view is gone after Place or Cancel.
- [ ] 7.3 If `game-ui-map-overlays` has landed, register an Amenities overlay with three colours, icons and a legend. Otherwise note in the PR that this is pending. Verify with the overlay control tests.

## 8. Details panels

- [x] 8.1 Make amenities selectable and add `AmenityDetailsContent` with the facts per kind, the Show coverage toggle (off when the panel closes) and the locker price row (− / + by Tl 1, field 0–99, shortcuts suppressed while focused). Add the window figures to the lift panel. Verify with edit-mode UI tests: tapping a pass office opens its panel with today's figures; + twice at Tl 5 gives Tl 7; Show coverage toggles the rings; every control is at least 44×44 reference pixels.

## 9. Resort value and integrations

- [x] 9.1 Add the toilets and lockers items to the Services checklist with their leave-out rules and reason texts (design §8). Verify with edit-mode tests: 2 of 4 points covered scores 50; adding a toilet block raises Services for every skill; 80 lockers for a peak of 200 scores 100; the toilets reason text appears when it is the lowest item.
- [x] 9.2 If `game-visitor-park-evaluation` has landed, register the three amenities as start features in `feature-availability`. If `game-play-visitor-inspect` has landed, add the mood effects and thoughts ("No toilet anywhere near.", "Handy to leave my bag in a locker.", "Gave up queueing for a lift pass."). Otherwise note both as pending in the PR. Verify with the related tests.

## 10. Docs

- [ ] 10.1 Update `docs/visitors.md` (§2 comfort field, §7 pass purchase, toilets, lockers), `docs/financial.md` (§6 locker income, §7 ticket office and windows) and `docs/resort-value.md` (§3 Services items, reason texts) to describe what was built.
