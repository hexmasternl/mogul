## 1. Locked build cards

- [x] 1.1 In `BuildCard.SetLocked`, hide the price text and "Not enough money" caption and show "Not available" in the price row with `build-card__price--invalid`; make `ApplyBalance` skip a locked card; make `SetUnlocked` restore the price and re-apply the last balance. Leave `SetDisabled` keeping its price. Edit-mode tests for lock, unlock and balance changes while locked.
- [x] 1.2 Centre the locked overlay in `Build.uss`: `.build-card__state` `align-items: center`, `.build-card__state-line` `justify-content: center`, caption text centred, `.build-card__open-research` `align-self: center` (still ≥ 44×44). Play-mode/layout test that the line and button centres match the card centre; check in Day and Night themes.

## 2. Full lift line-up in the type choice

- [x] 2.1 Extend `TowLiftTypePicker` with the chair and detachable catalogues: cards in the order tow lifts, fixed-grip, detachables, gondolas, cable cars; keys `chair-*` / `detachable-*`; facts "N riders per chair", nominal capacity at full speed and length range; "from" price from `DefaultPrices`. Add `ChairChosen` and `DetachableChosen` events that do nothing while the card is locked.
- [x] 2.2 Make `ApplyUnlocks` cover all five catalogues with one caption, "Requires research: <project name>" from the research tree; remove the gondola-only "Needs research" path and constant, and update the tests that expect it.
- [ ] 2.3 Pass the chair and detachable catalogues from `TowLiftBuildTool`; keep unlocking in place on invention (`research-locks` "Pickers update on invention"). Tests: new-game line-up (3 choosable, 10 locked with "Not available"), order of the 13 cards, Triple unlocked while open, keyboard focus order across the wrapped grid.
- [ ] 2.4 Render build thumbnails for the six chairlift types with the existing editor command (`build-thumbnails`); until then the lift placeholder shows.
- [ ] 2.5 Until the chairlift tool lands (section 4), choosing an available chairlift card must not break the picker: route `ChairChosen` / `DetachableChosen` to the new tool only once it exists.

## 3. Chairlift line checks and build commands

- [ ] 3.1 Add an `IChairLineSpec` (length range, max gradient, max span, gauge, seats, spacing, prices) built from `ChairLiftType` and `DetachableLiftType`.
- [ ] 3.2 Add `ChairLineChecker` (like `GondolaLineChecker`): base and end station ground, length, spans, steepest gradient, seat clearance (from `ChairLineDesigner` / `DetachableLineDesigner`), buildings, trees, other lifts (occupancy) and play area, each with a reason text and a place on the line. Unit tests for each reason, for both families.
- [ ] 3.3 Tower height and head choice per placed tower, and **Fill in towers** (fewest towers that fix spans and clearance), reusing the designers' clearance search. Unit tests.
- [ ] 3.4 Add `BuildChairLiftCommand` and `BuildDetachableLiftCommand`: re-check the line and the research lock, charge stations + length × price per metre + clearing, remove corridor trees, add the lift to `LiftRegistry` with its corridor in the occupancy, connect the stations to the slope start and end zones, start the lift, and raise a chairlift build event. Tests: built and charged, refused when locked or invalid or unaffordable, nothing changes on refusal.
- [ ] 3.5 On load, add restored chairlift and detachable corridors to the occupancy; save/load round-trip test for a tool-built chairlift.

## 4. Chairlift build tool

- [ ] 4.1 Add `ChairLiftBuildTool` (following `GondolaBuildTool`, without the mid-station): states PlaceBase, PlaceTowers, PlaceEnd; rotate control; Confirm, Confirm tower, Undo tower, Next: end station, Fill in towers, Back, Cancel; live figures and price; Confirm disabled when invalid or not affordable, with the reason.
- [ ] 4.2 Add the preview (stations, towers, cable, invalid tint and warning markers) that never touches the session, and the step bar texts; feedback by colour, icon and text.
- [ ] 4.3 Wire pointer, touch and keyboard input through `TowLiftBuildTool` as for the gondola tool: tap/drag to place, drag elsewhere moves the camera, submit presses the step's Confirm, cancel goes Back or Cancel. Hide the build menu while active and restore it when the tool ends.
- [ ] 4.4 Hook `ChairChosen` / `DetachableChosen` up to the tool. Tool tests: full build of a Double and of a Detachable Quad, span and length errors per family, Back keeps towers, Cancel leaves no trace.

## 5. Tutorial and HUD hooks

- [ ] 5.1 Make the chairlift build event count as a lift built wherever tow, gondola and cable car builds count (notifications, area-unlock requirements, the first-lift tutorial adapter if present).

## 6. Riding

- [ ] 6.1 Check that visitors route to, queue for, board and ride a built fixed-grip and detachable chairlift like the other lifts, and that lift-pass income and lift wear follow. Fix small gaps here; if boarding chairs needs a larger visitor change, record it as a follow-up issue and note it in this change.

## 7. Verification

- [ ] 7.1 Manual pass with mouse and with touch only (or touch simulation) at 1280×720 and 2560×1440: the 13 cards wrap and scroll, locked cards show "Not available" and a centred overlay, Open Research opens the Research panel, and a Double chairlift is built from base station to end station.
- [ ] 7.2 Run the edit-mode and play-mode test suites.
