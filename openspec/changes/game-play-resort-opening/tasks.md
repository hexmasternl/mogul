# Tasks

## 1. Opening state and demand

- [x] 1.1 Add `SeasonOpening` (season year, open, opening day, guarantee days left, announced) and `VisitorTuning.GuaranteeDays = 7`, and give `SeasonDemand.On` an overload that takes the opening day (0 before it, 0.3 from it to 19 December, the existing table after). Verify with edit-mode tests: 15 November gives 0 without an early opening and 0.3 with an opening on 3 November; 5 December still opens without readiness; the old overload returns the same values as before.
- [x] 1.2 Check readiness (ski loop plus an apartment, hotel or parking lot) after every network rebuild and at each 06:00 generation, open the resort on the first ready day or the first Saturday of December, keep it open for the rest of the season and reset it for a new season. Verify with edit-mode tests on a fake world: lift + slope loop + apartment on 3 November opens that day; lift + apartment without a slope stays closed through November; removing the slope afterwards keeps the resort open.
  - Done in `VisitorSystem.Opening.cs`: readiness is checked at the start of every step while the resort is closed (the session world already recomputes its network signature each step, so this costs nothing extra and also catches a new apartment or lot that does not change the network), and again in each 06:00 run. A fresh system or an older save found past the first Saturday of December opens with that day as its opening day, the guarantee counted from it and no announcement (so January scenarios and tests behave as before). No opening is checked from May to October; a new season record starts closed in November.
- [x] 1.3 Update `docs/seasons.md` §6 (preparation ends early once the resort is ready) and `docs/visitors.md` (opening-day arrivals and the first-week guarantee). Verify that the text matches `specs/resort-opening` and that links resolve.

## 2. Arrivals on opening

- [x] 2.1 Run a same-day generation when the resort opens after 06:00, with stay-guest arrivals drawn from the opening time to 20:00 and day visitors only before 10:00 with a parking lot; nothing at or after 20:00. Verify with edit-mode tests: opening at 11:00 with a 6-bed apartment gives a group arriving between 11:00 and 20:00 and no day visitors; opening at 21:00 gives nothing until the next 06:00; two runs with the same actions give the same visitors.
- [x] 2.2 Add the first-week guarantee: on each of the first 7 generation days, add one stay-guest group at the accommodation with the most free beds when the run created none, with the normal price check. Verify with edit-mode tests: a quiet first day gets one group; an apartment at four times its nightly value gets none and a refusal is counted; day 8 adds nothing.
- [x] 2.3 Raise one Info notification with a world location when the first group after opening is created. Verify with an edit-mode test that exactly one notification is raised, at the first group's accommodation (or parking lot), and none when the resort reopens after loading.
  - Tests: `ResortOpeningTests` (edit mode, fake world) cover 1.1, 1.2 and 2.1–2.3; `VisitorGeneratorTests.November_GeneratesNobody` became `November_WithoutASkiLoop_GeneratesNobody`, since a ready resort now opens in November.

## 3. Saving

- [x] 3.1 Save `SeasonOpening` in `SaveSnapshot`, bump the format version, and migrate older saves as design.md §6 describes. Verify with a round-trip test (opened 3 November, saved 5 November, loads open with the guarantee until 9 November), an older-save test (10 November with a loop and a hotel loads open from 10 November), and the `[NotSaved]` reflection test passing.

## 4. Integration check

- [x] 4.1 In a play-mode scenario, start a new game on 1 November, build a tow lift, a slope loop and an apartment before noon, and run to the next evening. Verify that the opening notification appears, guests arrive the same day, go out skiing the next morning, and accommodation and pass income rise.
  - `ResortOpeningPlayTests` (play mode, Game scene): a new game on 1 November 2026 at 08:00; a T-bar of 330–400 m, a slope from beside its top back to beside its base and an apartment beside the base are built on the real map near the start view through the session commands; the test steps the session to 18:00 on 2 November. Verified: the resort opens on 1 November, exactly one Info notification is raised and reaches the HUD queue, its Show me centres the apartment (with the camera focus limits lifted, since the camera bounds rectangle does not reach every buildable spot on the test map), same-day guests arrive, guests ride or ski the next morning, and accommodation and pass income come in. `ResortOpeningScenarioTests` (edit mode) runs the same scenario on the save test world and also checks accommodation income = price × guests × nights.

## Workflow follow-up

- Apply after `game-play-visitor-spawning` is archived, because the `visitor-arrivals` delta modifies a requirement that change adds.
- Archive the change after review and implementation are complete, and sync the specs to `openspec/specs/`.
