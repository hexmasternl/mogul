## ADDED Requirements

### Requirement: Requirement goal sentence

Every requirement SHALL give a player-facing goal sentence that names the action and the target in words, built from its kind, its filter and its target. A lift requirement without a family MUST say which lift families count. A building requirement MUST use the building's catalogue name, and a research requirement the research item's name.

#### Scenario: Any lifts
- **WHEN** the goal sentence of a requirement of 2 lifts without a family is read
- **THEN** it is "Build 2 lifts (tow, chair or detachable)"

#### Scenario: Lift family
- **WHEN** the goal sentence of a requirement of 1 chair lift is read
- **THEN** it is "Build 1 chair lift"

#### Scenario: Daily skiers
- **WHEN** the goal sentence of a requirement of 150 best daily skiers is read
- **THEN** it is "Have 150 different skiers ride a lift on one day"

#### Scenario: Reputation
- **WHEN** the goal sentence of a requirement of reputation 40 is read
- **THEN** it is "Reach a reputation of 40 (out of 100)"

#### Scenario: Building
- **WHEN** the goal sentence of a requirement of 1 Maintenance garage is read
- **THEN** it is "Build 1 Maintenance garage"

### Requirement: Requirement hint

Every requirement kind SHALL have a short "how to" hint in plain words that says what counts towards it and how the player raises it. The hints MUST state that slopes count once built, that the daily skier count is the best single day of different visitors riding a lift, and that reputation changes overnight from visitors' day ratings.

#### Scenario: Daily skiers hint
- **WHEN** the hint of a daily skiers requirement is read
- **THEN** it says the count is the best day so far of different visitors riding at least one lift, and that more lifts, slopes and lodging bring more visitors

#### Scenario: Reputation hint
- **WHEN** the hint of a reputation requirement is read
- **THEN** it says reputation changes overnight from how visitors rate their day

### Requirement: Missing amount phrase

An unmet requirement SHALL give a short phrase of what is still missing, from its target minus its current value. A met requirement MUST give no phrase.

#### Scenario: One slope missing
- **GIVEN** a requirement of 3 slopes with 2 slopes built
- **WHEN** its missing phrase is read
- **THEN** it is "1 more slope"

#### Scenario: Reputation missing
- **GIVEN** a requirement of reputation 40 with reputation 31
- **WHEN** its missing phrase is read
- **THEN** it is "reputation +9"

#### Scenario: Met
- **GIVEN** a requirement of 2 lifts with 3 lifts built
- **WHEN** its missing phrase is read
- **THEN** there is none
