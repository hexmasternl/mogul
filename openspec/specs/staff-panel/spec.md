# staff-panel Specification

## Purpose

TBD - created by archiving change game-play-mechanic-pool. Update Purpose after archive.

## Requirements

### Requirement: Staff entry in the Resort menu

The Resort menu SHALL have a **Staff** entry with an icon and its label, directly below Land, at least 44 reference pixels tall. Choosing it MUST close the menu and open the Staff panel. It MUST NOT open on hover.

#### Scenario: Open the Staff panel
- **WHEN** the player opens the Resort menu and taps Staff
- **THEN** the Resort menu closes and the Staff panel opens

### Requirement: Mechanics in the Staff panel

The Staff panel SHALL have a Mechanics section showing the number of mechanics and the pool's cap ("3 / 8 mechanics"), the wage per mechanic per day and in total, the number of groomers and how many had a driver last night, and a list of every mechanic with their name ("Mechanic <n>"), home garage and current activity. All of it MUST be visible without hover and MUST update while the panel is open.

#### Scenario: Panel values
- **GIVEN** 2 garages, 3 mechanics of whom 1 is servicing the Dorfbahn, and 3 of 4 groomers driven last night
- **WHEN** the player opens the Staff panel
- **THEN** it shows "3 / 8 mechanics", Tl 230 per mechanic and Tl 690 per day, "Groomers: 4 · drivers last night: 3", and lists "Servicing Dorfbahn" for one mechanic

### Requirement: Hiring and dismissing in the Staff panel

The Mechanics section SHALL have a Hire mechanic button and a Dismiss button per mechanic, each at least 44×44 reference pixels and working with one tap or click. Dismiss MUST ask for Confirm or Cancel. While no garage is built, Hire mechanic MUST be disabled with the text "Build a maintenance garage first to hire mechanics"; at the cap it MUST be disabled with "Build another maintenance garage to hire more".

#### Scenario: Before the first garage
- **WHEN** the player opens the Staff panel in a resort without a Maintenance garage
- **THEN** Hire mechanic is disabled and the panel says "Build a maintenance garage first to hire mechanics"

#### Scenario: Hire from the panel
- **WHEN** the player taps Hire mechanic with one garage and no mechanics
- **THEN** the list shows 1 mechanic "At the garage" and the count reads "1 / 4 mechanics"

#### Scenario: Touch only
- **WHEN** the player uses only touch
- **THEN** they can open the Staff panel, hire a mechanic and dismiss one with Confirm
