## ADDED Requirements

### Requirement: Who books a heli drop

When a visitor goes out to ski in the morning, after any rental and pass purchase, the visitor SHALL want a heli drop that day with a 30% chance, drawn from a seed of the visitor id and the day. This applies only to Expert visitors whose group budget is Premium or Luxury. A visitor who wants a drop SHALL book it only if all of these hold: a helipad has an open drop zone that is not grounded, the time is before 15:00, and the fee is at most Tl 450 × the group's tolerance. A visitor books at most one drop a day. Visitors without a budget (day visitors) count as Standard and MUST NOT book.

#### Scenario: Other visitors never book
- **GIVEN** a helipad with an open drop zone and good weather
- **WHEN** a day of visitors passes
- **THEN** no beginner, novice, intermediate or advanced visitor and no day visitor has booked a drop

#### Scenario: Fee too high
- **GIVEN** the fee is Tl 900 and an expert luxury visitor with tolerance 1.5 wants a drop
- **WHEN** the visitor decides
- **THEN** they do not book, ski as usual, and the helipad counts one refusal today

#### Scenario: Same result every run
- **GIVEN** the same save
- **WHEN** the morning is run twice
- **THEN** the same visitors book drops at the same drop zones

### Requirement: Choosing a drop zone and waiting

A visitor who books SHALL pick one of the open, not grounded drop zones by a seeded draw, with equal weights. They then walk to its helipad and wait in its lounge, in arrival order and grouped per drop zone.

#### Scenario: Walk to the pad
- **WHEN** an eligible visitor books a drop
- **THEN** they walk to the helipad instead of the first lift and are counted as waiting there

### Requirement: Flights depart and drop guests

A heli drop job for a drop zone SHALL be queued when 4 guests wait for it, or 15 game minutes after the first of them arrived, whichever comes first. No job starts before lift opening or after 15:00. A flight takes 3 game minutes of loading, the straight distance from pad to drop point at 180 km/h, and 3 game minutes of unloading, then the same distance back. The fee SHALL be paid by each guest at loading. Guests still waiting at 15:00 MUST leave without paying and ski as usual.

#### Scenario: Full flight
- **GIVEN** a drop point 6 km from the pad and 4 guests waiting for it at 10:00
- **WHEN** the job starts at 10:00
- **THEN** the guests pay at loading, are dropped at 10:08, and the helicopter is back at the pad at 10:10

#### Scenario: Partial flight after 15 minutes
- **GIVEN** 2 guests for a drop zone, the first arriving at 11:00
- **WHEN** no other guest arrives
- **THEN** a job with 2 guests is queued at 11:15

#### Scenario: Too late
- **GIVEN** guests waiting at 14:58 whose job cannot start before 15:00
- **WHEN** the clock passes 15:00
- **THEN** they leave the helipad without paying and go to a lift

### Requirement: Skiing the descent back into the network

Dropped guests SHALL ski the drop zone's descent at the expert slope speed and are drawn skiing along it. At the return point they MUST continue as visitors who reached that place at the end of a slope: they join that lift's queue or start that slope. From 16:00 they head home from there as usual.

#### Scenario: Back to the lift
- **GIVEN** a drop zone whose return point is a lift base station
- **WHEN** dropped guests reach the end of the descent
- **THEN** they join that lift's queue

### Requirement: Weather and danger ground flights

The game SHALL check every open drop zone every 10 game minutes, and again before a job starts. A drop zone is grounded for the first of these reasons that applies: "lightning" (the weather service reports thunder, once it does so), "strong wind" (the mean wind at the drop point's height and exposure is 50 km/h or more), "poor visibility" (the visibility category at the drop point is Poor or Whiteout), or "avalanche danger" (only once avalanche danger exists: the drop zone's area is at level 4 or more). A grounded drop zone MUST take no bookings and start no jobs. A flight already in the air SHALL complete. Guests waiting for a grounded drop zone leave without paying and ski as usual. A helipad is Grounded when all of its open drop zones are grounded.

#### Scenario: Wind grounds the flight
- **GIVEN** guests waiting for a drop zone
- **WHEN** the wind at its drop point rises to 55 km/h
- **THEN** no job starts for it, the waiting guests leave without paying, and the helipad shows "Grounded: strong wind" if it has no other flyable drop zone

#### Scenario: Peak inside the cloud
- **GIVEN** the cloud base is below the drop point and the visibility there is Poor
- **WHEN** the check runs
- **THEN** the drop zone is grounded for "poor visibility"

#### Scenario: Flight in the air finishes
- **GIVEN** a flight on its outbound leg
- **WHEN** the drop zone becomes grounded
- **THEN** the guests are still dropped and the helicopter returns

### Requirement: Grounding notification

When a helipad goes from not grounded to Grounded, the game SHALL raise one Warning notification "Heli-skiing grounded: <reason>" with Show me, which moves the camera to the helipad. No other notification for that helipad is raised until it has flown or been flyable again.

#### Scenario: One warning per spell
- **GIVEN** a helipad grounded by strong wind for three game hours
- **WHEN** the checks run during those hours
- **THEN** exactly one grounding notification was raised for it

### Requirement: Heli-skiing fee and income

The game SHALL have one resort-wide heli-skiing fee per guest per drop: default Tl 300, whole Taler from 0 to 2,000, set with − / + buttons in steps of Tl 10 in the Helipad panel. Fees SHALL be booked under a new income category **Heli-skiing**, per helipad, today and this season.

#### Scenario: Fees booked
- **GIVEN** the fee is Tl 300
- **WHEN** a flight with 4 guests loads
- **THEN** Heli-skiing income rises by Tl 1,200 for that helipad

#### Scenario: Price raised while waiting
- **GIVEN** a guest waiting when the fee is raised from Tl 300 to Tl 350
- **WHEN** their flight loads
- **THEN** they pay Tl 350

### Requirement: Heli state is saved

Waiting guests, guests on a descent with their progress, drops and refusals today, and the grounding state per helipad SHALL be saved and restored.

#### Scenario: Guest mid-descent
- **GIVEN** a guest halfway down a descent
- **WHEN** the game is saved and loaded
- **THEN** the guest continues from the same point on the descent
