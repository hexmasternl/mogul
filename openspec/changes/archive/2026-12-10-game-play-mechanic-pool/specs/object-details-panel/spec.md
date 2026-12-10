## MODIFIED Requirements

### Requirement: Maintenance garage details

The maintenance garage panel SHALL list each mechanic based there with their activity: "At the garage", "Riding to <lift>", "Servicing <lift>", "Repairing <lift>", "Driving groomer", "Driving groomer on <slope>" or "Returning". It MUST also show the number of lifts needing a repair or service and a **Manage mechanics** button of at least 44×44 reference pixels that opens the Staff panel. It MUST NOT offer Hire or Dismiss. At night, a groomer of the garage without a driver MUST show "No driver".

#### Scenario: Garage panel
- **WHEN** the player opens a garage with one mechanic servicing the Dorfbahn
- **THEN** the panel lists "Servicing Dorfbahn", offers Manage mechanics, and shows no Hire or Dismiss button

#### Scenario: Manage mechanics
- **WHEN** the player taps Manage mechanics
- **THEN** the Staff panel opens

#### Scenario: Groomer without driver
- **WHEN** the player opens a garage at night with one driven groomer and one without a driver
- **THEN** one groomer row shows its activity and the other shows "No driver"
