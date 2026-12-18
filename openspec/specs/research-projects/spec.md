# research-projects Specification

## Purpose

Defines research projects as data, the active project and queue that research points flow into, how a finished project invents its item, and how research state is saved.

## Requirements

### Requirement: Research project catalogue

Every research project SHALL be defined as data with a stable id, a display name, a branch, the research points it needs, its prerequisite projects, and what it unlocks (one or more buildable items, or an upgrade). The catalogue MUST contain the project **Triple chairlift** in branch *Lifts*, needing 60 points, with no prerequisites, unlocking the Triple chairlift. It MUST NOT contain a project that unlocks the T-bar.

#### Scenario: First project
- **WHEN** the research catalogue is read in a new game
- **THEN** it contains Triple chairlift, branch Lifts, 60 points, no prerequisites, unlocking the Triple chairlift, and no T-bar lift project

#### Scenario: Stable ids
- **WHEN** the project ids are read in two different game versions
- **THEN** each project has the same id in both

### Requirement: Available and locked projects

A project that isn't invented SHALL be **available** when it is not planned and all its prerequisites are invented, and **locked** otherwise. A locked project MUST NOT be switched on.

#### Scenario: Missing prerequisite
- **WHEN** project B needs project A and A is not invented
- **THEN** B is locked, and trying to switch it on changes nothing

### Requirement: Progress is kept per project

Each project SHALL keep the research points it has collected, also while it is switched off. Switching it on again MUST continue from those points.

#### Scenario: Return to a project
- **WHEN** project A was switched off at 20 of 60 points and is later switched on again
- **THEN** it continues from 20 points

### Requirement: Invention is announced

Inventing a project SHALL raise one Info notification that names the invention, for example "Triple chairlift invented". When the invention unlocks a buildable item, the notification MUST carry a **Show in build menu** action that opens the build row.

#### Scenario: Announcement
- **WHEN** Triple chairlift is invented
- **THEN** an Info notification "Triple chairlift invented" is shown with a Show in build menu action

### Requirement: Estimated finish date

For each switched-on project, the game SHALL estimate the finish date by stepping day by day from today with the current budget's daily points, counting the real lengths of the coming months, splitting each day's points evenly over the switched-on projects that are not yet finished, and passing a finished project's share to the others. Unassigned points count on the first day. At a budget of None there MUST be no estimate, and a switched-off project MUST have none.

#### Scenario: Estimate at Medium
- **WHEN** Triple chairlift is the only switched-on project, with 0 of 60 points, the budget is Medium, and it is 1 November
- **THEN** the estimated finish date is the day change on which the paid instalments first reach Tl 60,000: the end of 7 December (Tl 50,000 in November plus 7 × Tl 1,612 in December)

#### Scenario: No estimate at None
- **WHEN** the budget is None
- **THEN** no project has an estimated finish date

#### Scenario: Two projects share the points
- **GIVEN** projects A and B are switched on, A needs 10 more points and B 30 more, and each day earns 2 points
- **WHEN** the estimates are read
- **THEN** A is estimated to finish at the end of day 10 (1 point a day) and B at the end of day 20 (10 points by day 10, then 2 points a day)

#### Scenario: Switched off has no date
- **WHEN** the budget is Medium and Quad chairlift is available and switched off
- **THEN** Quad chairlift has no estimated finish date

### Requirement: Research state is saved

A save SHALL contain the research budget, the switched-on projects, each project's points, unassigned points, the invented projects, whether research is paused for lack of money, and the month and season spending totals. Loading MUST restore all of it, so that research continues exactly as without saving.

#### Scenario: Round trip
- **WHEN** a game with budget Low, Triple chairlift and Lift maintenance switched on at 33.3 and 4.2 points, and research paused for lack of money is saved and loaded
- **THEN** the loaded game has the same budget, switched-on projects, points and paused state, and its next save has identical research content

### Requirement: Older saves load with research reset

A save from before research existed SHALL load with the budget at None, no project switched on and no points. Items it already has built MUST stay built and working, and the projects that unlock them count as invented (`research-tree` "Older saves get research data").

#### Scenario: Old save with a T-bar
- **WHEN** a save from the previous format that contains a built T-bar is loaded
- **THEN** the T-bar is still there and running, the T-bar can be built without research, and no project is switched on

### Requirement: A finished project invents its item

When a switched-on project's points reach the points it needs, the project SHALL become **invented**, it MUST stop being switched on, and what it unlocks MUST become available at once. Points beyond the need MUST be split evenly over the remaining switched-on projects, repeating while that invents another project. With no switched-on project left, they are held as unassigned points. Projects that finish on the same day are handled in catalogue order.

#### Scenario: Invent the Triple chairlift
- **WHEN** Triple chairlift is the only switched-on project, has 59.5 points, and 1.666 points are earned
- **THEN** Triple chairlift is invented, the Triple chairlift can be built, and 1.166 points are held as unassigned points

#### Scenario: Extra points go to the others
- **GIVEN** A needs 60 and has 59.5 points, B needs 60 and has 10 points, and both are switched on
- **WHEN** 2 points are earned
- **THEN** A is invented and B has 11.5 points (its 1 point share plus A's 0.5 extra)

### Requirement: Switched-on projects

The player SHALL be able to switch any available project on or off at any time, also while time is paused. Any number of projects MAY be switched on at once. A project that becomes available MUST start switched off. Switching a project on that is locked, planned, invented or already on MUST change nothing.

#### Scenario: Three projects on
- **WHEN** the player switches on Triple chairlift, Lift maintenance and Hotels in a new game
- **THEN** all three are switched on

#### Scenario: New project starts off
- **WHEN** Triple chairlift is invented
- **THEN** Quad chairlift is available and switched off

#### Scenario: Locked project refused
- **WHEN** the player tries to switch on Quad chairlift in a new game
- **THEN** nothing changes and Quad chairlift is not switched on

### Requirement: Points are split evenly over switched-on projects

At each day change, the research points earned that day plus all unassigned points SHALL be split evenly over the projects that are switched on. With no project switched on, the day's points MUST be added to the unassigned points. Fractions of a point MUST be kept.

#### Scenario: Even split
- **WHEN** three projects are switched on and a day change earns 1.666 points
- **THEN** each of the three gets 0.555333… points

#### Scenario: Nothing switched on
- **WHEN** no project is switched on and a day change earns 1.666 points
- **THEN** no project gains points and the unassigned points grow by 1.666

#### Scenario: Unassigned points spread at the next day change
- **GIVEN** 5 unassigned points, the budget at None, and no project switched on
- **WHEN** the player switches on Triple chairlift and Lift maintenance and the next day changes
- **THEN** each of them gets 2.5 points and the unassigned points are 0

### Requirement: New research is announced

When an invention makes one or more projects available, the game SHALL raise one Info notification "New research available: <names>", naming each newly available project, with an **Open Research** action that opens the Research panel. Loading a save MUST NOT raise it.

#### Scenario: Quad chairlift becomes available
- **WHEN** Triple chairlift is invented
- **THEN** an Info notification "New research available: Quad chairlift" with Open Research is raised

#### Scenario: Nothing new
- **WHEN** a project is invented whose invention makes no other project available
- **THEN** no "New research available" notification is raised

### Requirement: Saves with an active project and queue

A save written before this change SHALL load with each project's points, the invented projects and the unassigned points unchanged. Its active project, and every queued project that is available after loading, MUST come back switched on; every other project MUST come back switched off.

#### Scenario: Active and queued project
- **GIVEN** an older save with Hotels active at 20 points and Lift maintenance and Quad chairlift queued, with Triple chairlift not invented
- **WHEN** it is loaded
- **THEN** Hotels (20 points) and Lift maintenance are switched on, and Quad chairlift is switched off

### Requirement: Saves with points beyond a lowered cost

When a save is loaded, every project that is not planned, has all its prerequisites invented, and holds at least the points it needs SHALL be invented at load, in catalogue order. Its points beyond the need MUST be added to the unassigned points. Loading MUST NOT raise an invention or "New research available" notification. A project below its need keeps its points.

#### Scenario: Hotels past the new cost
- **GIVEN** a save in which `research.hospitality.hotels` is switched on with 60 points and now needs 50
- **WHEN** it is loaded
- **THEN** Hotels is invented and not switched on, the Regular hotels can be built, the unassigned points have grown by 10, and no notification is raised

#### Scenario: Switched-off project past its cost
- **GIVEN** a save in which `research.lifts.extra-carriers` is switched off with 40 points and now needs 25
- **WHEN** it is loaded
- **THEN** Extra carriers is invented and the unassigned points have grown by 15

#### Scenario: Project below its cost
- **GIVEN** a save in which `research.hospitality.luxury-hotels` is switched on with 80 points and needs 100
- **WHEN** it is loaded
- **THEN** it is still switched on with 80 points
