## ADDED Requirements

### Requirement: Land entry

The Resort menu SHALL have a **Land** entry with an icon and its label, directly below Settings, at least 44 reference pixels tall. Choosing it closes the menu and opens the Expansion panel. While an area is ready to buy, the entry MUST show a marker that is not colour alone (for example a dot with the text "Ready").

#### Scenario: Open the Expansion panel
- **WHEN** the player opens the Resort menu and taps Land
- **THEN** the Resort menu closes and the Expansion panel opens

#### Scenario: Ready marker
- **WHEN** every requirement of the offered area is met
- **THEN** the Land entry shows the ready marker

### Requirement: Resort pill shows the level

The Resort pill SHALL show the resort level as a small number badge next to its caption. With the badge, the HUD MUST still fit as the "HUD still fits with the Resort pill" requirement says.

#### Scenario: Level badge
- **WHEN** a new game starts
- **THEN** the Resort pill shows the badge 1

#### Scenario: Still fits
- **WHEN** the window is 1440×1080 at the largest UI scale and the level is 6
- **THEN** no HUD element overlaps another
