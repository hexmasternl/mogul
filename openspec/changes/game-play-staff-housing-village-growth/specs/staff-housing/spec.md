# Spec Delta

## Purpose

Defines staff housing: the building that gives staff a bed, how staff and beds are counted, the wage premium and recruitment fee when staff have no bed, the housing notification, the building's details and how it is saved.

## ADDED Requirements

### Requirement: Staff housing building

The game SHALL offer one staff housing design with the stable identifier `service.staff-housing` and the player-facing name "Staff housing". It MUST have a 20 × 14 m footprint, 3 storeys and 24 staff beds. It MUST have a build cost and a running cost per game hour above zero in the price list (provisional: Tl 900,000 and Tl 45). It comes without vehicles and is available from the start of a new game.

#### Scenario: Catalogue entry
- **WHEN** the staff housing design is read
- **THEN** its identifier is `service.staff-housing`, its footprint is 20 × 14 m and it has 24 beds

#### Scenario: Priced
- **WHEN** `service.staff-housing` is looked up in the price list
- **THEN** it has a build cost and a running cost per game hour above zero

### Requirement: Building staff housing

The Services picker SHALL offer a Staff housing card with the design's picture, name, size, beds and price. Choosing it MUST start the same placement flow as the other service buildings: a preview that follows the mouse or a drag, on-screen rotate buttons, validity reasons, marked trees, and **Place**, **Back** and **Cancel**. A touch tap MUST NOT place the building by itself.

#### Scenario: Touch only
- **WHEN** the player drags the preview with one finger and taps Place
- **THEN** the building is placed where the preview stood, and the drag alone placed nothing

### Requirement: Staff housing placement rules

Staff housing SHALL use the service building placement rules, and like the Medical centre it MUST lie fully inside the valley, otherwise the placement is invalid with the reason "outside the valley". Placing it MUST charge its build cost and remove the marked trees.

#### Scenario: Place in the valley
- **WHEN** the player places Staff housing on flat valley ground and confirms with Place
- **THEN** the building stands there, its build cost is taken from the balance and the resort has 24 more staff beds

#### Scenario: On the mountain
- **WHEN** Staff housing is checked where part of its footprint lies outside the valley
- **THEN** the placement is invalid with the reason "outside the valley" and Place is disabled

#### Scenario: Cancel leaves no trace
- **WHEN** the player moves the preview over a forest and chooses Cancel
- **THEN** nothing is built, no money is taken and no trees are removed

### Requirement: Counting staff

The staff count SHALL be the number of people the resort employs: every hired mechanic, every ski school instructor, and every member of any later staff system that reports into the count (for example ski patrol). The count MUST change as soon as someone is hired or dismissed, or a ski school is built.

#### Scenario: Mixed staff
- **GIVEN** 2 mechanics and one ski school with 3 instructors
- **WHEN** the staff count is read
- **THEN** it is 5

### Requirement: Counting beds

The staff beds SHALL be 8 local beds, plus 24 for each built staff housing building, plus 2 for each village house (see `village-growth`). Unhoused staff MUST be the staff count minus the beds, and never below 0.

#### Scenario: No staff housing
- **GIVEN** no staff housing, no village houses and 12 staff
- **WHEN** the beds are counted
- **THEN** there are 8 beds and 4 unhoused staff

#### Scenario: One staff housing and two village houses
- **GIVEN** one staff housing building, two village houses and 12 staff
- **WHEN** the beds are counted
- **THEN** there are 36 beds and no unhoused staff

### Requirement: Housing wage factor

The housing wage factor SHALL be `1 + 0.30 × unhoused ÷ staff`, and 1 when there are no staff. Every daily wage the game pays to staff MUST be multiplied by the factor at the moment it is paid, and then rounded to whole Taler.

#### Scenario: Everyone housed
- **WHEN** every staff member has a bed
- **THEN** the wage factor is 1 and wages are paid unchanged

#### Scenario: Nobody housed
- **GIVEN** 20 staff and, hypothetically, 0 beds
- **WHEN** the wage factor is computed
- **THEN** it is 1.30

### Requirement: Recruitment fee

Hiring a staff member while no bed is free (staff count before the hire ≥ beds) SHALL take a one-off recruitment fee of Tl 1,000 from the balance, in addition to whatever the hire already costs. With a free bed no fee is taken. The balance MAY go below zero. Each place where staff can be hired MUST show the fee next to its hire button while no bed is free, as visible text and not only on hover.

#### Scenario: Instructor without a bed
- **GIVEN** 8 beds and 8 staff
- **WHEN** an instructor is hired at a ski school
- **THEN** Tl 1,000 is taken from the balance

#### Scenario: Fee shown
- **GIVEN** no free bed
- **WHEN** the player opens a maintenance garage's details
- **THEN** the Hire mechanic button shows "+ Tl 1,000 recruitment (no staff bed)"

### Requirement: Housing notification

When unhoused staff go from 0 to more than 0, the game SHALL send one Warning notification "Staff need housing: <n> staff have no bed, wages are <p> % higher". It MUST NOT be sent again until a whole game day has passed with no unhoused staff.

#### Scenario: Once per shortage
- **WHEN** hiring makes 1 staff member unhoused and the player hires two more the same day
- **THEN** exactly one "Staff need housing" notification is sent

#### Scenario: New shortage after a housed day
- **GIVEN** staff housing was built and a whole game day passed with no unhoused staff
- **WHEN** hiring makes staff unhoused again
- **THEN** a new "Staff need housing" notification is sent

### Requirement: Staff housing details

Selecting a staff housing building by click or tap SHALL open its details panel with the common structure facts and a staff section: beds in this building, staff in the resort, total beds, unhoused staff and the current wage premium in percent (for example "+7 %"). The values MUST update while the panel is open.

#### Scenario: Details after hiring
- **GIVEN** a staff housing details panel is open, with 32 beds and 32 staff
- **WHEN** the player hires 2 more mechanics
- **THEN** the panel shows 34 staff, 2 unhoused and a premium of "+2 %"

### Requirement: Saving staff housing

A save SHALL hold every staff housing building with its position and rotation, and whether the housing notification is waiting for a housed day. Staff and beds MUST be recounted from the loaded state, not stored. A save from before this change MUST load with no staff housing.

#### Scenario: Save and continue
- **WHEN** a game with one staff housing building is saved and loaded
- **THEN** the building stands in the same place and the bed count is the same
