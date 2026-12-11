# resort-value Specification

## Purpose

Defines how the game values the resort as visitors see it: factor scores for its facilities and conditions, visitor segments that weigh those factors differently, and the combined resort value with stars and reasons.

## Requirements

### Requirement: Factor scores

The game SHALL compute a score from 0 to 100 for each of these factors: Terrain, Lift service, Piste quality, Snow conditions, Food & drink, Accommodation, Services and Value for money. Each factor's formula MUST be the one documented in `docs/resort-value.md`.

#### Scenario: Scores stay in range
- **WHEN** the factors are computed for any resort state, including an empty resort and a very large one
- **THEN** every available factor score is between 0 and 100 inclusive

#### Scenario: More uphill capacity raises lift service
- **GIVEN** a resort whose lifts carry fewer people per hour than the expected visitor demand
- **WHEN** a lift is added that raises the total uphill capacity
- **THEN** the Lift service score is higher than before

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

### Requirement: Visitor segments

The game SHALL value the resort per visitor segment. The segments are the five skill levels (beginner, novice, intermediate, advanced, expert) crossed with the four budgets (economy, standard, premium, luxury), plus a freerider profile. Each segment has a share of visitors and its own factor weights.

#### Scenario: Shares sum to one
- **WHEN** the segment table is loaded
- **THEN** the segment shares sum to 1 and the freerider profile's share is 5%

#### Scenario: Beginners value easy terrain
- **GIVEN** two resorts that differ only in that one has green pistes and the other has only black pistes of the same total length
- **WHEN** the segment appeals are computed
- **THEN** the beginner segments rate the resort with green pistes higher, and the expert segments rate the black-only resort at least as high

### Requirement: Freeriders value ungroomed terrain

For the freerider profile, the Piste quality factor SHALL score ungroomed pistes, moguls and powder positively instead of negatively.

#### Scenario: Mogul piste
- **GIVEN** a resort whose only red piste is left ungroomed and has moguls
- **WHEN** the segment appeals are computed
- **THEN** the freerider appeal is higher than with the same piste groomed, and the intermediate appeal is lower

### Requirement: Shortfalls weigh more than surpluses

A segment's appeal SHALL penalise a factor that falls below that segment's expectation more strongly than it rewards a factor that exceeds it by the same amount.

#### Scenario: Symmetric change, asymmetric effect
- **GIVEN** a segment with expectation 60 for a factor and every other factor fixed
- **WHEN** that factor scores 40 instead of 60, and separately 80 instead of 60
- **THEN** the drop in appeal at 40 is larger than the rise in appeal at 80

#### Scenario: Essentials cannot be bought with extras
- **GIVEN** a resort with no lifts and excellent food, accommodation and services
- **WHEN** the resort value is computed
- **THEN** the resort value is below 20

### Requirement: Resort value

The resort value SHALL be the share-weighted mean of the segment appeals, from 0 to 100. It MUST be shown together with a label and a star rating, using the bands in `docs/resort-value.md`.

#### Scenario: Stars from score
- **WHEN** the resort value is 72
- **THEN** the star rating and label are the ones the documented bands give for 72

### Requirement: Top reasons

Together with the resort value, the game SHALL report up to three reasons that hold it back most. Each reason names a factor and the segment it hurts most, in player-readable text, ordered by how much value it costs.

#### Scenario: Missing beginner terrain
- **GIVEN** a resort with only red and black pistes
- **WHEN** the reasons are computed
- **THEN** one of the reasons says that beginners have no suitable pistes

### Requirement: Recalculation

The game SHALL recompute the factors and the resort value once each night, after any change to the resort that affects a factor's inputs, such as building or removing a lift, and after a feature becomes available.

#### Scenario: Building a lift
- **WHEN** the player confirms a new lift
- **THEN** the resort value reflects the new lift without waiting for the night

#### Scenario: Feature becomes available
- **GIVEN** the medical centre is locked and a ski school with instructors is built
- **WHEN** the medical centre becomes available
- **THEN** the resort value reflects the larger services checklist without waiting for the night

### Requirement: Deterministic valuation

The same resort state and the same inputs SHALL always give the same factor scores, segment appeals, resort value and reasons, at every game speed.

#### Scenario: Repeat computation
- **WHEN** the resort value is computed twice for the same state
- **THEN** both results are identical

### Requirement: Rental in the Services checklist

For beginner and novice segments, the Services checklist SHALL include a rental item: 100 when a ski rental stands within 300 m straight-line of a ski school or ski garden, or when any ski rental is built and the resort has neither; 50 when ski rentals are built but none is that near; 0 when no ski rental is built. The rental item MUST NOT be part of the checklist for intermediate, advanced and expert segments.

#### Scenario: Rental beside the ski school
- **GIVEN** a ski school with instructors, a medical centre, and a Ski rental 120 m from the ski school
- **WHEN** Services is computed
- **THEN** beginners and novices score the rental item 100, and their Services equals that of intermediates

#### Scenario: No rental
- **GIVEN** a ski school with instructors and a medical centre, and no ski rental
- **WHEN** Services is computed
- **THEN** beginners and novices score Services lower than intermediates, and intermediates score it as before this change

#### Scenario: Rental far away
- **GIVEN** a ski garden, and a Slope-side rental 900 m from it
- **WHEN** Services is computed
- **THEN** beginners and novices score the rental item 50

### Requirement: Rental reason text

When Services is among a beginner or novice segment's top reasons and the rental item is that segment's lowest Services item, the reason text SHALL name the rental: "No ski rental for beginners" when none is built, or "The ski rental is far from the ski school" when one is built but none is near.

#### Scenario: No rental reason
- **GIVEN** a resort with a ski school with instructors, a medical centre and no ski rental, where Services is a top reason for beginners
- **WHEN** the reasons are shown
- **THEN** the Services reason reads "No ski rental for beginners"

### Requirement: Long queues lower lift service

The Lift service factor SHALL be multiplied by a queue multiplier from the previous complete day's average wait: 1.0 up to 5 min, 0.9 at 10 min, 0.7 at 20 min and 0.5 at 30 min or more, linear between those points. Before the first complete day of play the multiplier MUST be 1.0.

#### Scenario: Busy yesterday
- **GIVEN** a resort whose Lift service would score 80 and whose average wait yesterday was 20 min
- **WHEN** the factors are computed
- **THEN** Lift service scores 56

#### Scenario: Short waits
- **GIVEN** an average wait yesterday of 4 min
- **WHEN** the factors are computed
- **THEN** the queue multiplier does not change Lift service

### Requirement: Long-queue reason

When Lift service is one of the top reasons and its queue multiplier costs it more than capacity and comfort do, the reason SHALL read "Lift queues are too long (average wait N min)", with N the previous day's average wait in whole minutes.

#### Scenario: Queues hold the resort back
- **GIVEN** a resort with ample uphill capacity on paper, an average wait yesterday of 25 min, and Lift service among the top reasons
- **WHEN** the reasons are computed
- **THEN** the Lift service reason reads "Lift queues are too long (average wait 25 min)"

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

### Requirement: Toilets in the Services checklist

For every skill segment, the Services checklist SHALL include a toilets item: 100 × the share of lift base stations and slope end zones that are covered by toilets (a Toilet block or a food and drink venue within 300 m straight-line). While the resort has no lift and no slope, the toilets item MUST be left out of the checklist.

#### Scenario: Half covered
- **GIVEN** a resort with 2 lift base stations and 2 slope end zones, of which 2 have a Toilet block within 300 m
- **WHEN** Services is computed
- **THEN** the toilets item scores 50

#### Scenario: Adding a toilet helps
- **GIVEN** a resort with lifts and slopes and no toilets or venues
- **WHEN** the player builds a Toilet block beside a lift base station
- **THEN** Services rises for every skill segment

### Requirement: Lockers in the Services checklist

For every skill segment, the Services checklist SHALL include a lockers item: the ratio curve of (lockers in built Locker rooms ÷ (the day-visitor peak × 30 %)). While the day-visitor peak is 0, the lockers item MUST be left out of the checklist.

#### Scenario: Enough lockers
- **GIVEN** a day-visitor peak of 200 and one Locker room with 80 lockers
- **WHEN** Services is computed
- **THEN** the lockers item is the ratio curve of 80 ÷ 60 and scores 100

### Requirement: Toilet and locker reason texts

When Services is among a segment's top reasons and the toilets item is that segment's lowest Services item, the reason text SHALL read "No toilets near the slopes". When the lockers item is the lowest, it SHALL read "Not enough lockers".

#### Scenario: No toilets
- **GIVEN** a resort where Services is a top reason for intermediates and the toilets item is their lowest Services item
- **WHEN** the reasons are listed
- **THEN** the Services reason reads "No toilets near the slopes"

### Requirement: Lift access counts for Services

The Services factor's checklist SHALL include a Lift access item: the share of the resort's beds and parking spaces, together, whose building or lot lies within 300 m (straight line) of a lift base station, or within 150 m of a bus stop on a shuttle line that also stops within 150 m of a lift base station, times 100. A resort with no beds and no parking spaces MUST leave the item out of the checklist.

#### Scenario: Shuttle raises lift access
- **GIVEN** a resort with 100 beds next to a lift and 100 beds 1 km from every lift, and no shuttle line
- **WHEN** a shuttle line is created with stops within 150 m of the far beds and of a lift base, and the resort value is recalculated
- **THEN** Lift access rises from 50 to 100 and the Services score rises

#### Scenario: Nothing to reach
- **GIVEN** a resort with no beds and no parking lots
- **WHEN** the factors are computed
- **THEN** Lift access is not part of the Services checklist
