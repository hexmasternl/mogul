# Spec Delta

## Purpose

Decides when the resort opens for the season, so the first visitors come as soon as the resort can take them, and gives a new resort a visible first week of guests.

## ADDED Requirements

### Requirement: The resort opens once it is ready

The resort SHALL be **ready** when it has at least one ski loop (a lift whose top connects to a slope that leads back to a lift, by the existing going-out rule) and at least one apartment, hotel or parking lot. The season's opening day MUST be the earlier of the first game day on which the resort is ready and the first Saturday of December. On the opening day and after it, the resort is open for the rest of the season.

#### Scenario: Ready in November
- **GIVEN** a new game on 1 November 2026
- **WHEN** the player completes a tow lift, a slope from its top back to its base, and an apartment on 3 November at 11:00
- **THEN** the resort opens on 3 November

#### Scenario: Not ready
- **GIVEN** a new game with a tow lift and an apartment but no slope
- **WHEN** the days of November pass
- **THEN** the resort does not open and no visitors arrive

#### Scenario: Fallback opening day
- **GIVEN** a resort that is never ready in November
- **WHEN** the first Saturday of December (5 December 2026) comes
- **THEN** the resort opens on that day, as before

#### Scenario: Stays open
- **GIVEN** a resort that opened on 3 November
- **WHEN** the player removes the only slope on 10 November
- **THEN** the resort stays open, the generator keeps creating arrivals, and stay guests stay in while there is no ski loop

### Requirement: Demand from an early opening

From an opening day before the first Saturday of December until 19 December, the season phase demand SHALL be the early-season demand of 0.3. Before the opening day it MUST be 0. The phases from 20 December onwards are unchanged.

#### Scenario: Early-season demand in November
- **GIVEN** a resort that opened on 3 November
- **WHEN** the season demand of 15 November is read
- **THEN** it is 0.3

### Requirement: Arrivals on the opening day

When the resort opens during the day, the day's arrivals SHALL be generated at that moment instead of at the next morning's generation. Stay guests MUST get arrival times between the opening moment and 20:00; when the resort opens at or after 20:00, the first arrivals are generated the next morning as usual. Day visitors MUST only be generated on the opening day when the resort opens before 10:00 and has a parking lot, with arrival times between the opening moment and 10:00.

#### Scenario: Opening at 11:00
- **GIVEN** a resort that becomes ready on 3 November at 11:00 with one apartment with 6 free beds
- **WHEN** it opens
- **THEN** at least one stay-guest group arrives in the apartment between 11:00 and 20:00 that day, and no day visitors come

#### Scenario: Opening at 21:00
- **GIVEN** a resort that becomes ready at 21:00
- **WHEN** it opens
- **THEN** no arrivals are generated that day, and the next morning's generation creates the first arrivals

### Requirement: First-week guest guarantee

On each of the first 7 days from the opening day, the generator SHALL create at least one stay-guest group when no other stay-guest group was created that day and an apartment or hotel has a free bed for the group's whole stay. The guaranteed group MUST follow the normal rules for group size, stay length and the nightly price: when its guests refuse the price, no group arrives and the refusal counts like any other.

#### Scenario: A quiet first day
- **GIVEN** a resort that opened today with one apartment with 6 free beds at its default nightly price
- **WHEN** the normal arrivals of the day create no group
- **THEN** one stay-guest group arrives in the apartment

#### Scenario: Overpriced
- **GIVEN** a resort in its first week whose only apartment is priced at four times its nightly value
- **WHEN** the day's guaranteed group is generated
- **THEN** the guests refuse, no group arrives, and the refusal counts towards the price Warning

#### Scenario: After the first week
- **GIVEN** a resort that opened 8 days ago
- **WHEN** the normal arrivals of the day create no group
- **THEN** no extra group is added

### Requirement: Opening notification

When the resort opens, the player SHALL get exactly one Info notification that the resort is open and the first guests are on their way. Its world location MUST be the accommodation of the first arriving stay-guest group, or the parking lot when only day visitors come, so the drawer offers **Show me**.

#### Scenario: Opening announced
- **WHEN** the resort opens on 3 November and the first group is booked into the Alpenrose apartment
- **THEN** one Info notification announces the opening, and Show me centres the camera on the Alpenrose apartment

### Requirement: The opening day is saved

The save game SHALL keep whether the resort is open, its opening day and the remaining guarantee days. A save without this data MUST load with the resort open when its date is on or after the first Saturday of December or the resort is ready, and with the guarantee days counted from that opening day.

#### Scenario: Round trip
- **GIVEN** a resort that opened on 3 November, saved on 5 November
- **WHEN** the save is loaded
- **THEN** the resort is open, its opening day is 3 November, and the guarantee runs until 9 November

#### Scenario: Older save
- **GIVEN** a save from before this change, dated 10 November, with a ski loop and a hotel
- **WHEN** it is loaded
- **THEN** the resort is open from 10 November and the game runs without errors
