# parking-fees Specification

## Purpose

TBD - created by archiving change game-play-parking-lot-upgrade. Update Purpose after archive.

## Requirements

### Requirement: One parking fee for the resort

The resort SHALL have one parking fee per car per day that applies to every parking lot. The fee MUST be a whole number of Taler from 0 to 50, where 0 means parking is free. A new game MUST start with the default fee from the balance file (Tl 2).

#### Scenario: New game
- **WHEN** the player starts a new game
- **THEN** the parking fee is Tl 2 at every lot

#### Scenario: Out of range
- **WHEN** the player types 80 into the parking fee field
- **THEN** the field shows 50 and the fee is limited to Tl 50

### Requirement: Parking section in the Lift passes panel

The Lift passes panel SHALL have a **Parking** section below the passes with one row: the label "Parking fee per car per day", a price field, a − and a + button that change the fee by Tl 1 per tap, and the hint "Visitors pay up to about Tl X", where X is the willingness to pay at the current number of lifts, rounded to whole Taler. The fee MUST be applied and cancelled with the panel's Apply and Cancel buttons. Every button MUST be at least 44 × 44 reference pixels, and nothing in the section MAY depend on hover, right-click or a keyboard shortcut. While the fee field has keyboard focus, game keyboard shortcuts MUST NOT act on the keys typed. When the panel is opened from a lot's Parking fee button or a notification's Set parking fee action, the Parking section MUST be in view.

#### Scenario: Touch only
- **WHEN** the player opens the Lift passes panel, taps + on the parking fee three times from Tl 2 and taps Apply
- **THEN** the parking fee is Tl 5

#### Scenario: Hint follows the lifts
- **GIVEN** a resort with 11 built lifts
- **WHEN** the player opens the Parking section
- **THEN** it shows "Visitors pay up to about Tl 6"

#### Scenario: Cancel
- **WHEN** the player changes the parking fee and taps Cancel
- **THEN** the panel closes and the fee is as it was before

### Requirement: Willingness to pay grows with the lifts

What a car's visitors will pay for parking SHALL be the base willingness for the number of built lifts times the group's price tolerance. The base willingness MUST be piecewise linear through anchor points read from the balance file, and flat before the first and after the last anchor. The shipped anchors MUST be Tl 3 at 1 lift, Tl 6 at 11 lifts and Tl 10 at 26 lifts. Every built lift of any type counts, including lifts closed for works, counted when the car enters the map.

#### Scenario: Start
- **WHEN** a car enters at a resort with 1 lift and its group's tolerance is 1.0
- **THEN** its visitors will pay up to Tl 3

#### Scenario: Gradual increase
- **WHEN** a car enters at a resort with 6 lifts and its group's tolerance is 1.0
- **THEN** its visitors will pay up to Tl 4.50

#### Scenario: Large resort
- **WHEN** a car enters at a resort with 30 lifts and its group's tolerance is 1.0
- **THEN** its visitors will pay up to Tl 10

#### Scenario: Tolerance
- **WHEN** a car enters at a resort with 11 lifts and its group's tolerance is 0.85
- **THEN** its visitors will pay up to Tl 5.10

### Requirement: Cars that won't pay drive on

When a day visitor car enters the map and a connected lot with room is found for it, but the parking fee is above what its visitors will pay, the car SHALL NOT reserve a bay. It MUST drive along the roads to the end of that lot's entry road, turn there, and drive to one of the two ends of the main road, chosen at random, where it is removed. Its group never arrives in the resort, its members are added to the day's turned-away count, and the car is counted as a fee drive-on for that lot and the resort for the day. The check for a lot with room comes first: a car that finds no lot with room drives through as before, and is not a fee drive-on.

#### Scenario: Too expensive
- **GIVEN** a resort with 1 lift, a parking fee of Tl 5 and a connected lot with free bays
- **WHEN** a car with 3 visitors and tolerance 1.0 enters at the west end
- **THEN** it drives to the end of the lot's entry road, turns, leaves at a main road end, takes no bay, the turned-away count rises by 3, and the lot's fee drive-ons today rise by 1

#### Scenario: Fair fee
- **GIVEN** a resort with 1 lift, a parking fee of Tl 2 and a connected lot with free bays
- **WHEN** a car enters
- **THEN** it reserves a bay and parks

#### Scenario: Full first
- **GIVEN** every connected lot is full and the parking fee is Tl 50
- **WHEN** a car enters
- **THEN** it drives through as for a full resort, and no fee drive-on is counted

### Requirement: Cars pay the fee when they park

A car that reaches its bay SHALL pay the parking fee once, for that day, including cars of season-pass holders. The payment MUST be booked as Parking income with the lot it parked at. A fee of Tl 0 books nothing. Cars that drive through or drive on pay nothing.

#### Scenario: One payment per car
- **GIVEN** a parking fee of Tl 3
- **WHEN** a car parks in the morning and leaves in the afternoon
- **THEN** one Parking booking of Tl 3 with that lot is recorded for the car

#### Scenario: Season-pass holders pay
- **GIVEN** a parking fee of Tl 3
- **WHEN** a car of season-pass holders parks
- **THEN** a Parking booking of Tl 3 is recorded

### Requirement: Parking too expensive warning

When more than 10 cars have driven on because of the fee on one game day, the game SHALL raise a Warning notification titled "Parking too expensive", at most once per game day. Its message MUST name the fee and say that visitors are driving away because it is more than they will pay. It MUST carry the location of the lot with the most fee drive-ons that day for Show me (lowest id on a tie), and a **Set parking fee** action that opens the Lift passes panel at its Parking section. The threshold and the period MUST be read from the balance file.

#### Scenario: Eleventh car
- **GIVEN** 10 cars have driven on because of the fee today
- **WHEN** an 11th car drives on because of the fee
- **THEN** one Warning "Parking too expensive" is raised with Show me at the lot and a Set parking fee action

#### Scenario: Not yet
- **GIVEN** 10 cars have driven on because of the fee today
- **WHEN** the day ends without another fee drive-on
- **THEN** no "Parking too expensive" warning was raised that day

#### Scenario: Once a day
- **GIVEN** a "Parking too expensive" warning was raised this morning
- **WHEN** twenty more cars drive on because of the fee the same day
- **THEN** no further warning is raised that day

#### Scenario: Set parking fee
- **WHEN** the player taps Set parking fee in the warning's details
- **THEN** the drawer closes and the Lift passes panel opens with the Parking section in view

### Requirement: Parking fee is saved

The parking fee, the fee drive-ons of today per lot and for the resort, and whether the "Parking too expensive" warning was raised today SHALL be saved with the game and restored on load. A save from before the parking fee existed MUST load with the default fee and no fee drive-ons.

#### Scenario: Round trip
- **WHEN** the player sets the parking fee to Tl 7, saves and loads
- **THEN** the parking fee is Tl 7

#### Scenario: Load after a warning
- **GIVEN** a "Parking too expensive" warning was raised at 09:00 and the game was saved at 09:30
- **WHEN** the save is loaded and more cars drive on because of the fee before midnight
- **THEN** no further "Parking too expensive" warning is raised that day

#### Scenario: Older save
- **WHEN** a save from before the parking fee existed is loaded
- **THEN** the parking fee is Tl 2
