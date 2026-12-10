# Tasks

## 1. Skill points

- [x] 1.1 Add `SkillPoints` to `Visitor` and `VisitorSkills.LevelOf(points)`; draw points uniformly within the drawn level's band in the generator and keep `Skill` in step with the points (design §1). Verify with edit-mode tests for "Arrival" and "Unchanged mix" in `visitor-skill-progression`.

## 2. Lesson types, prices and booking

- [x] 2.1 Add `LessonType`, `LessonPrices` (defaults 45 / 55 / 160, clamped 0–999) and the lesson values and shares in `VisitorTuning`; draw a lesson type at arrival (design §2). Verify with edit-mode tests for "New game", "Limits", "Intermediate visitor" and "Luxury beginners".
- [x] 2.2 Add `VisitorSystem.Lessons.cs`: the morning walk to the nearest ski school after the rental step, the price check and the "price" refusal for the stay (design §3). Verify with edit-mode tests for "Morning booking", "No school", "Late start", "Fair price" and "Too expensive".
- [x] 2.3 Add `LessonSession` and `LessonGroup` per school and slot, place bookings morning first, fill groups before opening new ones, refuse "full", and book the payment as ski school income of the school (design §3, §4). Verify with edit-mode tests for "Groups fill first", "Fully booked", "Hiring raises capacity" and "Group lesson paid".

## 3. Sessions on the snow

- [x] 3.1 Add `ResortNetwork.NearestLessonLoop` and the route choice from the weakest pupil (design §4). Verify with edit-mode tests for "First-day beginners", "Green loop" and "No easy loop".
- [x] 3.2 Add the `InLesson` state with the garden phase and the leader-and-followers slope phase, including queueing and riding together and finishing the run at the end time (design §4). Verify with edit-mode tests for "Following the leader" and "Session ends", and that a step with 10 groups allocates nothing.
- [x] 3.3 Award 4 / 7 skill points at session end, update the level, stop booking at 40 points, and raise the lesson mood events and thought (design §5). Verify with edit-mode tests for "Group lesson", "Private lesson", "Beginner becomes Novice" and "Lesson finished" (the last one once `game-play-visitor-inspect` has landed).

## 4. Instructors and money

- [ ] 4.1 Expose busy instructors and their positions (`LessonsView`) and make `SkiInstructorPresenter` draw teaching instructors at their group's head and free ones at their standing spots (design §6). Verify with an edit-mode test for "Teaching" and a play-mode check that figures return after a session.
- [x] 4.2 Pay instructor wages of Tl 190 per instructor per season day at the day change through `IWageSink` with the school as structure, and include them in the school's running cost per hour (design §6). Verify with edit-mode tests for "Season day" and "Off-season".
- [x] 4.3 Add the Ski school income category to `VisitorIncome` and `IncomeCategories`, today, season and per school; tag it Ski school (and wages Wages) when `game-play-finance-panel` has landed (design §7). Verify with an edit-mode test for "Two schools".
- [x] 4.4 Add the "price" and "full" refusal counters and the two Warnings with Show me (design §7). Verify with edit-mode tests for "Fully booked" in the warnings requirement and for the price warning.

## 5. Ski school details

- [ ] 5.1 Add `SkiSchoolDetailsContent` with instructors, Hire instructor / Dismiss with confirm, the wage, the three prices with − / field / +, today's sessions, pupils, refusals and income (design §8), registered for ski schools in the details panel. Verify with edit-mode UI tests for "Hiring raises capacity and cost", "Price by touch" and "Dismiss at minimum", and check targets of at least 44 × 44 reference pixels at the largest UI scale.

## 6. Saving and docs

- [ ] 6.1 Add `LessonsSnapshot` and the visitor fields to `SaveSnapshot`, take the next free `SaveFormat.Current` and add a migration for older saves (design §9). Verify with edit-mode tests for "Save mid-lesson" and "Older save", and that the not-saved reflection test passes.
- [ ] 6.2 Update `docs/game-plan.md` §8, `docs/visitors.md` §2 and `docs/financial.md` §5–§6 to describe lessons, prices, wages and skill progression as built.
