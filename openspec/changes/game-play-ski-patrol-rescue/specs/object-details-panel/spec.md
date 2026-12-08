## MODIFIED Requirements

### Requirement: Other service buildings

Selecting a rescue station or a medical centre SHALL open a details panel with the building's name and the vehicles based there, together with the rescue station or medical centre details. The medical centre panel MUST NOT offer hire controls. Both panels MUST update while open.

#### Scenario: Rescue station
- **WHEN** the player taps a rescue station
- **THEN** the panel shows "Rescue station" with its vehicles, Tl 200 per patroller per day and a Hire patroller button

#### Scenario: Medical centre
- **WHEN** the player taps a medical centre
- **THEN** the panel shows "Medical centre" with its treatment figures and no hire controls

## ADDED Requirements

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
