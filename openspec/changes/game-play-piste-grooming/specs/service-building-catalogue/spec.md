## MODIFIED Requirements

### Requirement: Vehicle kinds

The game SHALL know exactly 4 service vehicle kinds: piste groomer, winch groomer, snowmobile and snowmobile with rescue sled, each with a stable identifier and a player-facing name: "Piste groomer", "Winch groomer", "Snowmobile" and "Snowmobile with rescue sled". A Maintenance garage MUST still come with 2 piste groomers; a winch groomer only exists by converting one of them.

#### Scenario: Vehicle names
- **WHEN** the vehicle kinds are listed
- **THEN** they are "Piste groomer", "Winch groomer", "Snowmobile" and "Snowmobile with rescue sled", each with a different stable identifier

#### Scenario: New garage
- **WHEN** a Maintenance garage is built
- **THEN** it has 2 piste groomers and no winch groomer
