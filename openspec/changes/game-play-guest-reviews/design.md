# Design

## Context

See proposal.md for the motivation. What exists (observed in `game/Assets/Mogul` and open changes):

- `ResortValueService.RecordDayRating(double)` sums ratings for tonight's reputation update; `_ratingSum` and `_ratedVisitors` are `[NotSaved]` because no visitor rates yet. `Reputation.Night(value, meanDayRating, ratedVisitors)` already weighs them (w_r = 0.6 × min(1, n ÷ 50)).
- `EarlyLeaveRule.LeavesForDay(mood)` exists; the visitor simulation does not call it yet.
- `game-play-visitor-inspect` (#60) adds `VisitorMood` (0–100), `VisitorThoughts` (kind, place, time; ring of 5), names from the appearance seed, `VisitorGroup.Budget`, a `ThoughtFeed` and a left-anchored Resort-menu panel (What visitors say) with Show me. Thoughts are written by events in `VisitorSystem.Agents` (`Board`, run end, `BecomeStuck`, lift stop, venue exit, `Arrive`). This change requires it.
- Visit end points: `SendHome` / `Homeward` (evening, day visitors leave; stay guests go to accommodation), stay end on the departure day, and the early leave paths.
- `SaveFormat.Current` is 21 on `development`; other open changes also bump it.

## Goals / Non-Goals

**Goals:**
- Close the loop "mood → day rating → reputation" described in `docs/visitors.md` §8 and `docs/resort-value.md` §6.
- Reviews that read as written by a person and are traceable to a real cause and place.
- Cheap: no per-frame work, fixed memory per visitor, a 200-entry feed.

**Non-Goals:**
- New mood sources, mood changing behaviour beyond the existing early-leave rule, or reviews as a separate reputation input.
- Free-text generation, localisation of templates (templates are in English like the rest of the UI for now).

## Decisions

### 1. Day ratings at the end of a visitor's day

A single hook `EndDay(visitor)` is called from the three paths: evening home or accommodation (`Homeward`), early leave, and stay end. It records `rating = mood` (rounded to 0.1) in the visitor's `DayRatings` (a small list, at most stay length + 1 entries) and calls `ResortValueService.RecordDayRating`. A `LastRatedDay` field prevents a second rating the same day (early leave, then the evening sweep). Visitors still in the resort at midnight (none in practice, as everyone goes home or indoors in the evening) are rated by the night step before the reputation update.

Alternative considered: rating at midnight for everyone. Rejected because day visitors are gone by then and their mood at departure is the meaningful value.

`_ratingSum` and `_ratedVisitors` become saved fields (requirement in `resort-reputation`), so a mid-day save gives the same night.

### 2. Visit tally

`VisitTally` is a fixed array of 7 topic entries per visitor: `PosSum`, `NegSum` (floats), `Count` (ushort), `PlaceKind`/`PlaceId` and `PlaceAbs` (largest absolute delta). The thought-writing path in `VisitorMood.Apply(delta, kind, place)` also adds to the tally through a static map thought kind → topic:

| Thought kind (#60) | Topic |
|---|---|
| LongWait, ShortWait, LiftStopped, Stuck on a lift | Lifts & queues |
| Run enjoyed, run too hard/too easy, Stuck on a slope | Pistes |
| Venue visit (food/drink) | Food & drink |
| Venue visit (après/leisure) | Services |
| Accommodation arrival | Lodging |

Snow and Prices have no thought kind yet; future events map to them. Unknown kinds are not tallied. Places are kept as ids; the name is looked up when the review is written. When a place is removed, `RemovePlace(kind, id)` clears matching tally places (requirement "Removed place").

### 3. Writing a review

At the group's final departure (day visitors' `Homeward`, stay end, early stay end), after the members' last day ratings, `ReviewWriter.Write(group)`:

1. Skip if no member has a day rating.
2. Writer = members ordered by id, index = hash(group seed, "review") mod count.
3. Visit rating = mean of the writer's day ratings; stars by the resort-value bands (shared with `ResortValueTuning` star thresholds).
4. Lead topic: for 1–3 stars, the topic with the most negative `NegSum`; for 4–5 stars, the topic with the most positive `PosSum`; ties by topic order. If none, neutral.
5. Template: `ReviewTemplates` holds, per topic × polarity, 3–4 sentences with `{place}`, `{count}` and `{days}` placeholders, plus neutral sentences per star band. The template index = hash(writer seed, "template") mod count. Place name is resolved now and stored as text, together with the place kind and id, so the review keeps its text when the place is renamed or removed.

Example texts: "Waited ages at the {place}, {count} times. Not coming back." · "Perfect runs on the {place}, would book again." · "Couldn't find a table at {place}." · "Lovely room at {place}." · Neutral 3 stars: "A decent few days, nothing special."

### 4. Feed

`ReviewFeed` is a ring of 200 `Review` structs (writer name, skill, budget, kind, days, stars, topic, place kind/id, text, date) and a `Changed` event. Saved as an array in write order. The panel filters linearly (≤ 200 entries) on each change; no index needed.

### 5. Panel

A left-anchored panel built like the What visitors say panel: header (title, Close), summary row (average stars with a star icon and one decimal, "N reviews"), a filter row of four dropdown-style buttons (Stars, Skill, Budget, Topic) each opening a list of 44 px options by tap, and a scrolling list of review cards (stars, sentence, writer line, date, Show me). Show me uses the existing selection hub: `WorldSelectionHub.Select(kind, id)` and `CameraRig.FocusOn` the structure's anchor (a lift's base station, a slope's start). Show me is hidden when the place id no longer resolves. Refresh at most twice a second while open. One top popup at a time still holds because the panel is opened from the Resort menu.

### 6. Saving

Save format + 1: per visitor `DayRatings`, `LastRatedDay` and `VisitTally`; `ResortValueService` rating sum and count; `ReviewFeed`. Older saves: empty lists, zero sums, empty feed. The `[NotSaved]` reflection test is updated for the two rating fields.

## Risks / Trade-offs

- **Reputation balance changes** once ratings flow: with 50+ rated visitors 60 % of the target comes from mood. Mitigation: mood deltas and start values from #60 are tunable; add a play test in tasks comparing a week of reputation before and after.
- **Repetitive texts**: few templates feel robotic. Mitigation: 3–4 variants per topic and polarity, plus count/days placeholders; more can be added without code changes if templates live in a ScriptableObject (`ReviewTemplateSet`).
- **Dependency on #60**: if #60 changes its thought kinds, the topic map must follow. The map is one table with a unit test that every thought kind is either mapped or explicitly ignored.

## Open Questions

- Should the panel also show the average of the last 7 days?
- Should 1-star or 5-star reviews raise a notification?
- Should the Prices topic wait for a price-judgement mood event, or should the writer compare the lift-pass price with the group budget at departure?
