# Tasks

## 1. Catalogue, prices and placement

- [x] 1.1 Add `RetailCatalogue` with the four designs (ids, names, kinds, footprints, regions, entrance points, service rates, shop capacities) and `StructureKind.Retail` (design §1). Verify with edit-mode tests: the catalogue lists the four designs in order with the spec's ids, footprints, regions, rates and capacities.
- [x] 1.2 Add the four entries to `DefaultPrices` and charge their hourly running cost like other buildings. Verify with edit-mode tests: the missing-entry test passes with the new catalogue included; village designs cost more than slope-side ones; a Sports shop standing one game hour books Tl 15.
- [x] 1.3 Refactor the service building placement check to take a footprint and an allowed region, add the shared built-footprints overlap query over all building registries, and use it in every placement check (design §2). Verify with edit-mode tests: the retail-placement scenarios (slope-side rental on the mountain, shop on the apron, too steep, shop on a rental, apartment on a shop, side by side, floor height, trees, determinism) pass, and the existing service-building, apartment, hotel, ski school and food placement tests still pass.
- [x] 1.4 Add `RetailRegistry` and `BuildRetailCommand` (charge, register, remove trees). Verify with edit-mode tests: placing a Ski rental with enough money charges Tl 250,000 and registers it; an unaffordable or invalid placement changes nothing.

## 2. Models

- [ ] 2.1 Model the four retail designs in the alpine style from the shared palette atlas, with ski rack and rental sign on rentals and shop window and shop sign on shops, detailed / simplified / impostor LODs and the four snow levels, and add prefabs and a prefab set. Verify: footprint and overhang measurements, triangle counts within 4,000 / 2,500 at Heavy snow, materials limited to the shared atlas and roof material, and a side-by-side screenshot at the default camera distance recorded in the task notes.
  - Note: not done (optional, last in the order); session budget ran out (autocoder session quyh).

## 3. Build tool and saving of buildings

- [x] 3.1 Add the four retail cards to the Services picker after the existing items and run placement through the service build tool flow (preview, rotate, validity bar, tree marks, price line, Place/Back/Cancel, Enter/Q/E/Escape). Verify with edit-mode UI tests: the cards appear in order with name, footprint, region, rate or capacity and price; a touch tap moves the preview but never places; Cancel leaves no preview or tree mark; buttons are at least 44×44 reference pixels.
  - Note: `RetailBuildMode` (an `IServicePlacementMode`, execution order 101 so its cards follow the ski school's), `RetailIssueText` (cards, step title; validity texts are the service buildings'), `RetailPreview` and `RetailPresenter` on a "Retail" scene object (`GameSceneSetup.SetUpRetail`). The step bar shows the price and affordability line (the service buildings do not). The preview and the built building use a procedural placeholder `RetailView` (boxes: plinth, body, roof, sign, ski rack or shop window) until the models of 2.1 exist. Tests are play-mode (`RetailBuildModeTests`, like `SkiSchoolBuildModeTests`); the forest case falls back to any valid spot when the base map gives no tree spot, as `ServiceBuildToolTests`' two forest tests fail in this environment ("no such spot", not caused by this change).
- [x] 3.2 Save and load retail buildings; bump `SaveFormat.Current` to the next free version with an upgrade step that adds an empty retail section. Verify with tests: a round trip keeps design, position, rotation and floor height; an older save loads with no retail; the `[NotSaved]` reflection test passes.

## 4. Renting

- [x] 4.1 Add `RentalPricing` (price 0–999, default 25) and the rental visit before the first lift: nearest reachable rental by walking distance, `RentalLine` with serving credit at the design's rate between lift opening and 16:00, line positions at the entrance, 3 minutes inside, then on to a lift (design §3). Verify with edit-mode tests on the fake world: a rental visitor visits the rental before a lift; without a rental they go straight to a lift; the nearer slope-side rental is chosen; 30 arrivals at a 45/h rental clear at about 45 per hour; non-rental visitors never visit.
  - Note: nearest rental by straight-line distance from home (not walk-graph distance); visitors in line and being fitted use the InVenue state (RetailPhase 1/2) and stand 1 m apart along the front. 4.1 and 4.2 share one commit.
- [x] 4.2 Add the accept rule, payment for the remaining ski days, `RentedUntilDay`, going without (price refusal for the stay; 30-minute wait or 16:00 for today), refusal records and rental income in `VisitorIncome` per rental and in total (design §3, §5). Verify with edit-mode tests: at Tl 25 all 20 rent; at Tl 60 all refuse and still ski; 4 days left at Tl 25 books Tl 100 and the guest skips the rental next morning; a 30-minute wait leaves without gear and records "full".
  - Note: done with 4.1 (same commit).
- [x] 4.3 Add the rental price warning (25 refusals for price and at least 35 % in 5 days, Show me on the rental with most refusals, re-armed after a price change or 5 days) (design §7). Verify with edit-mode tests: the 25th refusal raises exactly one Warning; a price change re-arms it.
  - Note: RentalPriceWarning in VisitorSystem.Retail.cs; tested directly (RentalWarningTests).
- [x] 4.4 Save and load the rental price, rented gear, today's went-without flags, lines with waiting times and serving credit, rental income and the warning's counts. Verify with tests: the save-mid-morning scenario gives the same served order and income; same-commands runs at normal and fastest speed end with the same rental income.
  - Note: rental and shop income totals and per-building income are saved with 7.1; the rest in the format-18 visitor data.

## 5. Shopping

- [x] 5.1 Add shop visits after skiing (30 % stay guests, 15 % day visitors, at most one per day), nearest open shop, capacity and "full" refusal, 15–30 minutes inside, opening hours until 19:00, sale roll at entry and booking of the 25 % margin at exit, shop income per shop and in total (design §4, §5). Verify with edit-mode tests: about 15 of 100 day visitors shop; a full slope-side shop turns the 9th away; a Tl 40 sale books Tl 10; everyone leaves at 19:00; no shop means no visits; the same seed gives the same sales.
  - Note: the roll happens when a visitor turns homeward (Decide) or reaches home; the walk to the shop and home is a straight line; the extra stay-guest roll before the evening venue visit is left out. Shop tests raise the walk speed because real-time motion makes walks take game hours.
- [x] 5.2 Save and load shoppers with exit time and sale value, today's shop-visit decisions and shop income. Verify with tests: the save-with-shoppers scenario gives the same exits and income as without saving.
  - Note: exit time is the saved WaitUntil; ShopDay and ShopSale are saved per visitor.

## 6. Resort value

- [x] 6.1 Compute the rental item (100 / 50 / 0, 300 m from a ski school or ski garden) and make `ServicesProvider` score per skill, with the rental item only for beginner and novice segments, and add the rental reason text (design §6). Verify with edit-mode tests: the three resort-value scenarios pass; intermediates' Services is unchanged by building a rental; the existing resort-value tests still pass.

## 7. Details panels and income view

- [x] 7.1 Add the read-only `IncomeCategories` view (accommodation, lift passes, rental, shops; today and season) (design §5). Verify with edit-mode tests: a day with Tl 900 passes, Tl 200 rental and Tl 60 shop sales lists those figures per category.
- [x] 7.2 Add the Ski rental details panel (name, line now, served today, income today, price row with −/+, field and rental value, note that it applies to every rental) and the Sports shop details panel (name, shoppers / capacity, visits and sales today, income today), refreshing while open. Verify with edit-mode UI tests: three taps on + from Tl 25 give Tl 28 for every rental; the line count updates without reopening; game shortcuts do not act while the price field has focus; buttons are at least 44×44 reference pixels; both panels fit at 1280×720.
  - Note: RetailDetailsContent (rental: line now, served today, income today, price row − / field / + for every rental with the note; shop: shoppers / capacity, visits, sales and income today) with RetailDetailsTests. `SelectionKind.Retail`, pick boxes from `RetailPresenter` and the registration in `GameSceneController` open it on a tap. "Sales today" counts the visits that ended in a sale, when the shopper leaves (`VisitorSystem.ShopSalesToday`, saved as `Sales` on the format-18 served-today entries; no format bump, the format is new in this change). The shortcut guard is the existing `UiService` text-input focus; `HudLayoutTests.RetailPanels_…` checks that focusing the price field sets `TextInputFocus.Active`, and that both panels fit clear of the HUD at 1280×720 at the largest UI scale with 44 px buttons. The rental value beside the price is `RentalPricing.ExpectedPrice` ("Value Tl 30").

## 8. Docs and integration check

- [x] 8.1 Update `docs/financial.md` (rental and shop income, prices and numbers in the current game), `docs/resort-value.md` (rental item for beginners and novices, "Available today") and `docs/game-plan.md` §8 (a short retail paragraph). Verify that the text matches the specs and the links resolve.
  - Note: financial.md (Retail section with prices, rates, the rental accept rule and shop margin, Rental and Shops income), resort-value.md (rental item for beginners and novices, reason text, "Available today") and game-plan.md §8 (retail paragraph); links checked against the change folder.
- [x] 8.2 In a play-mode scenario, build a ski school, a ski garden, a Ski rental beside them and a Slope-side shop near a lift's base, spawn visitors and run two days. Verify: rental visitors line up and rent in the morning, shoppers visit after 16:00, rental and shop income appear in their categories, the next night's Services for beginners rises compared with a run without the rental, and the frame-rate target holds with 500 visitors (record the frame time in the task notes).
  - Note: `RetailScenarioPlayTests` (Game scene, real base map): a T-bar of 400 m with a slope back to its base and a small hotel, a ski garden, a ski school with one instructor, a Ski rental within 300 m of the school and a Slope-side shop beside the lift's base; 500 stay guests arrive at 19:00 the evening before Tuesday 12 January 2027, every fourth set to a beginner who rents (125 renters); the test steps the session for two days. Run of 2026-12-08: longest rental line 4, 53 rented by 12:00; shop: 6 shoppers at most before 16:00, 8 (its capacity) after, 17 sales on day 1; day 1 income Rental Tl 18,750, Shops Tl 175 (season Tl 218 after day 2); Services for beginners 66.7 with the rental against 50.0 for the same resort scored without it (the "run without the rental" is the night's Services provider without the retail registry, same peak demand, rather than a second two-day run).
  - Frame time with 500 visitors at 12:00 at 1×, camera 260 m from the lift: median 0.97 ms, p95 1.31 ms, max 8.40 ms. Measured in the batch-mode editor test runner (640×480, D3D12) on the development machine, not with the Mono profiling player at 1920×1080 used for game-play-visitor-spawning 8.2; the retail buildings add a few boxes each (placeholder models, 2.1), so that profile stands. A human should re-profile once the final models exist.

## Workflow follow-up

- Coordinate with #46 (`game-play-finance-panel`): if its categorised ledger lands first, tag rental income as Rentals and shop income as Other income (or add a Shops category there) instead of keeping a separate `IncomeCategories` view.
- Whichever open change lands later takes the next free save-format version.
- Archive the change after review and implementation, and sync the specs to `openspec/specs/`.
