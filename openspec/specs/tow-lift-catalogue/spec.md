# tow-lift-catalogue Specification

## Purpose

Defines the two tow lift types as data: how many riders a carrier takes, how fast the line runs, how far apart the carriers are, what capacity follows, and the limits on length, gradient and pole spacing that the line solver and build tool use.

## Requirements

### Requirement: Two tow lift types

The game SHALL offer exactly two tow lift types: **Button lift** and **T-bar**. Each type MUST have a stable id that never changes between versions and a display name.

#### Scenario: Catalogue contents
- **WHEN** the tow lift types are listed
- **THEN** there are exactly two, Button lift and T-bar

#### Scenario: Stable ids
- **WHEN** the type ids are read in two different game versions
- **THEN** each type has the same id in both

### Requirement: Carrier and speed values

Each type SHALL have these carrier and speed values:

| Value | Button lift | T-bar |
| --- | --- | --- |
| Riders per carrier | 1 | 2 |
| Maximum line speed | 2.5 m/s | 3.0 m/s |
| Nominal carrier spacing on the cable | 14 m | 20 m |

#### Scenario: Riders per carrier
- **WHEN** the two types are compared
- **THEN** a Button lift carrier takes 1 rider and a T-bar carrier takes 2

### Requirement: Line limits

Each type SHALL have these line limits. Length is measured along the line between the bullwheel centres; the cable gauge is the distance between the up and down cable.

| Value | Button lift | T-bar |
| --- | --- | --- |
| Length | 50–500 m | 300–1,500 m |
| Steepest gradient along the track | 30° | 30° |
| Nominal pole spacing | 30 m | 30 m |
| Cable gauge | 2.5 m | 3.2 m |

#### Scenario: Limits per type
- **WHEN** the line limits of the two types are read
- **THEN** they match the table above

### Requirement: Capacity follows from speed and spacing

A tow lift's capacity in people per hour SHALL be riders per carrier × 3600 / carrier interval, where the carrier interval is the carrier spacing divided by the current line speed. Capacity MUST change when the line speed changes, and the carrier spacing MUST stay fixed.

#### Scenario: Type figures use the nominal spacing
- **WHEN** the capacity of a type is shown before it is built
- **THEN** it uses the nominal spacing; a built lift uses its actual spacing, which is never smaller than the nominal one and less than 15% larger on any valid line

#### Scenario: Button lift at full speed
- **WHEN** a Button lift runs at 2.5 m/s
- **THEN** a carrier passes every 5.6 s and the capacity is about 643 people per hour

#### Scenario: T-bar at full speed
- **WHEN** a T-bar runs at 3.0 m/s
- **THEN** a carrier passes every 6.7 s and the capacity is 1,080 people per hour

#### Scenario: Slower line
- **WHEN** a T-bar's line speed is set to 1.5 m/s
- **THEN** its capacity is 540 people per hour and the carriers stay 20 m apart

### Requirement: Derived line figures

For any valid line, the game SHALL report its length, vertical rise, average gradient, steepest gradient, number of poles, number of carriers and ride time (length / line speed). These figures MUST be the same every time they are computed for the same stations on the same terrain.

#### Scenario: Ride time
- **WHEN** a 300 m Button lift runs at 2.5 m/s
- **THEN** its ride time is 120 s

#### Scenario: Repeatable figures
- **WHEN** the figures of the same line are computed twice
- **THEN** both results are equal
