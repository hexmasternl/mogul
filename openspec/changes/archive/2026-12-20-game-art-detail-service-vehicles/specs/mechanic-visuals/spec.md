## MODIFIED Requirements

### Requirement: Riding

While a mechanic travels, a mechanic figure seated on their snowmobile SHALL move along the simulated route, on the terrain surface, facing the direction of travel. The figure MUST sit at the snowmobile model's seat point without passing through the cowling. The snowmobile's lamps MUST be lit while it moves and unlit while parked. Positions MUST be interpolated between simulation steps so it moves smoothly at any frame rate.

#### Scenario: On the way
- **WHEN** a mechanic rides from the garage to a top station
- **THEN** the figure and snowmobile move smoothly over the ground towards the station, nose first, with the figure on the seat and the headlight lit

#### Scenario: Parked at the station
- **WHEN** the mechanic has stopped at the top station and is working
- **THEN** the parked snowmobile's headlight and tail light are unlit
