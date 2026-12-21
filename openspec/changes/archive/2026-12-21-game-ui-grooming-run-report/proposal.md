# Proposal

> GitHub issue: [#147 Last grooming run report in the maintenance garage panel, with a first-failure notification per slope](https://github.com/hexmasternl/mogul/issues/147)

## Why

A slope with grooming on can be left ungroomed night after night with no cause the player can see. The usual case is a black slope with no winch groomer, so it looks as if grooming ignores the setting. The simulation already works out why each slope was skipped (`slope-grooming`, "Night grooming result per slope"). The player can only see it one slope at a time, in the slope's own panel, or through the mogul warning after 5 ungroomed days. A resort-wide report of the last run, plus an early notification, makes the cause visible on the first night it happens.

## What Changes

- **Run report.** When the night run ends at 08:00, the game keeps a report of it: every slope that had grooming on when the run was planned, in planning order, each with Completed or the reason it was skipped. The report is saved. A slope demolished since the run drops out of it.
- **Last grooming run section in every maintenance garage panel.** It lists the report's slopes with their piste sign, name and **Completed** or **Failed**. Tapping **Failed** shows the reason and a suggested fix inline. Tapping a slope's name moves the camera to the slope. Before the first run it reads "No grooming run yet". During a run it shows the previous run, with "Tonight's run is under way".
- **First-failure notification.** At 19:00, a slope skipped for the first time for a reason (needs a winch groomer, no mechanic to drive, no groomer had time left) raises a Warning with Show me and a fix: Open Research (before the winch groomer is invented), Open Staff (no mechanic) or no action (no time left). First failures that share a reason on the same night are combined into one notification. Which slope and reason pairs have been notified is saved, so a pair is never notified twice.
- The save format goes up by one. Older saves load with no report and nothing notified.

## Capabilities

### New Capabilities
- `grooming-run-report`: the report of the last night grooming run, how the maintenance garage panel shows it, the first-failure notification per slope and reason, and saving both.

### Modified Capabilities
- None. The mogul warning, the slope panel's "Last night" line, the night result and how the run is planned stay unchanged.

## Impact

- Simulation: `game/Assets/Mogul/Simulation/Grooming/`. A run report snapshot taken when the run closes in `GroomingSystem.Step`, a notified set per slope and reason, a first-failure event raised after `RecordNightResults`, and the drop of demolished slopes from both, in line with "Grooming records follow the built slopes".
- Saving: `GroomingSystem.Saving.cs` and `Simulation/Saving/SaveFormat.cs` (format version + 1, migration for older saves, save-coverage checks).
- UI: `UI/Details/GarageDetailsContent.cs` (a new Last grooming run section) and `UI/Hud/MaintenanceNotificationFeed.cs` (the new notification). Camera focus reuses `CameraControls.Current.FocusOn`, the same call Show me uses.
- Tests: EditMode tests under `game/Assets/Tests/Simulation.Tests/Grooming/` and UI tests for the garage panel and the feed.

## Assumptions & open questions

Carried over from the issue:

- The report is a snapshot taken at 08:00. During the night the previous run stays on screen.
- The report covers the whole resort and is the same in every garage.
- "No maintenance garage" can still appear in the report when a garage was built after a run that had none. The original issue text assumed it couldn't.
- The notification is raised at 19:00, when the reasons are known, so the player has the evening to react.
- First failures that share a reason on the same night are combined into one notification, the same way as the mogul warning. Its severity is Warning.
- A slope and reason pair that has been notified is never notified again, also after the slope has been groomed in between. **Open question:** should grooming reset it?
- Slope names stay "Slope <id>".
- **Open question:** should the report become a tab once the details panel redesign (#149) lands, given how long the garage panel is getting?
