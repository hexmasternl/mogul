# building-relocation Specification

## Purpose

Defines how the player moves a built building or parking lot to a new position and rotation: the Move action, its placement preview, price and validity, what the building keeps, and how it is saved.

## Requirements

### Requirement: Move in building panels

The details panel of every apartment, hotel, chalet, guesthouse, hostel, food and drink venue, retail building, service building, ski school, ski garden and parking lot SHALL have a Move button of at least 44 × 44 px that works with one tap or click. Lifts and slopes MUST NOT have a Move button.

#### Scenario: Move a hotel
- **WHEN** the player opens a hotel's details panel and taps Move
- **THEN** the move preview for that hotel starts and the hotel still stands in its old place

#### Scenario: No move for lifts
- **WHEN** the player opens a T-bar's details panel
- **THEN** it has Demolish but no Move

### Requirement: Move preview

Move SHALL open the same placement preview the building's build tool uses, with the building's own design, showing a ghost at the new position and rotation, its validity, its price and on-screen rotate, Confirm and Cancel buttons. The building's own footprint MUST NOT count as an obstacle for the preview. Cancel MUST leave the building where it was and change nothing.

#### Scenario: Overlapping its old spot
- **WHEN** the player moves a bar 5 m sideways so the ghost overlaps its current footprint
- **THEN** the preview is valid if nothing else blocks it

#### Scenario: Cancelled
- **WHEN** the player taps Move on a ticket office, drags the ghost and taps Cancel
- **THEN** the ticket office stands where it was and the balance is unchanged

### Requirement: Move follows the placement rules

A move preview SHALL apply every placement rule the building's build tool applies at the new spot (ground, slope, play area, other structures, slopes, building-specific rules) and MUST show the same reasons when it is invalid. Confirm MUST be disabled while the preview is invalid.

#### Scenario: On a slope
- **WHEN** the player moves the ghost of a restaurant onto a built slope
- **THEN** Confirm is disabled and the step bar gives the same reason as when building on a slope

### Requirement: Move price

Moving SHALL cost 25 % of the building's build value plus the clearing price at the new spot, shown in the step bar with its parts and rounded to whole Taler. Confirm MUST follow the "Cannot build without the money" rule, and confirming MUST charge exactly the shown price.

#### Scenario: Move a hotel
- **GIVEN** a hotel with a build value of Tl 4,000,000
- **WHEN** the player previews it on a spot that needs Tl 30,000 of clearing
- **THEN** the step bar shows Tl 1,030,000 (move Tl 1,000,000, clearing Tl 30,000)

#### Scenario: Not enough money
- **WHEN** the balance is Tl 500,000 and the move preview shows Tl 1,030,000
- **THEN** Confirm is disabled and the step bar says "Not enough money: Tl 1,030,000 needed."

### Requirement: A moved building keeps its state

On Confirm the building SHALL appear at the new position and rotation at once and keep its id, name, type, options, prices, stars, guests, staff, vehicles, build date, build value, revenue and statistics. Visitors inside MUST stay inside, and visitors walking to it MUST walk to the new spot. Its old ground MUST stay flat and cleared, and its old footprint MUST be free for new builds.

#### Scenario: Guests stay
- **GIVEN** a hotel with 30 stay guests and a nightly price of Tl 90
- **WHEN** the player moves it
- **THEN** it still has 30 guests and a nightly price of Tl 90, and its build date is unchanged

#### Scenario: Garage vehicles
- **WHEN** the player moves a maintenance garage with 2 snowmobiles parked
- **THEN** the snowmobiles stand in the garage's parking spots at the new spot

### Requirement: Moves are saved

A moved building's new position and rotation SHALL be saved, and loading MUST place it there. Saving, loading and saving again MUST give identical content.

#### Scenario: Round trip
- **WHEN** a game with a moved bar is saved and loaded
- **THEN** the bar stands at its new position and rotation
