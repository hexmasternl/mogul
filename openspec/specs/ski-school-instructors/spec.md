# ski-school-instructors Specification

## Purpose

TBD - created by archiving change assets-ski-school. Update Purpose after archive.

## Requirements

### Requirement: A school starts with three instructors

A newly built ski school SHALL have 3 instructors. Every instructor teaches both skiing and snowboarding.

#### Scenario: New school
- **WHEN** a ski school is built
- **THEN** it has 3 instructors

### Requirement: Hiring and dismissing between three and ten

The game session SHALL let a ski school hire one instructor at a time up to 10 and dismiss one at a time down to 3. Hiring at 10 or dismissing at 3 MUST be refused and leave the count unchanged.

#### Scenario: Expand to ten
- **WHEN** 7 instructors are hired at a school with 3
- **THEN** it has 10 instructors

#### Scenario: Limit reached
- **WHEN** an instructor is hired at a school with 10
- **THEN** the hire is refused and the school still has 10

#### Scenario: Minimum kept
- **WHEN** an instructor is dismissed at a school with 3
- **THEN** the dismissal is refused and the school still has 3

### Requirement: Instructors shown in the garden

The world SHALL show one instructor figure per instructor of each ski school, standing in the ski garden nearest to that school when not teaching, mixing male and female figures and ski and snowboard variants. When the count changes, the figures MUST follow. While an instructor teaches a lesson session, their figure MUST leave its standing spot and lead the group, and return to it when the session is over.

#### Scenario: Three figures
- **WHEN** the first ski school is built in a resort with one ski garden
- **THEN** three instructor figures stand in that garden, with both male and female and both skis and a board among them

#### Scenario: Count changes
- **WHEN** a school's instructors go from 3 to 5
- **THEN** five instructor figures stand in its garden

#### Scenario: Teaching
- **WHEN** two of a school's three instructors start teaching groups on a green slope
- **THEN** one figure still stands in the garden and two lead their groups on the slope

### Requirement: Instructor wages

Each ski school SHALL pay Tl 190 per instructor per game day for every day from 1 November to 30 April, booked at the day change for the day that ended as wages of that school. No wages MUST be paid for days outside that period. The school's shown running cost MUST include its instructors' wages per hour.

#### Scenario: Season day
- **GIVEN** a ski school with 4 instructors on 10 January
- **WHEN** the day changes
- **THEN** Tl 760 of wages is booked for that school

#### Scenario: Off-season
- **GIVEN** a ski school with 4 instructors on 10 June
- **WHEN** the day changes
- **THEN** no wages are booked for it
