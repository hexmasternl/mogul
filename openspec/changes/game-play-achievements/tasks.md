# Tasks

## 1. Catalogue and metrics

- [x] 1.1 Add `Mogul.Simulation.Achievements` with `AchievementDefinition` (id, name, description, icon id, condition, target, hidden) and `AchievementCatalogue.All` with the launch set (design §1, §3). Leave out a row whose system does not exist yet, keeping at least 20. Verify with an edit-mode catalogue test: unique kebab-case ids, at least 20 rows, at least two hidden, targets ≥ 1, every metric known.
- [x] 1.2 Add `AchievementContext.Of(GameSession)` with the metrics of design §2, reusing the milestone metrics where they exist; add a season-visitor count and a season breakdown count if the statistics don't give them yet. Verify with edit-mode tests on a session: building a detachable raises "lifts of kind (detachable)" to 1; season visitors reset on 1 November; a breakdown raises the season breakdown count.
- [x] 1.3 Implement the season-end checks No breakdowns, Profitable season and Comeback (design §2). Verify with edit-mode tests for each, including "fewer than 3 lifts operated" not unlocking No breakdowns.

## 2. Profile store and platform

- [x] 2.1 Add `AchievementStore` for `achievements.json` next to `settings.json` (temp file and replace, format version, unknown ids kept, malformed file copied to `.bad`) (design §5). Verify with edit-mode tests in a temp directory: round trip of an unlock and progress; missing, unreadable and malformed files read as empty; the `.bad` copy; an unknown id survives a rewrite.
- [x] 2.2 Add `AchievementProfile` as an `AppRoot` service (load, `IsUnlocked`, `Unlock(id, utc)`, `OfferProgress(id, value)` keeping the capped maximum) shared by the menu and the game scene. Verify with edit-mode tests: unlock is idempotent; progress never drops; progress is capped at the target.
- [x] 2.3 Add `IAchievementPlatform` and `LocalAchievementPlatform`; route every unlock and progress change through it, catch and log platform failures, and re-push all unlocks and progress at startup (design §8). Verify with edit-mode tests with a recording platform and a throwing platform.

## 3. Evaluation, eligibility and notifications

- [x] 3.1 Add `AchievementSystem` on `GameSession`, evaluated nightly after the milestones, after lift, slope and building builds, at season end, and once after a save is restored (design §4). Verify with edit-mode tests: unlock on a build while paused; no evaluation during restore; one evaluation after restore; deterministic order.
- [x] 3.2 Add `GameSession.AchievementsEnabled`, save it, bump `SaveFormat.Current` by one, and load older saves as eligible (design §6). Verify with tests: round trip of an ineligible game; an older save loads eligible; the `[NotSaved]` reflection test passes.
- [x] 3.3 Turn eligibility off when a debug cheat changes the game (the HUD debug money buttons) and expose a call for the new-game setup (#81) to start a game ineligible in sandbox mode. Verify with edit-mode tests: a debug money tap makes the game ineligible and nothing unlocks afterwards; an ineligible game raises no best progress.
- [x] 3.4 Raise the "Achievement unlocked: <name>" Info notification, or one "<N> achievements unlocked" notification for more than 3 unlocks in an evaluation (design §7). Verify with edit-mode tests on the notification history.

## 4. Achievements panel

- [x] 4.1 Add the Achievements button between Continue and Settings in the main menu and the `AchievementsPanel` (UXML/USS on design-system tokens): title bar with count and Back, scrolling list in catalogue order (design §9). Verify with edit-mode UI tests: the button opens the panel; Back and Escape close it; the count matches the profile.
- [x] 4.2 Implement the row states: unlocked with date, locked with lock icon, counted with progress bar and "<best> / <target>", hidden masked until unlocked. Verify with edit-mode UI tests for each state, including that a locked hidden row never shows its real name.
- [x] 4.3 Check layout and input: rows ≥ 64 reference px, Back ≥ 44×44 px, scrolling by wheel, scroll bar and touch drag, everything visible at 1280×720 and 3840×2160, nothing hover-only. Verify with edit-mode UI tests at both resolutions and a touch-only open, scroll and close.
- [x] 4.4 Make the badge icons for the launch set (shared badge frame, one line icon each, a "?" badge for hidden ones) and run the `mogul-design-critic` agent on the panel UXML, USS and icons; address its findings.

## 5. Documentation and wrap-up

- [x] 5.1 Add `docs/achievements.md` (catalogue, metrics, eligibility, profile file, platform hook) and link it from game plan §13. Mention in `docs/milestones.md` how achievements differ from milestones.
- [ ] 5.2 Run the compile check and the full test suites (`tools/unity/compile.ps1`, `tools/unity/test.ps1`), and play a development build: unlock `first-lift`, restart, and see it still unlocked in the panel.
