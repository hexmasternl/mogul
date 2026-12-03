# detachable-lift-catalogue Specification

## Purpose

Defines the three detachable chairlift types as data: seats per chair, line and station speed, chair spacing, the capacity and ride time that follow, the cable gauge and line limits, and the comfort and weather exposure values a lift has with and without covers.

## Requirements

### Requirement: Three detachable chairlift types

The game SHALL offer exactly three detachable types, each with a stable id, a display name and these values:

| | Quad | Six | Eight |
| --- | --- | --- | --- |
| Seats | 4 | 6 | 8 |
| Max line speed | 5.0 m/s | 5.0 m/s | 5.0 m/s |
| Chair spacing | 30 m | 36 m | 40 m |
| Cable gauge | 5.6 m | 6.2 m | 6.8 m |

#### Scenario: Catalogue contents
- **WHEN** the detachable chairlift types are listed
- **THEN** there are exactly three, Quad with 4 seats, Six with 6 and Eight with 8, each with the values in the table

#### Scenario: Stable ids
- **WHEN** the type ids are read in two different game versions
- **THEN** each type has the same id in both

### Requirement: Line limits

Every detachable type SHALL carry the limits a line of that type must meet: a length between the bullwheel centres of 800 to 3,000 m, a steepest gradient along the line of 45°, and a longest span between two supports of 300 m.

#### Scenario: Limits per type
- **WHEN** the limits of the Quad, Six and Eight are read
- **THEN** each has a length of 800–3,000 m, a steepest gradient of 45° and a longest span of 300 m

### Requirement: Faster than fixed-grip chairlifts

Every detachable type's maximum line speed SHALL be higher than that of every fixed-grip chairlift and tow lift type, and lower than 6 m/s, the line speed of a gondola.

#### Scenario: Speed between the tiers
- **WHEN** the maximum line speeds of the tow lift, fixed-grip and detachable types are compared
- **THEN** every detachable type's maximum is above every fixed-grip and tow lift maximum and below 6 m/s

### Requirement: Station speed follows the line speed

In the loading zone, the unloading zone and the turnaround of both stations, a detachable chair SHALL move at one fifth of the current line speed. At the maximum line speed of 5.0 m/s this is 1.0 m/s, walking pace.

#### Scenario: Station speed at full speed
- **WHEN** a Six runs at 5.0 m/s
- **THEN** its chairs pass the load line at 1.0 m/s

#### Scenario: Station speed on a slowed lift
- **WHEN** a Quad's line speed is set to 3.0 m/s
- **THEN** its chairs pass the load line at 0.6 m/s

### Requirement: Capacity follows from speed and spacing

A detachable chairlift's capacity in people per hour SHALL be seats per chair × 3600 / chair interval, where the chair interval is the chair spacing on the cable divided by the current line speed. The type's figures use the nominal spacing; a built lift uses its actual spacing. Slowing in the stations MUST NOT change the interval at which chairs pass the load line.

#### Scenario: Quad at full speed
- **WHEN** a Quad runs at 5.0 m/s
- **THEN** a chair passes the load line every 6.0 s and the capacity is 2,400 people per hour

#### Scenario: Six at full speed
- **WHEN** a Six runs at 5.0 m/s
- **THEN** a chair passes the load line every 7.2 s and the capacity is 3,000 people per hour

#### Scenario: Eight at full speed
- **WHEN** an Eight runs at 5.0 m/s
- **THEN** a chair passes the load line every 8.0 s and the capacity is 3,600 people per hour

#### Scenario: Slower line
- **WHEN** a Six's line speed is set to 3.0 m/s
- **THEN** its capacity is 1,800 people per hour and the chairs on the cable stay 36 m apart

### Requirement: Ride time includes the stations

A detachable chairlift's ride time SHALL be the time a chair takes from the load line to the unloading point, including slowing down, the slow zones and speeding up in the stations. Like the line, the time spent in the stations MUST scale with the line speed.

#### Scenario: Ride time at full speed
- **WHEN** a Six whose up side is 1,500 m long between the bullwheels runs at 5.0 m/s
- **THEN** its ride time is about 306 s, about 6 s more than at line speed the whole way

#### Scenario: Ride time at half speed
- **WHEN** the same Six runs at 2.5 m/s
- **THEN** its ride time is about 611 s

### Requirement: Derived line figures

For any detachable line, the game SHALL report its length, vertical rise, average gradient, steepest gradient, number of towers, number of chairs, capacity, ride time and whether it has covers. These figures MUST be the same every time they are computed for the same line.

#### Scenario: Repeatable figures
- **WHEN** the figures of the same line are computed twice
- **THEN** both results are equal

### Requirement: Comfort and weather exposure

Every detachable lift SHALL report a **comfort** value (0–100) and a **weather exposure** factor (0–1) for its riders, for later visitor and reputation rules to read. Without covers, comfort MUST be 60 and exposure 1.0. With covers fitted, comfort MUST be 80, and a rider under a closed cover MUST have exposure 0.3; under an open cover it stays 1.0.

#### Scenario: Open lift
- **WHEN** the comfort and exposure of a Quad without covers are read
- **THEN** comfort is 60 and exposure is 1.0 everywhere on the ride

#### Scenario: Covered lift
- **WHEN** the comfort of an Eight with covers is read, and the exposure of a rider whose cover is closed
- **THEN** comfort is 80 and the exposure is 0.3

#### Scenario: Covers raise comfort
- **WHEN** the same lift is read with and without covers
- **THEN** its comfort is higher with covers
