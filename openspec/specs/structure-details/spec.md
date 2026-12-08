# structure-details Specification

## Purpose

Defines how the player inspects any built structure: selecting a lift, apartment, hotel, food and drink building or service building, and the facts its details panel shows for each kind, including the build date.

## Requirements

### Requirement: Selecting any structure

While no build tool is active, a click or a tap on any built lift, apartment, hotel, restaurant, bar, dancing or service building SHALL select it and open its details panel. A camera drag MUST NOT select anything, and selecting another structure MUST replace the panel's contents.

#### Scenario: Tap a hotel
- **WHEN** the player taps a built hotel with no build tool open
- **THEN** that hotel's details panel opens

#### Scenario: Switch selection
- **WHEN** a hotel's panel is open and the player taps a bar
- **THEN** the panel shows the bar's details instead

#### Scenario: Drag over a building
- **WHEN** the player drags across an apartment to pan the camera
- **THEN** no panel opens

### Requirement: Panel works by touch alone

Every value in the details panel SHALL be visible without hovering, and every control MUST be a button or switch of at least 44×44 px that works with a single tap or click. No action in the panel MUST need a right-click or a keyboard shortcut.

#### Scenario: Touch only
- **WHEN** the player uses only touch
- **THEN** they can open the panel, read every value, use every control and close it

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

A restaurant's, bar's or dancing's panel SHALL show, besides the common facts, its number of seats.

#### Scenario: Village pub
- **WHEN** the player opens a Village pub
- **THEN** the panel shows its name, type, build date, running cost, revenue and seats

### Requirement: Service building facts

A service building's panel SHALL show, besides the common facts, the vehicles based there. The maintenance garage panel MUST also keep its mechanics list with Hire mechanic and Dismiss, and its running cost MUST include the wages of its mechanics.

#### Scenario: Hiring raises the garage's running cost
- **WHEN** the player hires a mechanic at a garage whose panel is open
- **THEN** the mechanic is listed and the shown running cost rises by the mechanic's wage per hour

#### Scenario: Dismissing lowers it
- **WHEN** the player dismisses a mechanic and confirms
- **THEN** the mechanic is gone and the shown running cost drops by the same amount
