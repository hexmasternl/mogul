# milestones-panel Specification

## Purpose

TBD - created by archiving change game-play-milestones. Update Purpose after archive.

## Requirements

### Requirement: Goals pill

The HUD SHALL show a **Goals pill** in the top-left group, directly right of the money pill, in the same pill style as the other HUD pills, with a goals icon and the caption "Goals". The whole pill MUST be one button with a hit target of at least 44×44 reference pixels. Clicking or tapping it MUST open the Milestones panel, and clicking or tapping it while the panel is open MUST close it. It MUST NOT react to hover.

#### Scenario: Open the panel
- **WHEN** the player taps the Goals pill
- **THEN** the Milestones panel opens

#### Scenario: No hover
- **WHEN** the mouse pointer rests on the Goals pill without clicking
- **THEN** nothing opens

### Requirement: Unclaimed badge

While one or more completed milestones are unclaimed, the Goals pill SHALL show a badge with their number as text. With none, the badge MUST be hidden. The badge MUST NOT rely on colour alone. Above 99 unclaimed milestones, the badge MUST read `99+`.

#### Scenario: Two waiting
- **WHEN** two milestones are completed and unclaimed
- **THEN** the Goals pill shows a badge reading "2"

#### Scenario: More than 99 waiting
- **WHEN** 120 milestones are completed and unclaimed
- **THEN** the Goals pill shows a badge reading "99+"

### Requirement: HUD still fits with the Goals pill

With the Goals pill added, every HUD element SHALL stay fully visible and MUST NOT overlap any other element, at every window size from 1280×720 to 3840×2160, every aspect ratio from 4:3 to 21:9, and every UI scale the settings allow.

#### Scenario: Narrow window
- **WHEN** the window is 1440×1080 (4:3) at the largest UI scale
- **THEN** the money pill, Goals pill, speed controls, Resort pill, time pill, weather pill, visitors pill, notification bar and Build button are all fully visible and none of their bounds intersect

### Requirement: Panel groups

The Milestones panel SHALL show three groups in this order, each with a heading and its count: **Active**, **Completed** and **Upcoming**. A group with no milestones MUST show a short empty text instead of being left out.

#### Scenario: New game
- **WHEN** a new game starts and the player opens the panel
- **THEN** Active lists the milestones without prerequisites with progress 0, Completed shows its empty text, and Upcoming lists the rest with their prerequisites

### Requirement: Milestone rows

An active milestone SHALL show its title, a progress bar, the progress as text (for example "412 / 1,000") and its reward. Completed milestones MUST list unclaimed ones first, each with a **Claim** button, then claimed ones with the text "Claimed" and the game date. An upcoming milestone MUST show its title, its reward and "After: <prerequisite title>".

#### Scenario: Active row
- **WHEN** 412 visitors came yesterday and "Reach 1,000 daily visitors" is active
- **THEN** its row shows a progress bar at 41% and the text "412 / 1,000" with its reward

### Requirement: Claim from the panel

Tapping or clicking **Claim** on a completed milestone SHALL claim its reward. The row MUST then show "Claimed" with the date, the badge MUST update, and the money pill or reputation MUST show the new value.

#### Scenario: Claim
- **GIVEN** "Open your first lift" is completed and unclaimed
- **WHEN** the player taps its Claim button
- **THEN** the reward is applied, the row reads "Claimed", and the badge count drops by one

### Requirement: Live progress

While the panel is open, it SHALL update after every milestone evaluation and claim without being reopened.

#### Scenario: Build with the panel open
- **GIVEN** the panel is open and "Build 3 lifts" shows "2 / 3"
- **WHEN** the player builds a third lift
- **THEN** the milestone moves to Completed with a Claim button

### Requirement: Panel layout and input

The panel SHALL be anchored to the left edge inside the safe area, between the top HUD row and the bottom bar, and MUST scroll when its content does not fit. Its rows MUST use the details panel's compact rows and type from the design system. Every button and other control MUST have a hit target of at least 44×44 reference pixels; read-only rows need none. No information MUST be reachable by hover only. The panel MUST close with its Close button, by tapping outside it, or with Escape. The Milestones panel and the Resort value panel MUST NOT be open at the same time: opening one closes the other.

#### Scenario: Small window
- **WHEN** the panel is open in a 1280×720 window at the largest UI scale
- **THEN** all its content can be reached by scrolling, and no HUD element overlaps it

#### Scenario: Close
- **WHEN** the player taps Close, taps outside the panel, or presses Escape
- **THEN** the panel closes

#### Scenario: One panel
- **GIVEN** the Resort value panel is open
- **WHEN** the player taps the Goals pill
- **THEN** the Resort value panel closes and the Milestones panel opens

#### Scenario: Claim button keeps its hit target
- **WHEN** the panel shows an unclaimed completed milestone and an active milestone, at any UI scale
- **THEN** the Claim button is at least 44×44 reference pixels and the active milestone's progress text is a read-only compact row

### Requirement: Goals badge keeps its width

While shown, the Goals badge SHALL reserve the width of its `00` template, measured with the widest digit of its font, so the Goals pill's width MUST NOT change while the count changes between 1 and 99. Showing or hiding the badge, and the count first going above 99, are the only count changes that may change its width.

#### Scenario: Count gains a digit
- **WHEN** the unclaimed count goes from 9 to 10
- **THEN** the Goals pill's width stays the same
