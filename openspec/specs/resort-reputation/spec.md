# resort-reputation Specification

## Purpose

Defines the resort's reputation: a slow-moving value that follows the resort value and visitor ratings, is saved with the game, and drives how many and which visitors come and whether unsatisfied visitors leave.

## Requirements

### Requirement: Reputation value

The resort SHALL have a reputation from 0 to 100. A new game MUST start at 20, shown as "Unknown".

#### Scenario: New game
- **WHEN** the player starts a new game
- **THEN** the reputation is 20 and its label is "Unknown"

### Requirement: Nightly reputation update

Once each night the reputation SHALL move a fraction of the way towards a target. The target MUST combine the resort value and the average visitor day rating of that day. When no visitor ratings exist, the target MUST be the resort value alone.

#### Scenario: No visitors simulated
- **GIVEN** reputation 20 and resort value 70, with no visitor ratings
- **WHEN** a night passes
- **THEN** the reputation is above 20 and below 70

#### Scenario: Gradual change
- **GIVEN** reputation 20 and a resort value that stays at 70
- **WHEN** nights pass one after another
- **THEN** the reputation rises every night, never overshoots 70, and does not reach 70 within a single week

### Requirement: Reputation falls faster than it rises

For the same distance to its target, reputation SHALL fall faster than it rises.

#### Scenario: Asymmetric change
- **GIVEN** a reputation of 50
- **WHEN** one night passes with target 70, and separately one night with target 30
- **THEN** the fall towards 30 is larger than the rise towards 70

### Requirement: Reputation trend

The game SHALL keep the reputation of the last 7 nights so that its trend (rising, steady, falling) can be shown.

#### Scenario: Rising trend
- **WHEN** the reputation is more than 1 point higher than 7 nights ago
- **THEN** the trend is "rising"

### Requirement: Reputation is saved

The reputation and its 7-night history SHALL be written to the save file and restored on load, so a loaded game continues with the same reputation.

#### Scenario: Save and load
- **GIVEN** a game with reputation 47.3
- **WHEN** the game is saved and loaded again
- **THEN** the reputation is 47.3 and the trend is unchanged

### Requirement: Reputation factor for arrivals

The game SHALL expose a reputation factor for the visitor generator that maps reputation 0 to 0.3 and reputation 100 to 1.5, as documented in `docs/resort-value.md` and `docs/visitors.md` §6.

#### Scenario: End points
- **WHEN** the reputation is 0, and separately 100
- **THEN** the reputation factor is 0.3, and separately 1.5

### Requirement: Segment arrival weights

The game SHALL expose an arrival weight per visitor segment that is derived from that segment's appeal. The visitor generator uses it to shift the mix of arriving visitors towards segments the resort suits.

#### Scenario: Black-only resort
- **GIVEN** a resort with only black pistes
- **WHEN** the segment arrival weights are computed
- **THEN** the expert weight is higher than the beginner weight

### Requirement: Early leaving

The game SHALL expose an early-leave rule for the visitor simulation:
- a visitor whose mood falls below the documented threshold goes home early that day;
- a stay guest whose segment appeal stays below the documented threshold for three nights in a row ends the stay early.

#### Scenario: Unhappy day visitor
- **WHEN** a day visitor's mood falls below the early-leave threshold
- **THEN** the rule tells the simulation that the visitor leaves for the day

#### Scenario: Stay guest in a failing resort
- **WHEN** a stay guest's segment appeal has been below the stay threshold for three nights in a row
- **THEN** the rule tells the simulation that the guest ends the stay early

### Requirement: Major incident penalty

When a lift has a major incident (`lift-inspections`), the reputation SHALL drop at once by 3 points, not below 0. The nightly update then continues from the lowered value, and the 7-night history records the value of each night as before.

#### Scenario: Incident during the day
- **GIVEN** a reputation of 47.3
- **WHEN** a major incident is raised at 14:00
- **THEN** the reputation is 44.3 at once, and that night's update moves it from 44.3 towards its target

#### Scenario: Low reputation
- **GIVEN** a reputation of 2
- **WHEN** a major incident is raised
- **THEN** the reputation is 0

### Requirement: Visitor day ratings feed reputation

Every visitor day rating SHALL be recorded for the next nightly reputation update, so the mean day rating and the number of rated visitors in the reputation target come from the simulated visitors. Day ratings recorded since the last night MUST be saved, so saving and loading during the day does not change the next update.

#### Scenario: Happy guests raise the target
- **GIVEN** a resort value of 50 and 60 visitors whose day ratings average 80
- **WHEN** the night passes
- **THEN** the reputation target is 0.4 × 50 + 0.6 × 80 = 68

#### Scenario: Save during the day
- **GIVEN** 30 day ratings recorded today
- **WHEN** the game is saved, loaded and the night passes
- **THEN** the reputation is the same as without saving and loading
