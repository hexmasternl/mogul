# Proposal

> GitHub issue: [#61 [Game] - First-lift tutorial: guided steps from first lift to open resort](https://github.com/hexmasternl/mogul/issues/61)

## Why

A new game starts paused, closed to public and with an empty valley, and nothing tells the player what to do: no lift, no slope, no accommodation, so no guests. Game plan §5 promises a guided first-lift tutorial and §15 item 7 makes it part of the MVP. Several archived changes (#27, #30, the speed controls, the research panel) already left "the tutorial should point at this" as an open question.

## What Changes

- **Tutorial run (new)**: a run has a current step and a record of the tutorial actions the player has done since the run started. A step completes only when its action is done in the run; an action done early, out of order, completes its step as soon as that step comes up.
- **First-lift steps (new)**: 1 Move the camera, 2 Open the build menu, 3 Choose a lift, 4 Place the base station, 5 Place the top station (lift built), 6 Draw a slope, 7 Build an apartment (an apartment, hotel or parking lot counts, as these make the resort ready), 8 Open the resort, 9 Start the clock, then a closing card ("Your first guests are on their way") with pointers to lift pass prices and research and a **Finish** button.
- **Guide card (new)**: an edge-anchored, collapsible card with the step title, instruction, "Step N of 9", **Skip tutorial** and a collapse control; it collapses to a "Tutorial N/9" chip and never covers the Build button, build row, tool step bar or Confirm / Cancel.
- **Highlights (new)**: a non-interactive ring plus pointer arrow around the control a step needs; when that control is hidden, the control that reveals it is highlighted instead.
- **Show me (new)**: map steps move the camera to a fixed suggested beginner spot near the village and show an advisory marker there.
- **Skip and replay**: Skip asks for confirmation and ends the run. A **Tutorial** entry in the in-game Resort menu restarts the run from step 1 in the current game.
- **Preference**: "Tutorial on new games" (On/Off, default On) in the Settings panel. A new game starts the tutorial when it is On; finishing or skipping turns it Off.
- **Saving**: an active run is saved with the game and resumes on Continue. The save format goes up one version; older saves load with no run.
- **Never in the way**: the tutorial never pauses, blocks input, dims the screen or grants money.

Out of scope: voice-over and animation, tutorials for later features (research, area unlocks, chairlifts), §5 steps 6 and 7 as waiting steps, rewards on Finish, mobile-only gesture lessons.

## Capabilities

### New Capabilities

- `tutorial-guide`: the generic guide: tutorial runs and step completion from tutorial actions, the guide card and its collapsed chip, highlights, Show me, Skip with confirmation, the "Tutorial on new games" preference, the Resort menu Tutorial entry, layout and input rules, and saving a run.
- `first-lift-tutorial`: the content of the first tutorial: its nine steps in order, which action completes each, which control each highlights, the suggested beginner spot, the closing card, and when it starts.

### Modified Capabilities

None. The Resort menu gains an entry the way `resort-menu` already allows ("later entries plug into the same menu"), and the Settings panel's preference row is specified in `tutorial-guide` because `game-settings` is still in the open change `game-engine-scaffolding` and not yet in `openspec/specs/`.

## Impact

- **Simulation**: new `Mogul.Simulation.Tutorial` (step definitions, `TutorialRun`, action records) driven by events the game already raises: camera moved, build row opened, tool step changed, structure built, open-to-public changed, speed changed. Plain C#, covered by edit-mode tests.
- **UI**: new `TutorialGuide` UXML/USS and controller in `Mogul.UI` (guide card, chip, skip confirmation), a highlight overlay that tracks a target `VisualElement` by name, a Resort menu entry, a row in the Settings panel; Show me uses the camera's existing move-to-focus used by notifications.
- **Settings**: `GameSettings` gains `TutorialOnNewGames`, persisted with the other preferences; invalid or missing values fall back to On.
- **Saving**: `SaveSnapshot` gets an optional tutorial record; `SaveFormat.Current` + 1 with a migration step and a new `vN.mgl` fixture.
- **Content**: one fixed suggested spot on the committed base map (base and top station positions, slope corridor, apartment spot) as a small ScriptableObject.
- **Docs**: `docs/game-plan.md` §5 updated with the final step list; `docs/engine.md` gets the save format version.
- **Relations**: works with the start lifts of `game-play-tbar-start-lift` (any lift counts) and the notification action of `game-play-milestones`; neither is required.

## Assumptions & open questions

- **Assumption:** the issue's order (lift, slope, apartment, open) is used rather than §5's (lift, open, slope), because the resort only draws guests once it has a slope and accommodation.
- **Assumption:** a "Start the clock" step follows opening, since new games start paused.
- **Assumption:** "Replay from settings" means the Resort menu's Tutorial entry (in game) plus the Settings panel preference (for the next new game).
- **Assumption:** §5's "earn first income" and "first research" are pointers on the closing card, not waiting steps.
- **Assumption:** a replay is a new run, so the build steps ask the player to build again; the tutorial gives no money and relies on the build tools' price feedback.
- **Open question:** should Finish grant a reward (money or reputation)?
- **Open question:** should the closing card wait for the first lift pass sale?
- **Open question:** the exact suggested spot on the base map is picked during implementation (task 6.1).
