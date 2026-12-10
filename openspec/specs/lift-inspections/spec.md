# lift-inspections Specification

## Purpose

TBD - created by archiving change game-play-lift-inspections. Update Purpose after archive.

## Requirements

### Requirement: Lift certificate

Every built lift (Button lift, T-bar, fixed-grip chairlift, detachable chairlift, gondola, cable car) SHALL have a safety certificate. The certificate's state is Valid (with an expiry date), Withdrawn or Expired. Only a Valid certificate lets the lift run.

#### Scenario: Valid certificate
- **WHEN** a T-bar has a certificate valid until 31 October 2027 and the date is 5 January 2027
- **THEN** the T-bar can run as its opening hours, condition and status allow

#### Scenario: No valid certificate
- **WHEN** a chairlift's certificate is Expired or Withdrawn
- **THEN** the chairlift stays stopped and carries no riders

### Requirement: Certificate expiry after a pass

Every passed inspection SHALL make the certificate Valid until 31 October 24:00 of the season year (1 November to 31 October) in which the inspection is held. An inspection held in October MUST instead make it Valid until 31 October 24:00 of the next season year.

#### Scenario: Pass in January
- **WHEN** an incident inspection passes on 14 January 2027
- **THEN** the certificate is Valid until 31 October 2027

#### Scenario: Pass in October
- **WHEN** a re-inspection passes on 22 October 2027
- **THEN** the certificate is Valid until 31 October 2028

### Requirement: Acceptance inspection on build

A newly built lift SHALL be certified at once by an acceptance inspection that always passes and costs no fee. Its expiry follows the certificate expiry rule. The acceptance inspection MUST be recorded in the lift's inspection history.

#### Scenario: Built in winter
- **WHEN** a Button lift is built on 3 November 2026
- **THEN** its certificate is Valid until 31 October 2027, no fee is taken, and its history shows one passed acceptance inspection

#### Scenario: Built in October
- **WHEN** a T-bar is built on 12 October 2027
- **THEN** its certificate is Valid until 31 October 2028 and it gets no yearly inspection in October 2027

### Requirement: Yearly inspection schedule

Every lift whose certificate is Valid and expires on the coming 31 October SHALL get a yearly inspection at 07:00 on a day between 1 and 20 October. The day MUST be fixed per lift (1 + the lift's id modulo 20) so that inspections are spread over the period. A lift whose certificate is Withdrawn on that day MUST NOT get a yearly inspection: its re-inspection takes its place. A pass renews the certificate by the certificate expiry rule.

#### Scenario: Yearly pass
- **GIVEN** a T-bar with id 7 and a certificate valid until 31 October 2027
- **WHEN** its yearly inspection runs on 8 October 2027 at 07:00 and passes
- **THEN** its certificate is Valid until 31 October 2028

### Requirement: Expiry at the start of the season year

At 1 November 00:00, every certificate that ended on 31 October and was not renewed SHALL become Expired. A running lift with an expired certificate MUST stop with its normal smooth stop. A Warning notification "<lift>'s certificate has expired: it stays closed until it passes an inspection" MUST be raised with the lift as its location.

#### Scenario: Not renewed
- **GIVEN** a chairlift whose yearly inspection failed on 15 October and whose required work is not done
- **WHEN** the clock reaches 1 November 00:00
- **THEN** its certificate is Expired, it stays stopped, and the notification is raised

### Requirement: Pass chance

An inspection SHALL pass with a chance in percent computed from the lift at the moment of the inspection:
- The base chance follows the condition band: Good 98, Worn 85, Poor 55.
- 2 points come off for every full year since the lift was built, at most 20.
- 10 points come off when no service or repair was finished on the lift in the last 60 game days. For a lift that has never been serviced, the 60 days count from its build date.
- 3 points come off for every breakdown in the last 90 game days, at most 15.
- The result MUST be clamped to 0–100.
- A lift that is Critical, broken down or closed for safety at the moment of the inspection MUST fail.

#### Scenario: Well kept young lift
- **WHEN** a Good T-bar built 1 year and 2 months ago, serviced 10 game days ago, with 1 breakdown in the last 90 game days, is inspected
- **THEN** its pass chance is 93 %

#### Scenario: Neglected old lift
- **WHEN** a Poor chairlift built 12 years ago, not serviced in 60 game days, with 6 breakdowns in the last 90 game days, is inspected
- **THEN** its pass chance is 55 − 20 − 10 − 15 = 10 %

#### Scenario: Broken down at the inspection
- **WHEN** a lift is broken down at the moment of its yearly inspection
- **THEN** the inspection fails

### Requirement: Deterministic results

Inspection rolls SHALL come from a seeded random stream that is saved, separate from the breakdown stream. The same save run with the same commands for the same game time MUST give the same inspection results.

#### Scenario: Same save twice
- **WHEN** a save made on 30 September is loaded twice and both runs reach 21 October with the same commands
- **THEN** the same lifts passed and failed in both runs

### Requirement: Failed inspection

When an inspection fails, the lift's certificate SHALL become Withdrawn, and a running lift MUST stop with its normal smooth stop. The inspection MUST record its findings: each deduction that applied, and the condition when it was not Good, for example "Condition 62 % (Worn)", "Not serviced in 60 days", "3 breakdowns in 90 days", "Lift is 7 years old". It MUST also record the required work: Repair when the lift is broken down, otherwise Full service. A Warning notification "<lift> failed its inspection: <required work> needed" MUST be raised with the lift as its location.

#### Scenario: Failed yearly inspection
- **WHEN** a running Worn T-bar at 62 % fails its yearly inspection on 4 October
- **THEN** its certificate is Withdrawn, it stops smoothly, its findings include "Condition 62 % (Worn)", its required work is Full service, and the Warning is raised

### Requirement: Required work and re-inspection

The required work of a failed inspection SHALL be done when a mechanic finishes a service or repair on the lift after the failure. A re-inspection MUST then be booked for the first 07:00 that is at least one game hour later. A passed re-inspection MUST make the certificate Valid by the certificate expiry rule, and the lift MUST start again with its normal smooth start. A failed re-inspection follows the failed-inspection rules again.

#### Scenario: Fixed and re-inspected
- **GIVEN** a T-bar that failed its yearly inspection on 4 October
- **WHEN** a mechanic finishes its service on 4 October at 14:30
- **THEN** a re-inspection is booked for 5 October 07:00, and if it passes the certificate is Valid until 31 October of the next year and the T-bar starts again

#### Scenario: Work done just before 07:00
- **WHEN** the required work on a lift is finished at 06:30
- **THEN** the re-inspection is booked for 07:00 the next day

#### Scenario: Re-inspection after expiry
- **GIVEN** a lift whose certificate expired on 1 November with its required work still open
- **WHEN** the work is finished on 3 November and the re-inspection on 4 November passes
- **THEN** its certificate is Valid until 31 October of the next year

### Requirement: Major incident

A lift that is still broken down 4 game hours after it broke down, with at least one rider on its line at that moment, SHALL have a major incident. It MUST be raised at most once per breakdown. An Urgent notification "Major incident on <lift>: riders stranded for 4 hours" MUST be raised with the lift as its location. The reputation penalty of `resort-reputation` MUST be applied. When the breakdown is repaired, the lift MUST NOT start: an incident inspection is booked for the first 07:00 that is at least one game hour later, and its status shows "Awaiting inspection". A pass MUST make the certificate Valid by the certificate expiry rule and start the lift. A fail MUST follow the failed-inspection rules.

#### Scenario: Stranded riders
- **GIVEN** a chairlift that broke down at 10:00 with 12 riders on its line
- **WHEN** it is still broken down at 14:00 with riders on the line
- **THEN** a major incident is raised once, with the Urgent notification and the reputation penalty

#### Scenario: Empty line
- **WHEN** a lift with no riders on its line stays broken down for 6 game hours
- **THEN** no major incident is raised

#### Scenario: After the repair
- **GIVEN** a lift with a major incident whose repair finishes at 16:00
- **WHEN** the repair finishes
- **THEN** the lift stays stopped with status "Awaiting inspection", and an incident inspection is booked for 07:00 the next day

### Requirement: Inspection fees

Every inspection except the acceptance inspection SHALL cost a fee by lift type when it runs, whether it passes or fails: Button lift Tl 1,500, T-bar Tl 2,500, fixed-grip chairlift Tl 5,000, detachable chairlift Tl 8,000, gondola Tl 10,000, cable car Tl 12,000. The fee MUST be taken from the balance and booked against the lift. The balance MAY go below zero.

#### Scenario: Yearly fee
- **WHEN** the yearly inspection of a T-bar runs
- **THEN** Tl 2,500 is taken from the balance

#### Scenario: Acceptance is free
- **WHEN** a gondola is built
- **THEN** no inspection fee is taken

### Requirement: Inspection notifications

A passed yearly, re-inspection or incident inspection SHALL raise an Info notification "<lift> passed its inspection" with the lift as its location. On 24 September at 08:00 of every season year with at least one built lift, an Info notification "Yearly lift inspections start on 1 October: service worn lifts now" MUST be raised once.

#### Scenario: Reminder
- **WHEN** the clock reaches 24 September 08:00 with two lifts built
- **THEN** the reminder is raised once

### Requirement: Certificate section in the lift panel

The lift details panel SHALL show a Certificate section. It holds:
- the state: "Valid until <date>", "Withdrawn" or "Expired";
- the next booked inspection with its kind (Yearly, Re-inspection, Incident) and date and time, or the yearly date when nothing else is booked;
- for a Withdrawn or Expired certificate, the findings and required work of the last failed inspection, and whether the work is done.

A History button of at least 44×44 reference pixels MUST show the last 5 inspections, newest first, each with date, kind (Acceptance, Yearly, Re-inspection, Incident), result and fee. Everything MUST be reachable by click or tap alone, with no hover. The section MUST update while the panel is open.

#### Scenario: Failed lift panel
- **WHEN** the player opens the panel of a T-bar that failed on 4 October and is being serviced
- **THEN** the Certificate section shows "Withdrawn", the findings, "Full service: in progress" and no booked inspection yet

#### Scenario: History by touch
- **WHEN** the player taps History on a lift with 7 recorded inspections
- **THEN** the 5 newest are shown with date, kind, result and fee

#### Scenario: Live update
- **WHEN** the panel of a lift is open while its re-inspection passes
- **THEN** the section changes to "Valid until <date>" without reopening the panel

### Requirement: Inspections are saved

A save SHALL hold every lift's certificate state and expiry, the booked inspection, the findings and required work with their done state, the inspection history (the last 5 per lift), the breakdown times of the last 90 game days, an ongoing breakdown's major-incident state, whether this season year's reminder was raised, and the inspection random stream. Loading MUST continue exactly where the save left off. A save from before this change MUST load with every built lift certified until the next 31 October 24:00, no booked inspection and an empty history.

#### Scenario: Save with a booked re-inspection
- **WHEN** a game is saved with a re-inspection booked for 5 October 07:00, and loaded
- **THEN** the lift is still Withdrawn, and the re-inspection runs at 5 October 07:00

#### Scenario: Old save
- **WHEN** a save made before this change on 10 January 2027 is loaded
- **THEN** every built lift has a certificate Valid until 31 October 2027 and an empty history
