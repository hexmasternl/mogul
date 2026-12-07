# Spec Delta

## MODIFIED Requirements

### Requirement: Factors not available yet

A factor SHALL be reported as "not available yet" when its game system does not exist yet, or when none of the features that feed it is available (`feature-availability`). Such a factor MUST NOT score 0, and it MUST be left out of every weighting. The weights of the remaining factors are renormalised so they still sum to 1. The features that feed each factor are documented in `docs/resort-value.md`.

#### Scenario: No restaurant system yet
- **GIVEN** the game has no food and drink buildings
- **WHEN** the resort value is computed
- **THEN** Food & drink is reported as "not available yet" and the resort value equals the value computed from the other factors alone

#### Scenario: System exists but nothing is built
- **GIVEN** the lift system exists and the resort has no lifts
- **WHEN** the factors are computed
- **THEN** Lift service is available and scores 0

#### Scenario: Every feeding feature is locked
- **GIVEN** restaurants, bars and dancings are all locked
- **WHEN** the resort value is computed
- **THEN** Food & drink is reported as "not available yet" and the resort value equals the value computed from the other factors alone

#### Scenario: One feeding feature is available
- **GIVEN** only bars are available among the food and drink features and none is built
- **WHEN** the factors are computed
- **THEN** Food & drink is available and scores 0

### Requirement: Recalculation

The game SHALL recompute the factors and the resort value once each night, after any change to the resort that affects a factor's inputs, such as building or removing a lift, and after a feature becomes available.

#### Scenario: Building a lift
- **WHEN** the player confirms a new lift
- **THEN** the resort value reflects the new lift without waiting for the night

#### Scenario: Feature becomes available
- **GIVEN** the medical centre is locked and a ski school with instructors is built
- **WHEN** the medical centre becomes available
- **THEN** the resort value reflects the larger services checklist without waiting for the night

## ADDED Requirements

### Requirement: Every buildable system is valued

The live resort value SHALL value everything the player can build: lifts (Lift service, Value for money), slopes (Terrain, Value for money), apartments and hotels (Accommodation, and the beds in the peak demand), food and drink venues (Food & drink) and the service checklist buildings (Services). Built slopes MUST count as open pistes of their colour.

#### Scenario: Building a slope
- **GIVEN** a resort with a running lift and no slopes
- **WHEN** the player builds a green slope
- **THEN** the beginners' Terrain score rises above 0 and the resort value rises

#### Scenario: Building a hotel
- **GIVEN** a resort with apartments
- **WHEN** the player builds a hotel
- **THEN** its guest capacity counts as beds for Accommodation and for the peak demand

#### Scenario: Building a restaurant
- **GIVEN** a resort without food and drink venues
- **WHEN** the player builds a restaurant
- **THEN** its places count as seats and the Food & drink score rises above 0

#### Scenario: Lifts without slopes
- **GIVEN** a resort with running lifts, beds and services, but no slopes
- **WHEN** the resort value is computed
- **THEN** Terrain is available and scores 0, and the resort value is at most 15

### Requirement: Lift comfort relative to available lift types

Lift comfort SHALL be measured against the most comfortable available lift type: the capacity-weighted comfort divided by that type's comfort, capped at 1. This relative comfort MUST be used by Lift service and Value for money.

#### Scenario: Only drag lifts available
- **GIVEN** only the Button lift and the T-bar lift are available, and the resort runs only drag lifts
- **WHEN** Lift service is computed
- **THEN** the comfort part is at its maximum and Lift service equals the ratio curve score

#### Scenario: Detachable chairs available
- **GIVEN** the detachable chairlift is available and the resort runs only drag lifts
- **WHEN** Lift service is computed
- **THEN** the comfort part is below its maximum, as documented for drag lifts

### Requirement: Budget match only for available accommodation classes

Accommodation's budget match SHALL expect luxurious beds only when at least one luxurious accommodation feature is available. When none is available, every bed MUST fit every budget.

#### Scenario: No luxurious accommodation available
- **GIVEN** luxurious apartments and luxurious hotels are locked, and the resort has enough regular beds for the stay demand
- **WHEN** Accommodation is computed
- **THEN** premium and luxury guests score Accommodation the same as standard guests

#### Scenario: Luxurious accommodation available but not built
- **GIVEN** luxurious apartments are available and the resort has only regular beds
- **WHEN** Accommodation is computed
- **THEN** premium and luxury guests score Accommodation lower than standard guests

### Requirement: Services checklist follows available features

The Services checklist SHALL contain only items whose feature is available: ski school (ski school), first aid (rescue station or medical centre), parking (parking lot) and rental once it exists. When no item is available, Services MUST be "not available yet".

#### Scenario: First aid locked
- **GIVEN** the rescue station and the medical centre are locked, and a ski school with instructors is built
- **WHEN** Services is computed
- **THEN** Services scores 100

#### Scenario: First aid available but not built
- **GIVEN** the medical centre is available, and only a ski school with instructors is built
- **WHEN** Services is computed
- **THEN** Services scores below 100

### Requirement: Mountain seats only when a mountain venue is available

Food & drink SHALL require its share of seats on the mountain for the mountain bonus only when a venue that can stand on the mountain is available. Otherwise any resort with seats MUST receive the bonus.

#### Scenario: Only valley venues available
- **GIVEN** only valley venue designs are available and the resort has seats only in the valley
- **WHEN** Food & drink is computed
- **THEN** the score includes the mountain bonus

### Requirement: Reasons name only available features

The top reasons and the factor explanations SHALL name only available features. A reason or explanation MUST NOT ask the player to build a locked feature.

#### Scenario: Locked first aid
- **GIVEN** the rescue station and the medical centre are locked, and no ski school is built
- **WHEN** the reasons are computed
- **THEN** the Services reason mentions the ski school and does not mention first aid
