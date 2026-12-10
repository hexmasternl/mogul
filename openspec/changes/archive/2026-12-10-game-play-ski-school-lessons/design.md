# Design

## Context

See proposal.md (Why). What is on `development` today:

- **Ski school:** `SkiGardenRegistry` and `SkiSchoolRegistry` (`Mogul.Simulation.Services.SkiSchool`) keep built gardens and schools; `BuiltSkiSchool.Instructors` is 3–10, changed by `InstructorCommands` through `GameSession.ChangeInstructors` (event `InstructorsChanged`). `SkiInstructorPresenter` draws one standing figure per instructor in the garden nearest to its school. There is no ski school details content, no wage and no income.
- **Visitors:** `Visitor.Skill` is a `VisitorSkill` level drawn at arrival from the shares 10/20/40/22/8 % and never changes. Route choice uses `VisitorSkills.CanSki` / `Enjoys` and `ResortNetwork.LiftAllowed` / `CanGetDown`. The ski garden is not part of `ResortNetwork`.
- **Rental pattern:** `VisitorSystem.Retail.cs` sends rental visitors to the nearest rental before their first lift, serves a line, checks a resort-wide price against `Tl 30 × Tolerance`, books income into `VisitorIncome` (exposed through `IncomeCategories`), counts refusals and raises a Warning. `RetailDetailsContent` shows the price with − / field / +.
- **Wages:** `MaintenanceSystem` pays mechanics Tl 230 per day through `IWageSink` / `LedgerWageSink` at day changes, and the garage details include the wages in its running cost.
- **Saving:** `SaveSnapshot`, `SaveFormat.Current` and `Migrations`; a reflection test fails on running state that is neither saved nor `[NotSaved]`.

**Goals:** lessons that earn money and cost wages, visible instructor-led groups, and skill growth that changes which pistes visitors use, all deterministic and saved.

**Non-Goals:** instructor quality, advance bookings, club groups, returning visitors, a pricing panel.

## Decisions

### 1. Skill points behind the level

`Visitor` gets `byte SkillPoints` (0–100). `Skill` becomes derived: `VisitorSkills.LevelOf(points)` with bands 0–19, 20–39, 40–64, 65–84, 85–100. The generator keeps drawing the level from the existing shares, then draws the points uniformly in that level's band from the visitor's seeded generator, so the level mix is unchanged. `Skill` stays a field (updated whenever points change) so the hot routing code reads it without a lookup.

*Alternative:* replace the enum by points everywhere. Rejected: the routing code reads levels in many places and gains nothing.

### 2. Lesson types and prices

`enum LessonType { None, KidsGroup, AdultGroup, Private }` on `Visitor`, drawn at arrival: Beginners always, Novices with 40 %; among them Private with 5 % (economy), 15 % (standard), 40 % (premium, luxury), else a group lesson: KidsGroup when the visitor is a child (no child visitors exist yet, so always AdultGroup today). `LessonPrices` holds one whole-Taler price per type (0–999, defaults 45 / 55 / 160) on the session, like the rental price. Values: Tl 50 / 60 / 180 × group `Tolerance`, in `VisitorTuning`.

### 3. Booking at the school

In the morning routine, after the rental step, a visitor with a lesson type, no "price" refusal this stay, level Beginner or Novice and no lesson booked today walks to the nearest ski school (walking distance, like rentals). On arrival (booking is instant, no line):

1. Price above value → refusal "price", `LessonsRefused = true` for the stay, mood event, walk to a lift.
2. Else find a place: morning session first, then afternoon (only when it is before 13:30). A group lesson joins the first group of its type with fewer than 8 pupils, or opens a new group with a free instructor; a private lesson needs a free instructor. No place → refusal "full" for today, walk to a lift.
3. Else pay the price (income category Ski school, with the school), and wait at the school until the session's meeting time, then walk to the garden.

Visitors who arrive after 13:30 don't go to the school that day. Without a ski school, nothing changes.

### 4. Sessions, groups and routes

A `LessonSession` per school per day per slot (morning 10:00–12:30, afternoon 13:30–15:30) holds its groups; a `LessonGroup` has the instructor index, the type, the pupil ids and a route. At session start the group's route is chosen from its weakest pupil:

- skill below 10 → garden only;
- Beginner from 10 → the nearest loop (from the garden's entrance, walking distance) of a lift whose exit has an all-green way down and that green way down;
- Novice → the nearest loop with green or blue slopes;
- no such loop → garden only.

`ResortNetwork.NearestLessonLoop(position, hardestColour)` finds it once per group and caches it for the session.

**Garden phase:** pupils and instructor move in a slow figure inside the garden (conveyor up, ski down) using positions in the garden's local frame; they are drawn as skiing but are in a new `VisitorState.InLesson`, so the agent step skips their normal decisions.

**Slope phase:** the instructor is a leader agent on the network edges at the slowest pupil's ski speed; pupils follow on the same edge, each a fixed spacing (4 m) behind the one before, and ride the lift together (they board consecutive carriers or join the queue together). Queue time counts against the session; at session end the group finishes the run it is on, the instructor walks back to the garden and the pupils go on with their own day.

### 5. Progression and mood

When a pupil's session ends, they gain 4 points (groups) or 7 (private), up to 100, and `Skill` is updated. Their routing uses the new level from the next decision. At 40 points or more the lesson type is kept but no further lessons are booked. Mood events (`LessonFinished` raise, `LessonRefused` lower) go through the mood system of `game-play-visitor-inspect`; if that change has not landed, these calls are added when it does.

### 6. Instructors and wages

Instructor figures are owned by `SkiInstructorPresenter`. It reads a per-school list of busy instructors with their positions from the simulation (`LessonsView`), and draws busy instructors at that position instead of their standing spot; free ones keep standing in the garden. Wages: a `SkiSchoolWages` day handler pays `Tl 190 × instructors` per school at each day change for the day that ended when that day lies in the season (1 November – 30 April), through `IWageSink` with the school as structure. The ski school's shown running cost includes `190 × instructors / 24` per hour, like the garage.

### 7. Income, figures and warnings

`VisitorIncome` gets `SkiSchoolToday`, `SkiSchoolSeason` and per-school figures; `IncomeCategories` adds "Ski school". Per school and day the simulation keeps sessions run, pupils, refusals by reason and income. Warnings follow the rental rule: 25 or more "price" refusals in 5 game days that are at least 35 % of bookings tried → "Visitors find ski lessons too expensive"; 25 or more "full" refusals in 5 game days → "The ski school is fully booked: hire more instructors" with Show me on the school with the most refusals. Each is raised again only after the price or instructor count changes, or after 5 more game days.

### 8. Ski school details

`SkiSchoolDetailsContent` (`Mogul.UI.Details`) shows: instructors N of 10 with Hire instructor (disabled at 10) and Dismiss (disabled at 3, with a confirm step), wage per instructor per day; the three lesson prices with − / field / + (step Tl 5, clamped 0–999) and the note that prices apply to every ski school; today's sessions (busy instructors per session), pupils, refusals (price / full); lesson income today and this season. All targets at least 44 × 44 reference pixels.

### 9. Saving

`LessonsSnapshot`: prices, sessions of today with groups, pupils, route and progress, refusal counters for the warnings, per-school day figures; visitor snapshot adds `SkillPoints`, `LessonType`, `LessonsRefused`, `LessonToday`. A migration gives older saves default prices, no sessions, and skill points at the middle of each visitor's level band, with lesson types drawn from the visitor id seed.

## Risks / Trade-offs

- **Group movement on the network** is new: a leader and followers on one edge. Mitigation: followers derive their position from the leader's (offset along the edge) instead of running their own decisions, which also keeps it cheap.
- **Queues:** a group of 9 in a queue can block a lift for a while. Accepted; it is realistic.
- **Save format:** other open changes bump it too; whichever lands second takes the next version.
- **Depends on mood** (`game-play-visitor-inspect`): if it lands later, the mood scenarios are added then.
