## MODIFIED Requirements

### Requirement: Walk to the nearest lift or slope

A visitor who goes out SHALL go from their accommodation or parking lot to the nearest lift base station or slope start zone they may use, measured as travel time: walking over the terrain, or riding the shuttle bus when that is quicker (see the `shuttle-bus` capability). Walking visitors MUST carry their skis or board.

#### Scenario: Two lifts
- **GIVEN** a hotel 150 m from lift A's base station and 600 m from lift B's base station, both usable by the guest, and no shuttle line
- **WHEN** the guest goes out
- **THEN** the guest walks to lift A

#### Scenario: Bus makes a far lift nearer
- **GIVEN** a hotel 40 m from a bus stop, lift A's base station 700 m away on foot, and lift B's base station 900 m away on foot but 50 m from a stop on the same line
- **WHEN** the guest goes out and the bus route to lift B takes less time than the walk to lift A
- **THEN** the guest rides the bus and goes to lift B
