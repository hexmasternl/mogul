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

A project that isn't invented SHALL be **available** when all its prerequisites are invented, and **locked** otherwise. A locked project MUST NOT be made active or queued.

#### Scenario: Missing prerequisite
- **WHEN** project B needs project A and A is not invented
- **THEN** B is locked, and trying to start or queue it changes nothing

### Requirement: Active project and queue

At most one project SHALL be **active**, and up to three more MAY wait in a **queue** in the player's order. The player MUST be able to start an available project, add it to the end of the queue, remove a queued project, move a queued project up or down, and stop the active project. A project MUST NOT be both active and queued, or queued twice.

#### Scenario: Queue is full
- **WHEN** one project is active and three are queued
- **THEN** no further project can be queued

#### Scenario: Start replaces the active project
- **WHEN** project A is active with 20 points and the player starts project B
- **THEN** B is active and A keeps its 20 points and is placed at the front of the queue, or dropped from the queue (keeping its points) when the queue is full

### Requirement: Progress is kept per project

Each project SHALL keep the research points it has collected, also while it isn't active. Making it active again MUST continue from those points.

#### Scenario: Return to a project
- **WHEN** project A was stopped at 20 of 60 points and is later made active again
- **THEN** it continues from 20 points

### Requirement: Points flow into the active project

Research points earned SHALL be added to the active project. Points earned while no project is active MUST be held as unassigned points and added to the next project that becomes active.

#### Scenario: Accrual
- **WHEN** Triple chairlift is active with 10 points and 1.666 points are earned
- **THEN** Triple chairlift has 11.666 points

#### Scenario: No active project
- **WHEN** 5 points are earned with no active project and the player then starts Triple chairlift
- **THEN** Triple chairlift has 5 points

### Requirement: Invention is announced

Inventing a project SHALL raise one Info notification that names the invention, for example "Triple chairlift invented". When the invention unlocks a buildable item, the notification MUST carry a **Show in build menu** action that opens the build row.

#### Scenario: Announcement
- **WHEN** Triple chairlift is invented
- **THEN** an Info notification "Triple chairlift invented" is shown with a Show in build menu action

### Requirement: Estimated finish date

For the active and queued projects, the game SHALL estimate the finish date from the remaining points, the projects ahead of it in the queue, and the current budget's daily points, counting the real lengths of the coming months. At a budget of None there MUST be no estimate.

#### Scenario: Estimate at Medium
- **WHEN** Triple chairlift is active with 0 of 60 points, the budget is Medium, and it is 1 November
- **THEN** the estimated finish date is the day change on which the paid instalments first reach Tl 60,000: the end of 7 December (Tl 50,000 in November plus 7 × Tl 1,612 in December)

#### Scenario: No estimate at None
- **WHEN** the budget is None
- **THEN** no project has an estimated finish date

### Requirement: Research state is saved

A save SHALL contain the research budget, the active project, the queue in order, each project's points, unassigned points, the invented projects, whether research is paused for lack of money, and the month and season spending totals. Loading MUST restore all of it, so that research continues exactly as without saving.

#### Scenario: Round trip
- **WHEN** a game with budget Low, Triple chairlift active at 33.3 points and research paused for lack of money is saved and loaded
- **THEN** the loaded game has the same budget, project, points and paused state, and its next save has identical research content

### Requirement: Older saves load with research reset

A save from before research existed SHALL load with the budget at None, no active or queued project and no points. Items it already has built MUST stay built and working, and the projects that unlock them count as invented (`research-tree` "Older saves get research data").

#### Scenario: Old save with a T-bar
- **WHEN** a save from the previous format that contains a built T-bar is loaded
- **THEN** the T-bar is still there and running, and the T-bar can be built without research

### Requirement: A finished project invents its item

When the active project's points reach the points it needs, the project SHALL become **invented**, and what it unlocks MUST become available at once. Points beyond the need MUST carry over to the first queued project, which becomes active. With an empty queue they are held as unassigned points.

#### Scenario: Invent the Triple chairlift
- **WHEN** Triple chairlift has 59.5 points and 1.666 points are earned
- **THEN** Triple chairlift is invented, the Triple chairlift can be built, and 1.166 points carry over
