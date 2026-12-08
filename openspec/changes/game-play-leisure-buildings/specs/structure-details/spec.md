# Spec Delta

## MODIFIED Requirements

### Requirement: Selecting any structure

While no build tool is active, a click or a tap on any built lift, apartment, hotel, restaurant, bar, dancing, service building or leisure building SHALL select it and open its details panel. A camera drag MUST NOT select anything, and selecting another structure MUST replace the panel's contents.

#### Scenario: Tap a hotel
- **WHEN** the player taps a built hotel with no build tool open
- **THEN** that hotel's details panel opens

#### Scenario: Switch selection
- **WHEN** a hotel's panel is open and the player taps a bar
- **THEN** the panel shows the bar's details instead

#### Scenario: Tap an ice rink
- **WHEN** the player taps a built Ice rink with no build tool open
- **THEN** the Ice rink's details panel opens

#### Scenario: Drag over a building
- **WHEN** the player drags across an apartment to pan the camera
- **THEN** no panel opens

## ADDED Requirements

### Requirement: Leisure building facts

A leisure building's panel SHALL show, besides the common facts, its capacity, its opening hours, whether it is open now, the number of guests inside now, the number of visits today, the refusals in the last 7 days and the entry fee row (`leisure-visits`). The values MUST update while the panel is open.

#### Scenario: Spa in the evening
- **WHEN** the player opens a Spa & wellness at 18:00 with 12 guests inside
- **THEN** the panel shows its name, type, build date, running cost, revenue, capacity 50, open 14:00–21:00, "Open", 12 guests inside, the visits today, the refusals and the entry fee row
