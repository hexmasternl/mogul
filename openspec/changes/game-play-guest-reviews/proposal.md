# Proposal

> GitHub issue: [#79 [Game] - Guest reviews feed: departing visitors rate their stay](https://github.com/hexmasternl/mogul/issues/79)

## Why

The resort value panel gives reasons and `game-play-visitor-inspect` (#60) lets the player read one visitor's thoughts, but there is no resort-wide voice of the guests that sums up whole visits. Game plan §9 and `docs/visitors.md` §8 say mood becomes a day rating, a visit becomes a visit rating, and those ratings drive reputation. The reputation update in code already accepts day ratings (`ResortValueService.RecordDayRating`), but nothing feeds it. Short guest reviews (stars and a sentence) close that loop and tell the player in plain words what guests liked and disliked.

## What Changes

- **Day and visit ratings (new):** a visitor's mood at the end of each of their days (going to their accommodation or home in the evening, or leaving early) becomes a day rating (0–100). Every day rating is recorded for that night's reputation update. When the visit ends, the mean of the visitor's day ratings is the visit rating.
- **Visit tally (new):** during the visit each visitor keeps, per topic (Lifts & queues, Pistes, Snow, Food & drink, Lodging, Prices, Services), the summed positive and negative mood change from their thoughts, the number of such moments, and the place with the strongest effect. Mood events from #60 are mapped to topics; later mood sources add to the same tally.
- **Guest reviews (new):** when a group leaves the resort for good, one member (chosen deterministically) writes a review: name, skill level, budget, stay or day visitor, number of days, stars (visit rating with the resort-value star bands), a templated sentence built from the strongest negative and positive topic naming its place, and the game date.
- **Guest reviews panel (new):** a Resort menu entry **Guest reviews** opens a left-anchored panel with the average stars and count for the current filter, filters by stars, skill level, budget and topic, the reviews newest first, and **Show me** for reviews that name a lift, slope or building (camera moves there and selects it).
- **Bounded and saved:** the feed keeps the latest 200 reviews; reviews, day ratings recorded since the last night, and per-visitor tallies and day ratings are saved. The save format goes up one version; older saves load with an empty feed and empty tallies.

Out of scope: notifications for reviews; replies; reviews on the map; reviews written mid-stay; charts of ratings over time (#78); new mood sources for prices, snow and services (their topics fill in as other changes add events).

## Capabilities

### New Capabilities

- `visitor-ratings`: day ratings from end-of-day mood, the visit rating, and the per-topic visit tally, with determinism and saving.
- `guest-reviews`: writing one review per departing group, its stars and sentence, the bounded feed, the Guest reviews panel with filters, average and Show me.

### Modified Capabilities

- `resort-reputation`: the nightly update now receives the day ratings of real visitors instead of none.

## Impact

- **Depends on:** `game-play-visitor-inspect` (#60): visitor mood, thoughts (kind and place), group budget, visitor names and the Resort menu panel pattern. This change is applied after it.
- **Code:** `Mogul.Simulation.Visitors` (end-of-day hook in `SendHome`/`Homeward`/early leave, `VisitorRatings`, `VisitTally`, thought-kind → topic map), `Mogul.Simulation.Economy.ResortValue` (calls to `RecordDayRating`; the `[NotSaved]` rating sums become saved), new `Mogul.Simulation.Visitors.Reviews` (`ReviewWriter`, `ReviewTemplates`, `ReviewFeed`), `Mogul.UI.Game` (Guest reviews panel, Resort menu entry), selection and camera for Show me, saving (`SaveFormat.Current` + 1).
- **Docs:** `docs/visitors.md` §8 and §11 (reviews and day ratings exist), `docs/resort-value.md` §6 (day ratings now come from visitors).
- **Balance:** with ratings present the reputation target weight w_r reaches 0.6 at 50 rated visitors a night, so reputation will move differently than in today's builds; tuning may follow.
- **Performance:** reviews are written at most once per departing group; the panel filters at most 200 entries.

## Assumptions & open questions

- **Assumption:** applied after `game-play-visitor-inspect` (#60), which supplies mood, thoughts, names and budget.
- **Assumption:** one review per departing group, not per visitor, so the feed stays readable; every visitor still gives day ratings to reputation.
- **Assumption:** "reviews feed reputation" means the day ratings behind the stars feed the existing reputation update (`docs/resort-value.md` §6); reviews are not a second reputation input. This answers #60's open question on whether end-of-day mood becomes a day rating.
- **Assumption:** stars use the resort-value bands (below 20 → 1, 20–39 → 2, 40–59 → 3, 60–79 → 4, 80+ → 5).
- **Assumption:** the feed keeps 200 reviews; the average is over the reviews in the feed that match the filter.
- **Assumption:** the panel is named "Guest reviews" and is a Resort menu entry next to What visitors say.
- **Open:** should the panel also show the average of the last 7 days?
- **Open:** should 1-star or 5-star reviews raise a notification?
- **Open:** should the Prices topic wait for a price-judgement mood event, or should the writer compare the lift-pass price with the group's budget at departure?
