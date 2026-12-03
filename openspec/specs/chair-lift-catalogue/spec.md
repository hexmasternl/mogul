# chair-lift-catalogue Specification

## Purpose

Defines the three fixed-grip chairlift types as data: how many seats a chair has, how fast the line runs, how far apart the chairs are, what capacity follows, and the cable gauge and line limits that the models, the running lift and the later line solver use.

## Requirements

### Requirement: Three fixed-grip chairlift types

The game SHALL offer exactly three fixed-grip chairlift types: **Double**, **Triple** and **Quad**. Each type MUST have a stable id that never changes between versions, a display name, and the values in the table below.

| Value | Double | Triple | Quad |
| --- | --- | --- | --- |
| Seats per chair | 2 | 3 | 4 |
| Maximum line speed | 3.2 m/s | 3.2 m/s | 3.2 m/s |
| Nominal chair spacing on the cable | 22.4 m | 24.0 m | 25.6 m |
| Cable gauge | 4.0 m | 4.6 m | 5.2 m |

#### Scenario: Catalogue contents
- **WHEN** the chairlift types are listed
- **THEN** there are exactly three, Double with 2 seats, Triple with 3 and Quad with 4, each with the values in the table

#### Scenario: Stable ids
- **WHEN** the type ids are read in two different game versions
- **THEN** each type has the same id in both

### Requirement: Line limits

Every chairlift type SHALL carry the limits a line of that type must meet: a length between the bullwheel centres of 300 to 2,000 m, a steepest gradient along the line of 45°, and a longest span between two supports of 250 m. The cable gauge is the distance between the up and down cable.

#### Scenario: Limits per type
- **WHEN** the limits of the Double, Triple and Quad are read
- **THEN** each has a length of 300–2,000 m, a steepest gradient of 45° and a longest span of 250 m

### Requirement: Faster than tow lifts, slower than detachables

Every fixed-grip chairlift type's maximum line speed SHALL be higher than that of every tow lift type and lower than 5 m/s, the line speed of a detachable chairlift.

#### Scenario: Speed between the tiers
- **WHEN** the maximum line speeds of the tow lift and chairlift types are compared
- **THEN** every chairlift type's maximum is above 3.0 m/s and below 5 m/s

### Requirement: Capacity follows from speed and spacing

A chairlift's capacity in people per hour SHALL be seats per chair × 3600 / chair interval, where the chair interval is the chair spacing divided by the current line speed. The type's figures use the nominal spacing; a built lift uses its actual spacing. Capacity MUST change with the line speed while the chair spacing stays fixed.

#### Scenario: Double at full speed
- **WHEN** a Double runs at 3.2 m/s
- **THEN** a chair passes every 7.0 s and the capacity is about 1,029 people per hour

#### Scenario: Triple at full speed
- **WHEN** a Triple runs at 3.2 m/s
- **THEN** a chair passes every 7.5 s and the capacity is 1,440 people per hour

#### Scenario: Quad at full speed
- **WHEN** a Quad runs at 3.2 m/s
- **THEN** a chair passes every 8.0 s and the capacity is 1,800 people per hour

#### Scenario: Slower line
- **WHEN** a Quad's line speed is set to 2.0 m/s
- **THEN** its capacity is 1,125 people per hour and the chairs stay 25.6 m apart

### Requirement: Derived line figures

For any chairlift line, the game SHALL report its length, vertical rise, average gradient, steepest gradient, number of towers, number of chairs, capacity and ride time (length / line speed). These figures MUST be the same every time they are computed for the same line.

#### Scenario: Ride time
- **WHEN** a 1,200 m Triple runs at 3.2 m/s
- **THEN** its ride time is 375 s

#### Scenario: Repeatable figures
- **WHEN** the figures of the same line are computed twice
- **THEN** both results are equal
