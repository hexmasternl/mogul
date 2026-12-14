## ADDED Requirements

### Requirement: Parking values in the balance file

The balance file SHALL hold, per parking lot type, its fixed base build price, its build price per space and its running cost per space per game hour, and for the parking fee: the default fee, the fee limits, the willingness anchors (number of lifts and Taler), the fee drive-on warning threshold and its period in game days. The simulation MUST read these values from the file and MUST NOT keep its own copy of them as code constants. The balance check MUST report willingness anchors that are not in rising order of lifts, a willingness that falls with more lifts, a default fee outside its limits, and a Large parking lot that costs less to build at its default size, or less to run per space, than a Parking lot.

#### Scenario: Willingness from the file
- **GIVEN** the balance file gives the anchor at 1 lift as Tl 3
- **WHEN** the file is changed to Tl 4 and a new game is started
- **THEN** at 1 lift a car with tolerance 1.0 will pay up to Tl 4 for parking

#### Scenario: Broken anchors
- **WHEN** the balance file gives Tl 8 at 11 lifts and Tl 6 at 26 lifts
- **THEN** the check reports that the parking willingness falls with more lifts

#### Scenario: Large lot cheaper
- **WHEN** the balance file prices a default Large parking lot below a default Parking lot
- **THEN** the check reports the parking lot price order
