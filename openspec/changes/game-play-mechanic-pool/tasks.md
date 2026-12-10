# Tasks

> Apply after `game-play-piste-grooming`: this change modifies its `slope-grooming` spec and its night planner.

## 1. Mechanic pool

- [x] 1.1 Add `MechanicPool` on the game session: `Hire()` without a garage argument, refused with no garage or at 4 × built garages, home garage = fewest mechanics (lowest id on a tie); move `Dismiss` to the pool and refuse it for a mechanic driving tonight (design §1). Verify with edit-mode tests for each scenario of *Hiring a mechanic* and *Dismissing a mechanic*; the wage rules are unchanged.
- [ ] 1.2 Load older saves into the pool with every mechanic keeping their garage as home. Verify with an edit-mode test loading a save with mechanics at two garages.

## 2. Groomer drivers

- [ ] 2.1 Assign drivers at 19:00 before planning: free mechanics, own garage first (winch first), then the rest by garage id, ride-in time at 30 km/h for drivers from another garage; drivers skip lift jobs at night and are home by 08:00 (design §2). Verify with edit-mode tests for each scenario of *Mechanics drive groomers at night*.
- [ ] 2.2 Limit `NightGroomingPlanner` to driven groomers and start a groomer after its driver's ride-in. Verify with edit-mode tests for *Not enough drivers* and *No mechanics*, and that results don't depend on game speed.
- [ ] 2.3 Track `MissedForLackOfDriver` per slope and groomers without a driver per night; choose the warning reason in the order no garage, winch, mechanics, garage; add the Open Staff action (design §3). Verify with edit-mode tests for *Short of mechanics*, *Short of groomers* and the existing warning scenarios.

## 3. UI

- [ ] 3.1 Add the Staff entry to the Resort menu below Land and the Staff panel with the Mechanics section, Hire and Dismiss (Confirm / Cancel) and the disabled texts (design §4). Verify with edit-mode UI tests for each `staff-panel` scenario, including touch only.
- [ ] 3.2 Change the Maintenance garage panel: activities including the groomer ones, Manage mechanics, no Hire or Dismiss, "No driver" for undriven groomers at night. Verify with edit-mode UI tests for the *Maintenance garage details* scenarios.
- [ ] 3.3 Show drivers riding to another garage on their snowmobile and back, using the existing mechanic visuals; a driver's snowmobile parks beside the groomer's garage while they drive. Verify in play mode with a mechanic driving at another garage.

## 4. Saving and wrap-up

- [ ] 4.1 Save each groomer's driver for a run in progress and each slope's `MissedForLackOfDriver`; older saves load with no drivers and flags false (design §5). Verify with edit-mode round-trip tests saved at 23:00.
- [ ] 4.2 Run the full edit-mode and play-mode suites and fix failures; update `docs/emergency-services.md` §3–4 for the shared mechanic pool and groomer drivers.
