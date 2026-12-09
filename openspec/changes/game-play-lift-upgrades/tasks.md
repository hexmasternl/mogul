# Tasks

## 1. Upgrade catalogue and modifiers

- [x] 1.1 Add `LiftUpgradeCatalogue` with the five upgrades, their families, price shares, work days, research node ids and needed upgrade (design §1). Verify with edit-mode tests for the `lift-upgrades` scenarios "Upgrades for a T-bar", "Upgrades for a cable car" and "Upgrades for a detachable".
- [x] 1.2 Add per-lift fitted upgrades (`LiftUpgrades`) and `LiftModifiers.For(liftId)` (spacing, max speed rounded up to 0.1 m/s, wear, comfort, running cost). Verify with edit-mode tests of the factors for each upgrade combination.
- [x] 1.3 Make each lift family read the modifiers when it builds its loop and clamps speed, and make `LiftCondition` and the running costs multiply their rates. Verify with edit-mode tests for "Extra carriers on a T-bar", "Stronger drive on a T-bar", "Sheaves and research multiply" and "Heated seats on a covered lift".

## 2. Prices

- [x] 2.1 Factor `PriceList.LinePrice` (no trees) out of the lift build price and add the upgrade and replacement prices (design §5). Verify with edit-mode tests for "Price follows the line" and "Salvage credit", and that existing `build-costs` tests still pass.

## 3. Research

- [x] 3.1 Add the five nodes to `research-tree.json`, add the upgrade ids to `ResearchItems.CatalogueIds()`, and grant fitted upgrades (and covers on older saves) in `GrantBuilt` (design §6). Verify with edit-mode tests for the `research-tree` scenarios "Upgrade unlocked by invention", "Unreachable upgrade reported" and "Older save with a covered detachable", and that the shipped tree passes the check.

## 4. Works

- [x] 4.1 Add `LiftWorks` with the Emptying and Working phases: close the queue, wait for riders to unload, stop, count game hours (design §3). Verify with edit-mode tests for "Riders finish their ride" and "Stopped lift".
- [x] 4.2 Skip wear, breakdown rolls and running costs, refuse opening, and cancel mechanic jobs on replacement while works run. Verify with an edit-mode test for "No running cost" and a test that a claimed mechanic goes back.
- [x] 4.3 Finish works: apply the upgrade (rebuild the loop while stopped, fit covers through the existing operation), reopen inside opening hours or at the next opening, raise "<lift> has reopened". Verify with edit-mode tests for "Reopens on its own" and "Finishes at night".

## 5. Replacement

- [ ] 5.1 Add the eligible-target rule (same family larger variant, or higher tier; build-tool types only) (`lift-replacement` "Eligible target types"). Verify with edit-mode tests for "Choices for a Button lift" and "Choices for a Gondola 10".
- [ ] 5.2 Add the replace planner: hand the existing stations to the target family's line solver and checks with the old lift and corridor excluded, and fill in supports automatically (design §4). Verify with edit-mode tests for "Valid replacement", "Line too short" and "Larger station in the way".
- [ ] 5.3 Finish a replacement: remove the old lift, build the new one from the plan under the same id and name, recompute lift ends and slope connections, reset condition and upgrades. Verify with edit-mode tests for "Connections kept" and "Upgrades dropped".

## 6. Details panel UI

- [ ] 6.1 Add the Upgrades section to `LiftDetailsContent`: rows with name, effect, price, work days and state (Fitted, Locked with Open Research, Needs, Not enough money, Buy), 44×44 px controls, live updates; "Repair the lift first" for broken-down lifts. Verify with play-mode tests for "Locked upgrade", "Heated seats need covers", "Unlocked while the panel is open" and "Broken-down lift".
- [ ] 6.2 Add the Buy confirmation with Confirm / Cancel that charges and starts works. Verify with play-mode tests for "Confirm a purchase" and "Cancel a purchase".
- [ ] 6.3 Show the works status with days left in the panel and the upgraded capacity, maximum speed and comfort. Verify with a play-mode test for "Days left".
- [ ] 6.4 Add the Replace button, the type choice with locked cards and Cancel, and the in-world preview with price, work time, reasons, Confirm, Back and Cancel, reusing the build tools' line preview. Verify with play-mode tests for "Replace a worn lift", "Under works", "Locked target" and a touch-only run of the whole flow.

## 7. Saving

- [ ] 7.1 Add a save format version with `LiftUpgradeSnapshot` and `LiftWorksSnapshot` (including the replace plan), and the upgrade step from older formats (design §7). Verify with edit-mode tests for the `lift-upgrades` "Round trip" and "Older save", `lift-works` "Round trip" and `lift-replacement` "Save during replacement" scenarios.

## 8. Docs

- [ ] 8.1 Update `docs/lifts.md` §8, §10 and §11 and `docs/game-plan.md` §6 and §11 with the upgrades, replacement, works and the new research nodes.
