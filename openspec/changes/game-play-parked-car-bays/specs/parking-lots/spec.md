## ADDED Requirements

### Requirement: Parked cars stand square in their bays

A parked car SHALL stand centred in its bay with its long axis along the bay's depth, square to its row of bays, with its nose towards the bay's back line (away from the lot's front edge). All parked cars in one row MUST face the same way. The facing MUST follow the lot's rotation, so it is the same in the lot's own frame whatever the lot's yaw. This MUST also hold for parked cars restored from a save and for cars added to a lot when an older save is loaded.

#### Scenario: Full lot
- **GIVEN** a lot where every bay holds a parked car
- **WHEN** the player looks at the lot
- **THEN** every car stands inside a marked bay, square to its row, and all cars face the lot's back edge

#### Scenario: Rotated lot
- **GIVEN** a lot built at a yaw of 0°, 15°, 45° or 90°
- **WHEN** cars park in its bays
- **THEN** each parked car faces along the lot's own −Z axis (its back edge), rotated with the lot

#### Scenario: Loaded from a save
- **GIVEN** a save with parked cars in a lot
- **WHEN** the game is loaded
- **THEN** the cars stand centred in their bays, square to their rows, facing the lot's back edge

### Requirement: Cars drive to their bay along the row

Inside a lot, a car SHALL drive from the entrance in straight legs parallel to the lot's edges: along the lot's centre line to the front line of its bay's row, along that front line to its bay, then straight into the bay. The last leg MUST run along the bay's depth and be at least 2 m long. A car leaving its bay MUST drive the same legs in reverse to the entrance. No leg of a car's route inside the lot may run diagonally to the lot's edges.

#### Scenario: Car parks in a back row
- **GIVEN** a lot with four rows of bays
- **WHEN** a car drives in to a bay in the back row
- **THEN** it drives from the entrance along the lot's centre line to the front line of the back row, along that line to its bay, and straight into the bay

#### Scenario: Car parks in the front row
- **WHEN** a car drives in to a bay in the front row
- **THEN** it drives from the entrance along the lot's front line to its bay and straight into it

#### Scenario: Car leaves
- **GIVEN** a parked car whose group has left the resort
- **WHEN** the car drives out
- **THEN** it drives the same legs in reverse order to the entrance and then follows the entry road

### Requirement: Drawn bays and car bays share one layout

The marked bays drawn on a lot and the bay positions cars park in SHALL come from one bay layout, so every bay a car can be given is a drawn bay and every parked car stands at the centre of a drawn bay. The number of drawn bays MUST equal the lot's spaces.

#### Scenario: Car on a drawn bay
- **GIVEN** a built lot of any allowed size and yaw
- **WHEN** a car parks in any of its bays
- **THEN** the car's position is the centre of a drawn bay
