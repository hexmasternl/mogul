# research-panel Specification

## Purpose

Defines how the player manages research: a Research entry in the Resort menu and a panel to set the monthly budget, see spending and status, and start, queue and order research projects, usable by mouse, touch and keyboard.

## Requirements

### Requirement: Research menu entry

The Resort menu SHALL contain a **Research** entry with an icon and its label, at least 44 reference pixels tall. Choosing it closes the menu and opens the Research panel. The panel MUST NOT open on hover.

#### Scenario: Open the panel
- **WHEN** the player taps or clicks Research in the Resort menu
- **THEN** the menu closes and the Research panel opens

### Requirement: Budget control

The panel SHALL show the four budget presets as a row of buttons labelled with their name and monthly amount (for example "Medium · Tl 50,000 / month"), with the current one shown as selected by more than colour alone. Choosing a preset MUST change the budget at once.

#### Scenario: Choose High
- **WHEN** the player taps "High · Tl 120,000 / month"
- **THEN** High is shown as selected and the research budget is High

### Requirement: Spending and status

The panel SHALL show the daily instalment for the current month, the money paid this month and this season, and the research status in text: **Researching**, **Paused (no budget)**, **Paused (not enough money)** or **Idle (no project)**.

#### Scenario: Short of money
- **WHEN** research is paused for lack of money and the panel opens
- **THEN** the status reads "Paused (not enough money)"

### Requirement: Project cards

The panel SHALL show a card for every project that isn't invented. Each card MUST show the name, branch, what the project unlocks, points collected and needed as a bar and as numbers, the prerequisites, and, for the active and queued projects, the estimated finish date or "No estimate" at budget None. All of this MUST be visible without hover.

#### Scenario: T-bar card in a new game
- **WHEN** a new game opens the Research panel
- **THEN** no T-bar lift card is shown, and a Triple chairlift card shows branch Lifts, "Unlocks: Triple chairlift", "0 / 60 RP", no prerequisites, and a Start button

### Requirement: Active project and queue shown first

The active project SHALL be shown at the top, marked **Active**, followed by the queued projects in order, numbered, then the other available projects, then locked ones.

#### Scenario: Order
- **WHEN** project A is active, B and C are queued and D is available
- **THEN** the panel lists A (Active), B (1), C (2), then D

### Requirement: Project controls

Each card SHALL offer the actions that apply to it: **Start** and **Queue** on available projects, **Stop** on the active project, and **Move up**, **Move down** and **Remove** on queued projects. Queue MUST be disabled with the text "Queue full" when three projects are queued. Ordering MUST NOT need dragging or right-click.

#### Scenario: Reorder
- **WHEN** B and C are queued in that order and the player taps Move up on C
- **THEN** the queue is C, B

### Requirement: Locked projects

A locked project's card SHALL be shown with a lock icon and the text "Requires: <missing prerequisites>". It MUST have no Start or Queue action.

#### Scenario: Locked card
- **WHEN** a project needs Triple chairlift and Triple chairlift is not invented
- **THEN** its card shows "Requires: Triple chairlift" and offers no Start or Queue

### Requirement: Invented list

The panel SHALL list the projects already invented, collapsed by default and expanded by tap or click.

#### Scenario: After the first invention
- **WHEN** Triple chairlift has been invented and the player expands the invented list
- **THEN** it shows Triple chairlift

### Requirement: Panel layout and input

The panel SHALL be anchored to a screen edge inside the safe area and scroll when its content doesn't fit. Every button MUST have a hit target of at least 44×44 reference pixels. Every control MUST be reachable by focus navigation and work with Submit. The panel MUST close with its Close button, by tapping outside it, or with Escape.

#### Scenario: Small window
- **WHEN** the panel is open in a 1280×720 window at the largest UI scale
- **THEN** all its content can be reached by scrolling, and no HUD element overlaps it

#### Scenario: Keyboard only
- **WHEN** the player opens the panel and uses only focus navigation and Submit
- **THEN** they can choose a budget, start a project, queue another and close the panel

### Requirement: Live panel

While open, the panel SHALL update when points are earned, a project is invented, the budget or status changes, or the queue changes.

#### Scenario: Day change while open
- **WHEN** a day change pays an instalment while the panel is open
- **THEN** the active project's points and the month's spending update without reopening the panel
