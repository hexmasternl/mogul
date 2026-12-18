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
- for a merged slope, the slope it joins ("Joins Slope 3") and, when its colour is raised, its steepness colour, e.g. "Red (joins Slope 3; blue on its own)";
- for a host, the slopes merged into it ("Joined by Slope 5, Slope 6");
- its mogul level as text ("Smooth", "Moguls level 1", "Moguls level 2", "Moguls level 3") and its days ungroomed;
- its snow level in whole centimetres;
- its build date and its age in whole days ("Unknown" for both when the build date is not known);
- its last groomed date, or "Never" when it has not been groomed since it was built;
- its last night's grooming result, when it has one: "Last night: Groomed", "Last night: Not groomed – grooming off", "Last night: Skipped – no maintenance garage", "Last night: Skipped – needs a winch groomer", "Last night: Skipped – no mechanic to drive" or "Last night: Skipped – no groomer had time left"; while tonight's run is under way and the slope is planned but not finished, "Tonight: Planned";
- a Grooming switch, on or off, of at least 44×44 reference pixels.

The panel MUST update while open, also when the morning changes the mogul level, when a night run is planned or a slope is groomed, and when the network changes a merged slope's colour.

#### Scenario: Panel values
- **GIVEN** a blue slope 7 built on 1 December 2026 with grooming off, today 7 December 2026
- **WHEN** the player opens its panel
- **THEN** it shows "Slope 7", "Blue, currently skis as red", "Moguls level 1", 6 days ungroomed, built 1 December 2026, age 6 days, last groomed "Never", "Last night: Not groomed – grooming off" and the Grooming switch off

#### Scenario: Freshly groomed
- **WHEN** the panel of a slope groomed in the last night is opened
- **THEN** it shows "Smooth", yesterday's date as last groomed and "Last night: Groomed"

#### Scenario: Skipped slope
- **GIVEN** a slope with grooming on that no groomer had time for last night
- **WHEN** the player opens its panel
- **THEN** it shows "Last night: Skipped – no groomer had time left"

#### Scenario: New slope
- **GIVEN** a slope built today, before its first night run
- **WHEN** the player opens its panel
- **THEN** no "Last night" line is shown

#### Scenario: Merged slope
- **GIVEN** slope 5 has a blue steepness colour and is merged into slope 3, whose way on is red
- **WHEN** the player opens slope 5's panel
- **THEN** it shows "Red (joins Slope 3; blue on its own)"

#### Scenario: Host slope
- **GIVEN** slopes 5 and 6 are merged into slope 3
- **WHEN** the player opens slope 3's panel
- **THEN** it shows "Joined by Slope 5, Slope 6"

### Requirement: Grooming switch in the panel

Tapping or clicking the Grooming switch SHALL toggle the slope's grooming at once, also while the game is paused, and the switch MUST show its state by text ("Grooming on" / "Grooming off") as well as by its position. No confirmation is needed.

#### Scenario: Switch off
- **WHEN** the player taps the Grooming switch of a slope with grooming on
- **THEN** the switch reads "Grooming off" and the slope is left out of the next night run

#### Scenario: Touch only
- **WHEN** the player uses only touch
- **THEN** they can select a slope, read all its conditions and switch its grooming
