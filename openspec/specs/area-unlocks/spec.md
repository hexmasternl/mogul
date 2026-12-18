# area-unlocks Specification

## Purpose

Decides when and how the play area grows: every lockable area has an unlock offer of requirements and a land price, and the player buys the next area once its requirements are met.

## Requirements

### Requirement: Every lockable area has an unlock offer

Every area in the reveal order SHALL have an unlock offer in one tunable settings table. An offer is a list of one or more requirements and a land and permit price in whole Taler. The start area has no offer. Loading settings in which a reveal-order area has no offer MUST fail with an error that names the area.

#### Scenario: Default offers
- **WHEN** the default settings are loaded
- **THEN** each of Lower slopes, West flank, East flank, Upper mountain and Summit has an offer with at least one requirement and a price above 0, and Foot of the mountain has none

#### Scenario: Missing offer
- **WHEN** settings are loaded in which the reveal order contains an area without an offer
- **THEN** loading fails and the error names that area

### Requirement: Requirement kinds

A requirement SHALL be one of these kinds, each with a target number:
- lifts built, optionally of one lift family (tow, chair, detachable)
- slopes built
- best daily skiers
- reputation of at least the target (0–100)
- buildings of one kind built
- research item done

A requirement MUST report its current value, its target, and whether it is met (current ≥ target).

#### Scenario: Lift family
- **GIVEN** a requirement of 1 chair lift, and a resort with 3 tow lifts and no chair lift
- **WHEN** the requirement is evaluated
- **THEN** its current value is 0, its target is 1, and it is not met

#### Scenario: Reputation threshold
- **GIVEN** a requirement of reputation at least 40
- **WHEN** it is evaluated with reputation 40
- **THEN** it is met

#### Scenario: Research before the research tree exists
- **GIVEN** a research requirement and a game without research
- **WHEN** it is evaluated
- **THEN** it is not met, and its current value is 0

### Requirement: Default offer values

The default table SHALL give each lockable area the requirements and price in the scenarios below. Reputation is on the 0–100 scale. The default table MUST NOT contain research requirements.

#### Scenario: Lower slopes
- **WHEN** the default offer for Lower slopes is read
- **THEN** it asks for 2 lifts, 3 slopes, 150 daily skiers and reputation 40, at Tl 750,000

#### Scenario: West flank
- **WHEN** the default offer for West flank is read
- **THEN** it asks for 4 lifts, 6 slopes, 300 daily skiers and reputation 50, at Tl 1,500,000

#### Scenario: East flank
- **WHEN** the default offer for East flank is read
- **THEN** it asks for 5 lifts, 1 chair lift, 500 daily skiers and reputation 60, at Tl 2,500,000

#### Scenario: Upper mountain
- **WHEN** the default offer for Upper mountain is read
- **THEN** it asks for 800 daily skiers, 1 Maintenance garage, 1 Rescue station and reputation 65, at Tl 4,000,000

#### Scenario: Summit
- **WHEN** the default offer for Summit is read
- **THEN** it asks for 1,000 daily skiers, 1 detachable lift and reputation 70, at Tl 6,000,000

### Requirement: Only the next area is offered

The offered area SHALL be the first area in the reveal order that is not yet revealed. When every area in the reveal order is revealed, there MUST be no offered area.

#### Scenario: New game
- **WHEN** a new game starts
- **THEN** the offered area is Lower slopes

#### Scenario: Revealed out of order
- **GIVEN** Lower slopes and East flank are revealed
- **WHEN** the offered area is asked for
- **THEN** it is West flank

#### Scenario: Final area
- **GIVEN** every area in the reveal order is revealed
- **WHEN** the offered area is asked for
- **THEN** there is none

### Requirement: Daily skier record

The game SHALL count, for each game day, the distinct visitors who rode at least one lift that day. The best daily skier count is the highest of these counts in the game so far, and MUST never go down.

#### Scenario: A visitor riding twice counts once
- **WHEN** one visitor rides two lifts three times in one day and no one else rides
- **THEN** that day's count is 1

#### Scenario: A bad day keeps the record
- **GIVEN** a best daily skier count of 180
- **WHEN** a day ends on which 40 visitors rode a lift
- **THEN** the best daily skier count is still 180

### Requirement: Progress stays current

The requirements of the offered area SHALL be re-evaluated whenever a lift, slope or building is built or removed, the reputation changes, a day's skier count is closed, or an area is revealed. Listeners MUST be told when the progress changed.

#### Scenario: Building a lift updates progress
- **GIVEN** the offered area needs 2 lifts and 1 lift is built
- **WHEN** a second lift is built
- **THEN** the lift requirement reports 2 of 2 and is met, and progress listeners are told

#### Scenario: Demolishing loses progress
- **GIVEN** every requirement of the offered area is met
- **WHEN** one of the counted lifts is demolished so the lift requirement is no longer met
- **THEN** the offer is no longer ready

### Requirement: Ready notification

The first time every requirement of an offered area is met, the game SHALL raise one info notification "<area name> is ready to buy". It MUST be raised at most once per area in a game, also when the offer becomes unready and ready again.

#### Scenario: Ready once
- **WHEN** the last requirement of Lower slopes is met
- **THEN** one notification "Lower slopes is ready to buy" is raised

#### Scenario: Ready again
- **GIVEN** the Lower slopes notification was raised, then a lift was demolished
- **WHEN** a lift is built again and every requirement is met again
- **THEN** no second notification is raised

### Requirement: Buying the next area

Buying SHALL be possible only for the offered area, only while every requirement is met, and only while the ledger can pay its price. A purchase MUST charge the price exactly once and reveal exactly the offered area. A refused purchase MUST change nothing and report why: requirements not met, too little money, or no area on offer.

#### Scenario: Successful purchase
- **GIVEN** every Lower slopes requirement is met and the balance is Tl 900,000
- **WHEN** the player buys the offered area
- **THEN** the balance is Tl 150,000, Lower slopes is revealed, and the offered area is West flank

#### Scenario: Requirements not met
- **GIVEN** Lower slopes needs 3 slopes, 2 are built, and the balance is Tl 5,000,000
- **WHEN** the player tries to buy
- **THEN** nothing is charged or revealed, and the reason is that the requirements are not met

#### Scenario: Too little money
- **GIVEN** every Lower slopes requirement is met and the balance is Tl 700,000
- **WHEN** the player tries to buy
- **THEN** nothing is charged or revealed, and the reason is too little money

#### Scenario: Double purchase
- **GIVEN** the player has just bought Lower slopes
- **WHEN** the same purchase is sent again for Lower slopes
- **THEN** nothing more is charged, and West flank is not revealed

#### Scenario: Nothing left to buy
- **GIVEN** every area in the reveal order is revealed
- **WHEN** the player tries to buy
- **THEN** nothing is charged, and the reason is that no area is on offer

### Requirement: Unlock progress is saved

A save SHALL contain the best daily skier count, the current day's skier count so far, and the areas whose ready notification was raised. Loading MUST restore them, so that a loaded game reports the same offer progress and raises no notification again.

#### Scenario: Round trip
- **GIVEN** a best daily skier count of 220 and a raised Lower slopes notification
- **WHEN** the game is saved and continued
- **THEN** the best daily skier count is 220, and meeting Lower slopes again raises no notification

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
