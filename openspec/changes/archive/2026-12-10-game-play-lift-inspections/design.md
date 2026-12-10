# Design

## Context

Lift maintenance exists in `Mogul.Simulation.Maintenance`:
- `MaintenanceSystem` keeps a `LiftCondition` per lift with its percent, `LiftStatus` (Running, BrokenDown, ClosedForSafety), the claiming mechanic and `LastServicedAt`.
- The breakdown rolls come from a seeded, saved stream.
- `MaintenanceNotificationFeed` raises the maintenance notifications.
- `BuildDateBook` records every structure's build date.
- `LiftDetailsContent` renders the lift panel.

The calendar runs continuously, including the off-season (1 May to 31 October, no visitors). Reputation is updated nightly by `resort-reputation`. Riders on a stopped lift stay on their carriers (`lift-riding`).

The issue asks for:
- certificates with an expiry;
- inspections before the season and after major work or incidents;
- a pass chance from condition, age and maintenance history;
- a list of required work when an inspection fails;
- a reputation hit for major incidents;
- the certificate in the lift details.

## Goals / Non-Goals

**Goals:**
- A certificate per lift that gates running, with acceptance, yearly, re-inspection and incident inspections.
- A deterministic pass chance that rewards maintenance and penalises age and breakdowns.
- Failed inspections that feed the existing mechanics flow, with no new player micromanagement.
- Clear player information: a panel section, a history and notifications, all touch-ready.
- Saving, with older saves migrated.

**Non-Goals:**
- Evacuation of stranded riders, or an inspector moving in the world.
- Player-scheduled or early inspections.
- Inspections tied to upgrades or moving lifts (#66, #65). Those changes can call the same "withdraw certificate and book inspection" entry point.
- The off-season build phase (#45), inspections of non-lift structures, and research effects on the pass chance.

## Decisions

### 1. A separate inspection system next to maintenance

Add an `InspectionSystem` in `Mogul.Simulation.Maintenance`. It owns a `LiftCertificate` per lift id:
- the state (Valid, Withdrawn, Expired) and the expiry (calendar game seconds);
- the booked inspection (kind and time) or none;
- the last failure's findings and required work, with its done flag;
- the history (a ring of 5 entries);
- the breakdown times of the last 90 game days;
- the incident state of the current breakdown.

`LiftCondition` stays as it is: the certificate is not a new `LiftStatus` value. The run gate becomes "status Running **and** certificate allows running (Valid, and no incident inspection pending)". The UI status text is derived in this order:
1. Broken down, Closed for safety, Mechanic on the way or Being serviced, as today. Mechanic work is the more useful information while it happens.
2. Otherwise "Awaiting inspection" when an inspection is booked and the lift may not run.
3. Otherwise "No certificate" when the certificate is not Valid.
4. Otherwise Running.

*Alternative:* add `LiftStatus.NoCertificate`. Rejected: the status is the mechanic-facing state, and mixing it in would make lifts with a withdrawn certificate look like they need no service.

### 2. Run gate

The lift operation step (tow, chair, detachable, gondola, cable car) already asks maintenance whether a lift may run. Extend that single query, so every lift kind is covered with no per-kind code. Stopping uses the existing smooth stop. A gated lift's cable doesn't run, so it neither wears nor rolls for breakdowns, and it books no running cost, through the existing rules.

### 3. Schedule

The inspection step runs on the calendar in the fixed simulation step, like the maintenance step, so the results are the same at every speed:
- **07:00 each day:** run every booked inspection due at or before now, in lift id order, so the random stream is consumed deterministically.
- **1–20 October:** at 07:00, book and run the yearly inspection for each lift whose day is today (1 + id mod 20), whose certificate is Valid and whose certificate expires on this 31 October.
- **1 November 00:00:** expire the certificates that ended on 31 October.
- **24 September 08:00:** raise the reminder once per season year when at least one lift exists.

Booking rule for re-inspections and incident inspections: the first 07:00 at least 3,600 game seconds after the trigger.

### 4. Pass chance

`chance = base(band) − min(20, 2 × fullYearsSinceBuild) − (noServiceIn60Days ? 10 : 0) − min(15, 3 × breakdownsIn90Days)`, clamped to 0–100:
- The base is Good 98, Worn 85 and Poor 55.
- Critical, BrokenDown and ClosedForSafety fail outright, without a roll.
- The "years since build" come from `BuildDateBook`, using the build date's calendar.
- "No service in 60 days" uses `LastServicedAt`, or the build date when the lift was never serviced.

A roll draws one value from the inspection stream; it passes when the value × 100 is below the chance. Each deduction that applied becomes a finding, and so does the condition when it is not Good. The numbers live in one tunable table next to `LiftWearTable`.

*Alternative:* reuse the breakdown stream. Rejected: inspection rolls would shift every later breakdown and make the existing deterministic tests brittle.

### 5. Required work hooks into mechanics

Failure sets the required work to Repair (when broken down) or Full service. `LiftCondition.NeedsService` gets one extra term, "inspection work outstanding". The inspection system exposes it through a query that maintenance reads, so a mechanic claims the lift even at 80 % or more. When maintenance raises its existing "work finished" event, the inspection system marks the work done and books the re-inspection. The restart after the work goes through the run gate, so a lift with a Withdrawn certificate stays stopped. The "running again" notification moves to the moment the lift actually starts.

### 6. Major incidents

On every breakdown, record its start time. The maintenance step checks the open breakdowns each game minute. At 4 game hours, if any rider is on the lift's carriers, it raises the incident once:
- the Urgent notification;
- the reputation penalty, through a new `ResortReputation.ApplyPenalty(points)` that clamps at 0;
- a pending incident inspection, booked when the repair finishes.

### 7. Fees

The fees per `LiftKind` are booked through the existing balance change with the lift as the structure, so the finance records (#46, when merged) can show them per lift. Until finance categories exist, they book like other maintenance costs.

### 8. UI

Add a Certificate section in `LiftDetailsContent`:
- the state line;
- the next inspection line;
- for a failed or expired certificate, the findings as a list, and the required work with "to do", "in progress" or "done";
- a History button (at least 44×44 reference pixels) that expands an inline list of the 5 newest entries.

This uses the existing panel styles. Nothing depends on hover. The section refreshes with the panel's existing update tick. Notifications go through `MaintenanceNotificationFeed`, with the lift as the location for **Show me**.

### 9. Saving

Add an `InspectionSnapshot`: certificates, bookings, findings, history, breakdown times, incident state, the reminder flag and the random stream state. `SaveFormat.Current` goes up to the next free version. The migration for older saves gives every built lift a Valid certificate until the 31 October that ends the season year of the save's date, and empty everything else. A save made in October therefore still gets its yearly inspections if their day hasn't passed. The `[NotSaved]` reflection test must cover the new types.

## Risks / Trade-offs

- **A lift fails repeatedly with age.** At 10 or more years, a freshly serviced lift has 78 % at best. That is intended pressure towards replacement (#66), but it could feel punishing. Mitigation: all the numbers are in one table, to tune in playtesting.
- **The 4-hour incident threshold.** At Play, 4 game hours is about 4 real minutes, and repairs of long lifts plus travel can approach it with too few mechanics. That is intended ("falling behind"), but it should be watched in playtesting.
- **Closing at once in October.** This could surprise players who don't read the reminder. Mitigation: the reminder on 24 September, and the 1–20 October window leaves time to fix things before 1 November.
- **Interaction with later lift changes.** Upgrades and moves should call a single "withdraw and book" entry point, kept public for #65 and #66.

## Migration Plan

This is a save-format bump with a migration (see §9). There is no change to existing specs' numbers. Rollback means reverting the change. Saves made with it won't load in older builds, as with every format bump.

## Open Questions

- Should a failed yearly inspection close the lift at once (assumed) or only from 1 November?
- Should the player be able to request an early inspection or choose the yearly date?
- Should research (for example lift maintenance) raise the pass chance?
- Should upgrading, replacing or moving a lift (#66, #65) need a new acceptance inspection with a fee?
