# object-details-panel Specification

## Purpose

Defines how the player opens information about built objects: selecting a lift or service building with a click or tap, and the edge-anchored details panel that shows the lift's condition and status or the maintenance garage's mechanics with hire and dismiss controls.

## Requirements

### Requirement: Selecting an object

While no build tool is active, a click or a tap on a lift (station, pole or cable) or on a service building SHALL select it and open its details panel. A camera drag MUST NOT select anything. Selecting another object MUST replace the panel's contents.

#### Scenario: Tap a lift
- **WHEN** the player taps a lift's pole with no build tool open
- **THEN** that lift's details panel opens

#### Scenario: Dragging the camera
- **WHEN** the player drags across a lift to pan the camera
- **THEN** no panel opens

#### Scenario: Build tool active
- **WHEN** the apartment build tool is open and the player taps a lift
- **THEN** no details panel opens

### Requirement: Details panel layout

The details panel SHALL be anchored to the right screen edge, scale with the UI scale, and MUST NOT overlap the HUD pills, notification drawer or Build button at 1280×720. Every control in it (buttons, switches, steppers, swatches, fields) MUST be at least 44×44 px; read-only fact rows are not controls and need no 44 px height. It MUST have a close button, and Escape MUST also close it.

#### Scenario: Close
- **WHEN** the player taps the panel's close button
- **THEN** the panel closes and nothing is selected

#### Scenario: Compact facts, full-size controls
- **WHEN** the player opens a lift's details panel at any UI scale
- **THEN** its read-only fact rows are shorter than 44 reference px, and its close button and every action button are at least 44×44 reference px

### Requirement: Lift details

The lift panel SHALL show the lift's name or type and its condition as a whole percentage with its band (Good, Worn, Poor, Critical). It MUST also show the lift's status: Running, Broken down, Closed for safety, Mechanic on the way, Being serviced, No certificate, or Awaiting inspection. It MUST also show the number of people in the queue, the wait now (in minutes, or Stopped) and the peak wait today. It MUST also show the Certificate section of `lift-inspections`. The panel MUST update while open.

#### Scenario: Mechanic arrives
- **WHEN** the panel of a broken-down lift is open and the claiming mechanic starts working
- **THEN** the status changes from "Mechanic on the way" to "Being serviced" without reopening the panel

#### Scenario: Queue grows while the panel is open
- **GIVEN** the open panel of a running lift with a capacity of 600 people per hour and 60 people in its queue
- **WHEN** the queue grows to 120 people
- **THEN** the panel shows Queue 120, Wait now 12 min, and a Peak wait today of at least 12 min, without reopening the panel

#### Scenario: Stopped lift
- **WHEN** the panel of a broken-down lift with people in its queue is open
- **THEN** Wait now reads Stopped

#### Scenario: Waiting for a re-inspection
- **WHEN** the panel of a serviced lift with a booked re-inspection is open
- **THEN** the status reads "Awaiting inspection" and Wait now reads Stopped

#### Scenario: Expired certificate
- **WHEN** the panel of a lift whose certificate expired and whose required work is not done is open
- **THEN** the status reads "No certificate"

### Requirement: Maintenance garage details

The maintenance garage panel SHALL list each mechanic based there with their activity: "At the garage", "Riding to <lift>", "Servicing <lift>", "Repairing <lift>", "Driving groomer", "Driving groomer on <slope>" or "Returning". It MUST also show the number of lifts needing a repair or service and a **Manage mechanics** button of at least 44×44 reference pixels that opens the Staff panel. It MUST NOT offer Hire or Dismiss. At night, a groomer of the garage without a driver MUST show "No driver".

#### Scenario: Garage panel
- **WHEN** the player opens a garage with one mechanic servicing the Dorfbahn
- **THEN** the panel lists "Servicing Dorfbahn", offers Manage mechanics, and shows no Hire or Dismiss button

#### Scenario: Manage mechanics
- **WHEN** the player taps Manage mechanics
- **THEN** the Staff panel opens

#### Scenario: Groomer without driver
- **WHEN** the player opens a garage at night with one driven groomer and one without a driver
- **THEN** one groomer row shows its activity and the other shows "No driver"

### Requirement: Confirming dismissal

Dismiss SHALL ask for confirmation with on-screen Confirm and Cancel buttons before the mechanic is dismissed. Cancel MUST change nothing.

#### Scenario: Cancelled
- **WHEN** the player taps Dismiss and then Cancel
- **THEN** the mechanic is still employed

### Requirement: Other service buildings

Selecting a rescue station or a medical centre SHALL open a details panel with the building's name and the vehicles based there, together with the rescue station or medical centre details. The medical centre panel MUST NOT offer hire controls. Both panels MUST update while open.

#### Scenario: Rescue station
- **WHEN** the player taps a rescue station
- **THEN** the panel shows "Rescue station" with its vehicles, Tl 200 per patroller per day and a Hire patroller button

#### Scenario: Medical centre
- **WHEN** the player taps a medical centre
- **THEN** the panel shows "Medical centre" with its treatment figures and no hire controls

### Requirement: Ski rental details

Selecting a Ski rental or Slope-side rental SHALL open a details panel with the building's name, the people in its line now, the visitors served today, its rental income today and the rental price row. The panel MUST update while open.

#### Scenario: Line grows while open
- **GIVEN** the open panel of a Slope-side rental with 4 people in its line
- **WHEN** 6 more rental visitors arrive
- **THEN** the panel shows 10 in line without reopening

### Requirement: Rental price row

The ski rental details panel SHALL show the resort-wide rental price per day with a − and a + button that change it by Tl 1 per tap, a field to type it, the rental value of Tl 30 beside it, and a note that the price applies to every rental. Every button MUST be at least 44 × 44 reference pixels and nothing MAY depend on hover, right-click or a keyboard shortcut. While the field has focus, game keyboard shortcuts MUST NOT act.

#### Scenario: Touch only
- **WHEN** the player taps + three times in a Ski rental's panel at Tl 25
- **THEN** the rental price is Tl 28 for every rental and the panel shows the rental value beside it

#### Scenario: Typing a price
- **WHEN** the player types 30 into the price field and presses Q while the field has focus
- **THEN** the field shows 30 and no game shortcut acts

### Requirement: Sports shop details

Selecting a Sports shop or Slope-side shop SHALL open a details panel with the building's name, its shoppers inside now out of its capacity, the visits and sales today, and its shop income today, with no price controls. The panel MUST update while open.

#### Scenario: Shop panel
- **WHEN** the player taps a Slope-side shop with 3 shoppers inside that has made 12 sales today worth Tl 105 to the resort
- **THEN** the panel shows "Slope-side shop", 3 / 8 shoppers, 12 sales and Tl 105 income today

### Requirement: Gondola details

A gondola's lift panel SHALL show, in addition to the lift details, its type, whether it has a mid-station, that it carries riders up and down, and a cabin colour choice of the six cabin colours as swatches of at least 44×44 px, each with a text name and the current one marked by more than colour alone. Choosing a swatch MUST change the lift's cabin colour at once.

#### Scenario: Recolour from the panel
- **WHEN** the player opens a gondola's panel and taps the third colour swatch
- **THEN** every cabin of that gondola shows the third colour and the swatch is marked as current with a check mark

#### Scenario: Mid-station shown
- **WHEN** the player opens the panel of a gondola with a mid-station
- **THEN** the panel says it has a mid-station and that it carries riders up and down

### Requirement: Groomers in the garage panel

The maintenance garage panel SHALL also list the garage's 2 groomers with their kind ("Standard groomer" or "Winch groomer") and activity: "At the garage", "Driving to <slope>", "Grooming <slope>" or "Returning". The rows MUST update while the panel is open.

#### Scenario: Groomers in the panel
- **WHEN** the player opens a garage at night while one groomer grooms Slope 3 and the other is at the garage
- **THEN** the panel lists "Standard groomer: Grooming Slope 3" and "Standard groomer: At the garage"

### Requirement: Make winch groomer

Once `research.snow.winch-groomer` is invented, each standard groomer row in the garage panel SHALL have a "Make winch groomer" button of at least 44×44 reference pixels that shows the price and asks for Confirm or Cancel. Confirm MUST convert the groomer; Cancel MUST change nothing. Before the invention the button MUST NOT be shown.

#### Scenario: Winch conversion offered
- **GIVEN** `research.snow.winch-groomer` is invented
- **WHEN** the player opens a garage with 2 standard groomers at home
- **THEN** each groomer row has a "Make winch groomer" button showing Tl 40,000

#### Scenario: No conversion before research
- **WHEN** the player opens a garage before the winch groomer is invented
- **THEN** no "Make winch groomer" button is shown

### Requirement: Lift hours status

Besides the statuses of *Lift details*, the lift panel SHALL show the status "Closing" while a lift empties after closing, and "Closed – opens 08:30" (with the opening time from the lift hours) while an able lift is stopped by the lift hours; Wait now then reads Closed. A fault or works status MUST take precedence over both. The panel MUST update while open.

#### Scenario: Closing time
- **GIVEN** the open panel of a running lift with 20 people in its queue
- **WHEN** the clock passes 17:30
- **THEN** the status reads "Closing" while the queue empties, and "Closed – opens 08:30" with Wait now Closed once the lift has stopped, without reopening the panel

#### Scenario: Broken down after closing
- **WHEN** the panel of a lift that broke down and is not repaired is open at 19:00
- **THEN** the status reads "Broken down", not "Closed – opens 08:30"

#### Scenario: Before opening
- **WHEN** the panel of a working lift is opened at 08:10
- **THEN** the status reads "Closed – opens 08:30" and Wait now reads Closed

### Requirement: Details panel height follows content

The details panel's height SHALL follow its content: a panel with few facts MUST be shorter than one with many, and no panel MUST be taller than the free space between the top HUD row and the bottom bar. When the content is taller than that maximum, only the panel's body MUST scroll; the title bar and any confirmation strip MUST stay visible.

#### Scenario: Short content gives a short panel
- **WHEN** the player opens the panel of a structure with five facts and no blocks at 1280×720
- **THEN** the panel is only as tall as its title bar, facts and actions, and is shorter than the panel of a lift with its upgrades and certificate blocks

#### Scenario: Long content scrolls
- **WHEN** the player opens a panel whose content is taller than the free space between the top HUD row and the bottom bar
- **THEN** the panel's height stops at that maximum, its body scrolls by wheel, scrollbar or touch drag, and the title bar with its close button stays visible

### Requirement: Details panel look

The details panel SHALL follow the design system's details panel component: a `dusk` title bar with the title in `gold` display type, and a `surface-200` body with `ink` text, using the token values of the active theme and no fixed colours. Read-only facts MUST be compact key/value rows: a small muted key, a stronger value aligned right, and a small gap between rows.

#### Scenario: Colours follow the theme
- **WHEN** the player opens a details panel in the Day theme and then switches to the Night theme
- **THEN** the title bar is `dusk` with a `gold` title and the body is `surface-200` with `ink` text in each theme's token values

#### Scenario: Fact row layout
- **WHEN** the player opens a hotel's details panel
- **THEN** each fact shows its key in small muted text on the left and its value in stronger text aligned right

### Requirement: Close lift button

The lift panel SHALL have a **Close lift** button on a lift that is not closed by the player and an **Open lift** button on one that is (`lift-closures`), at least 44×44 reference pixels and reachable by click or tap without hover or right-click. No confirmation MUST be asked. While the lift is under works, Close lift MUST be disabled with the reason "Not available during works".

#### Scenario: Close and reopen
- **WHEN** the player taps Close lift in a running T-bar's panel
- **THEN** the button reads Open lift without reopening the panel, and tapping it opens the lift again

#### Scenario: Under works
- **WHEN** the panel of a lift under upgrade works is open
- **THEN** Close lift is disabled and shows "Not available during works"

### Requirement: Player closure status

The lift panel SHALL show the status "Closing" while a lift closed by the player winds down and "Closed" once it has stopped; Wait now MUST then read Closed. Works statuses and the statuses of *Lift details* other than Running MUST take precedence; the player closure MUST take precedence over the *Lift hours status*. The panel MUST update while open.

#### Scenario: Winding down
- **GIVEN** the open panel of a running chairlift with 12 riders
- **WHEN** the player taps Close lift
- **THEN** the status reads "Closing" until the last rider is off, then "Closed", without reopening the panel

#### Scenario: At night
- **WHEN** the panel of a lift the player closed is opened at 21:00
- **THEN** the status reads "Closed", not "Closed – opens 08:30"

#### Scenario: Broken down and closed
- **WHEN** the panel of a broken-down lift that the player closed is open
- **THEN** the status reads "Broken down"

### Requirement: Rescue station details

The rescue station panel SHALL list each patroller based there with their activity: "At the station", "Riding to <slope>", "Treating a skier on <slope>", "Bringing a skier to <medical centre>", "Handing over" or "Returning", each with a Dismiss button. It MUST show the wage per patroller per day and a Hire patroller button, disabled when the station holds 2 patrollers.

#### Scenario: Patroller on a rescue
- **GIVEN** a rescue station whose patroller is riding to an injured visitor on the "Waldabfahrt"
- **WHEN** the player opens its panel
- **THEN** the panel lists "Riding to Waldabfahrt" with a Dismiss button, and the activity changes to "Treating a skier on Waldabfahrt" without reopening the panel when the patroller arrives

#### Scenario: Full station
- **GIVEN** a rescue station with 2 patrollers
- **WHEN** the player opens its panel
- **THEN** the Hire patroller button is disabled

### Requirement: Rescue statistics in the rescue station panel

The rescue station panel SHALL show the number of rescues waiting for a patroller across the resort, today's injuries, today's rescues and today's average response time in whole minutes, with a dash when there were no rescues today.

#### Scenario: A day with rescues
- **GIVEN** 3 injuries and 2 rescues today with response times of 6 and 14 minutes, and none waiting
- **WHEN** the player opens a rescue station
- **THEN** the panel shows 0 waiting, 3 injuries, 2 rescues and an average response of 10 min

#### Scenario: No rescues yet
- **WHEN** the player opens a rescue station on a day without rescues
- **THEN** the average response time shows a dash

### Requirement: Confirming patroller dismissal

Dismiss SHALL ask for confirmation with on-screen Confirm and Cancel buttons before the patroller is dismissed. Cancel MUST change nothing.

#### Scenario: Cancelled
- **WHEN** the player taps Dismiss next to a patroller and then Cancel
- **THEN** the patroller is still employed

### Requirement: Medical centre details

The medical centre panel SHALL show the number of patients in treatment, the patients treated today and the insurance fees booked today.

#### Scenario: Medical centre with a patient
- **GIVEN** a medical centre with one patient in treatment that has treated 2 patients for Tl 480 today
- **WHEN** the player taps it
- **THEN** the panel shows 1 patient in treatment, 2 patients today and Tl 480 in fees today
