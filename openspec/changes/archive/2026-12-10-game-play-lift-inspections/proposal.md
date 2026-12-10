# Proposal

> GitHub issue: [#92 [Game] - Lift safety inspections and certification](https://github.com/hexmasternl/mogul/issues/92)

## Why

Lift condition, breakdowns and mechanics exist (`lift-condition`, `maintenance-mechanics`, #19), but running a worn or old lift has no consequence beyond the next breakdown, and there is no recurring safety check. `docs/lifts.md` §8 plans reliability that falls with age and rises with maintenance, and §6 says a long stop with riders on the line is a costly event that hurts reputation. Yearly inspections by the lift authority give maintenance a seasonal deadline (October, before the season starts on 1 November, `docs/seasons.md` §7). They also make age and neglect visible, and give the player a reason to keep enough mechanics.

## What Changes

- **Certificate per lift:** every built lift has a certificate that is Valid until a date, Withdrawn or Expired. A lift runs only with a Valid certificate. Without one it stays stopped, doesn't wear, and shows "No certificate" or "Awaiting inspection".
- **Acceptance inspection:** a newly built lift is certified at once and free of charge. The certificate runs until 31 October of the current season year, or of the next one when the lift is built on or after 1 October.
- **Yearly inspection:** every lift whose certificate ends on 31 October is inspected on a fixed day between 1 and 20 October at 07:00, spread by lift. A pass renews the certificate for a year. Certificates that are not renewed expire on 1 November 00:00.
- **Pass chance:** the chance starts from the condition band: Good 98 %, Worn 85 %, Poor 55 %. Critical, broken down or closed for safety always fails. Points come off for age (2 per full year, at most 20), for no service in 60 game days (10), and for breakdowns in the last 90 game days (3 each, at most 15). The roll comes from a seeded, saved random stream.
- **Failed inspection:** the certificate is withdrawn and the lift stops at once. The result lists findings and required work (Full service, or Repair). The mechanics take the lift as a service job even at 80 % or more. When the work is done, a re-inspection is booked automatically for the next 07:00 that is at least one game hour away.
- **Major incident:** a breakdown that still holds riders on the line 4 game hours after it started is a major incident. It raises an Urgent notification and takes 3 points off the reputation at once. After the repair, the lift waits for an incident inspection at the next 07:00 before it runs again.
- **Fees:** every inspection except the acceptance inspection costs a fee by lift type (Button lift Tl 1,500 up to cable car Tl 12,000), taken from the balance.
- **Lift details panel:** a Certificate section with the state, expiry, next inspection, and the findings and required work of a failed inspection. A History button shows the last 5 inspections.
- **Notifications:**
  - Passed (Info).
  - Failed (Warning).
  - Expired (Warning).
  - Major incident (Urgent).
  - A one-off reminder on 24 September (Info).
- **Saving:** the certificates, booked inspections, findings, history, incident tracking and the random stream are saved. The save format goes up one version. Older saves load with every lift certified until the next 31 October.

Out of scope:
- Actual evacuation of riders.
- An inspector moving through the world.
- Player-requested or player-scheduled inspections.
- Inspections after upgrading, replacing or moving a lift (#66, #65), which can reuse the withdrawal rule.
- Inspections of other structures.
- The off-season build phase (#45).
- Research that changes pass chances.

Lift inspections are outside the MVP scope (game plan §15). They are specced because the issue asks for them, and they build on maintenance that is already in the game.

## Capabilities

### New Capabilities

- `lift-inspections`: lift certificates and their states, acceptance, yearly, re-inspection and incident inspections, the schedule, the pass chance, findings and required work, fees, the major-incident rule, the certificate section in the lift panel, the notifications and saving.

### Modified Capabilities

- `lift-condition`: a lift without a valid certificate stays stopped and doesn't wear. Restoring after work no longer restarts a lift that lacks a valid certificate or awaits an incident inspection.
- `maintenance-mechanics`: a lift with a failed inspection whose work is outstanding needs a service whatever its condition.
- `object-details-panel`: the lift status list gains "No certificate" and "Awaiting inspection".
- `resort-reputation`: a major incident lowers the reputation at once by a fixed penalty.

## Impact

- **Code:**
  - `Mogul.Simulation.Maintenance`: a new inspection system next to `MaintenanceSystem`, with certificate records per lift, a schedule, pass-chance calculation, incident tracking and a saved random stream. It also gates the lift run state and service jobs.
  - `Mogul.Simulation.Structures`: the build date from `BuildDateBook` is used for the lift's age.
  - Reputation gets a direct penalty hook.
  - Economy books the inspection fees.
  - UI: a Certificate section and a History view in `LiftDetailsContent`, plus notifications through the maintenance notification feed.
- **Saving:** a new snapshot section, `SaveFormat.Current` up by one, and a migration that certifies every built lift until the next 31 October.
- **Docs:** `docs/lifts.md` §8 and `docs/emergency-services.md` §3 get an inspections paragraph.
- **Related issues:**
  - #19 (maintenance, done).
  - #45 off-season: the yearly round falls in the off-season.
  - #66 lift upgrades and #65 moving lifts: these may withdraw a certificate.
  - #46 finance panel: the fees can get their own category.

## Assumptions & open questions

- **Assumption:** a certificate covers one season year (1 November to 31 October). The yearly round runs from 1 to 20 October, so a failed lift has time to be fixed before the season.
- **Assumption:** the acceptance inspection of a new lift is instant and free, part of the build, so the first-lift flow and tutorial are not slowed down.
- **Assumption:** inspections are scheduled events at 07:00, with no inspector moving through the world.
- **Assumption:** a "major incident" is a breakdown with riders still on the line 4 game hours after it broke down. Evacuation itself is not modelled yet.
- **Assumption:** the major-incident penalty is a direct −3 points on reputation, on top of the normal nightly update.
- **Assumption:** the pass-chance numbers and fees are starting values for playtesting.
- **Open question:** should a failed yearly inspection close the lift at once, as assumed here, or only from 1 November?
- **Open question:** should the player be able to request an early inspection, or pick the date of the yearly one?
- **Open question:** should research (for example lift maintenance) raise the pass chance?
- **Open question:** should upgrading, replacing or moving a lift (#66, #65) need a new acceptance inspection with a fee?
