# Tasks

## 1. Prerequisites and build dates (simulation)

- [x] 1.1 Check that `game-play-lift-maintenance`, `game-play-economy` and `game-hud-time-of-day` are merged on `development` (`DetailsPanel`, `ConfirmDialog`, price list and ledger, running-cost source, calendar). If one is missing, stop and note which in the PR. Verify by building the solution.
- [x] 1.2 Record `BuiltOn` on every lift and building when its build command runs, and add `StructureFactsQuery` with build date, running cost per hour and revenue from an `IRevenueSource` that returns 0. Verify with edit-mode tests: a T-bar built on 3 December 2026 reports that date, and a new restaurant reports revenue 0.
- [ ] 1.3 Record the game time of the last completed service or repair per lift in the maintenance system, and add the "x days ago / x hours ago / Just now / Never" formatter. Verify with tests for a never-serviced lift and one serviced 3 game days ago.

## 2. Accommodation options and stars (simulation)

- [ ] 2.1 Add `ApartmentAddOn`, `AccommodationOptionTable` with the design §4 values, and `AccommodationOptions` state per apartment and hotel (flags and paid price). Verify with tests: a Luxurious hotel allows 8 options, a Regular hotel 4, every apartment 5, and a new building has none enabled.
- [ ] 2.2 Add `EnableOptionCommand` and `DisableOptionCommand` through the economy ledger: charge the price with the build affordability check, refund 50 % of the paid price, adjust the running cost, raise `AccommodationChanged`. Verify with tests for the sauna enable and disable scenarios (Tl 30,000 back), the refused unaffordable pool, and a refused luxury-only option on a Regular hotel.
- [ ] 2.3 Add `StarRating` (lowest star + ⌊3 × enabled ÷ count⌋, plus options needed for the next star) and `NightlyValue` from `docs/accomodations.md` §6. Verify with tests for the Regular 0/2/4 → 1/2/4 stars, Luxurious 7 → 4 and 8 → 5 stars, the next-star hint, and a higher nightly value at more stars.
- [ ] 2.4 Update `docs/accomodations.md` §4, §5 and §9 with the simple star rule, the 50 % refund on disabling, the apartment add-ons and the option table. Verify the doc links to this change's specs.

## 3. Lift speed (simulation)

- [ ] 3.1 Add `SetLiftSpeedCommand` for detachable lifts (clamp to [1.0, max], snap to 0.5 m/s) on the existing line speed setting, and refuse it for other lift kinds. Verify with tests: − on a Quad at 5.0 sets 4.5, 7.0 on an Eight sets 5.0, and a T-bar is refused.
- [ ] 3.2 Apply the running-cost factor (0.6 + 0.4 × s ÷ max) in the running-cost source and the wear factor (0.85 + 0.15 × s ÷ max) in the wear tick. Verify with tests: a Tl 100/h Quad at 2.5 m/s costs Tl 80/h and wears 92.5 %, and at maximum both match the type values.

## 4. Saving

- [ ] 4.1 Add `BuiltOn`, `AccommodationOptionsSnapshot` and the set detachable speed to `SaveSnapshot`, bump `SaveFormat.Current` and migrate older saves (no date, no options, maximum speed). Verify with round-trip tests: a hotel with sauna and bar keeps its stars and running cost, an Eight at 3.5 m/s keeps its speed, and an old-format fixture loads with "Before records".

## 5. Selection and panel contents (UI)

- [ ] 5.1 Add colliders on the `Selectable` layer to apartment, hotel and food and drink views, and map hits to the right structure in `WorldSelection`. Verify with play-mode tests: a tap on a hotel opens its panel, a tap on a bar replaces it, and a drag over an apartment opens nothing.
- [ ] 5.2 Add `StructureFactsBlock` and put it at the top of every content type; update `LiftDetailsContent` with length, capacity, last maintenance and the build date. Verify with a UI test for the never-serviced T-bar panel and that a running-cost change updates while open.
- [ ] 5.3 Add `AccommodationDetailsContent`: capacity, occupation with "No guests yet", stars with the next-star hint, nightly value, included services and option rows with switch, price and running cost; switches open `ConfirmDialog` with price or refund and a disabled Confirm with reason when unaffordable. Verify with UI tests for the Small Regular hotel panel, the confirmed and cancelled sauna, and the unaffordable pool.
- [ ] 5.4 Add the speed stepper (− / + with disabled limits) to the detachable lift contents, and the plain speed line for other lifts. Verify with a UI test that − on a Quad shows 4.5 m/s and a higher capacity on +, and that a T-bar shows no buttons.
- [ ] 5.5 Add `FoodAndDrinkDetailsContent` with seats, show the vehicles and the wage-inclusive running cost in the garage and service building contents. Verify with UI tests for the Village pub panel and the garage running cost rising on Hire and dropping on Dismiss.
- [ ] 5.6 Add the Luxurious hotel panel (8 options) to `HudLayoutTests` at 1280×720 at the largest UI scale: no overlap with the HUD, the content scrolls, and every control is at least 44×44 px. Verify the tests pass, and walk through a touch-only run in the Device Simulator.
