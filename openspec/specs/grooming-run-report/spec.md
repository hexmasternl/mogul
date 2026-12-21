# grooming-run-report Specification

## Purpose

Shows the player what the last night grooming run did with each slope that had grooming on, and why a slope was skipped. It does this through a report in the maintenance garage panel and a notification the first time a slope fails for a reason.

## Requirements

### Requirement: Last run report

When a night grooming run ends at 08:00, the game SHALL keep a report of that run. The report MUST list every slope that had grooming on when the run was planned at 19:00, in the run's candidate order. Each slope MUST have one of these results: **Completed** when the slope was groomed that night, or **Failed** with the slope's night result as the reason (No maintenance garage, Needs a winch groomer, No mechanic to drive or No groomer had time left). A slope with grooming off MUST NOT be listed. The report MUST replace the previous one only when the next run ends. A slope demolished after the run MUST be left out of the report. Before the first run has ended, there MUST be no report.

#### Scenario: Report after a night
- **GIVEN** slopes 1 and 2 with grooming on and slope 3 with grooming off, and one driven standard groomer with time for both slopes
- **WHEN** the run of the night ends at 08:00
- **THEN** the report lists slopes 1 and 2 as Completed and does not list slope 3

#### Scenario: Black slope without a winch groomer
- **GIVEN** a black slope with grooming on and only standard groomers
- **WHEN** the run ends at 08:00
- **THEN** the report lists the slope as Failed with the reason Needs a winch groomer

#### Scenario: During the next run
- **GIVEN** a report of last night's run
- **WHEN** the clock passes 19:00 and tonight's run is planned
- **THEN** the report still shows last night's run until tonight's run ends at 08:00

#### Scenario: Demolished slope
- **GIVEN** a report that lists slope 4 as Failed
- **WHEN** the player demolishes slope 4
- **THEN** the report no longer lists slope 4

#### Scenario: New game
- **WHEN** a new game is started and no run has ended yet
- **THEN** there is no report

### Requirement: Last grooming run section in the garage panel

The details panel of every maintenance garage SHALL show a **Last grooming run** section with the whole resort's report. Each slope MUST be listed in report order with its piste sign and colour, its name and its result. A row MUST be at least 44 reference pixels tall. A failed slope's result MUST be a **Failed** button of at least 44×44 reference pixels. Tapping or clicking it MUST show the reason and its suggested fix under the row, and tapping or clicking it again MUST hide them. The fixes are:

- Needs a winch groomer: "Research the winch groomer, then make a groomer a winch groomer at a maintenance garage." Once the winch groomer is invented: "Make a groomer a winch groomer at a maintenance garage."
- No mechanic to drive: "Hire more mechanics in the Staff panel."
- No groomer had time left: "Build another maintenance garage for more groomers."
- No maintenance garage: "Build a maintenance garage."

Tapping or clicking a slope's name MUST move the camera to the slope and keep the panel open. With no report, the section MUST read "No grooming run yet". While a run is in progress, the section MUST show the last report with the note "Tonight's run is under way". The section MUST update while the panel is open. None of this MAY depend on hover, right-click or a keyboard shortcut.

#### Scenario: Same report in every garage
- **GIVEN** two maintenance garages and a report with 3 slopes
- **WHEN** the player opens either garage
- **THEN** both panels list the same 3 slopes with the same results

#### Scenario: Reason on tap
- **GIVEN** a report that lists Slope 5 as Failed with No mechanic to drive
- **WHEN** the player taps Failed on Slope 5
- **THEN** the row shows "No mechanic to drive" and "Hire more mechanics in the Staff panel."
- **WHEN** the player taps Failed again
- **THEN** the reason and the fix are hidden

#### Scenario: Focus a slope
- **WHEN** the player taps the name of Slope 2 in the section
- **THEN** the camera moves to Slope 2 and the garage panel stays open

#### Scenario: No run yet
- **WHEN** the player opens a garage before the first run has ended
- **THEN** the section reads "No grooming run yet"

#### Scenario: Run in progress
- **GIVEN** a report of last night's run
- **WHEN** the player opens a garage at 22:00
- **THEN** the section lists last night's slopes and shows "Tonight's run is under way"

#### Scenario: Keyboard
- **WHEN** the player focuses a Failed button and presses Submit
- **THEN** the reason is shown as if it had been tapped

### Requirement: First-failure notification

When the night run is planned at 19:00, each slope with grooming on that is skipped for the reason Needs a winch groomer, No mechanic to drive or No groomer had time left, and has not been notified for that reason before, SHALL raise a Warning notification. The slope and reason pair MUST then count as notified and MUST NOT raise this notification again. The skip reason No maintenance garage MUST NOT raise it. Slopes notified on the same night for the same reason MUST share one notification. It names the first of them in the run's candidate order and, when there are more, how many others ("Slope 3 and 2 other slopes"). Different reasons on the same night MUST raise one notification each. Each notification MUST carry the first slope's location for Show me, and its message MUST name the reason and the fix:

- Needs a winch groomer: research the winch groomer and make a groomer a winch groomer, with an **Open Research** action while the winch groomer is not invented, and no action after it is invented;
- No mechanic to drive: hire more mechanics, with an **Open Staff** action;
- No groomer had time left: build another maintenance garage for more groomers, with no action.

A demolished slope's notified pairs MUST be dropped.

#### Scenario: First time short of a driver
- **GIVEN** a red slope with grooming on that has never been notified, and a standard groomer that stands parked without a driver
- **WHEN** the run is planned at 19:00 and the slope is skipped
- **THEN** one Warning notification names the slope and "no mechanic to drive", offers Open Staff and has Show me

#### Scenario: Not twice
- **GIVEN** a black slope that was notified for Needs a winch groomer last night
- **WHEN** it is skipped again tonight for the same reason
- **THEN** no notification is raised for it

#### Scenario: New reason for the same slope
- **GIVEN** a slope notified before for No mechanic to drive
- **WHEN** it is skipped tonight for No groomer had time left
- **THEN** a notification is raised for No groomer had time left

#### Scenario: Several slopes, one reason
- **WHEN** 3 black slopes are skipped for Needs a winch groomer for the first time on the same night
- **THEN** exactly one notification is raised, naming the first slope and "2 other slopes", with Show me to the first slope

#### Scenario: Winch groomer not yet invented
- **GIVEN** `research.snow.winch-groomer` is not invented
- **WHEN** a black slope is notified for Needs a winch groomer
- **THEN** the notification offers Open Research

#### Scenario: No garage
- **GIVEN** a resort without a maintenance garage and a slope with grooming on
- **WHEN** the run is planned
- **THEN** no first-failure notification is raised

### Requirement: Report and notified pairs are saved

The last run report and the notified slope and reason pairs SHALL be saved and restored. A save written before these existed MUST load with no report and no notified pairs.

#### Scenario: Round trip
- **GIVEN** a report with Slope 1 Completed and Slope 2 Failed with Needs a winch groomer, and Slope 2 notified for that reason
- **WHEN** the game is saved and continued
- **THEN** the garage panel shows the same report, and Slope 2 raises no notification when it is skipped for the same reason again

#### Scenario: Older save
- **WHEN** a save written before the report existed is loaded
- **THEN** the section reads "No grooming run yet" until the next run ends, and no slope counts as notified
