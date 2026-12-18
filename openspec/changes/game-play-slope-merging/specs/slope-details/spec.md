## MODIFIED Requirements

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
- a Grooming switch, on or off, of at least 44×44 reference pixels.

The panel MUST update while open, also when the morning changes the mogul level or the network changes a merged slope's colour.

#### Scenario: Panel values
- **GIVEN** a blue slope 7 built on 1 December 2026 with grooming off, today 7 December 2026
- **WHEN** the player opens its panel
- **THEN** it shows "Slope 7", "Blue, currently skis as red", "Moguls level 1", 6 days ungroomed, built 1 December 2026, age 6 days, last groomed "Never" and the Grooming switch off

#### Scenario: Freshly groomed
- **WHEN** the panel of a slope groomed in the last night is opened
- **THEN** it shows "Smooth" and yesterday's date as last groomed

#### Scenario: Merged slope
- **GIVEN** slope 5 has a blue steepness colour and is merged into slope 3, whose way on is red
- **WHEN** the player opens slope 5's panel
- **THEN** it shows "Red (joins Slope 3; blue on its own)"

#### Scenario: Host slope
- **GIVEN** slopes 5 and 6 are merged into slope 3
- **WHEN** the player opens slope 3's panel
- **THEN** it shows "Joined by Slope 5, Slope 6"
