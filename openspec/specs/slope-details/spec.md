# slope-details Specification

## Purpose

TBD - created by archiving change game-play-piste-grooming. Update Purpose after archive.

## Requirements

### Requirement: Selecting a slope

While no build tool is active, a tap or click on the surface of a built slope SHALL select it, mark it by more than colour alone (its outline is highlighted) and open its details panel. A camera drag MUST NOT select it, selecting another slope or structure MUST replace the panel's contents, and selection MUST NOT need hover or right-click.

#### Scenario: Tap a slope
- **WHEN** the player taps a built slope with no build tool open
- **THEN** its outline is highlighted and its details panel opens

#### Scenario: Drag over a slope
- **WHEN** the player drags across a slope to pan the camera
- **THEN** no panel opens

#### Scenario: Build tool open
- **WHEN** the Draw slope tool is open and the player taps a built slope
- **THEN** the slope is not selected

### Requirement: Slope details panel

The slope details panel SHALL use the details panel layout and show, all without hover:

- the slope's name ("Slope <id>");
- its colour as word and icon and, when it has moguls, its current colour, e.g. "Blue, currently skis as red";
- its mogul level as text ("Smooth", "Moguls level 1", "Moguls level 2", "Moguls level 3") and its days ungroomed;
- its snow level in whole centimetres;
- its build date and its age in whole days ("Unknown" for both when the build date is not known);
- its last groomed date, or "Never" when it has not been groomed since it was built;
- a Grooming switch, on or off, of at least 44×44 reference pixels.

The panel MUST update while open, also when the morning changes the mogul level.

#### Scenario: Panel values
- **GIVEN** a blue slope 7 built on 1 December 2026 with grooming off, today 7 December 2026
- **WHEN** the player opens its panel
- **THEN** it shows "Slope 7", "Blue, currently skis as red", "Moguls level 1", 6 days ungroomed, built 1 December 2026, age 6 days, last groomed "Never" and the Grooming switch off

#### Scenario: Freshly groomed
- **WHEN** the panel of a slope groomed in the last night is opened
- **THEN** it shows "Smooth" and yesterday's date as last groomed

### Requirement: Grooming switch in the panel

Tapping or clicking the Grooming switch SHALL toggle the slope's grooming at once, also while the game is paused, and the switch MUST show its state by text ("Grooming on" / "Grooming off") as well as by its position. No confirmation is needed.

#### Scenario: Switch off
- **WHEN** the player taps the Grooming switch of a slope with grooming on
- **THEN** the switch reads "Grooming off" and the slope is left out of the next night run

#### Scenario: Touch only
- **WHEN** the player uses only touch
- **THEN** they can select a slope, read all its conditions and switch its grooming
