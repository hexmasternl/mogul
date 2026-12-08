# resort-opening Specification

## Purpose

Decides whether the resort is open to the public. The player sets this, and it gates visitor arrivals. The first opening of a season gives a new resort its opening day, same-day arrivals and a visible first week of guests.

## Requirements

### Requirement: The player sets whether the resort is open

The resort SHALL have an open-to-public state that only the player changes. A new game MUST start closed. The state MUST NOT change by itself: not when the resort becomes ready, not on any calendar date, and not at the start of a new season.

#### Scenario: New game starts closed
- **WHEN** the player starts a new game
- **THEN** the resort is closed to the public

#### Scenario: Ready but closed
- **GIVEN** a closed resort on 3 November with a tow lift, a slope from its top back to its base and an apartment
- **WHEN** the days of November and December pass
- **THEN** the resort stays closed and no visitors arrive

#### Scenario: Open carries into the next season
- **GIVEN** a resort that is open on 30 April
- **WHEN** the game reaches 1 November of the next season
- **THEN** the resort is still open

### Requirement: No arrivals while closed

While the resort is closed, the visitor generator SHALL create no stay-guest groups and no day visitors. Guests who are already in the resort when it closes MUST stay: stay guests finish their booked stay and leave as usual, and day visitors leave at their usual time.

#### Scenario: Closing keeps current guests
- **GIVEN** an open resort with a stay-guest group booked until 12 November
- **WHEN** the player closes the resort on 9 November
- **THEN** no new groups arrive from then on, and the booked group stays until its departure on the morning of 12 November

### Requirement: Arrivals while open

While the resort is open, the visitor generator SHALL create arrivals by the normal rules: season demand, reputation, day of the week, price check, free beds and parking. An open resort that is not ready, with no ski loop or no apartment, hotel or parking lot, MUST get no visitors only because those rules give none.

#### Scenario: Open and ready
- **GIVEN** an open resort in its early season with a ski loop and an apartment with free beds at its default price
- **WHEN** the day's generation runs
- **THEN** stay-guest groups are created as the normal rules give

### Requirement: The first opening of a season

The first time the player opens the resort in a season (November to April), that game day SHALL become the season's opening day. From the opening day, the season's early-season demand applies. In that season, before the opening day, there is no demand.

#### Scenario: Opening day in November
- **GIVEN** a new game on 1 November 2026
- **WHEN** the player opens the resort on 3 November
- **THEN** 3 November is the season's opening day, and the season demand of 15 November is the early-season demand

#### Scenario: Reopening keeps the opening day
- **GIVEN** a resort that first opened on 3 November and was closed on 6 November
- **WHEN** the player opens it again on 10 November
- **THEN** the season's opening day is still 3 November

### Requirement: Arrivals on opening

When the resort opens during the day and no generation has run yet that day, the day's arrivals SHALL be generated at once. Stay guests MUST arrive between the opening moment and 20:00. Day visitors come only if it opens before 10:00 with a parking lot. Opening at or after 20:00 leaves arrivals to the next 06:00 run.

#### Scenario: Opening at 11:00
- **GIVEN** a closed resort on 3 November with a ski loop and an apartment with 6 free beds
- **WHEN** the player opens it at 11:00
- **THEN** at least one stay-guest group arrives in the apartment between 11:00 and 20:00 that day, and no day visitors come

#### Scenario: Opening at 21:00
- **WHEN** the player opens a closed, ready resort at 21:00
- **THEN** no arrivals are generated that day, and the next 06:00 run creates the first arrivals

### Requirement: At most one generation per day

The visitor generator SHALL run at most once per game day. The run happens at 06:00 when the resort is open then. Otherwise it happens at the first opening before 20:00. Closing and reopening the resort MUST NOT give a second run on the same day.

#### Scenario: Toggling on the same day
- **GIVEN** a resort that opened at 11:00 and got its same-day arrivals
- **WHEN** the player closes it at 12:00 and opens it again at 13:00
- **THEN** no further arrivals are generated that day

### Requirement: First-week guest guarantee

On each of the first 7 days from the season's opening day, the generator SHALL add one stay-guest group when that day's run created none and an apartment or hotel has free beds for the whole stay. The group follows the normal rules for size, stay length and price: if its guests refuse the price, no group comes and the refusal counts. Days the resort is closed get no group.

#### Scenario: A quiet first day
- **GIVEN** a resort that first opened today, with one apartment with 6 free beds at its default nightly price
- **WHEN** the day's normal arrivals create no group
- **THEN** one stay-guest group arrives in the apartment

#### Scenario: Overpriced
- **GIVEN** a resort in its first week whose only apartment is priced at four times its nightly value
- **WHEN** the day's guaranteed group is generated
- **THEN** the guests refuse, no group arrives, and the refusal counts towards the price Warning

#### Scenario: After the first week
- **GIVEN** a resort that first opened 8 days ago
- **WHEN** the day's normal arrivals create no group
- **THEN** no extra group is added

### Requirement: Opening notification

After the first opening of a season, the player SHALL get exactly one Info notification that the resort is open and the first guests are on their way. It is raised when the first group arrives. Its location MUST be that group's accommodation, or its parking lot for day visitors, so the drawer offers **Show me**. Reopening in the same season MUST NOT raise it again.

#### Scenario: Opening announced
- **WHEN** the player opens the resort on 3 November and the first group is booked into the Alpenrose apartment
- **THEN** one Info notification announces the opening, and Show me centres the camera on the Alpenrose apartment

#### Scenario: No second announcement
- **GIVEN** a resort whose opening was announced on 3 November and that was closed on 6 November
- **WHEN** the player opens it again on 10 November and a group arrives
- **THEN** no opening notification is raised

### Requirement: The open state is saved

The save game SHALL keep the open state, the season's opening day, the remaining guarantee days and whether the opening was announced. A save from before this change MUST load open only if it was already open: a recorded opening that says so or, without a record, a date on or after the season's first Saturday of December. Otherwise it loads closed.

#### Scenario: Round trip
- **GIVEN** a resort first opened on 3 November and saved on 5 November
- **WHEN** the save is loaded
- **THEN** the resort is open, its opening day is 3 November, and the guarantee runs until 9 November

#### Scenario: Older save that was open
- **GIVEN** a save from before this change whose opening record says the resort opened on 10 November
- **WHEN** it is loaded
- **THEN** the resort is open with 10 November as its opening day

#### Scenario: Older save that was not open
- **GIVEN** a save from before this change, dated 20 November, whose opening record says the resort is closed
- **WHEN** it is loaded
- **THEN** the resort is closed and stays closed until the player opens it
