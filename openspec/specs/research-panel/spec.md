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

The panel SHALL show the daily instalment for the current month, the money paid this month and this season, and the research status in text: **Researching**, **Paused (no budget)**, **Paused (not enough money)** or **Idle (no project)**. The status MUST read Idle (no project) when the budget is set, money is not short, and no project is switched on.

#### Scenario: Short of money
- **WHEN** research is paused for lack of money and the panel opens
- **THEN** the status reads "Paused (not enough money)"

#### Scenario: Nothing switched on
- **WHEN** the budget is Medium, money is not short, every listed project is switched off and the panel opens
- **THEN** the status reads "Idle (no project)"

### Requirement: Project cards

The panel SHALL show one row for every **available** project (not planned, not invented, every prerequisite invented), in catalogue order, and no row for a locked, planned or invented project. Each row MUST show the name, a short description, what the project unlocks, its progress as a bar and as a percentage, the estimated finish date (or "Switched off", or "No estimate" at budget None) and an on/off switch. All of this MUST be visible without hover.

#### Scenario: T-bar card in a new game
- **WHEN** a new game opens the Research panel
- **THEN** no T-bar lift row is shown, and a Triple chairlift row shows "Unlocks: Triple chairlift", "0 %", "Switched off" and its switch off

#### Scenario: Locked and planned projects are not listed
- **WHEN** a new game opens the Research panel
- **THEN** the list shows no row for the Quad chairlift (locked) or Grooming basics (Coming soon)

#### Scenario: Progress as a percentage
- **WHEN** Triple chairlift has 15 of 60 points
- **THEN** its row shows a bar a quarter full and "25 %"

### Requirement: Invented list

The panel SHALL list the projects already invented, collapsed by default and expanded by tap or click.

#### Scenario: After the first invention
- **WHEN** Triple chairlift has been invented and the player expands the invented list
- **THEN** it shows Triple chairlift

### Requirement: Panel layout and input

The panel SHALL be anchored to a screen edge inside the safe area and scroll when its content doesn't fit. Every button and switch MUST have a hit target of at least 44×44 reference pixels. Every control MUST be reachable by focus navigation and work with Submit. The panel MUST close with its Close button, by tapping outside it, or with Escape.

#### Scenario: Small window
- **WHEN** the panel is open in a 1280×720 window at the largest UI scale
- **THEN** all its content can be reached by scrolling, and no HUD element overlaps it

#### Scenario: Keyboard only
- **WHEN** the player opens the panel and uses only focus navigation and Submit
- **THEN** they can choose a budget, switch two projects on, switch one of them off again and close the panel

### Requirement: Live panel

While open, the panel SHALL update when points are earned, a project is invented or becomes available, the budget or status changes, or a project is switched on or off.

#### Scenario: Day change while open
- **WHEN** a day change pays an instalment while the panel is open and two projects are switched on
- **THEN** both projects' progress and the month's spending update without reopening the panel

### Requirement: Research switch per project

Each row SHALL have an on/off switch of at least 44×44 reference pixels that switches research on that project on or off at once. Any number of rows MAY be on together. The state MUST be shown by the switch position and an "On" or "Off" text, not by colour alone, and the switch MUST work with tap, click, and focus navigation plus Submit, without hover or right-click.

#### Scenario: Switch two projects on
- **WHEN** the player taps the switches of Triple chairlift and Lift maintenance
- **THEN** both rows read "On" and both projects are switched on

#### Scenario: Switch off by keyboard
- **WHEN** the Triple chairlift switch, which is on, has focus and the player presses Enter
- **THEN** the row reads "Off" and Triple chairlift is switched off

### Requirement: Hint when nothing is switched on

When no listed project is switched on, the panel SHALL show the hint "No research selected: points are being saved" above the list. The hint MUST disappear as soon as a project is switched on.

#### Scenario: Hint appears
- **WHEN** the panel is open and the player switches off the last switched-on project
- **THEN** the hint "No research selected: points are being saved" is shown

#### Scenario: Hint goes
- **WHEN** the hint is shown and the player switches a project on
- **THEN** the hint is no longer shown

### Requirement: Newly available projects appear at once

When an invention makes projects available while the panel is open, the invented project SHALL leave the list and move to the Invented list, and each newly available project MUST appear in the list in its catalogue position, switched off, without reopening the panel.

#### Scenario: Quad chairlift appears
- **WHEN** the panel is open and Triple chairlift is invented
- **THEN** the Triple chairlift row leaves the list, Triple chairlift is in the Invented list, and a Quad chairlift row appears, switched off
