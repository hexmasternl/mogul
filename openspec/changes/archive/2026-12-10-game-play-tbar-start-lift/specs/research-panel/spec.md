## MODIFIED Requirements

### Requirement: Project cards

The panel SHALL show a card for every project that isn't invented. Each card MUST show the name, branch, what the project unlocks, points collected and needed as a bar and as numbers, the prerequisites, and, for the active and queued projects, the estimated finish date or "No estimate" at budget None. All of this MUST be visible without hover.

#### Scenario: T-bar card in a new game
- **WHEN** a new game opens the Research panel
- **THEN** no T-bar lift card is shown, and a Triple chairlift card shows branch Lifts, "Unlocks: Triple chairlift", "0 / 60 RP", no prerequisites, and a Start button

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
