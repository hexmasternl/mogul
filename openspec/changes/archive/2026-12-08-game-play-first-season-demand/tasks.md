# Tasks

## 1. Demand from the first day

- [x] 1.1 Remove the preparation phase from `SeasonDemand.On` (0.3 from 1 November to 19 December), and remove `OpeningDay` and `VisitorTuning.OpeningEarliestDecemberDay` with their tests. Verify with edit-mode tests: 1 November 2026, 15 November 2026 and 10 November 2027 give 0.3; 15 May 2027 gives 0; the later phases return the same values as before.
- [x] 1.2 Add the new-resort factor (`VisitorTuning.NewResortBoostStart = 3.0`, linear fade to 1.0 on 30 April 2027 with the last day taken from the calendar, 1.0 after) and multiply both candidate formulas in `VisitorSystem.Generator` by it. Verify with edit-mode tests: 3.0 on 1 November 2026, about 2.0 on 31 January 2027, 1.0 on 30 April 2027 and 1 November 2027; a 30-day run from 1 November 2026 creates more stay-guest groups than the same run from 1 November 2027; the refusal rate of an overpriced apartment is unchanged.
- [x] 1.3 Update `docs/seasons.md` §6 (no preparation phase, early season from 1 November, no player-chosen opening day) and `docs/visitors.md` (the new-resort boost). Verify that the text matches `specs/visitor-arrivals` and that links resolve.

## 2. Integration check

- [x] 2.1 In a play-mode scenario, start a new game on 1 November 2026, build a tow lift, a slope loop and an apartment on the first day, and run for a week. Verify that stay guests arrive within the first days, go out skiing, and accommodation and pass income rise.
  - Note: the scenario opens the resort on the first day (game-play-open-to-public) and prices the apartment at 60% of its nightly value, like the other opening scenarios. At the default price nobody came in a week: the new resort's reputation (about 14 after the first week) gives a reputation factor of about 0.47, so the price check refuses every group. That is a balance question for the reputation or pricing model, outside this change.

## Workflow follow-up

- Apply after `game-play-visitor-spawning` is archived, because the `visitor-arrivals` delta modifies a requirement that change adds.
- Archive the change after review and implementation are complete, and sync the specs to `openspec/specs/`.
