# structure-demolition Specification

## Purpose

Defines how the player demolishes a built lift, slope, building or parking lot: the Demolish action, the confirmation with refund and warnings, how the structure is removed safely, what happens to guests, staff and ground, and how it is saved.

## Requirements

### Requirement: Demolish in every details panel

The details panel of every built lift, slope, apartment, hotel, chalet, guesthouse, hostel, food and drink venue, retail building, service building, ski school, ski garden and parking lot SHALL have a Demolish button of at least 44 × 44 px that works with one tap or click. Tapping it MUST open the demolition confirmation and change nothing yet.

#### Scenario: Demolish a bar
- **WHEN** the player opens a bar's details panel and taps Demolish
- **THEN** the demolition confirmation for that bar opens and the bar still stands

#### Scenario: Touch only
- **WHEN** the player uses only touch
- **THEN** they can open any structure's panel, tap Demolish, read the confirmation and Confirm or Cancel

### Requirement: Demolition confirmation

The confirmation SHALL show the structure's name, its refund, any demolition fee and the net amount, the network warnings and the affected people, all readable without hovering, with on-screen Confirm and Cancel buttons. Cancel MUST change nothing.

#### Scenario: Cancelled
- **WHEN** the player taps Demolish on a T-bar and then Cancel
- **THEN** the T-bar still runs and the balance is unchanged

#### Scenario: Lift amounts
- **GIVEN** a T-bar with a build value of Tl 600,000, built 8 game months ago, at 80 % condition
- **WHEN** the player taps Demolish
- **THEN** the confirmation shows refund Tl 240,000, demolition fee Tl 30,000 and net Tl 210,000 to receive

### Requirement: Build value is recorded

Every lift, building and parking lot SHALL record its build value when it is built: the price charged for it without tree and rock clearing. A structure without a recorded build value (from an older save) MUST use the price the price list gives today for the same design, line or size, without clearing.

#### Scenario: Recorded value
- **WHEN** a hotel is built for Tl 4,120,000, of which Tl 120,000 is clearing
- **THEN** its build value is Tl 4,000,000

#### Scenario: Older save
- **WHEN** a save without build values is loaded and a T-bar's Demolish is tapped
- **THEN** its refund is based on what the price list charges today for a T-bar on the same line, without clearing

### Requirement: Resale share by age

The refund of a lift, building or parking lot SHALL be its build value × a resale share: 50 % in its first game year, 10 percentage points less for every full game year of age, never below 10 %. A structure without a build date MUST count its age from the start of the game. Refunds MUST be rounded to whole Taler.

#### Scenario: New hotel
- **WHEN** a hotel with a build value of Tl 4,000,000 built 3 game months ago is demolished
- **THEN** the refund is Tl 2,000,000

#### Scenario: Two years old
- **WHEN** the same hotel is demolished 2 game years and 3 months after it was built
- **THEN** the refund is Tl 1,200,000

#### Scenario: Floor
- **WHEN** a ticket office with a build value of Tl 80,000 is demolished 6 game years after it was built
- **THEN** the refund is Tl 8,000

### Requirement: Lift refund follows condition

A lift's refund SHALL also be multiplied by its condition (0 % to 100 %).

#### Scenario: Worn lift
- **WHEN** a Button lift with a build value of Tl 100,000, under one game year old, at 50 % condition is demolished
- **THEN** the refund is Tl 25,000

### Requirement: Lift demolition fee

Demolishing a lift SHALL cost a demolition fee of 5 % of its build value, at least Tl 5,000. Buildings, parking lots and slopes MUST NOT have a demolition fee.

#### Scenario: Minimum fee
- **WHEN** a Button lift with a build value of Tl 80,000 is demolished
- **THEN** the demolition fee is Tl 5,000

#### Scenario: No fee for a building
- **WHEN** a restaurant is demolished
- **THEN** the confirmation shows no demolition fee

### Requirement: Slopes refund nothing

Demolishing a slope SHALL give no refund and cost no fee.

#### Scenario: Slope
- **WHEN** the player taps Demolish on a blue slope that cost Tl 120,000
- **THEN** the confirmation shows refund Tl 0 and net Tl 0

### Requirement: Paying and receiving on confirm

Confirm SHALL book the net amount at once: a positive net as income, a negative net as an expense. When the net is negative, Confirm MUST be disabled while the net cost is more than the balance or the balance is below zero, with the same "Not enough money" text as a build.

#### Scenario: Income
- **WHEN** the balance is Tl 1,000,000 and the player confirms a demolition with net Tl 210,000
- **THEN** the balance becomes Tl 1,210,000

#### Scenario: Cannot pay the fee
- **GIVEN** a lift at 0 % condition whose net is −Tl 5,000 and a balance of Tl 3,000
- **WHEN** the player opens its demolition confirmation
- **THEN** Confirm is disabled and the confirmation says "Not enough money: Tl 5,000 needed."

### Requirement: Network warnings before demolishing

The confirmation for a lift or slope SHALL list what the demolition disconnects: every slope whose start zone would no longer be reached by any lift top or slope end, every lift whose top would have no slope starting there, and a warning when the resort would have no lift whose end connects to a slope that ends at a lift's queue. The player MUST still be able to confirm.

#### Scenario: Stranded slope
- **GIVEN** a T-bar whose top is the only way to reach the start zone of slope "Waldweg"
- **WHEN** the player taps Demolish on the T-bar
- **THEN** the confirmation lists "Waldweg can no longer be reached"

#### Scenario: Lift without a way down
- **GIVEN** a chairlift whose top has one slope leaving it
- **WHEN** the player taps Demolish on that slope
- **THEN** the confirmation lists the chairlift as having no way down

#### Scenario: Last loop
- **GIVEN** a resort with one T-bar and one slope from its top to its base
- **WHEN** the player taps Demolish on the T-bar
- **THEN** the confirmation warns that visitors will no longer ski at the resort

#### Scenario: Nothing disconnected
- **WHEN** the player taps Demolish on a hotel
- **THEN** the confirmation shows no network warnings

### Requirement: Lifts empty before they go

When a lift's demolition is confirmed, its queue SHALL close at once and the visitors in it choose again. A running lift MUST keep running until no riders are on it, then be removed with its stations, supports, line and carriers. A stopped lift MUST be removed at once. While emptying, the lift MUST NOT open again, cost running cost or take mechanic jobs.

#### Scenario: Riders finish
- **GIVEN** a running T-bar with 12 riders on the line and 30 visitors in its queue
- **WHEN** the player confirms its demolition
- **THEN** the queue empties at once, the 12 riders reach the top, and then the T-bar is gone

#### Scenario: Broken-down lift
- **GIVEN** a broken-down chairlift with riders on it
- **WHEN** the player confirms its demolition
- **THEN** its riders are placed at the station they were riding to and the chairlift is gone at once

### Requirement: Slopes empty before they go

When a slope's demolition is confirmed, no visitor SHALL start skiing it, and visitors who planned it choose again. Visitors already on it MUST finish their run, and the slope MUST be removed from the network and the map once nobody is on it.

#### Scenario: Skiers finish
- **GIVEN** a slope with 5 skiers on it
- **WHEN** the player confirms its demolition
- **THEN** no new skier enters it, the 5 skiers reach its end zone, and then the slope is gone

### Requirement: Visitors leave a demolished building

When a building's demolition is confirmed, it SHALL be removed at once. Visitors inside or queuing for it MUST be placed outside its entrance and choose what to do next. A parking lot's parked cars MUST move to another lot with free spaces, or leave with their visitors' day plans unchanged.

#### Scenario: Restaurant guests
- **WHEN** the player demolishes a restaurant with 20 visitors eating
- **THEN** the restaurant is gone and the 20 visitors stand at its former entrance and choose again

### Requirement: Stay guests are re-housed or refunded

Stay guests of a demolished accommodation SHALL move, group by group, to another accommodation with enough free beds for their remaining nights, at no extra charge. A group for whom no such accommodation exists MUST get its remaining nights refunded at the price it paid, booked as an accommodation expense, and leave the resort. The confirmation MUST show how many guests would be re-housed and the total refund.

#### Scenario: Re-housed
- **GIVEN** a hotel with 12 guests and another hotel with 20 free beds for the coming week
- **WHEN** the player demolishes the first hotel
- **THEN** the 12 guests stay in the other hotel for the rest of their stays and no money is refunded

#### Scenario: Refunded
- **GIVEN** a chalet with a group of 4 paying Tl 60 each per night with 3 nights left, and no other free beds
- **WHEN** the player demolishes the chalet
- **THEN** Tl 720 is booked as an accommodation expense and the group leaves the resort

### Requirement: Staff lose their base

Mechanics based at a demolished maintenance garage SHALL move to another garage with room for them, and ski instructors of a demolished ski school to another ski school with room. Staff for whom there is no room MUST be dismissed. The confirmation MUST list how many staff move and how many are dismissed.

#### Scenario: Last garage
- **GIVEN** one maintenance garage with 2 mechanics
- **WHEN** the player taps Demolish on it
- **THEN** the confirmation says 2 mechanics will be dismissed, and confirming dismisses them

### Requirement: Ground stays as it was left

Demolishing a structure SHALL NOT change the terrain: flattened ground MUST stay flat, cleared trees, boulders and rock outcrops MUST NOT return, and a demolished slope's cleared strip MUST stay clear. The freed footprint MUST be available for new builds straight away.

#### Scenario: Build on the old spot
- **WHEN** the player demolishes an apartment and then places a hotel on the same flattened spot
- **THEN** the hotel's price has no clearing for that spot and the placement is valid

### Requirement: Everything about the structure is removed

A demolished structure SHALL stop costing running costs, leave every list, total and search that counts built structures, and have its open maintenance jobs cancelled. Its id MUST NOT be reused for a new structure in the same game. Its details panel MUST close.

#### Scenario: Running cost stops
- **WHEN** a bar with a running cost of Tl 40 per hour is demolished
- **THEN** the next game hour books no running cost for it

#### Scenario: Panel closes
- **WHEN** the player confirms the demolition of a hotel from its panel
- **THEN** the details panel closes

### Requirement: Demolition is saved

A save SHALL contain every structure's recorded build value and every lift or slope that is still emptying for demolition. Loading MUST give a game where demolished structures are gone, emptying lifts and slopes finish emptying and are removed, and freed ids are not reused. A save without build values MUST load with the price-list fallback.

#### Scenario: Save while emptying
- **WHEN** a game is saved while a demolished chairlift still has riders on it, and the save is loaded
- **THEN** the chairlift's queue is closed, its riders reach their station, and then it is gone
