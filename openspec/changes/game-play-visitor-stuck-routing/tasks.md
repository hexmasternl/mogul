# Tasks

## 1. Reproduce the stuck cases

- [x] 1.1 Add `StuckRoutingTests` under `game/Assets/Tests/Simulation.Tests/Visitors/`, built on `VisitorTestWorld`, with one failing test per cause in the proposal: a green slope into a zone whose only lift has a red-only top (beginner); a slope whose end zone lies on another slope's run in a different zone; a slope end zone overlapping the zone holding a T-bar's entrance; a skier whose slope is demolished mid-run on another slope's strip. Mark the tests that fail on `development` and keep a passing regression test for the existing dead-end case (**Stuck visitors**, "Dead-end slope"). Verify with `tools/unity/test.ps1` filtered to `StuckRoutingTests`: the four cause tests fail, the dead-end test passes.

## 2. Way-on table per skill level

- [x] 2.1 Replace `ComputeEasiestWayDown` in `ResortNetwork.cs` with the per-level fixpoint of design §1 (optimistic lift bases, backwards spread, removal of lift bases whose exit has no way on, repeat), keeping `EasiestWayDown`, `CanGetDown` and `LiftAllowed` with the same signatures and meaning, and drop the `== -1` shortcut in `SlopeAllowed`. Verify with new `ResortNetworkTests` cases: a zone whose only lift has a red-only top has `EasiestWayDown` red; a tow-lift loop stays allowed for beginners; the gondola ride-down cases still pass; the green-slope-into-red-lift test from 1.1 passes; `tools/unity/compile.ps1` succeeds.
- [x] 2.2 Run the existing visitor, merged-slope, gondola, cable car, mogul and lift-choice test classes (`ResortNetworkTests`, `MergedSlopeVisitorTests`, `MergedSlopeScenarioTests`, `GondolaVisitorTests`, `CableCarVisitorTests`, `MogulVisitorTests`, `LiftChoiceTests`, `VisitorAgentTests`, `VisitorDayScenarioTests`) and fix any regressions in the new table. Verify they pass with `tools/unity/test.ps1`.

## 3. Way on from a zone on another slope's run

- [x] 3.1 Add to `ISlopeSource` a way to read the current colour of a slope's run below a distance, implement it in `SlopeNetworkSource` with `SlopeNetwork.RunColourBelow` and the mogul colour function, and in the test sources from the slope colour. Verify with an edit-mode test that a blue slope with a red lower half reports red below a point in the lower half and blue at its start, and that `compile.ps1` succeeds.
- [x] 3.2 In `ResortNetworkBuilder.Build`, add the way-on slope edges of design §2 for ordinary zones that lie on another slope's run (not its start or end zone, start zone not overlapping, between its official start and 10 m above its official end), entered where the centre line leaves the zone, coloured by the run below. Verify with `ResortNetworkTests` (an edge with the right `StartAlong` and colour exists; none for a zone near the slope's bottom or for a junction zone, which keeps its own edge) and with the slope-ending-mid-slope test from 1.1 and the spec scenarios "Slope ending partway down another slope" and "Too hard below".

## 4. Overlapping zones

- [ ] 4.1 In `ResortNetworkBuilder.Build`, link overlapping zones as in design §3: connections to the lifts whose entrance lies in the other zone, and slope edges for the slopes starting in it, entered with a glide to the official start point; built only from each zone's own slopes and lifts. Make `GlideTarget` / `Travel` glide to the queue entrance and to the official start point for these edges. Verify with `ResortNetworkTests` (the links exist; no link to a third zone through a chain) and with the overlapping-lift-zone test from 1.1 and the spec scenarios "Slope end overlapping a lift's zone" and "No chain of zones"; the glide is drawn as gliding (`GlideLegTests` still pass).

## 5. Going on from where the visitor is

- [ ] 5.1 Change the skier remapping on a network rebuild in `VisitorSystem.Agents.cs` (and the mountain-stop return in `VisitorSystem.MountainStops.cs`) to design §4: continue on a slope whose strip holds the visitor at a colour within their skill, otherwise go to the nearest zone or lift base with a way on at their skill, and only then to the nearest node. Verify with the demolished-slope test from 1.1, the spec scenario "Slope removed under a skier", and the existing `MountainStopTests` and `VisitorAgentTests`.
- [ ] 5.2 Add the spec scenario "Not stuck in a lift's zone" as a test and check that the stuck notification still names the place for a real dead end (`player-notifications` message with the zone or lift station name). Verify with `StuckRoutingTests`: every test in the class passes.

## 6. Skiing on when a slope is too difficult

- [ ] 6.1 Add `ThoughtKind.TooDifficult` at the end of the enum in `VisitorMood.cs` with thought text "<slope> is too difficult for me." and feed summary "<slope> is too difficult", map it to the Pistes topic in `VisitorRatings`, and add `TooDifficultPace` (0.5) and `TooDifficultMood` (8) to `VisitorTuning`. Verify with an edit-mode test that the thought renders both texts and counts under Pistes, that a save with the thought round-trips, and that `compile.ps1` succeeds.
- [ ] 6.2 In `VisitorSystem.Agents.cs`, before `NoWay` in `ChooseOnMountain`, take the open slope with the lowest current colour above the visitor's skill (preferring one whose end has a way on at that level), with no wait first (design §6). Ski a slope above skill at `TooDifficultPace`, write the `TooDifficult` thought once with mood −`TooDifficultMood` when the visitor starts on it or its colour rises under them, and skip the end-of-run thought for that run. Extend the rebuild remapping of 5.1 to ski on along the easiest too-difficult slope under the visitor when no slope within skill is under them. Verify with `StuckRoutingTests` for the spec scenarios "Only a too-difficult way on", "Moguls under a skier", "Never chosen when there is another way", "Only a too-difficult slope under the skier" and the mood scenario "Too difficult"; the "Dead-end slope" test still ends stuck.
- [ ] 6.3 Add the spec scenario "Too difficult further down" (a lift whose green top slope leads only to a red-only zone is not chosen by a beginner) as a `LiftChoiceTests` case. Verify it passes along with the existing `LiftChoiceTests` and `VisitorMoodTests`.

## 7. Integration

- [ ] 7.1 Run `tools/unity/compile.ps1` and the full simulation and play-mode suites with `tools/unity/test.ps1 -Shards 4`. Verify all pass.
- [ ] 7.2 Play a resort in the Game scene with the issue's layout (a lift with a slope down, a second slope ending partway down the first, a slope ending in a zone overlapping another lift's zone) for a game day at the fastest speed. Verify that no "Stuck near …" notification appears and that visitors ski on and queue at both places. Close the green slope below a lift top while beginners are up there and check that they ski the harder slope down slowly and that "is too difficult" appears in the visitor feed.

## Workflow follow-up

- After archiving, close issue #179 and move it to Done on the project board (`git-workflow`).
