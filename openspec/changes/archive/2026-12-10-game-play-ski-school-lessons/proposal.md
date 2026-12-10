# Proposal

> GitHub issue: [#75 [Game] - Ski school lessons: prices, instructor-led groups and skill progression](https://github.com/hexmasternl/mogul/issues/75)

## Why

The ski garden, the ski school and its 3 to 10 instructors are built and drawn, but they do nothing: the game plan (§8) says "Lessons, prices and wages come later". Beginners never improve, so they stay on green slopes for their whole stay, the ski school earns nothing and costs nothing, and the player has no reason to hire instructors. `docs/visitors.md` §2 and `docs/financial.md` §5–§7 already describe lessons, skill growth, lesson prices and instructor wages; this change makes them play.

## What Changes

- **Lesson types and prices:** three lesson types, Kids' group, Adult group and Private, each with one resort-wide price per lesson day (whole Taler 0–999; defaults Tl 45, 55, 160).
- **Lesson visitors:** at arrival every Beginner and 40 % of Novices get a lesson type (private more often for premium and luxury budgets, kids' group only for children). Others never visit the school.
- **Booking:** while a ski school is built, a lesson visitor walks to the nearest school each morning (after the rental, if they rent) and books today's lesson. A price above their value (Tl 50 / 60 / 180 × group tolerance) is refused for "price" and ends lessons for the stay; no free place is refused for "full" and they ski on their own today.
- **Sessions and groups:** each school runs a morning (10:00–12:30) and an afternoon (13:30–15:30) session. Each instructor teaches one group of up to 8 or one private pupil per session.
- **Routes and visible groups:** the group meets its instructor in the ski garden nearest to the school; by its weakest pupil it stays in the garden (skill below 10), uses the nearest lift and green-slope loop (Beginner from 10) or the nearest green/blue loop (Novice). The instructor figure leads and the pupils follow in single file; afterwards the instructor returns to the garden.
- **Skill progression:** visitors get skill points 0–100 within their level's band; the level follows the points. A finished session adds 4 points (group) or 7 (private), so a Beginner crossing 20 becomes a Novice and starts using blue pistes; crossing 40 ends the wish for lessons.
- **Mood:** a finished lesson raises mood with the thought "Learned a lot at ski school."; a refused booking lowers it (through the mood events of `game-play-visitor-inspect`).
- **Money:** lesson income is its own income category (today, this season, per school). Instructor wages of Tl 190 per instructor per day are booked at each day change in the season (1 November – 30 April) as wages of their school and included in its shown running cost.
- **Ski school details:** instructors with Hire instructor / Dismiss (3–10, Dismiss confirms), the three lesson prices (− / field / +), today's sessions and pupils, refusals by reason, and lesson income today and this season.
- **Warnings:** "Visitors find ski lessons too expensive" and "The ski school is fully booked: hire more instructors", each with Show me.
- **Saving:** prices, skill points, lesson types, today's sessions and groups, refusals and lesson income are saved; the save format goes up one version and older saves load with defaults.

Out of scope: instructor quality and training, snowboard-specific lessons, courses booked in advance, club and school groups, returning visitors, the resort-wide pricing panel with market band, child visitors themselves.

## Capabilities

### New Capabilities

- `ski-school-lessons`: lesson types and prices, who wants lessons, booking with price and capacity checks, the two daily sessions, group forming, the garden / green / blue routes and the instructor-led group movement, lesson income, refusal warnings and saving.
- `visitor-skill-progression`: skill points behind the skill level, their start values, gaining points from lessons, level-ups and saving.

### Modified Capabilities

- `ski-school-instructors`: instructors leave their standing spot to lead lessons and return afterwards; instructors earn a daily wage in the season.
- `structure-details`: the ski school details panel with instructors, Hire / Dismiss, lesson prices and today's lesson figures.

## Impact

- **Code (simulation):** `Mogul.Simulation.Visitors`: `Visitor` gets `SkillPoints`, `LessonType`, `LessonsRefused` and today's lesson; the generator draws them; a new `VisitorSystem.Lessons.cs` partial handles booking, sessions, group movement and progression, alongside `VisitorSystem.Retail.cs`. `VisitorIncome` / `IncomeCategories` get a Ski school category. `Mogul.Simulation.Services.SkiSchool` gets `LessonPrices`, `LessonSession` and per-school day figures, and instructor wages through the existing `IWageSink` pattern. `ResortNetwork` gets a query for the nearest green or green/blue loop from a garden.
- **Code (presentation/UI):** `SkiInstructorPresenter` moves instructor figures along the group's route; pupils are drawn by the existing visitor rendering. New `SkiSchoolDetailsContent` in `Mogul.UI.Details`, following `GarageDetailsContent` and `RetailDetailsContent`.
- **Saving:** a lessons snapshot in `SaveSnapshot`, skill points and lesson type in the visitor snapshot, and the next free `SaveFormat.Current` with a migration.
- **Tests:** edit-mode tests for booking, refusals, capacity, routes, progression, wages, income and the save round trip; UI tests for the details panel.
- **Docs:** `docs/game-plan.md` §8, `docs/visitors.md` §2 and `docs/financial.md` §5–§6 describe lessons as built.
- **Related:** `game-play-finance-panel` (#46) tags lesson income as Ski school and wages as Wages, whichever lands second; `game-play-visitor-inspect` adds the mood and thoughts the lesson events feed; #53 (staff panel) may later move instructor hiring into a staff panel. Other open changes also bump the save format; whichever lands second takes the next free version.

## Assumptions & open questions

- **Assumption:** prices are resort-wide per lesson type, like the rental price, not per school.
- **Assumption:** lessons are paid per lesson day when booking each morning; a "price" refusal ends lessons for the stay, a "full" refusal only for that day.
- **Assumption:** defaults Tl 45 / 55 / 160, values Tl 50 / 60 / 180 × tolerance, 4 / 7 skill points per session and 40 % of Novices wanting lessons are starting values, kept in tuning.
- **Assumption:** skill points are drawn uniformly within the level's band at arrival, as `docs/visitors.md` §2 describes.
- **Assumption:** a visitor takes at most one session a day; morning places are filled first.
- **Assumption:** the kids' group price exists now, but only children book it; there are no child visitors yet, so it earns nothing until they are added.
- **Assumption:** "pupils rate the resort higher and come back" is covered by the mood raise; coming back waits for returning visitors.
- **Assumption:** instructor wages are seasonal (financial.md §5): paid only on days from 1 November to 30 April.
- **Open question:** should a school keep one instructor in the garden at all times, or can all of them be out on the slopes?
- **Open question:** should skiing on your own also raise skill slowly?
- **Open question:** should pupils from one visitor group be kept together in one lesson group?
