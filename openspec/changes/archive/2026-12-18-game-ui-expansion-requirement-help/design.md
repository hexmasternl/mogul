# Design

## Context

See proposal.md for why. Today:

- `AreaRequirement.Label` (`Simulation/Progression/AreaUnlockSettings.cs`) gives a noun per kind ("Lifts", "Best daily skiers"); `RequirementProgress` (`RequirementEvaluator.cs`) gives "current / target".
- `ExpansionPanel` (`UI/Hud/ExpansionPanel.cs`) builds one non-pickable `Row` per requirement (label, value, icon, bar) and sets `ReasonLabel` to `RequirementsNotMetText` ("Meet every requirement first") when any requirement is unmet.
- `DailySkierRecord.TodayCount` and `Reputation.Trend` (`ReputationTrend` Rising / Steady / Falling over the last 7 nights) already exist.
- `BuildMenuController.Open()` / `Choose(BuildCategory)` and `StatisticsPanel.Open()` / `SelectTab(...)` exist; the UI layer can call them through `GameSceneController`, which already owns both panels and the Expansion panel.

## Goals / Non-Goals

**Goals:**
- Texts live in the simulation layer, next to the requirement kinds, pure and testable in edit mode, so the Milestones panel can reuse them.
- The panel change is local to `ExpansionPanel` plus wiring in `GameSceneController`.

**Non-Goals:**
- Changing what a requirement counts, its targets or the offer table.
- Localisation: texts are English strings in code like the rest of the HUD.

## Decisions

### 1. Texts on `AreaRequirement` and `RequirementProgress`

Add `AreaRequirement.Goal` (goal sentence) and `AreaRequirement.Hint` (how-to text), and `RequirementProgress.Missing` (null when met). Each switches on `RequirementKind` and the filter, as `Label` does today; `Label` stays for compact uses. Singular/plural is chosen from the target or missing amount ("1 more slope", "2 more slopes").

| Kind | Goal (target n) | Missing (m) | Hint |
|---|---|---|---|
| Lifts, no family | Build n lifts (tow, chair or detachable) | m more lift(s) | Every built Button lift, T-bar, chairlift and detachable lift counts, also while closed. Gondolas and cable cars don't count. |
| Lifts, family | Build n chair lift(s) / tow lift(s) / detachable lift(s) | m more chair lift(s) … | Only lifts of this family count. Locked lift types are unlocked through research. |
| Slopes | Build n slopes | m more slope(s) | Every slope you build counts, whatever its colour. Draw slopes from the Build menu. |
| Daily skiers | Have n different skiers ride a lift on one day | m more daily skiers | Your best day so far: different visitors who rode at least one lift that day. More lifts, slopes and lodging bring more visitors; a bad day never lowers the record. |
| Reputation | Reach a reputation of n (out of 100) | reputation +m | Reputation changes overnight from how visitors rate their day: short queues, varied slopes, food and comfort help. |
| Buildings | Build n <catalogue name> | m more <name> | Build it from the Build menu. |
| Research | Research <item name> | research <item name> | Switch the project on in the Research panel. |

Alternative considered: keep texts in the UI. Rejected because the Milestones panel and notifications will need the same wording.

### 2. Row layout and expansion

`Row` becomes a pickable button-like element (header at least 44 px high): goal sentence on top, then "current / target" and the icon, then the bar. An extra context line shows "Today: 87" for daily skiers and "Trend: rising" for reputation. A hidden hint block holds the hint text and the optional action button. `ExpansionPanel` keeps the index of the expanded row (`-1` none); `Open()` resets it; a click on a row toggles it and collapses the previous one. Refresh keeps the expanded index while the row count stays the same.

Click handling uses `ClickEvent` on the row header (tap and mouse alike) and `NavigationSubmitEvent` for keyboard; no `PointerEnter` handlers. The body is already a `ScrollView`.

### 3. Action buttons

`ExpansionPanel` raises `OpenBuildMenuRequested(BuildCategory?)` and `OpenStatisticsRequested()` events; it does not reference the other panels. `GameSceneController` closes the Expansion panel and opens the Build menu, choosing Lifts, Slopes or Services when `Choose` accepts it, or the Statistics panel on its Visitors tab (daily skiers) or Satisfaction tab (reputation). The UI assembly holds these types, so `BuildCategory` is usable without crossing layers. Building requirements map to the category of the building's catalogue entry, falling back to the plain menu.

### 4. Reason text

`RequirementsNotMetText` is replaced by `"Still needed: " + string.Join(", ", missing phrases)` in requirement order. The money text stays as it is.

### 5. Refresh triggers

The panel already refreshes on `Unlocks.ProgressChanged` and balance changes. Today's skier count changes on every first ride of a visitor, which doesn't raise `ProgressChanged`; the panel refreshes the daily skiers context line at most once per second while open (the same poll rhythm as the HUD) instead of adding a per-ride event.

## Risks / Trade-offs

- [Longer rows make the panel taller] → only one row expands at a time and the body scrolls; a play-mode layout test covers 1280×720 at the largest UI scale.
- [Hint texts drift from the rules they describe] → edit-mode tests assert each hint against the evaluator's behaviour words (for example that gondolas are excluded while `RequirementEvaluator` excludes them).
- [Whole row is now pickable and could swallow scroll drags on touch] → use `ClickEvent` (fires only without a drag) so scrolling the body still works.

## Open Questions

- Whether gondolas and cable cars should count as lifts is a balance question for a later change; this change only states the current rule in the hint.
