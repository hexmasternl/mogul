# Design

## Context

See proposal.md for the motivation. What exists today (observed in `game/Assets/Mogul`):

- `Simulation/Services` has the catalogue, placement and registry of service buildings. The Rescue station (`service.rescue-station`, 12 × 16 m, anywhere) comes with one snowmobile and one snowmobile with rescue sled in fixed parking spots; the Medical centre (`service.medical-centre`, 20 × 16 m, valley only) with none. Neither has behaviour; `ServiceBuildingRegistry` can remove a vehicle. Buildings cannot be demolished yet.
- `Simulation/Maintenance` is the model to copy: `MaintenanceSystem` (partial: `.Mechanics`, `.Jobs`, `.Activities`, `.Saving`) is pure and deterministic, stepped by `GameSession` once per fixed step in calendar game seconds; mechanics ride a `TerrainRoute` (straight line over the height field, 30 km/h, 1,000 m = 2 game minutes); wages go through `IWageSink`/`LedgerWageSink` with `IDayClock` for the date change; `[NotSaved]` marks rules. The night fast-forward counts as no operating time for mechanics.
- `Presentation/Maintenance` (`MechanicPresenter`, `MechanicView`, `MechanicFigure`) draws mechanics with interpolation.
- `Simulation/Visitors/VisitorSystem` runs visitor agents with `VisitorState` (Walking, Queueing, Riding, Skiing, InVenue, Stuck, Leaving…). Skiing advances `v.Along` by `Tuning.SkiSpeed(v.Skill) × dt` along an edge; `Travel` starts a slope edge; `WalkToVenue`/`WalkHome`/`SendHome` exist; `Homeward` handles 16:00; `Depart` handles departure days. `VisitorSkills.Hardest` maps a skill to its hardest colour. Notifications are raised through the visitor system's feed with an optional world location.
- `Simulation/Economy/ResortValue/Reputation.Night(resortValue, meanDayRating, ratedVisitors)` is the nightly update. Visitors have no mood; `RecordDayRating` is not called yet.
- `Ledger` has a balance only, without booking categories.
- `UI/Details` has `GarageDetailsContent` (mechanics list, Hire, Dismiss with Confirm / Cancel) and rows via `DetailsRows`.
- Snowfall rate is a single input (`snow-cover`); avalanche danger and slope exposure arrive with `game-play-avalanche-control` (not yet applied).

## Goals / Non-Goals

**Goals:**
- Injuries, rescues and treatment as deterministic simulation that runs the same at every game speed and survives save and load.
- Reuse the maintenance patterns (system per area, wage sink, terrain route, presenter) instead of inventing new ones.
- Keep the injury chance in one function with named factors, so later inputs (snow surface, visibility, crowding) slot in without touching the visitor agent code.

**Non-Goals:**
- Visitor mood or satisfaction, serious injuries, helicopter, lift accidents, collisions, illness.
- Patrollers following pistes or riding lifts; patrol sweeps and stuck-visitor help.
- Medical centre capacity or queues; demolishing buildings.

## Decisions

### 1. `RescueSystem` beside `MaintenanceSystem`

A new `Simulation/Rescue` area holds `RescueSystem` (partial like `MaintenanceSystem`: `.Patrollers`, `.Rescues`, `.Activities`, `.Saving`) and `RescueState` (patrollers, open rescues, patients in treatment, today's statistics, pending reputation loss, last wage day). `GameSession` owns it and steps it after the visitor system in each fixed step.

- `Patroller { Id, StationId, Spot, Activity, RescueId, PatientVisitorId, Position, Heading, ActivityLeft, Route }`, activities `Idle`, `RidingToVictim`, `SteppingOff`, `Treating`, `SteppingOn`, `RidingDown`, `HandingOver`, `Returning`.
- `Rescue { Id, VisitorId, Point, SlopeId, AlarmTime, ClaimedBy, Valley, Warned, ResponseSeconds }`.
- Unlike mechanics, patrollers keep working through the night fast-forward: open rescues are finished even after closing. Rescues are rare and short, so a few large night steps are acceptable; the activity timers simply run down. Injuries cannot start at night because nobody skis.
- Claiming: on an alarm, take the free patroller with the smallest ground distance (`TerrainRoute` length) to the point; ties by patroller id. When a patroller becomes free (end of hand-over, or during `Returning`), claim the open unclaimed non-valley rescue with the smallest distance, ties by alarm time then id.
- Wage: Tl 200 per day through the same `IWageSink` and day-change logic as mechanics (`PayWagesForNewDays`), its own `LastWageDay`.
- Dismiss: remove patroller and their vehicle; free the rescue; a carried patient is put down at the patroller's position and the rescue becomes open again (alarm time kept, `Warned` kept).

Alternative: fold patrollers into `MaintenanceSystem` as a generic "staff" system. Rejected for now: the job models differ (lift jobs vs. moving visitors), and a later staff screen can read both.

### 2. Vehicles and parking spots

The rescue station's two included vehicles keep their catalogue spots. A hired patroller takes spot 0 (the sled snowmobile's) first, then spot 1. While a spot has a patroller, the presenter hides the included vehicle in that spot and draws the patroller's snowmobile with rescue sled there when the patroller is idle. Task 4.1 checks that the sled model fits spot 1 inside the footprint; if not, spot 1's position is shifted in the presenter only (the catalogue is unchanged). This keeps `service-building-catalogue` untouched; whether the catalogue should list two sled snowmobiles is an open question.

### 3. Injury roll in the visitor system

`VisitorSystem.Travel` already starts a slope edge. There, for a visitor starting a slope, call `InjuryModel.Roll(visitor, slope, context, rng)`, which returns `None` or `(severity, alongFraction)`. `InjuryModel.Chance` multiplies the named factors from `InjuryTuning` (base 0.00013, colour factors 2.5/1.0/0.6, beginner 1.5, snowfall ≥ 2 cm/h ×1.3, avalanche ×1.5 at effective danger ≥ 3, surface factor per slope). `context` is an `IInjuryConditions` with `SnowfallRate`, `EffectiveAvalancheDanger(slopeId)` (returns null until `game-play-avalanche-control` provides it) and `SurfaceFactor(slopeId)` (1.0). The roll uses the visitor system's seeded random so determinism and save/load are kept.

The visitor stores `InjuryAt` (distance along the edge) and `PendingSeverity`. When `v.Along` passes `InjuryAt` during Skiing:
- **Minor:** set `Injured = Minor`; ski speed is halved for the rest of the edge; at the end zone the visitor is sent home through a new `WalkToClinic` (nearest medical centre by walking distance, as `WalkToVenue` does for venues) or `WalkHome` when none is built.
- **Moderate:** new `VisitorState.Injured`, position fixed at the point; raise the alarm via `RescueSystem.Alarm(visitorId, point, slopeId, time)`; call the group-stop path (the same as `Homeward` but for one group).

Calibration: the base 0.013% assumes about 12 runs per skier day and an average factor of about 1.3 (most runs at the visitor's hardest or one easier colour), which gives about 2 injuries per 1,000 skier days. Task 1.2 checks the band with a long simulated run and adjusts the base in `InjuryTuning` if needed.

### 4. Patient hand-over and treatment

When the patroller reaches the injured visitor, the rescue records `ResponseSeconds` and the visitor switches to `VisitorState.Carried` (drawn on the sled, position slaved to the patroller each step). Hand-over:
- At a medical centre: the visitor becomes `VisitorState.InTreatment` with `TreatmentLeft` (2 h moderate, 30 min minor walk-in) and `ClinicId`; not drawn.
- At the patroller's own station without a medical centre: the visitor leaves the resort (the group's other members continue their own homeward path; a stay guest's group leaves the next morning as below).

Treatment end books the fee (Tl 400 / Tl 80) to the `Ledger`; when `game-play-finance-panel` lands with booking categories, the booking uses a "Medical care" income category. The visitor then walks home (`WalkHome`). For moderate injuries the group is marked `EndsStayEarly`, and the existing departure logic runs for that group on the next morning (day visitors leave with their group the same day, as at 16:00).

The medical centre chosen is the nearest built one by ground distance from the loading point. Without any built medical centre the patroller returns to their own station.

### 5. Valley rescue

`RescueSystem.Alarm` checks whether any patroller is employed. If none, the rescue is `Valley = true` with a due time of alarm + 60 min; at the due time `ResponseSeconds = 3600` and the visitor leaves the resort. Valley rescues are never claimed by patrollers hired later, which keeps the rule simple and the 60-minute cost predictable.

### 6. Response statistics and reputation

`RescueState` keeps today's counts (minor, moderate injuries; rescues; response sum) rolled at lift opening, like the lift-queue statistics, and a list of the day's response times with a valley flag (`PendingPenalties`). `GameSession`'s nightly step calls `Reputation.Night(...)` as today, then `Reputation.Apply(-RescuePenalty.For(pending))`, clamped at 0, and clears the list. `RescuePenalty.For` = Σ(0.5 for 20–40 min, 1.5 for > 40 min patroller, 2 for valley), capped at 5. Applying it after the nightly move keeps the existing reputation tests and asymmetry untouched. The 7-night history records the value after the penalty.

Alternative: feed rescues into the reputation target through day ratings. Rejected while visitors have no ratings; the direct penalty can be replaced once a mood model exists.

### 7. Notifications

- Moderate injury: Info "Skier injured on <slope name>" with location; Warning with the "no ski patrol" message when no patroller is employed (the same moment the valley rescue is chosen).
- Waiting: each step, for open, unclaimed or not-yet-reached rescues with no patroller in `RidingToVictim`, raise the Warning "Injured skier still waiting" once when `t − AlarmTime ≥ 20 min`; set `Warned`. Valley rescues are skipped.
- Minor injuries raise nothing.

### 8. Presentation

`Presentation/Rescue/PatrollerPresenter` mirrors `MechanicPresenter`: a pooled `PatrollerView` per patroller with the snowmobile-with-rescue-sled model (from `service-vehicle-models`) and a `PatrollerFigure` using the mechanic figure rig with a red-and-white-cross material, a kneeling pose while treating and the seated pose while riding. The visitor renderer gets two poses: `Lie_Injured` (lying in the snow, skis or board beside) and `Lie_OnSled` (attached to the sled's load point). Positions are interpolated between steps as for mechanics.

> **Note from game-art-detail-staff-uniforms (#155):** use the `staff-figures` medic for the patroller instead of a `PatrollerFigure` on the mechanic rig: `MechanicFigure` is gone. Give each patroller a renderer-less anchor with `StaffFigure.On(go, StaffKind.Medic, patrollerId, clip)` (Presentation/Staff), which `StaffRenderSource` draws on the visitor figure in the white suit with the red cross, red helmet, mittens and skis (`StaffLook`), sharing the visitor material. Seat it on the snowmobile like the mechanic (`MechanicView.SeatOffset` with `Rest_Sit`); kneeling while treating needs a new visitor clip. Remember that simulated positions are altitudes: convert with `MapAltitude.ToWorldY` before placing the anchor (the mechanic presenter drew 1,200 m too high until #155). The medic is in the model galleries already (`StaffGallery`).

### 9. UI

`RescueStationDetailsContent` follows `GarageDetailsContent`: patroller rows with activity text and Dismiss (Confirm / Cancel), Hire patroller (disabled at 2), wage, waiting rescues, today's injuries, rescues and average response. `MedicalCentreDetailsContent` shows patients in treatment, patients today and fees today. Both refresh every frame while open. The debug control "Injure a visitor" joins the existing Debug controls (development builds and editor only).

### 10. Saving

`SaveSnapshot` gets a `RescueSnapshot` (patrollers, rescues, statistics, pending penalties, last wage day, per-centre day statistics) and the visitor snapshot gets the injury fields (`InjuryAt`, `PendingSeverity`, `Injured`, `TreatmentLeft`, `ClinicId`, `EndsStayEarly`) and the new states. `SaveFormat.Current` is bumped to the next free version; older saves load with an empty `RescueState` and default visitor fields. The `[NotSaved]` reflection test covers the new classes.

## Risks / Trade-offs

- **Rare events are hard to see in play** → the debug control and the Info notification with Show me make rescues easy to trigger and find.
- **Straight-line snowmobile rides cross cliffs and buildings** → the same simplification mechanics use; listed as an open question.
- **Night steps are large** → patroller timers are clamped per step so a hand-over never skips a state, and statistics roll at lift opening, not midnight.
- **Parallel changes touch the same files** (`VisitorSystem`, `SaveFormat`, `object-details-panel`, `Reputation`) → the save version is taken at apply time and the details-panel delta only changes the "Other service buildings" requirement.
- **Without a medical centre a valley ambulance takes patients at the station**, so a rescue station alone is enough to rescue; this is deliberate, so the start set's rescue station is useful on its own.

## Migration Plan

Save format bump; older saves load with no patrollers, rescues or injuries. No data migration.

## Open Questions

- Should patrollers ride along pistes and use lifts instead of a straight line?
- Should the rescue station's catalogue list two snowmobiles with rescue sled?
- Should avalanche control (#44) become a ski patrol job?
- Should a fast rescue also improve reputation, or only limit the damage?
- Should the medical centre get a capacity, with patients waiting or being sent to the valley when it is full?
