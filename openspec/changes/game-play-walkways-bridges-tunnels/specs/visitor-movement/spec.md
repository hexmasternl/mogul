## ADDED Requirements

### Requirement: Walking takes the quickest way

A visitor who walks SHALL take the walk with the shortest walking time, where off-path walking goes at 1.2 m/s, walking on a walkway goes at 1.5 m/s, and every metre climbed adds 6 s. A resort without walkways MUST route visitors as before this change.

#### Scenario: Walkway beats the short cut
- **GIVEN** a hotel and a lift base 250 m apart in a straight line over a 20 m rise, and a 290 m walkway between them over the same rise
- **WHEN** a guest walks from the hotel to the lift
- **THEN** the guest takes the walkway, because 290 / 1.5 + 120 s is less than 250 / 1.2 + 120 s

#### Scenario: No walkways
- **GIVEN** a resort with no walkways
- **WHEN** visitors walk between places and lifts
- **THEN** they choose the same destinations and walks as before this change

### Requirement: Walkways extend walking

A visitor SHALL be able to reach a walkway off-path within 50 m of where they are, walk any distance along connected walkways, and leave it off-path within 50 m of where they are going, even when the start and the end are further apart than the walk radius or lie outside the valley. A walk along a walkway MAY go up or down the mountain.

#### Scenario: Far lift reached on foot
- **GIVEN** an apartment 700 m from a lift base, beyond the 300 m walk radius, with a walkway from 10 m in front of the apartment to 15 m from the lift base
- **WHEN** a guest goes out and that lift is the best choice
- **THEN** the guest walks to it along the walkway

### Requirement: Walkways are ways on from a slope

A walkway that connects a slope end zone to a lift base station, a building or a parking lot SHALL count as a green way on from that zone in route planning and in the easiest-way-down check, so visitors who end their run there are not stuck and the zone is not a dead end.

#### Scenario: End zone walked out
- **GIVEN** a slope whose end zone holds no lift entrance, and a walkway from inside that zone to a T-bar's base station
- **WHEN** a visitor skis the slope to its end
- **THEN** the visitor walks along the walkway to the T-bar and is not stuck

#### Scenario: Ski home
- **GIVEN** a slope whose end zone connects by walkway to a hotel
- **WHEN** a guest of that hotel heads home at the end of the day from the top of that slope
- **THEN** the guest may ski the slope and walk home along the walkway

### Requirement: Long walks lower mood

When a visitor's walk from leaving a place, a lift exit or a slope end to reaching their next lift queue, slope zone, building or parking lot takes more than 8 game minutes, their mood SHALL fall by a tunable amount and they MUST get a negative thought naming the destination, such as "Long walk to Dorfbahn." This requirement applies to the visitor mood and thoughts of the visitor inspection feature and MUST follow its rules for thoughts.

#### Scenario: Long walk
- **WHEN** a guest walks 12 game minutes from their apartment to the Dorfbahn queue
- **THEN** their mood falls and their thoughts include "Long walk to Dorfbahn."

#### Scenario: Short walk
- **WHEN** a guest walks 4 game minutes along a walkway to a lift
- **THEN** their mood does not change for the walk
