# Design

## Context

When the run is planned at 19:00, `GroomingSystem.Step` calls `PlanRun` and then `RecordNightResults`. That sets `SlopeGrooming.LastNightResult` to Grooming off or a skip reason. `ApplyFinished` sets it to Groomed when a slope's grooming ends. A slope planned for tonight keeps last night's value until it is finished. So at any moment during the night, the per-slope field mixes two runs. The run closes when `toGameSeconds >= CurrentRun.EndSeconds` (08:00), and every planned slope has finished by then.

The garage panel (`GarageDetailsContent`) already builds mechanic, groomer and vehicle rows, and refreshes them while it is open. Grooming notifications go through `MaintenanceNotificationFeed`, which already turns `MogulWarningRaised` into a `Notification` with a location and an action (`NotificationActions.OpenStaff`, `OpenResearch`). The `slope-grooming` spec's "Grooming records follow the built slopes" keeps per-slope records in step with the slope network by id.

## Goals / Non-Goals

**Goals:** a stable, saved snapshot of the last completed run that the UI can read without working anything out; a first-failure event that is deterministic and the same at every game speed; no change to planning, night results or the mogul warning.

**Non-Goals:** run history, per-garage reports, live display of tonight's run, slope naming.

## Decisions

### D1. Snapshot at run close, with the candidate order captured at planning

When the run is planned, keep the ordered list of candidate slope ids (grooming on) as tonight's pending report. When the run closes at 08:00, turn it into the `GroomingRunReport`: for each id still built, Completed when its `LastNightResult` is Groomed, else Failed with its `LastNightResult`. The finished report replaces `LastRunReport`.

*Alternative:* derive the report live from `LastNightResult`. Rejected because during the night the field mixes two runs (see Context), and the order would be lost.

*Alternative:* snapshot at 19:00 with planned slopes as "Planned". Rejected because the issue asks for the previous run, and "Planned" is neither Completed nor Failed.

The pending list is saved with the run in progress, so a save made during the night still produces the right report at 08:00.

### D2. Report lives in the simulation, the UI only reads it

`GroomingSystem` exposes `LastRunReport` (null before the first run) and `RunInProgress` (`CurrentRun != null`). Entries are a slope id and a `GroomingNightResult`, nothing more. The panel works out the name ("Slope <id>"), the current piste sign and colour, the reason text and the fix. Demolished slopes are filtered in the same `Sync()` that drops grooming records by id, so the report never names a slope that is gone.

### D3. First-failure event raised after `RecordNightResults`

After `RecordNightResults`, walk tonight's candidates in order and collect skipped slopes whose result is NeedsWinch, NoDriver or NoTimeLeft and whose (slope id, reason) pair is not yet in `NotifiedFailures`. Add the pairs, group them by reason (keeping candidate order), and raise one `FirstGroomingFailure` event per reason, with the first slope id, the count of the others, the reason, the first slope's mid-point location and `WinchInvented`. Raising the event at planning time ties it to the same deterministic moment as the night result, so game speed doesn't change it.

*Alternative:* one notification per slope. Rejected because it spams the 25-entry history on a big resort, and the mogul warning already sets the combined pattern.

### D4. Notified pairs are a set kept per slope

`NotifiedFailures` is a set of (slope id, reason). It is never cleared on grooming (assumption, see Open Questions). A demolished slope's pairs are dropped in `Sync()`. A rebuilt slope gets a new id, so it starts clean.

### D5. Notification texts and actions in the feed

`MaintenanceNotificationFeed` subscribes to `FirstGroomingFailure` and builds a Warning:

- Title: "<Slope> wasn't groomed: <reason>", or "<Slope> and N other slopes weren't groomed: <reason>".
- Message: the fix from the spec.
- Action: Open Research for NeedsWinch while the winch groomer is not invented, Open Staff for NoDriver, none otherwise.
- Location: the first slope's location, for Show me.

The fix strings are shared constants used by both the feed and the garage panel, so the two always use the same wording.

### D6. Panel section

A `GroomingReportBlock` is added to `GarageDetailsContent` after Groomers and before Vehicles. Each row holds:

- the piste sign
- a name button that calls `CameraControls.Current?.FocusOn` at the slope's mid-point, the same as notification Show me
- the result: a "Completed" label, or a "Failed" button that toggles an inline reason and fix label

Rows are rebuilt only when the report object or the slope set changes, so an open "Failed" stays open while the panel refreshes. All targets are at least 44 reference pixels. The block uses the details panel's existing row, button and caption classes, so the redesign in #149 restyles it with the rest of the panel.

### D7. Saving

The save format goes up by one. Saved:

- the report: entries of slope id and result name, or nothing when there is no report
- tonight's pending candidate order, while a run is in progress
- the notified pairs

Older saves load with no report, no pending list and no notified pairs. A save made mid-run in an older format closes its run without a report, and the next night produces one.

## Risks / Trade-offs

- [The garage panel gets long on a big resort] → the section sits in the panel's scroll view, the rows are compact, and the open question about a tab is left for #149.
- [Report and slope panel could disagree] → both read `LastNightResult`. The report freezes it at 08:00, and the slope panel shows "Tonight: Planned" during the run, so they only differ in a way the note "Tonight's run is under way" explains.
- [Notification noise on the first night of a new resort with many black slopes] → grouping by reason caps it at 3 notifications a night.

## Migration Plan

Save format + 1, with a migration that fills empty values. There is no rollback concern beyond the usual: older builds can't read newer saves.

## Open Questions

- Should grooming a slope reset its notified pairs, so a later failure is reported again? Assumed no. Changing this only touches D4's clearing rule.
- Should the section become a tab after the details panel redesign (#149)? That only changes where `GroomingReportBlock` is placed.
