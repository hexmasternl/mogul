## MODIFIED Requirements

### Requirement: Current colour

A slope's current colour SHALL be its colour (slope-network, including the raised colour of a merged slope) while its mogul level is 0, and one colour harder from mogul level 1: green becomes blue, blue becomes red, red becomes black, and black stays black and is named "Black (moguls)".

#### Scenario: Blue with moguls
- **GIVEN** a blue slope at mogul level 1
- **THEN** its current colour is red

#### Scenario: Black with moguls
- **GIVEN** a black slope at mogul level 2
- **THEN** its current colour is black, named "Black (moguls)"

#### Scenario: Raised merged slope with moguls
- **GIVEN** a slope with a blue steepness colour merged into a red way on, at mogul level 1
- **THEN** its current colour is black
