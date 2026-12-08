## MODIFIED Requirements

### Requirement: Two kinds of visitor

Every visitor SHALL be either a **stay guest**, who sleeps in one of the resort's accommodation buildings (apartment, hotel, chalet, guesthouse or hostel), or a **day visitor**, who comes by car to a parking lot and leaves the same day. Each visitor MUST belong to a group of 1 to 4 visitors that arrives, stays and leaves together, and MUST have a sex, a sport (ski or snowboard), a skill level and an appearance from the visitor character catalogue.

#### Scenario: A new stay guest group
- **WHEN** a group of stay guests is created
- **THEN** it has 1 to 4 members, each with a sex, sport, skill level and appearance, and all members share the same accommodation and stay

### Requirement: Stay guests appear inside their accommodation

Stay guests SHALL only arrive at an accommodation building with enough free beds for the whole group on every night of the stay. They MUST appear inside that building at their arrival time, which falls between 10:00 and 20:00 game time.

#### Scenario: Arrival in a hotel
- **GIVEN** a hotel with 10 free beds for the next 7 nights
- **WHEN** a group of 4 arrives for a 7-day stay
- **THEN** the 4 guests appear inside that hotel between 10:00 and 20:00, and the hotel has 6 free beds for those nights

#### Scenario: Arrival in a hostel
- **GIVEN** a hostel with 24 free beds
- **WHEN** a group of 2 arrives for a 5-day stay
- **THEN** the 2 guests appear inside that hostel and it has 22 free beds for those nights

#### Scenario: Full accommodation
- **GIVEN** every accommodation building is full
- **WHEN** the day's stay guests are generated
- **THEN** no stay guest arrives

## ADDED Requirements

### Requirement: Stay groups have a budget

Every stay group SHALL have one of the budgets economy, standard, premium or luxury, drawn when it books from its accommodation's budget mix: a lodging building's mix from `lodging-catalogue`, a Regular apartment or hotel 50 % economy and 50 % standard, and a Luxurious apartment or hotel 50 % premium and 50 % luxury. Day visitors have no budget yet. The budget MUST be saved with the group; a group loaded from an older save MUST get the budget drawn from its accommodation's mix, deterministically from the group's id.

#### Scenario: Regular apartment guests
- **WHEN** a group books a Regular apartment
- **THEN** its budget is economy or standard

#### Scenario: Older save
- **WHEN** a save from before this change with a stay group in a Luxurious hotel is loaded twice
- **THEN** both times the group has the same budget, premium or luxury
