# Spec Delta

## ADDED Requirements

### Requirement: One model per design

Each leisure design SHALL have its own 3D model that fits its footprint, excluding roof overhangs. The Spa & wellness MUST read as a wellness building from the default camera distance: a two-storey building with large glass fronts and a steaming outdoor hot tub on a deck inside its footprint. The Ice rink MUST read as an outdoor rink: a white ice surface with low boards, a small warming hut with skate hire, and floodlight masts at the corners.

#### Scenario: Told apart from outside
- **WHEN** a Spa & wellness and an Ice rink stand next to a Regular restaurant at the default camera distance
- **THEN** each can be told apart by its outline and features

### Requirement: Alpine style from the shared palette

Both models SHALL follow the design system's alpine building style and use only the shared building palette and materials, like the food and drink and accommodation models.

#### Scenario: Shared materials
- **WHEN** the materials of the two leisure models are listed
- **THEN** each comes from the shared building palette

### Requirement: Floodlights after sunset

The ice rink's floodlights SHALL be lit from today's sunset until the rink closes, and unlit otherwise. The spa's windows MUST glow while it is open after sunset.

#### Scenario: Winter evening
- **GIVEN** a day whose sunset is at 16:45
- **WHEN** the clock is 17:00
- **THEN** the ice rink's floodlights are lit

#### Scenario: After closing
- **WHEN** the clock passes 21:00
- **THEN** the ice rink's floodlights are off

#### Scenario: Daytime
- **WHEN** the clock is 12:00
- **THEN** the ice rink's floodlights are off

### Requirement: Triangle budgets and levels of detail

Each model SHALL stay within the triangle budget the design system sets for a valley building of its size, and MUST have levels of detail like the food and drink models.

#### Scenario: Budget check
- **WHEN** an automated check counts the triangles of each leisure model's most detailed level
- **THEN** each is within its budget

### Requirement: Snow levels

Both models SHALL show the four snow levels on roofs and the warming hut like other buildings. The ice surface MUST stay clear of snow at every level.

#### Scenario: Heavy snow
- **WHEN** the snow level is the highest
- **THEN** the spa's and the warming hut's roofs carry snow and the ice surface is clear
