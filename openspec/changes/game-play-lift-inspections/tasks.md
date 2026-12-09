# Tasks

## 1. Certificates and the run gate

- [x] 1.1 Add `InspectionSystem` and `LiftCertificate` (state, expiry, booking, findings, required work, history ring of 5, breakdown times, incident state) in `Mogul.Simulation.Maintenance`, owned by the game session next to `MaintenanceSystem` (design §1). Verify with edit-mode tests: a certificate is created for every built lift kind, and removed with the lift.
- [x] 1.2 Implement the certificate expiry rule and the acceptance inspection on build (free, always passes, recorded in the history). Verify with edit-mode tests: a lift built on 3 November 2026 is Valid until 31 October 2027; a lift built on 12 October 2027 is Valid until 31 October 2028; no fee is taken.
- [x] 1.3 Extend the maintenance run query so a lift runs only with a Valid certificate and no pending incident inspection, using the smooth stop and start (design §2). Verify with edit-mode tests for a tow lift, a chairlift and a gondola: a Withdrawn lift stops smoothly, doesn't wear, rolls no breakdowns and books no running cost.

## 2. Schedule, pass chance and results

- [x] 2.1 Add the tunable inspection table (base chance per band, age, service and breakdown deductions, fees per `LiftKind`) and the pass-chance calculation with findings (design §4). Verify with edit-mode tests: the spec examples give 93 % and 10 %; a Critical, broken-down or closed-for-safety lift fails without a roll; the findings list each deduction that applied.
- [x] 2.2 Add the saved inspection random stream, and the daily 07:00 step that runs due inspections in lift id order (design §3, §4). Verify with edit-mode tests: the same seed and inputs give the same results; the breakdown stream is unchanged by inspections; the results are the same at every game speed.
- [x] 2.3 Implement the yearly round (1–20 October, day 1 + id mod 20, only Valid certificates ending on this 31 October) and expiry at 1 November 00:00 with the Warning notification. Verify with edit-mode tests: lift id 7 is inspected on 8 October; a pass renews it until next 31 October; a Withdrawn lift gets no yearly inspection; an unrenewed lift is Expired on 1 November and stops.
- [x] 2.4 Implement failure (withdraw, stop, findings, required work, Warning notification) and the re-inspection booking after the work is done (design §5). Verify with edit-mode tests: work done at 14:30 books 07:00 the next day; work done at 06:30 books 07:00 the next day; a pass restarts the lift with the expiry rule; a fail withdraws it again.
- [x] 2.5 Charge the fees per lift kind on every non-acceptance inspection, booked against the lift (design §7). Verify with edit-mode tests: a T-bar yearly inspection takes Tl 2,500 whether it passes or fails; the balance may go negative.

## 3. Mechanics and lift condition

- [x] 3.1 Make `NeedsService` true while inspection work is outstanding, and mark the work done when a service or repair on the lift finishes (design §5). Verify with edit-mode tests: a lift at 91 % that failed is claimed by an idle mechanic; finishing the service marks the work done and books the re-inspection.
- [x] 3.2 Keep a restored lift stopped while it lacks a Valid certificate or waits for an incident inspection, and move the "running again" notification to its actual start. Verify with edit-mode tests matching the `lift-condition` delta scenarios.

## 4. Major incidents and reputation

- [x] 4.1 Track breakdown start times and the 90-day breakdown history, and raise a major incident once when a breakdown is still open after 4 game hours with riders on the line (design §6). Verify with edit-mode tests: 12 riders at 10:00 give an incident at 14:00, once; an empty line gives none; the repair keeps the lift on "Awaiting inspection" with a booking for 07:00 the next day.
- [x] 4.2 Add `ResortReputation.ApplyPenalty` (clamped at 0) and apply −3 on a major incident. Verify with edit-mode tests: 47.3 becomes 44.3 at once and the nightly update starts from 44.3; 2 becomes 0.

## 5. Player information

- [x] 5.1 Add the status texts "No certificate" and "Awaiting inspection" with the precedence of design §1 to the lift panel. Verify with edit-mode UI tests matching the `object-details-panel` delta scenarios.
- [x] 5.2 Add the Certificate section (state, next inspection, findings, required work with to do / in progress / done) and the History button (at least 44×44 reference pixels) with the 5 newest entries to `LiftDetailsContent` (design §8). Verify with edit-mode UI tests: the section updates live when a re-inspection passes; History opens by click and by tap; no information needs hover.
- [x] 5.3 Add the notifications: passed (Info), failed (Warning), expired (Warning), major incident (Urgent), all with the lift as their location, and the 24 September reminder (Info, once per season year). Verify with edit-mode tests: each is raised once with the right severity, and **Show me** moves the camera to the lift.

## 6. Saving

- [ ] 6.1 Add `InspectionSnapshot`, bump `SaveFormat.Current` to the next free version, and migrate older saves so every built lift is Valid until the 31 October that ends the save's season year (design §9). Verify with tests: a round trip with a booked re-inspection runs it at the saved time; an older save from 10 January 2027 loads with certificates Valid until 31 October 2027 and empty histories; the `[NotSaved]` reflection test passes.

## 7. Docs and integration check

- [ ] 7.1 Add an inspections paragraph to `docs/lifts.md` §8 and `docs/emergency-services.md` §3 that matches the specs and links to `specs/lift-inspections`. Verify that the text matches the specs and the links resolve.
- [ ] 7.2 In a play-mode scenario, start on 20 September with two lifts (one Good, one Poor and never serviced) and one mechanic, and run to 2 November at Hyper speed. Verify:
  - the reminder appears on 24 September;
  - both yearly inspections run on their days and the fees are taken;
  - a failed lift is serviced, re-inspected and reopened;
  - any lift that is not renewed is closed on 1 November;
  - saving and loading midway gives the same results.
