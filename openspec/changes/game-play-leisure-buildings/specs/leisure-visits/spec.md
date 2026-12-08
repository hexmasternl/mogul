# Spec Delta

## ADDED Requirements

### Requirement: Entry fee per leisure building

Every built leisure building SHALL have an entry fee per visit in whole Taler, from 0 to 999, that the player sets. A newly built leisure building MUST start at its design's default entry fee.

#### Scenario: New spa
- **WHEN** the player builds a Spa & wellness
- **THEN** its entry fee is Tl 25

### Requirement: Entry fee row in the details panel

A leisure building's details panel SHALL show the entry fee with a − and a + button that change it by Tl 1 per tap, a field to type it, and the entry value next to it for comparison. Every button MUST be at least 44 × 44 reference pixels, and nothing MAY depend on hover, right-click or a keyboard shortcut. While the field has focus, game keyboard shortcuts MUST NOT act.

#### Scenario: Touch only
- **WHEN** the player taps + twice in an Ice rink's panel at Tl 8
- **THEN** the rink's entry fee is Tl 10 and the panel shows the entry value Tl 8 beside it

### Requirement: Opening hours

A leisure building SHALL accept visitors only between its opening and closing time. At closing time every visitor inside MUST leave and walk back to their accommodation.

#### Scenario: Spa before opening
- **WHEN** a stay guest looks for a leisure building at 11:00 and the resort has only a Spa & wellness
- **THEN** the spa is not chosen

#### Scenario: Closing time
- **GIVEN** guests inside an Ice rink at 20:55
- **WHEN** the clock passes 21:00
- **THEN** they leave the rink and walk back to their accommodation

### Requirement: Visitors accept or refuse the fee

When a visitor reaches a leisure building, they SHALL compare the entry fee with what they are willing to pay: the design's entry value × the reputation factor × the visitor's own tolerance between 0.85 and 1.25 (the same rule as accommodation prices). If the fee is higher, the visitor MUST NOT enter and the refusal is counted for that building. They then try their next destination, or walk home if they have none.

#### Scenario: Fee far above value
- **GIVEN** a Spa & wellness with an entry value of Tl 25 and a fee of Tl 100, at reputation 50
- **WHEN** 20 guests reach the spa
- **THEN** none of them enters

#### Scenario: Fair fee
- **GIVEN** a Spa & wellness with its fee equal to its entry value, at reputation 50
- **WHEN** 20 guests reach the spa
- **THEN** most of them enter

### Requirement: Capacity

A leisure building SHALL hold at most its design's capacity at the same time. A visitor who reaches a full building MUST NOT enter and MUST NOT pay. They try their next destination or walk home.

#### Scenario: Full ice rink
- **GIVEN** an Ice rink with 60 skaters inside
- **WHEN** another guest reaches it
- **THEN** the guest does not enter, pays nothing and moves on

### Requirement: Paying the fee and leisure income

A visitor who enters SHALL pay the entry fee once per visit. The amount MUST be added to the balance, booked as leisure income, and added to that building's revenue today and this season. A visitor inside a leisure building MUST NOT be drawn.

#### Scenario: Ten skaters
- **GIVEN** an Ice rink with a fee of Tl 8
- **WHEN** 10 guests enter it
- **THEN** the balance rises by Tl 80, leisure income today shows Tl 80 and the rink's revenue today is Tl 80

### Requirement: Preferences

When a visitor picks a leisure building, a guest staying in luxurious accommodation SHALL be at least twice as likely to pick a Spa & wellness as other guests, and a beginner or novice SHALL be at least twice as likely to pick an Ice rink as other guests. Other guests pick among open leisure buildings evenly.

#### Scenario: Luxury guests at the spa
- **GIVEN** a resort with one open Spa & wellness and one open Ice rink, and 200 evening outings each by guests in luxurious and in regular accommodation
- **WHEN** the leisure destinations are picked
- **THEN** the share of spa visits among luxurious guests is clearly higher than among regular guests

### Requirement: Day outlook

The visitor system SHALL read a day outlook each morning: Normal, Poor or Storm. On a Normal day every stay guest goes out to ski as before. On a Poor day about 50 % of stay guests go out, and on a Storm day about 10 %. The others stay in that day. Until a weather source provides the outlook, it MUST be Normal every day.

#### Scenario: Storm day
- **GIVEN** a resort with a lift and slope loop, 100 stay guests and a Storm outlook
- **WHEN** the morning passes
- **THEN** about 10 of them go out to ski and the others stay in

#### Scenario: No weather source
- **WHEN** a day starts without a weather source
- **THEN** the outlook is Normal and every stay guest goes out to ski

### Requirement: Stay-in guests use leisure buildings

A stay guest who does not ski on a day (no lift and slope loop, arrival in the afternoon, or kept in by the day outlook) SHALL, while leisure buildings are open, visit 1 to 3 of them during the day for 60 to 150 minutes each, returning to their accommodation in between and by 21:00. Without leisure buildings, they stay in their accommodation as before.

#### Scenario: Storm day at the spa
- **GIVEN** a Storm outlook, a Spa & wellness and 100 stay guests
- **WHEN** the day passes
- **THEN** guests who stayed in visit the spa between 14:00 and 21:00, pay its fee and are back in their accommodation by 21:00

#### Scenario: No leisure buildings
- **GIVEN** a Storm outlook and no leisure buildings
- **WHEN** the day passes
- **THEN** the guests who stayed in remain in their accommodation, except for evening venue visits

### Requirement: Leisure income and refusals are saved

A save SHALL contain the leisure income today and this season, each building's revenue today and this season, and its refusal count. Continuing the game MUST show the same figures.

#### Scenario: Save mid-season
- **WHEN** a game with an Ice rink that earned Tl 1,200 this season is saved and continued
- **THEN** the rink's revenue this season is still Tl 1,200

### Requirement: Deterministic visits

The same game state, seed and inputs SHALL give the same leisure visits, refusals and income at every game speed.

#### Scenario: Two runs
- **WHEN** the same day is simulated twice from the same save
- **THEN** both runs give the same leisure income and the same visits
