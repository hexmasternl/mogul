## MODIFIED Requirements

### Requirement: Step 1 places the base station

In step 1 the tool SHALL show a preview of the base station on the terrain and whether the spot is valid, with the reason if it is not: ground too steep to level for the station (`lift-station-levelling`), a levelling or footprint that touches something it may not, a building in the way, or outside the play area. When the station needs levelling, the preview MUST show its levelled area and blend band. The step bar MUST show "Place the base station", a **Confirm** button that is disabled while the spot is invalid, and a **Cancel** button. The station preview MUST turn to face a direction the player chooses with a rotate control.

#### Scenario: Levelled base spot
- **WHEN** the base station preview stands on ground steeper than its station allows, and levelling it stays within the limits
- **THEN** the preview is shown as valid with its levelled area and blend band, and Confirm is enabled

#### Scenario: Invalid base spot
- **WHEN** the base station preview stands where levelling would need more than 8 m of cut or fill
- **THEN** the preview is marked invalid with "Ground too steep to level for the base station.", and Confirm is disabled

### Requirement: Live figures and price

From step 2 on, the step bar SHALL show the line's total length, the length of each section, vertical rise, steepest gradient, number of towers, whether it has a mid-station, capacity and the total price with its parts (stations, line, clearing, and Terrain work when any station is levelled), updated whenever the preview changes and readable without hovering. The mid-station and end station MUST be levelled by the same rules as the base station, and the line checks MUST read the levelled ground.

#### Scenario: Price grows with a mid-station
- **WHEN** the player adds a mid-station to a previewed line on ground that needs no levelling
- **THEN** the shown price rises by the type's price per station

#### Scenario: Levelled end station
- **WHEN** the end station preview stands on ground steeper than its station allows, and levelling it stays within the limits
- **THEN** its levelled area is shown and the step bar shows a Terrain work part included in the total

### Requirement: Confirm builds the gondola

Confirming a valid line in step 3 SHALL build the gondola at once: the price is taken from the balance, every planned station levelling is applied, the stations, towers, cable and cabins appear, the trees in the corridor and the levelled areas are removed, the gondola is registered with its stations connected to the slope start and end zones they lie in, it starts running, and the tool ends. Confirm MUST be disabled when the balance does not cover the price, with the reason shown.

#### Scenario: Build
- **WHEN** the player confirms a valid Gondola 8 line with a mid-station
- **THEN** the gondola appears with the previewed stations and towers, cabins run through all three stations, and the Build button is shown again

#### Scenario: Build with levelled stations
- **WHEN** the player confirms a valid line whose base and end stations show a levelling
- **THEN** the ground under both stations and their aprons is levelled as previewed and the balance drops by the shown total
