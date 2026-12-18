## MODIFIED Requirements

### Requirement: Last groomed date

A slope's last groomed date SHALL start as its build date and MUST be set to the night's date (the date at 19:00 on the evening the run started) when its grooming is finished: when the groomer grooming it finishes or, for a slope shared by several groomers, when the last of them finishes its lane. The game time at that moment MUST be kept as the slope's last groomed moment.

#### Scenario: Groomed in the night
- **WHEN** a groomer finishes a slope at 01:30 in the night of 5 to 6 December 2026
- **THEN** the slope's last groomed date is 5 December 2026 and its last groomed moment is 01:30 on 6 December 2026

#### Scenario: Shared slope finished
- **GIVEN** a slope shared by 2 groomers that finish their lanes at 23:10 and 23:40
- **THEN** the slope counts as groomed from 23:40, not before

### Requirement: Night grooming run

At 19:00, after drivers are assigned (`maintenance-mechanics`), the game SHALL plan one grooming run for the groomers that have a driver, for the night up to 08:00. Groomers without a driver MUST stay parked. Every slope with grooming on MUST be a candidate, and only slopes with grooming off MUST be left out on purpose. Candidates MUST be ordered by their last groomed moment, oldest first, then lower slope id. The last groomed moment is the game time the slope's last grooming ended; for a slope never groomed it is the moment the slope was built; when neither is known (older saves) it is 00:00 on its last groomed date. Each candidate MUST go to the driven groomer that can groom it, finishes it earliest and can still get back to its garage by 08:00. When no single groomer fits, the smallest team of able driven groomers that can finish it together, each grooming an equal share of its area and each getting home by 08:00, MUST groom it; team members are taken in order of earliest arrival at the slope's start, then lower garage id, then lower groomer index. Drives are straight over the map at 15 km/h; a groomer starts at its garage at 19:00, or later when its driver rides in from another garage. A candidate that fits no groomer and no team MUST be skipped for the night, and the next candidates MUST still be tried. The run MUST be the same for the same game state, whatever the game speed or frame rate.

#### Scenario: Oldest first
- **GIVEN** one driven standard groomer with time for one slope, slope A last groomed on 1 December and slope B on 3 December
- **WHEN** the night run is planned
- **THEN** slope A is groomed and slope B is not

#### Scenario: Same night, earlier finish goes first
- **GIVEN** slope 2 last groomed at 20:10 and slope 1 at 03:40 in the same night, and one driven groomer with time for one slope
- **WHEN** the next night run is planned
- **THEN** slope 2 is groomed and slope 1 is not

#### Scenario: Never groomed counts from its build
- **GIVEN** slope A never groomed and built on 2 December at 11:00, and slope B last groomed in the night of 2 December at 22:00
- **WHEN** the night run is planned with time for one slope
- **THEN** slope A is groomed

#### Scenario: Everything groomed with enough capacity
- **GIVEN** 6 slopes with grooming on, 1 slope with grooming off, and enough driven groomers to groom all 6 in one night
- **WHEN** the night passes
- **THEN** all 6 slopes are groomed and the slope with grooming off is not

#### Scenario: Small slope fills the gap
- **GIVEN** one driven groomer with 1 hour left, a 2 ha slope groomed longest ago and a 1 ha slope next to it
- **WHEN** the night run is planned
- **THEN** the 2 ha slope is skipped and the 1 ha slope is groomed

#### Scenario: Too big for one groomer
- **GIVEN** a black slope of 24 ha with grooming on and two driven winch groomers at the same garage close to it, no speed effect
- **WHEN** the night run is planned
- **THEN** both groomers groom it together, each 12 ha, and it is groomed by 08:00

#### Scenario: Too big for the whole fleet
- **GIVEN** a slope that even all able driven groomers together cannot finish and get home by 08:00
- **WHEN** the night run is planned
- **THEN** it is skipped and the next candidates are still planned

#### Scenario: Too big for one garage
- **GIVEN** a resort with 1 garage whose 2 groomers can't finish all slopes with grooming on in one night
- **WHEN** several nights pass
- **THEN** each night the slopes groomed longest ago are groomed first, and slopes that miss a night keep ageing

#### Scenario: Not enough drivers
- **GIVEN** 4 groomers and 3 mechanics free at 19:00
- **WHEN** the night run is planned
- **THEN** at most 3 groomers groom slopes and 1 stays parked

#### Scenario: No mechanics
- **GIVEN** a garage with 2 groomers and no mechanics
- **WHEN** the night passes
- **THEN** no slope is groomed

#### Scenario: No garage
- **GIVEN** a resort with slopes and no Maintenance garage
- **WHEN** the night passes
- **THEN** no slope is groomed

### Requirement: Grooming is saved

The build date, grooming switch, last groomed date, last groomed moment and last night result of every slope, the kind of every groomer and, during the night, the planned run including shared lanes SHALL be saved and restored. A save written before grooming existed MUST load with grooming on for every slope, an unknown build date, a last groomed date equal to the loaded game date, and standard groomers. A save written before the night result existed MUST load with no night result for every slope, except slopes flagged as missed for lack of a driver, which MUST load with the result "no driver"; a run in progress MUST load with every leg on its own (lane 1 of 1).

#### Scenario: Round trip
- **GIVEN** a slope with grooming off, last groomed on 2 December 2026, and a garage with 1 winch groomer
- **WHEN** the game is saved and continued
- **THEN** the slope has grooming off, last groomed 2 December 2026, the same mogul level, and the garage still has 1 winch groomer

#### Scenario: Night result and shared run round trip
- **GIVEN** a slope skipped last night because no groomer had time left, and during the night a slope shared by 2 groomers
- **WHEN** the game is saved and continued
- **THEN** the first slope's night result is still "no groomer had time left" and both groomers still groom their own lane of the shared slope

#### Scenario: Older save
- **GIVEN** a save without grooming data, loaded on 10 December 2026
- **THEN** every slope has grooming on, mogul level 0 and last groomed date 10 December 2026

## ADDED Requirements

### Requirement: Slopes take turns

Over a run of nights, a slope with grooming on that a groomer is able to groom SHALL NOT be passed over in favour of slopes groomed after it. A slope skipped tonight MUST rank ahead, the next night, of every slope groomed tonight.

#### Scenario: Rotation with short capacity
- **GIVEN** 6 equal slopes with grooming on and driven groomers with time for exactly 2 slopes a night
- **WHEN** 3 nights pass
- **THEN** every slope has been groomed exactly once

### Requirement: Night grooming result per slope

When the night run is planned at 19:00, every slope SHALL get a night result: **Groomed** when a groomer (or team) is planned for it, set when its grooming ends; **Grooming off** when its grooming is switched off; or for a skipped slope with grooming on, the first matching reason of: **No maintenance garage** (no garage is built), **Needs a winch groomer** (the slope is black and the fleet has no winch groomer), **No mechanic to drive** (an able groomer stood parked without a driver), otherwise **No groomer had time left**. The mogul warning's reason MUST agree with the slope's night result. A slope that has not yet been through a night run MUST have no night result.

#### Scenario: Skipped for time
- **GIVEN** 2 driven groomers that are busy all night with older slopes, and slope 5 with grooming on
- **WHEN** the night run is planned
- **THEN** slope 5's night result is "No groomer had time left"

#### Scenario: Skipped for a driver
- **GIVEN** a red slope that was skipped while a standard groomer stood parked without a driver
- **THEN** its night result is "No mechanic to drive"

#### Scenario: Black without winch
- **GIVEN** a black slope with grooming on and only standard groomers
- **WHEN** the night run is planned
- **THEN** its night result is "Needs a winch groomer"

#### Scenario: Groomed
- **WHEN** a groomer finishes a slope in the night
- **THEN** its night result is "Groomed"

### Requirement: Grooming records follow the built slopes

The grooming records SHALL always match the built slopes by slope id: a built slope MUST always have a record, and a demolished slope's record MUST be dropped, whatever order slopes are built and demolished in, also when the number of slopes stays the same.

#### Scenario: Demolish one, build one
- **GIVEN** 3 built slopes with grooming records
- **WHEN** slope 2 is demolished and a new slope 4 is built before the next night
- **THEN** slope 4 has a grooming record with grooming on, slope 2 has none, and slope 4 is a candidate in the next run
