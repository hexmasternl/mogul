# structure-details Specification

## Purpose

Defines how the player inspects any built structure: selecting a lift, apartment, hotel, food and drink building or service building, and the facts its details panel shows for each kind, including the build date.

## Requirements

### Requirement: Selecting any structure

While no build tool is active, a click or a tap on any built lift, slope, apartment, hotel, restaurant, bar, dancing, service building or parking lot SHALL select it and open its details panel. A camera drag MUST NOT select anything, and selecting another structure MUST replace the panel's contents.

#### Scenario: Tap a hotel
- **WHEN** the player taps a built hotel with no build tool open
- **THEN** that hotel's details panel opens

#### Scenario: Switch selection
- **WHEN** a hotel's panel is open and the player taps a bar
- **THEN** the panel shows the bar's details instead

#### Scenario: Drag over a building
- **WHEN** the player drags across an apartment to pan the camera
- **THEN** no panel opens

#### Scenario: Tap a slope
- **WHEN** the player taps a built slope with no build tool open
- **THEN** that slope's details panel opens

#### Scenario: Tap a parking lot
- **WHEN** the player taps a built parking lot with no build tool open
- **THEN** that parking lot's details panel opens

### Requirement: Panel works by touch alone

Every value in the details panel SHALL be visible without hovering, and every control MUST be a button or switch of at least 44×44 px that works with a single tap or click. Read-only fact rows are text, not controls: they MUST NOT react to a tap and need no 44×44 px hit target. No action in the panel MUST need a right-click or a keyboard shortcut.

#### Scenario: Touch only
- **WHEN** the player uses only touch
- **THEN** they can open the panel, read every value, use every control and close it

#### Scenario: Fact rows are not tap targets
- **WHEN** the player taps a read-only fact row such as the build date or running cost
- **THEN** nothing happens and the panel stays open

### Requirement: Common facts

Every structure's panel SHALL show its name and type, its build date, its running cost per game hour and its revenue today and this season. Revenue MUST show Tl 0 while the structure has earned nothing. The values MUST update while the panel is open.

#### Scenario: New restaurant
- **WHEN** the player opens a restaurant built today that has had no guests
- **THEN** the panel shows today's date as build date, its running cost per hour and revenue Tl 0

#### Scenario: Running cost changes
- **WHEN** the panel is open and the structure's running cost changes
- **THEN** the shown running cost changes without reopening the panel

### Requirement: Build date is recorded

Every lift and building SHALL record the game date on which it was built. A structure loaded from a save that has no build date MUST show "Before records" as its build date.

#### Scenario: Recorded date
- **WHEN** a T-bar is built on 3 December 2026 and its panel is opened later
- **THEN** the build date shows 3 December 2026

#### Scenario: Old save
- **WHEN** a save from before this change is loaded and a lift's panel is opened
- **THEN** the build date shows "Before records"

### Requirement: Lift facts

A lift's panel SHALL show, besides the common facts, its length along the line, its capacity in riders per hour at its current speed, its condition and band, its status, and its last maintenance as time ago ("3 days ago", "5 hours ago") or "Never".

#### Scenario: Never serviced
- **WHEN** the player opens a T-bar that has not been serviced since it was built
- **THEN** the panel shows its length, capacity per hour, condition, status and last maintenance "Never"

#### Scenario: Serviced earlier
- **WHEN** a mechanic finished servicing a lift 3 game days ago and its panel is opened
- **THEN** the last maintenance shows "3 days ago"

### Requirement: Accommodation facts

An accommodation building's panel (apartment, hotel, chalet, guesthouse or hostel) SHALL show, besides the common facts, its type, its capacity in guests, its current occupation in guests, its star rating, its options and the visitor budgets it suits ("Suits: economy", "Suits: economy, standard", "Suits: premium, luxury"). While no guests have stayed there, occupation MUST show 0 with the text "No guests yet".

#### Scenario: Hotel panel
- **WHEN** the player opens a Small Regular hotel with 18 rooms and no guests
- **THEN** the panel shows capacity 36 guests, occupation 0 with "No guests yet", its stars, its options and "Suits: economy, standard"

#### Scenario: Hostel panel
- **WHEN** the player opens a Medium hostel with 12 guests staying
- **THEN** the panel shows type Hostel, capacity 48 guests, occupation 12, its stars, its four options and "Suits: economy"

### Requirement: Food and drink facts

A restaurant's, bar's or dancing's panel SHALL show, besides the common facts, its number of seats, its opening hours, its status (`venue-opening-hours`) and the number of guests it had today. Revenue today and this season MUST show the venue's paid visits. A slopeside venue's panel MUST also show its party hours, and while it is not connected, the reason "Party closed: no slope to the valley". The values MUST update while the panel is open.

#### Scenario: Village pub
- **WHEN** the player opens a Village Pub
- **THEN** the panel shows its name, type, build date, running cost, revenue today and this season, seats, opening hours 16:30–21:00, its status and guests today

#### Scenario: Unconnected slopeside venue
- **GIVEN** a Snow Lounge whose party slope was deleted
- **WHEN** the player opens it at 17:00
- **THEN** the panel shows the status "Party closed: no slope to the valley"

### Requirement: Service building facts

A service building's panel SHALL show, besides the common facts, the vehicles based there. The maintenance garage panel MUST also keep its mechanics list with Hire mechanic and Dismiss, and its running cost MUST include the wages of its mechanics.

#### Scenario: Hiring raises the garage's running cost
- **WHEN** the player hires a mechanic at a garage whose panel is open
- **THEN** the mechanic is listed and the shown running cost rises by the mechanic's wage per hour

#### Scenario: Dismissing lowers it
- **WHEN** the player dismisses a mechanic and confirms
- **THEN** the mechanic is gone and the shown running cost drops by the same amount

### Requirement: Ski school facts

A ski school's panel SHALL show, besides the common facts: the number of instructors out of 10 with Hire instructor and Dismiss, the wage per instructor per day, the three lesson prices each with −, a number field and + (steps of Tl 5, limited to 0–999) and a note that they apply to every ski school, today's sessions with the busy instructors in each, today's pupils, today's refusals for "price" and "full", and the school's ski school income today and this season. Hire instructor MUST be disabled at 10 and Dismiss at 3; Dismiss MUST ask for confirmation. Every control MUST be usable by tap or click alone, at least 44 × 44 reference pixels, without hover or right-click.

#### Scenario: Hiring raises capacity and cost
- **WHEN** the player taps Hire instructor on a school with 3 instructors
- **THEN** the panel shows 4 instructors and the shown running cost rises by the wage per hour

#### Scenario: Price by touch
- **WHEN** the player taps + next to the Adult group price of Tl 55
- **THEN** the Adult group price is Tl 60 for every ski school

#### Scenario: Dismiss at minimum
- **WHEN** a school's panel shows 3 instructors
- **THEN** Dismiss is disabled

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

### Requirement: Slope facts

A slope's panel SHALL show its name, its colour, its length and its vertical drop. Slopes have no build date, running cost or revenue, so the panel MUST leave those common facts out instead of showing empty values.

#### Scenario: Slope panel
- **WHEN** the player opens a blue slope 850 m long with 210 m of vertical drop
- **THEN** the panel shows its name, Blue, 850 m and 210 m, and no build date, running cost or revenue

### Requirement: Parking lot facts

A parking lot's panel SHALL show, besides the common facts, its capacity in cars and the cars parked now. A parking lot built before build dates were recorded for parking lots MUST show "Before records" as its build date.

#### Scenario: Parking lot panel
- **WHEN** the player opens a parking lot with 120 spaces and 45 cars parked
- **THEN** the panel shows capacity 120 cars and 45 parked, with its running cost and build date
