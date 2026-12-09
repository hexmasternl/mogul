# Tasks

## 1. Tutorial runner

- [ ] 1.1 Add `Mogul.Simulation.Tutorial` with `TutorialAction`, `TutorialStep`, `TutorialDefinition` and `TutorialRun` (`Record`, `CompleteCurrent` for button-only steps, `IsFinished`, `Changed` event) as design §1 describes; verify with edit-mode tests: an action completes the current step, an action done early completes its step when it comes up (chain of several), actions before the run do not count, a button-only step completes only through `CompleteCurrent`
- [ ] 1.2 Add the first-lift definition (nine steps plus the closing card, texts, highlight chains, spot ids) as `FirstLiftTutorial`; verify with edit-mode tests that the steps are in the spec's order with the spec's actions, and that no text mentions hover, right-click or a key as the only way

## 2. Action source

- [ ] 2.1 Add `TutorialActionSource` that maps the camera, build menu, build tool, structure-built, resort-open and speed events to actions (design §2), including the camera threshold and recording both `BaseStationConfirmed` and `LiftBuilt` on any lift build; verify with play-mode tests: keyboard pan, on-screen rotate and pinch each record `CameraMoved`; building a Double chairlift records both lift actions; cancelling the tow lift tool after the base station records no `LiftBuilt`; a hotel or parking lot records `ReadyAccommodationBuilt`

## 3. Guide card and highlights

- [ ] 3.1 Add `TutorialGuide.uxml`/`.uss` and its controller: card with title, instruction, "Step N of M", Skip tutorial, collapse control and Show me; chip "Tutorial N/M"; closing card with Finish; skip confirmation with Skip and Keep going (Escape = Keep going); Day and Night themes; verify with play-mode tests for each state, 44×44 minimum hit targets and no reaction to hover
- [ ] 3.2 Add the highlight overlay (`picking-mode="Ignore"`, ring plus arrow, fallback chain, follows `GeometryChangedEvent`) as design §3 describes; verify with play-mode tests: with the build row folded the Build button is highlighted, after opening it the Lifts option is, and a tap on the highlighted control reaches it
- [ ] 3.3 Place the card on the left edge with automatic collapse while a left panel is open (design §4); verify with a layout test at 1280×720 to 3840×2160, 4:3 to 21:9 and every UI scale that the card and chip do not overlap the Build button, build row, step bar, its Confirm, Back and Cancel, or the HUD pills

## 4. Starting, skipping and replay

- [ ] 4.1 Add `TutorialOnNewGames` to `GameSettings` (default On, invalid or missing falls back to On), persist it in `SettingsStore`, and add an On/Off row to the Settings panel; verify with edit-mode tests for defaults and fallback, and a play-mode test that the row is shown and changes apply at once
- [ ] 4.2 Add `TutorialService` and start the first-lift run from `GameSceneController` on a new game when the preference is On; set the preference Off on Finish and on Skip; verify with play-mode tests: first new game starts at step 1, preference Off starts nothing, Continue starts nothing, Skip and Finish turn the preference Off
- [ ] 4.3 Add the Tutorial entry to the Resort menu that restarts the run at step 1; verify with a play-mode test in a resort that already has lifts that the run starts at step 1 and the lift steps wait for a new lift

## 5. Saving

- [ ] 5.1 Add the optional tutorial record to `SaveSnapshot`, raise `SaveFormat.Current` to the next free version with a migration step, ship the new `vN.mgl` fixture, and restore the run on load (design §7); verify with edit-mode tests: round trip keeps step, done actions and collapsed flag; no run saves no record; an older fixture loads with no run; unknown step or action names end the run without failing the load; the save-coverage reflection test passes

## 6. Suggested spot and Show me

- [ ] 6.1 Pick the suggested base station, top station, slope start/end and apartment spots on the committed base map near the start village and store them in a `TutorialSpots` asset under `Content/Tutorial/`; verify with a play-mode test on a new game that a Button lift between the two station spots, a slope along the corridor (green or blue) and an apartment at its spot are all valid
- [ ] 6.2 Show me moves the camera with `CameraRig.FocusOn` and shows the labelled terrain marker while the step is current; verify with a play-mode test that the camera focus ends at the spot and the marker is removed when the step completes

## 7. End-to-end and docs

- [ ] 7.1 Add a play-mode test that plays the whole tutorial with touch-style input only (taps and drags through the UI), checks each step's highlight resolves to a shown element, and ends at the closing card and Finish
- [ ] 7.2 Update `docs/game-plan.md` §5 with the final step list and `docs/engine.md` with the new save format version and the `Tutorial` folder
