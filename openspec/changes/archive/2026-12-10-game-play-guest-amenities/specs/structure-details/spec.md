## ADDED Requirements

### Requirement: Amenity facts

Built amenities SHALL be selectable. Besides the common facts and a Show coverage toggle, the panel MUST show, updating while open: for a pass office the line, served today, average wait, gave up today and pass sales today and this season; for a locker room the lockers in use out of 80 and locker income today and this season; for a toilet block the visitors inside out of 6, the line and visits today.

#### Scenario: Pass office panel
- **WHEN** the player taps a Lift pass office that has served 300 visitors today
- **THEN** its panel opens and shows 300 served today, the average wait, the line and today's sales

### Requirement: Locker price row

A Locker room's panel SHALL show the locker price row: − and + buttons that change the resort-wide locker price by Tl 1 and a number field from 0 to 99. Keyboard shortcuts MUST be suppressed while the field has focus, and every control in an amenity's panel MUST be at least 44×44 reference pixels.

#### Scenario: Locker price by touch
- **WHEN** the player taps + twice in a Locker room's panel at a price of Tl 5
- **THEN** the locker price is Tl 7 for every Locker room

### Requirement: Lift windows in the lift panel

A lift's panel SHALL show its ticket window's people in line, visitors served today and pass sales today.

#### Scenario: Window figures
- **WHEN** the player opens the panel of a lift whose window sold 40 passes today
- **THEN** it shows 40 served today and their sales
