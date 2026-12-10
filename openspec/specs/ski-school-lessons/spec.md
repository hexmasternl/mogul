# ski-school-lessons Specification

## Purpose

TBD - created by archiving change game-play-ski-school-lessons. Update Purpose after archive.

## Requirements

### Requirement: Lesson types and prices

The resort SHALL have three lesson types, Kids' group, Adult group and Private, each with one price per lesson day in whole Taler from 0 to 999 that applies to every ski school. A new game MUST start at Tl 45 for Kids' group, Tl 55 for Adult group and Tl 160 for Private. A price change MUST apply to the next booking.

#### Scenario: New game
- **WHEN** a new game starts
- **THEN** the lesson prices are Tl 45 for Kids' group, Tl 55 for Adult group and Tl 160 for Private

#### Scenario: Limits
- **WHEN** the player types 1500 into the Private price field
- **THEN** the Private price is limited to Tl 999

### Requirement: Who wants lessons

At arrival, every Beginner visitor and 40 % of Novice visitors SHALL get a lesson type; all other visitors MUST get none. Among lesson visitors the share of Private MUST be 5 % for economy budgets, 15 % for standard and 40 % for premium and luxury; the others get Kids' group when they are a child and Adult group otherwise. The draw MUST be deterministic for the same seed.

#### Scenario: Intermediate visitor
- **WHEN** an Intermediate visitor arrives
- **THEN** they have no lesson type and never walk to a ski school

#### Scenario: Luxury beginners
- **WHEN** 1,000 Beginner adults with a luxury budget arrive
- **THEN** about 400 have Private and the rest Adult group

### Requirement: Lesson visitors book at the nearest school

While at least one ski school is built, a visitor with a lesson type, a skill below 40, no lesson booked today and no price refusal this stay SHALL, when going out before 13:30, walk to the nearest ski school by walking distance (after collecting rental gear, if they rent) and book today's lesson there. While no ski school is built, lesson visitors MUST go to the lifts as before.

#### Scenario: Morning booking
- **GIVEN** a resort with a ski garden, a ski school and a lift and slope loop, and a Beginner stay guest with Adult group
- **WHEN** the guest goes out at 09:00
- **THEN** they walk to the ski school, book a lesson and later walk to the ski garden for the morning session

#### Scenario: No school
- **GIVEN** a resort with a ski garden but no ski school
- **WHEN** a Beginner visitor goes out
- **THEN** they walk straight to a lift

#### Scenario: Late start
- **WHEN** a Beginner with a lesson type goes out at 14:00
- **THEN** they do not visit the ski school that day

### Requirement: Price check

When booking, a visitor SHALL compare the price of their lesson type with their value: Tl 50 for Kids' group, Tl 60 for Adult group or Tl 180 for Private, × their group's tolerance. If the price is higher they MUST refuse with reason "price", book no lessons for the rest of their stay and go skiing on their own.

#### Scenario: Fair price
- **GIVEN** the Adult group price is Tl 55
- **WHEN** 20 Adult group visitors book
- **THEN** all of them book a lesson

#### Scenario: Too expensive
- **GIVEN** the Adult group price is Tl 120
- **WHEN** 20 Adult group visitors book
- **THEN** every one refuses for "price", no lesson income is booked, they go skiing, and they do not come back to the school on later days of their stay

### Requirement: Sessions and capacity

Each ski school SHALL run two sessions a day, morning from 10:00 to 12:30 and afternoon from 13:30 to 15:30. In each session each instructor MUST teach either one group of up to 8 pupils of one lesson type or one Private pupil. A booking MUST take a place in the morning session first and in the afternoon session only when the morning has no place or has started; a group lesson MUST join an existing group of its type with a free place before a new group is opened. When no place is left, the visitor MUST refuse with reason "full", go skiing on their own today and may book again the next day. A visitor MUST take at most one session a day.

#### Scenario: Groups fill first
- **GIVEN** a school with 3 instructors and one Adult group of 5 in the morning session
- **WHEN** another Adult group visitor books
- **THEN** they join that group, which now has 6 pupils

#### Scenario: Fully booked
- **GIVEN** a school with 3 instructors whose morning and afternoon sessions each have 3 full groups of 8
- **WHEN** another lesson visitor books
- **THEN** they refuse for "full" and walk to a lift

#### Scenario: Hiring raises capacity
- **WHEN** a school goes from 3 to 5 instructors
- **THEN** each of its sessions can hold 5 groups

### Requirement: Payment

A visitor who books SHALL pay the price of their lesson type for that day at once. The amount MUST be added to the balance and booked as ski school income of that school.

#### Scenario: Group lesson paid
- **WHEN** a visitor books an Adult group lesson at Tl 55
- **THEN** the balance rises by Tl 55 and ski school income today shows Tl 55 for that school

### Requirement: Lesson route

At the start of a session, each group SHALL meet its instructor in the ski garden nearest to the school and get a route from its weakest pupil: with skill below 10 the lesson stays in the garden; a Beginner with skill 10 or more uses the nearest lift whose exit has an all-green way down, with that way down; a Novice uses the nearest lift with a green or blue way down, with that way down. When no such lift exists the lesson MUST stay in the garden.

#### Scenario: First-day beginners
- **WHEN** a group whose weakest pupil has skill 4 starts its session
- **THEN** the group stays in the ski garden for the whole session

#### Scenario: Green loop
- **GIVEN** a Button lift with a green slope back to its base near the garden
- **WHEN** a group whose weakest pupil has skill 14 starts its session
- **THEN** the group rides the Button lift and skis the green slope

#### Scenario: No easy loop
- **GIVEN** a resort whose only lift has a red way down
- **WHEN** a group of Beginners with skill 15 starts its session
- **THEN** the group stays in the ski garden

### Requirement: Groups move together

During a session the instructor SHALL lead the group and the pupils MUST follow one behind the other at the pace of the slowest pupil: in the garden going up the conveyor and skiing down, and on a route queueing, riding and skiing together. Pupils in a session MUST NOT make their own route decisions. At the session's end time the group MUST finish the run it is on, after which the pupils continue their own day and the instructor returns to the garden.

#### Scenario: Following the leader
- **WHEN** a group of 6 skis the green slope of its route
- **THEN** the instructor skis first and the 6 pupils follow behind on the same slope

#### Scenario: Session ends
- **WHEN** the morning session ends while the group is halfway down the green slope
- **THEN** the group skis to the end of the slope, the pupils go on by themselves and the instructor goes back to the garden

### Requirement: Lesson effects on mood

When a pupil finishes a session, their mood SHALL rise and they MUST get the thought "Learned a lot at ski school."; a refused booking MUST lower their mood.

#### Scenario: Lesson finished
- **WHEN** a pupil's session ends
- **THEN** their mood is higher than before the session and their thoughts include "Learned a lot at ski school."

### Requirement: Ski school income is its own category

Ski school income SHALL be kept as its own income category, today and this season, per ski school and in total, next to accommodation, lift passes and rental. Today's figures MUST reset at the start of each game day and the season figures at the start of each season.

#### Scenario: Two schools
- **WHEN** one ski school earns Tl 550 and another Tl 160 in one day
- **THEN** ski school income today is Tl 710 in total, Tl 550 and Tl 160 per school

### Requirement: Lesson warnings

When 25 or more lesson visitors refuse for reason "price" within 5 game days and they are at least 35 % of the bookings tried in that time, the player SHALL get one Warning "Visitors find ski lessons too expensive". When 25 or more refuse for reason "full" within 5 game days, the player SHALL get one Warning "The ski school is fully booked: hire more instructors". Each Warning MUST have Show me on the ski school with the most refusals of that reason and is raised again only after a lesson price or instructor count changes, or after 5 more game days.

#### Scenario: Fully booked
- **GIVEN** a school with 3 instructors and many beginners
- **WHEN** the 25th "full" refusal in 5 days happens
- **THEN** one Warning "The ski school is fully booked: hire more instructors" with Show me is raised

### Requirement: Lesson state is saved

A save SHALL contain the lesson prices, every visitor's lesson type, price refusal and lesson booked today, today's sessions with their groups, pupils, routes and progress, the refusals counted for the warnings, and today's and this season's ski school income. Loading and running on MUST give the same lessons, refusals and income as running on without saving. A save from before this change MUST load with default prices, no sessions and no ski school income.

#### Scenario: Save mid-lesson
- **WHEN** the player saves while a group is on its green loop, loads the save and lets the session end
- **THEN** the same pupils finish the session at the same time and gain the same skill as without the save and load
