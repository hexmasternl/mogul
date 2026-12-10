## ADDED Requirements

### Requirement: Visitors have a name

Every visitor SHALL have a name made of a first name, from a fixed list for their sex, and a surname initial, such as "Lena K.". The name MUST be derived deterministically from the visitor's seed, so the same visitor has the same name after saving and loading and in a replay of the same save.

#### Scenario: Name after loading
- **WHEN** a game with the visitor "Lena K." is saved and loaded
- **THEN** that visitor is still called "Lena K."

### Requirement: Every group has a budget

Every visitor group SHALL have a budget of economy, standard, premium or luxury, shared by its members. A stay group MUST draw it from its accommodation's budget mix: a Regular apartment or hotel 50 % economy and 50 % standard, a Luxurious apartment or hotel 50 % premium and 50 % luxury, and other accommodation types by their own catalogue mix. A day-visitor group MUST have standard. The budget MUST be saved; a group loaded from an older save without one MUST get it drawn from its accommodation's mix, deterministically from the group's id.

#### Scenario: Regular apartment guests
- **WHEN** a group arrives at a Regular apartment
- **THEN** its budget is economy or standard

#### Scenario: Day visitors
- **WHEN** a day-visitor group arrives at a parking lot
- **THEN** its budget is standard

#### Scenario: Older save
- **WHEN** a save from before budgets with a stay group in a Luxurious hotel is loaded twice
- **THEN** both times the group has the same budget, premium or luxury
