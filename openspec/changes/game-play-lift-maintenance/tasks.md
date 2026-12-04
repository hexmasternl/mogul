# Tasks

## 1. Lift condition and breakdowns (simulation)

- [x] 1.1 Check that `game-play-build-service-buildings` is merged on `development` (`ServiceBuildingRegistry`, snowmobile prefab). If it isn't, do groups 1–2 against a fake garage registry and note it in the PR. Verify by building the solution.
- [x] 1.2 Add `Simulation/Maintenance/` with `LiftKind`, `LiftWearTable` (design §2 tables), `LiftStatus`, `LiftCondition` and `MaintenanceState`. Create a 100% entry when any lift kind is built. Verify with edit-mode tests that a new lift of each kind is at 100% and Good, and that the band edges are right (spec "Condition bands").
- [x] 1.3 Add `MaintenanceSystem.Tick` on the game-minute tick in `GameSession`. Wear while the cable runs, no wear while stopped, clamp at 0. Verify with tests: a Button lift at 100% run for 10 h ends at 96%, and a stopped lift doesn't change.
- [x] 1.4 Add the `"lift-breakdowns"` named random stream and the breakdown roll in ascending lift id. A breakdown sets `BrokenDown`, calls `Stop()` and raises `LiftBrokeDown`. Verify with tests: the same seed gives the same breakdown minutes, and the rates over 100,000 simulated hours per band are within ±10% of 0.5/3/10%.
- [x] 1.5 Add closing at Critical: below 25% sets `ClosedForSafety`, calls `Stop()` and raises `LiftClosedForSafety`. Add the no-mechanics latch and `LiftsNeedMechanics`. Verify with tests for the 25.0 → 24.9 crossing and for the latch firing once.

## 2. Mechanics (simulation)

- [x] 2.1 Add `Mechanic`, `MechanicRegistry`, `HireMechanicCommand` and `DismissMechanicCommand`. Add the snowmobile `BuiltVehicle` on the garage, the cap of 4, and wages through `IWageSink` and `IDayClock` (the fallback 24-game-hour day). Verify with tests: hiring a fifth is refused, hiring takes Tl 230, a new day with 2 mechanics takes Tl 460, and dismissing removes the vehicle and frees the claim.
- [x] 2.2 Add job selection and claiming (design §3): repairs first, nearest top station, one claim per lift, mechanics in id order, search on the minute and on `LiftBrokeDown`. Verify with tests for the "repair first" and "one mechanic per lift" scenarios.
- [x] 2.3 Add travel: the terrain-projected straight path sampled every 2 m at 8.333 m/s along the ground, and the standing point 6 m beside the top station for each lift kind. Verify with tests that 1,000 m along the ground takes 120 s, and that the position always sits on the height field.
- [x] 2.4 Add the activity state machine: step off for 10 s, work for the service or repair time from the table, step on for 10 s. Then restore the lift (100%, `Start()` and `LiftBackInService` when it was stopped), and chain to the nearest lift below 90% or return home. Verify with tests for the T-bar repair (75 min), the chaining to an 86% lift, and the return with nothing to do.
- [x] 2.5 Add a falling-behind check: a scenario test with 1 mechanic and 10 spread-out lifts over 10 game days shows lifts reaching Worn and Poor and more breakdowns than the same map with 4 mechanics, both from a fixed seed.

## 3. Saving

- [x] 3.1 Add `LiftConditionSnapshot`, `MechanicSnapshot`, `MaintenanceSnapshot` and the stream state to `SaveSnapshot`. Bump `SaveFormat.Current` by one and load older saves with 100% lifts and no mechanics. Verify with round-trip tests: the mechanic 20 minutes into a 45-minute service resumes with 25 minutes left, the breakdown sequence continues identically after the load, and an old-format fixture loads.

## 4. Selection and details panel (UI)

- [x] 4.1 Add a `Selectable` layer and colliders on the lift station, pole and cable views and on service building views. Add `WorldSelection`, which separates taps from drags with the `BuildPointer` rule and is off while a build tool is active. Verify with play-mode tests: a tap on a pole selects the lift, a drag does not, and nothing is selected with the apartment tool open.
- [ ] 4.2 Add `DetailsPanel` (UXML/USS, design tokens, right-anchored, close button, Escape through `NavigationCancelEvent`) and `IDetailsContent`. Add the panel to `HudLayoutTests` at 1280×720 at the largest UI scale with no overlaps and with hit targets of at least 44 px. Verify the tests pass.
- [ ] 4.3 Add `LiftDetailsContent`, which shows the label, condition % and band, and the status, including "Mechanic on the way" and "Being serviced" from the claim. It updates while open. Verify with a UI test that the status changes when the mechanic starts working.
- [ ] 4.4 Add `GarageDetailsContent` with the mechanic list and activities, the wage, the number of lifts needing work, Hire mechanic (disabled at 4), Dismiss with a `ConfirmDialog`, and `ServiceBuildingDetailsContent` for the rescue station and medical centre. Verify with UI tests for the garage panel scenario, the cancelled dismiss, and the rescue station panel.
- [ ] 4.5 Add `MaintenanceNotificationFeed`, which maps the maintenance events to the notification texts in the specs, and wire it into the HUD next to the existing feed. Verify with a test that a breakdown raises "T-bar 3 has broken down".

## 5. Mechanic visuals

- [ ] 5.1 Add the mechanic figure: the visitor rig with the work palette if `assets-visitor-characters` is merged, otherwise the `MechanicPlaceholder` prefab in the same colours (add palette swatches if missing). Verify in the gallery scene at the default camera distance that it reads as orange and differs from visitors.
- [ ] 5.2 Add `MechanicView` and its presenter: seated riding with interpolation, ground placement and slope pitch, get-off and get-on blends, the working pose, and the snowmobile parked beside the station. It hides the parked forecourt snowmobile while its mechanic is away. Verify with a play-mode test that the view matches the simulated position within 0.1 m at step boundaries, and by watching a full round in the game scene.

## 6. Integration

- [ ] 6.1 Wire `MaintenanceSystem`, the presenters, selection and the panel into `GameSceneSetup`, and play a round by hand. Build a garage and two lifts, hire a mechanic, let a lift wear, and watch the ride, the work and the return, with touch simulation on (no hover, no right-click). Record the result in the PR.
- [ ] 6.2 Update `docs/emergency-services.md` §3 and `docs/lifts.md` §8 with the play-tuned wear rates, the breakdown chances and the "service does not stop the lift" rule, or note them as deliberate deviations. Verify that the doc links still resolve.

## Workflow follow-up

- When #16's calendar lands, swap the fallback `IDayClock` for its `DayStarted`, and tune the wear rates against the day length.
- When #17 lands, route wages through its expense ledger instead of `ResortStatus.AddToBalance`.
- Archive the change after review. Its specs depend on `service-vehicle-models` and `player-notifications` existing in `openspec/specs/`, so archive it after `game-play-build-service-buildings` and `game-player-hud`.
