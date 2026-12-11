## ADDED Requirements

### Requirement: Roads overlay button

The Overlays column SHALL include a Roads button after the other overlay buttons, at least 44×44 reference pixels, with a road icon and the label "Roads". It MUST always be available in a game. Clicking or tapping it MUST turn the roads overlay on, and clicking or tapping it while the roads overlay is on MUST turn it off, following the one-overlay-at-a-time rule.

#### Scenario: Turn the roads overlay on
- **GIVEN** the Overlays column is open and no overlay is on
- **WHEN** the player taps Roads
- **THEN** the roads overlay is shown, the Roads button is marked active by fill and ring, and the roads legend is shown

#### Scenario: Turn it off again
- **GIVEN** the roads overlay is on
- **WHEN** the player taps Roads again
- **THEN** no overlay is shown and no overlay button is marked active

#### Scenario: Switch from steepness to roads
- **GIVEN** the steepness overlay is on
- **WHEN** the player taps Roads
- **THEN** the steepness tint is gone and only the roads overlay is shown

### Requirement: Roads overlay tint

While the roads overlay is on, the ground of the whole map SHALL be tinted on a grid of at most 2 m cells: every cell of the road network (the valley road and every built road, 6 m wide) in the `road` colour, every cell of the base map's service road in the `service-road` colour with a hatch, and every other cell with a dimming tint so the roads stand out. The walking paths of the base map MUST NOT be tinted as roads.

#### Scenario: Valley road on a new game
- **GIVEN** a new game on the committed base map
- **WHEN** the roads overlay is on
- **THEN** every cell along the valley road from the map edge onto the valley floor is tinted in the road colour, without a gap, and the cells next to it that are not on the road are dimmed

#### Scenario: Service road
- **WHEN** the roads overlay is on
- **THEN** the service road from the valley edge to above the treeline is tinted and hatched in the service road colour, and the walking paths are only dimmed

### Requirement: Road cells

The roads overlay SHALL count a cell as a road cell when its centre lies within half the road's width of the road's centre line, and every cell the centre line passes through MUST count as well, so a road is never shown broken up.

#### Scenario: Exactly the road cells
- **GIVEN** the road network and the service road of a generated map
- **WHEN** the roads overlay classifies the map
- **THEN** a cell is a road cell exactly when its centre lies within 3 m of a road centre line or the centre line passes through it, and a service road cell by the same rule for the service road

### Requirement: Roads overlay legend

While the roads overlay is on, the legend SHALL be titled "Roads" and show a "Road" band with the label "Drivable, 6 m" and a "Service road" band with the label "Groomers only", each with its swatch and its own icon, so the bands never depend on colour alone.

#### Scenario: Roads legend
- **WHEN** the roads overlay is turned on
- **THEN** the legend shows "Road" and "Service road", each with a swatch, an icon and its label

### Requirement: Roads overlay follows the road network

While the roads overlay is on, the tint SHALL match the current road network within one second after a road is built or the network changes otherwise, at every game speed and while the game is paused.

#### Scenario: New road
- **GIVEN** the roads overlay is on
- **WHEN** the player builds a 120 m road from the valley road
- **THEN** within one second its cells are tinted in the road colour

#### Scenario: Road built while the overlay is off
- **GIVEN** the roads overlay is off
- **WHEN** the player builds a road and then turns the roads overlay on
- **THEN** the new road is tinted from the first frame the overlay is shown

### Requirement: Roads overlay colours

The `road` and `service-road` colours and the dimming tint SHALL come from design tokens with Day and Night values, and MUST switch with the theme in the same frame as the rest of the UI. The road colour MUST stand out against snow in both themes, with a contrast ratio of at least 3:1 against the snow colour of the theme.

#### Scenario: Night theme
- **GIVEN** the roads overlay is on
- **WHEN** the theme changes to Night
- **THEN** the road, service road and dimming tints and the legend swatches use their Night values in the same frame
