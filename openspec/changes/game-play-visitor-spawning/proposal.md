# Proposal

> GitHub issue: [#24 Visitor spawning: stay guests and day visitors arrive, ski, pay and go home](https://github.com/hexmasternl/mogul/issues/24)

## Why

The resort has lifts, accommodation and (soon) slopes, but nobody comes. MVP item 5 (game plan §15, "basic skier simulation: arrive, ride, ski down, leave") and the money loop of §10 (lift-pass and accommodation income) both need visitors who arrive, use what the player built, pay for it and leave. The visitor characters (`assets-visitor-characters`), the clock (`game-hud-time-of-day`), reputation (`game-resort-value`) and prices (`game-play-economy`) are all proposed, so the simulation that ties them together can now be specified. Issue #24 describes the day the player wants to watch: guests step out of their hotel in the morning, find the nearest lift, ski, come back at four, go for a drink in the evening, and pay for their stay and their passes.

## What Changes

- **Stay guests** arrive at the resort's apartments and hotels while there are free beds:
  - They appear inside their accommodation. They arrive spread between 10:00 and 20:00, and those who arrive after 16:00 do not go out that day.
  - Each stay lasts a random 3 to 14 days. A higher reputation brings more guests and longer stays; a low one brings fewer guests and shorter stays.
  - On arrival they pay the player-set nightly price for every night, and buy lift passes that cover every day of the stay. The 1, 3, 5 and 7-day passes of `game-play-economy` are combined, so a stay longer than 7 days buys more than one pass.
- **Accommodation prices:** the player sets a nightly price per guest for each apartment and hotel in its details panel. Guests compare it with what they think the place is worth (its stars and the resort's reputation). When it is too high, they stay away, and after repeated refusals at the same accommodation the player gets a Warning with **Show me**.
- **Day visitors** come only when the resort has a **parking lot**:
  - A new buildable parking lot in the valley, offered in the Services build row.
  - Day visitors arrive between 08:00 and 10:00 and leave between 16:00 and 18:00. The parking capacity caps their number, and reputation scales it.
  - Each one buys a 1-day pass.
- **Going out:**
  - Visitors only go out to ski or board when the resort has at least one lift whose end station connects to a slope, and one slope that ends at a lift.
  - Without that, stay guests stay in and no day visitors come.
- **Moving through the resort:**
  - Visitors walk from their accommodation or parking lot to the nearest lift or slope start, queue, ride, and ski down to the next lift.
  - They only use lifts and slopes that suit their skill.
- **Going home:**
  - From 16:00, visitors stop taking lifts, ski down to the end zone nearest their accommodation or parking lot, step out of their skis or board, and walk back.
  - In the evening, stay guests visit open bars, restaurants and dancings for a while, and then go back to their accommodation.
- **Stuck visitors:**
  - A visitor who cannot find a way on or home becomes stuck.
  - The player gets one Urgent notification per place, with the number of visitors stuck there and a **Show me** button that moves the camera to that spot.
- **Show me on notifications:** notifications can carry a world location. When they do, the open drawer shows a **Show me** button that moves the camera to that location.
- **Saving:** visitors, their state and position, stays, accommodation prices, refusal counts and parking lots are saved with the game.

Out of scope (see design.md):
- Bookings made weeks in advance.
- Weather and conditions effects on arrivals.
- Hunger, energy and mood, beyond what reputation already reads.
- Spending in bars and restaurants.
- Ski school and ski patrol rescues.
- Pass refusals and the price monitor.
- The simple off-screen simulation for large crowds.
- Car models on the parking lot.

## Capabilities

### New Capabilities

- `visitor-arrivals`: how many stay guests and day visitors come and when, where they appear, stay length, the reputation effect, determinism, and saving of visitors.
- `visitor-day-routine`: the going-out rule (a lift and slope loop must exist), the 16:00 cut-off, heading home, evening visits to bars, restaurants and dancings, and departure.
- `visitor-movement`: walking to the nearest lift or slope, queueing, riding, skiing down, the skill rule for lifts and slopes, getting stuck, and the stuck notification.
- `accommodation-pricing`: the player-set nightly price per accommodation, how guests accept or refuse it, payment for the stay, and the refusal warning.
- `lift-pass-sales`: which passes day visitors and stay guests buy and how the payment is booked.
- `parking-lots`: the buildable parking lot, its placement, its capacity and its role as the day visitors' arrival point.

### Modified Capabilities

- `player-notifications`: notifications can carry a world location and then offer a **Show me** button that moves the camera there. This adds a requirement; the existing ones are unchanged.

## Impact

- **Depends on** these changes; apply this change after them:
  - The slope-drawing change from issue #23, for slopes, start zones and end zones.
  - `game-hud-time-of-day`, for the clock, the date and weekdays.
  - `game-resort-value`, for reputation and its factor of 0.3 to 1.5.
  - `game-play-economy`, for the pass types and prices and for booking income.
  - `game-play-structure-details`, for the accommodation details panel, stars and nightly value.
  - `assets-visitor-characters`, for drawing visitors.
  - `game-play-build-service-buildings`, for the Services build row.
  - `assets-restaurants-and-bars`, for the evening venues. Without them, evenings are spent in the accommodation.
- **Code:**
  - `Mogul.Simulation` gains a `Visitors` area: the generator, visitor records, the agent state machine, the route rules and stuck detection. It also gains a resort network built from lifts and slopes, accommodation pricing and refusal counters, pass sales, and a parking lot registry, plus save snapshot entries.
  - `Mogul.Presentation` feeds visitor positions to `VisitorRenderer` and adds the parking lot view and preview.
  - `Mogul.UI` gains the price row in the accommodation panel, the parking lot entry in the Services build row and the Show me button in the notification drawer.
- **Docs:** `docs/visitors.md` §5–§7 and §12 are updated to the arrival rules chosen here (stay length 3–14 days, same-day arrival, parking lots).
- **Tests:** edit-mode tests for every rule; play-mode tests for Show me, the price row and the parking lot tool at 44×44 px targets; a performance check with 500 visitors.

## Assumptions & open questions

- **Assumption:** stay length is drawn from 3 to 14 days, so it replaces the stay-type table in `visitors.md` §5. Higher reputation moves the draw towards longer stays.
- **Assumption:** stay guests arrive on the day they book; advance bookings come later. Arrival times are spread between 10:00 and 20:00.
- **Assumption:** a stay of N days means N nights paid and N days of lift passes. The pass combination is the cheapest set of 1, 3, 5 and 7-day passes whose days add up to exactly N, with the fewest passes on a tie.
- **Assumption:** guests accept the nightly price when it is no more than the accommodation's nightly value (from its stars) × the reputation factor × a personal tolerance between 0.85 and 1.25. A refusal means that guest does not come.
- **Assumption:** "multiple times" means 3 refusals at the same accommodation within 7 game days. Then one Warning with Show me is raised. It is raised again only after the price changes or 7 days have passed.
- **Assumption:** the new nightly price defaults to the accommodation's nightly value, so a fresh building is accepted by most guests.
- **Assumption:** the parking lot is a flat, marked valley area (40 m × 25 m, 60 cars, about 2.5 visitors per car) placed through the Services build tool. Day visitors appear at it on foot, and no cars are drawn yet.
- **Assumption:** lifts stop taking new riders at 16:00 for this change. Visitors in a queue or on a lift at 16:00 finish their ride, and lift hours that follow daylight come later.
- **Assumption:** visitors use the slope-difficulty colours from #23. A visitor never takes a lift whose top has no way down at their level, nor a slope above their level.
- **Assumption:** season phase demand from `seasons.md` §6 applies, with the opening day fixed at the first Saturday of December until the player can choose it. So a new game has no visitors in November. A development-build command spawns visitors at any date for testing.
- **Assumption:** a stuck visitor who is still stuck at 18:00 is moved back to their accommodation or parking lot, and is counted in the day's stuck count. There is no ski patrol yet.
- **Assumption:** visitors always buy their passes at the set price; pass refusals belong to the price monitor work.
- **Open question:** should stay guests also pay for evening food and drink now, or wait for food prices?
- **Open question:** should the parking lot come in several sizes, and should cars be drawn?
- **Open question:** should the stuck notification also suggest fixes ("Draw a slope from here to …"), as `simulator.md` §10 describes?
- **Open question:** should the going-out rule check reachability from each accommodation, or is one lift-and-slope loop anywhere in the resort enough? This proposal uses the issue's resort-wide rule.
