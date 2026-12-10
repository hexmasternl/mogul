# Tasks

## 1. Staff roster and beds

- [ ] 1.1 Add `StaffHousingTuning` (8 local beds, 24 beds per building, 2 per village house, premium 0.30, fee Tl 1,000) and a `StaffRoster` with `IStaffHeadcount` providers for mechanics and ski school instructors. Verify with EditMode tests: 2 mechanics + 3 instructors count as 5, and hiring or dismissing changes the count at once.
- [ ] 1.2 Add `StaffHousing` with `Beds`, `Unhoused`, `WageFactor` and `HasFreeBed` from the roster, built staff housing and village houses (village houses stubbed to 0 until group 4). Verify with EditMode tests for the `staff-housing` "Counting beds" and "Housing wage factor" scenarios.
- [ ] 1.3 Wire `StaffRoster` and `StaffHousing` into `GameSession`. Verify with a session test that the values follow hires made through the session.

## 2. Wages and recruitment fee

- [ ] 2.1 Apply `WageFactor` to the mechanic day payment (rounded once per payment) in `MaintenanceSystem`. Verify with EditMode tests for the `maintenance-mechanics` "Mechanic wage" scenarios (Tl 460 housed, Tl 529 at factor 1.15), and run the existing maintenance tests.
- [ ] 2.2 Charge the recruitment fee when a mechanic or an instructor is hired with no free bed. Verify with EditMode tests for "Hire with a free bed", "Hire without a free bed" and "Instructor without a bed".
- [ ] 2.3 If `game-play-ski-patrol-rescue` has landed, register patrollers as a headcount provider and apply the factor and the fee to patrol wages and hires. Verify with a test. Otherwise, add a note to that change's open tasks.
- [ ] 2.4 Show the "+ Tl 1,000 recruitment (no staff bed)" caption on the Hire buttons of the garage and ski school details while no bed is free. Verify with a PlayMode/UI test that the caption appears and disappears as beds change.
- [ ] 2.5 Send the "Staff need housing" Warning with the latch that resets after a whole housed game day. Verify with EditMode tests for "Once per shortage" and "New shortage after a housed day".
- [ ] 2.6 Update `docs/financial.md` §5 with the housing premium and the recruitment fee. Verify by reading it through.

## 3. Staff housing building

- [ ] 3.1 Add `service.staff-housing` (20 × 14 m, 3 storeys, 24 beds, valley only, no vehicles) to the service building catalogue, and its build and running cost to the price list. Verify with the catalogue and price list tests, including the missing-price check.
- [ ] 3.2 Build the staff housing model (alpine style, shared palette, four snow levels) in the building prefab builder. Verify by viewing it in the gallery scene.
- [ ] 3.3 Add the Staff housing card to the Services picker and place it through the Services tool with the valley check. Verify with tests for "Place in the valley", "On the mountain" and "Cancel leaves no trace", and by trying it with touch input in the editor.
- [ ] 3.4 Add the staff section to the staff housing details panel (beds here, staff, total beds, unhoused, premium), updating live. Verify with a UI test for "Details after hiring".
- [ ] 3.5 Save and load staff housing buildings and the notification latch, and bump the save version with a migration for older saves. Verify with save round-trip and old-save tests.
- [ ] 3.6 Describe staff housing in `docs/accomodations.md`. Verify by reading it through.

## 4. Village plots and growth

- [ ] 4.1 Add `VillageTuning` (plot 24 × 24 m, permit Tl 10,000, thresholds, supported counts, leases) and `VillageSystem` with plots in zoning order. Verify with EditMode tests for the tuning tables.
- [ ] 4.2 Record the daily distinct visitor count in `VisitorSystem` and keep the last 7 days in `VillageSystem`. Verify with EditMode tests for "Average over a short history" and a 7-day roll-over.
- [ ] 4.3 Compute the village level at each day change. Verify with EditMode tests for "Level 2" and "Visitors fall away".
- [ ] 4.4 Implement the growth rule (one building per day change, oldest free plot, kind rule) and the Info notification with Show me. Verify with EditMode tests for "First growth", "Café at level 2", "No free plot", and a mix test over 20 buildings at level 6.
- [ ] 4.5 Pay leases at each day change, keep the season totals per building, and feed village houses into `StaffHousing`. Verify with EditMode tests for "Day's lease" and "Houses house staff".
- [ ] 4.6 Save and load plots, private buildings, visitor history and level, in the same save version as 3.5. Verify with tests for "Save and continue" and "Old save".

## 5. Plot zoning tool and models

- [ ] 5.1 Add the Village plot card to the Services picker. Zone plots with the Services tool flow (valley check, overlap, trees, permit fee). Register plots in the occupancy that other valley placements check. Verify with tests for "Zone a plot" and "Building over a plot", and by trying it with touch input.
- [ ] 5.2 Build the empty plot marker (dashed outline, small sign) and the Village house, Café and Shop models with two colour variants each and four snow levels. Verify in the gallery scene and with a PlayMode test that a grown building appears on its plot facing the plot's rotation.
- [ ] 5.3 Add details panels for plots (waiting text, next level, **Un-zone** with Confirm / Cancel) and private buildings (kind, lease per day, season total). Verify with UI tests for "Un-zone" and "Café details".

## 6. Village factor and Village panel

- [ ] 6.1 Add the Village factor provider and weights (0.04 / 0.06) to the resort value. Verify with EditMode tests for "No private buildings", "A café opens" and "Luxury guests care more", and run the existing resort-value tests.
- [ ] 6.2 Describe the Village factor in `docs/resort-value.md` §3, and lease income in `docs/financial.md` §6. Verify by reading them through.
- [ ] 6.3 Add the Village entry to the Resort menu and build the Village panel (level and progress, plots, buildings by kind, lease income, staff and beds), edge-anchored, scrolling, live, following the one-popup rule. Verify with UI tests for "Open by touch" and "Highest level", and by checking 44 × 44 targets at mobile scale.

## 7. Integration

- [ ] 7.1 Play a session from a new game with the development tools: zone plots, raise visitors, and check that buildings grow one per night, leases are booked, beds rise with houses, and hiring past the beds shows the fee and the premium. Then save, load and continue. Verify with a PlayMode smoke test that follows these steps.
