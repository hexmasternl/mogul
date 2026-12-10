## MODIFIED Requirements

### Requirement: Selecting any structure

While no build tool is active, a click or a tap on any built lift, slope, apartment, hotel, restaurant, bar, dancing, service building or parking lot SHALL select it and open its details panel. A camera drag MUST NOT select anything, and selecting another structure MUST replace the panel's contents.

#### Scenario: Tap a hotel
- **WHEN** the player taps a built hotel with no build tool open
- **THEN** that hotel's details panel opens

#### Scenario: Switch selection
- **WHEN** a hotel's panel is open and the player taps a bar
- **THEN** the panel shows the bar's details instead

#### Scenario: Drag over a building
- **WHEN** the player drags across an apartment to pan the camera
- **THEN** no panel opens

#### Scenario: Tap a slope
- **WHEN** the player taps a built slope with no build tool open
- **THEN** that slope's details panel opens

#### Scenario: Tap a parking lot
- **WHEN** the player taps a built parking lot with no build tool open
- **THEN** that parking lot's details panel opens

## ADDED Requirements

### Requirement: Slope facts

A slope's panel SHALL show its name, its colour, its length and its vertical drop. Slopes have no build date, running cost or revenue, so the panel MUST leave those common facts out instead of showing empty values.

#### Scenario: Slope panel
- **WHEN** the player opens a blue slope 850 m long with 210 m of vertical drop
- **THEN** the panel shows its name, Blue, 850 m and 210 m, and no build date, running cost or revenue

### Requirement: Parking lot facts

A parking lot's panel SHALL show, besides the common facts, its capacity in cars and the cars parked now. A parking lot built before build dates were recorded for parking lots MUST show "Before records" as its build date.

#### Scenario: Parking lot panel
- **WHEN** the player opens a parking lot with 120 spaces and 45 cars parked
- **THEN** the panel shows capacity 120 cars and 45 parked, with its running cost and build date
