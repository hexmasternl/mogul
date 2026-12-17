## MODIFIED Requirements

### Requirement: Slope details panel

The slope details panel SHALL use the details panel layout and show, all without hover:

- the slope's name ("Slope <id>");
- its colour as word and icon and, when it has moguls, its current colour, e.g. "Blue, currently skis as red";
- its mogul level as text ("Smooth", "Moguls level 1", "Moguls level 2", "Moguls level 3") and its days ungroomed;
- its snow level in whole centimetres;
- its build date and its age in whole days ("Unknown" for both when the build date is not known);
- its last groomed date, or "Never" when it has not been groomed since it was built;
- its last night's grooming result, when it has one: "Last night: Groomed", "Last night: Not groomed – grooming off", "Last night: Skipped – no maintenance garage", "Last night: Skipped – needs a winch groomer", "Last night: Skipped – no mechanic to drive" or "Last night: Skipped – no groomer had time left"; while tonight's run is under way and the slope is planned but not finished, "Tonight: Planned";
- a Grooming switch, on or off, of at least 44×44 reference pixels.

The panel MUST update while open, also when the morning changes the mogul level and when a night run is planned or a slope is groomed.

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
