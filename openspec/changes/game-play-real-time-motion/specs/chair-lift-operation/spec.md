## MODIFIED Requirements

### Requirement: Restraint bar pose

Each chair SHALL know how many of its places are taken, from zero up to its seat count, and the places taken MUST be the visitors who boarded it at the load line. A chair with nobody on it MUST show its bar up everywhere. A chair with riders MUST lower its bar 10 m after the load line and raise it 30 m before the top station's unloading point; at the unloading point its riders get off and its places are cleared. The game MUST still be able to set the number of riders on any chair on the up side (for tools and previews).

#### Scenario: Empty chairs
- **WHEN** an empty chair goes round the loop
- **THEN** its bar stays up the whole way

#### Scenario: Chair with riders
- **WHEN** two riders are set on a Quad chair as it leaves the load line
- **THEN** its bar goes down 10 m after the load line, goes up 30 m before the unloading point, and the chair is empty after the unloading point

#### Scenario: Visitors board a chair
- **WHEN** three visitors from the queue board a Quad chair at the load line
- **THEN** the chair has three places taken, lowers its bar 10 m after the load line, and the three visitors get off at the unloading point
