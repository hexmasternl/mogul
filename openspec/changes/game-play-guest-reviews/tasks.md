# Tasks

Before starting, check that `game-play-visitor-inspect` (#60) has landed on `development`: this change uses its mood, thoughts, names and budget.

## 1. Ratings

- [x] 1.1 Add the `EndDay` hook with `DayRatings` and `LastRatedDay` per visitor, called from the evening path, early leave and stay end, and record each rating in `ResortValueService.RecordDayRating` (design §1). Verify with edit-mode tests: a day visitor going home with mood 72 gets one rating 72; early leave at 18 then the evening sweep gives one rating; a three-day stay with 80, 60, 40 gives visit rating 60; the night after 60 ratings averaging 80 with value 50 uses target 68.
- [x] 1.2 Add `VisitTally` and the thought kind → topic map, fed by the mood-change path, and `RemovePlace` on demolition (design §2). Verify with edit-mode tests: waits −8 and −6 at Dorfbahn and −3 at Bergbahn give −17, 3 moments, Dorfbahn; demolishing Dorfbahn keeps the sums and clears the place; every #60 thought kind is mapped or listed as ignored.

## 2. Reviews

- [x] 2.1 Add `ReviewTemplates` (per topic and polarity, neutral per star band, placeholders) as a designer asset with code defaults (design §3). Verify with edit-mode tests: every topic and polarity has at least 3 templates; every template's placeholders resolve.
- [x] 2.2 Add `ReviewWriter` (writer choice, stars, lead topic, template, place text) and `ReviewFeed` (ring of 200, `Changed`), called at a group's final departure (design §3, §4). Verify with edit-mode tests: a departing group of 3 writes one review; a stay group mid-stay writes none; rating 34 gives 2 stars and 86 gives 5; a queue-heavy writer names the Dorfbahn; an empty tally gives a neutral sentence; the 201st review drops the oldest; the same seed gives the same writer and text.

## 3. Saving

- [x] 3.1 Save and load day ratings, `LastRatedDay`, tallies, the rating sum and count in `ResortValueService`, and the feed; bump `SaveFormat.Current` to the next free version; older saves load empty (design §6). Verify with tests: a round trip keeps 57 reviews in order and a mid-stay guest's ratings and tally; a mid-day save gives the same reputation after the night; the `[NotSaved]` reflection test passes; same-command runs at normal and fastest speed write the same reviews.

## 4. Panel

- [x] 4.1 Add the Resort menu entry **Guest reviews** and its left-anchored panel: average and count, newest-first list, empty text, Close / tap outside / Escape, refresh at most twice a second (design §5). Verify with edit-mode UI tests: opening shows the newest review first; a review written while open appears on top and updates the average; the empty state text shows; every control is at least 44×44 px; one top popup at a time still holds.
- [x] 4.2 Add the Stars, Skill, Budget and Topic filters, the no-match text with Clear filters, and the average that follows the filter (design §5). Verify with edit-mode UI tests: 12 of 80 one-star reviews list 12 with average 1.0; Beginner + Lifts & queues combine; no match shows Clear filters, which restores all.
- [x] 4.3 Add Show me on review cards (camera focus and selection; hidden for removed places) (design §5). Verify with edit-mode UI tests: Show me on a Dorfbahn review moves the focus to its base station and opens its details panel; a demolished lift's review keeps its text and has no Show me. Check the panel at 1280×720 and 1440×1080 at the largest UI scale for overlap with the HUD.
  - Checked by the PlayMode test `At1280x720And1440x1080_AtTheLargestScale_ThePanelStaysClearOfTheHud` (UI scale 130 %, 30 reviews): no overlap with the top HUD row, bottom bar, build row, camera strip or debug stack; the frame is 440 × 627 at 1280×720 (list viewport 384 high) and 441 × 739 at 1440×1080 (viewport 497 high), in panel units. No demolish action exists yet, so the "demolished lift" case uses a review whose lift id no longer resolves in the visitor network (the same check).

## 5. Docs and balance

- [x] 5.1 Update `docs/visitors.md` §8 and §11 (day ratings, reviews, Guest reviews panel) and `docs/resort-value.md` §6 (day ratings now come from visitors).
- [x] 5.2 Play-test a week in a small resort with long queues and one without, and record the reputation trajectories in the PR; adjust tuning only if reputation swings more than 10 points in one night.
  - Automated as the edit-mode test `ReputationWeekPlayTests` (category PlayTest, about 30 s): the rich test world's T-bar with its two slopes, a small hotel and a parking lot, open from 12 Jan 2027 07:00 at reputation 20, with the generator's own arrivals (about 150 day visitors a day). **Long queues:** 30 stay groups of 4 (2 to 5 nights) on the T-bar slowed to 1.2 m/s, 56 to 102 guests queueing at noon. **No queues:** 5 groups of 4 on the T-bar at full speed, nobody queueing at noon. Reputation after each night, 12 to 18 Jan (day ratings n / mean):
    - Long queues: 20.47, 20.94, 21.37, 21.77, 22.15, 22.44, 22.72 (+0.47 at most per night; 270 / 57.1 on the first day, 150 / 52.7 on the last; 200 reviews, 3.5 stars on average).
    - No queues: 20.66, 21.28, 21.89, 22.47, 23.04, 23.31, 23.56 (+0.66 at most per night; 170 / 54.8 on the first day, 150 / 52.8 on the last; 200 reviews, 3.5 stars on average).
    - The largest change in one night is +0.66 points, far under 10, so no tuning was changed. Finding for a later change: a guest waiting in a lift queue loses mood only on boarding (the LongWait thought), so guests who queue for most of the day hardly lower their day rating (only 1 LongWait thought in the whole crowded week), and the crowded resort's day ratings are not lower than the quiet one's. Day visitors in this test world mostly give up at the lift pass queue (about 70 PassQueueGaveUp thoughts a day), which caps both trajectories. The resort value of the crowded resort stays at 0 to 3.7 against 22.5 for the quiet one, so the queue effect currently reaches reputation through the value, not the ratings.
