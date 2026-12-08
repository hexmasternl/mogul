# Spec Delta

## Purpose

Lets slopes and lifts be closed and reopened, by the player or by game rules, with a visible reason, and makes visitors route around closed slopes and lifts.

## ADDED Requirements

### Requirement: Slopes and lifts can be closed

Every built slope and lift SHALL be open or closed. A new slope or lift MUST be open. A slope or lift MUST be closed while it has at least one closure reason: closed by the player, "Avalanche danger", "Avalanche" or "Avalanche control". It MUST be open when it has none.

#### Scenario: New slope
- **WHEN** the player builds a slope
- **THEN** it is open

#### Scenario: Two reasons
- **GIVEN** a lift closed by the player that is also closed by auto-close
- **WHEN** auto-close reopens it
- **THEN** it stays closed because the player closed it

### Requirement: The player closes and opens

The details panel of a slope or lift SHALL have an Open or Close button. Close MUST add the player's closure; Open MUST clear the player's closure and an "Avalanche danger" closure. Closing MUST happen at once, also while the game is paused. Open MUST be disabled, with the reason shown, while a closure reason the player can't clear is present.

#### Scenario: Close a slope
- **WHEN** the player taps Close on an open slope's panel
- **THEN** the slope is closed and the panel shows "Closed" and an Open button

#### Scenario: Reopen
- **WHEN** the player taps Open on a slope they closed, with no other reason present
- **THEN** the slope is open

### Requirement: The status shows the reason

A closed slope or lift SHALL show its status with the reason as text: "Closed: avalanche" first, then "Closed: avalanche control", then "Closed: avalanche danger", then "Closed" for a player closure. For a lift, the condition statuses of `lift-condition` (Broken down, Closed for safety, Mechanic on the way, Being serviced) MUST be shown before these.

#### Scenario: Reason shown
- **WHEN** a slope is closed by auto-close and by the player
- **THEN** its status is "Closed: avalanche danger"

### Requirement: A closing lift winds down

A lift that closes SHALL stop letting visitors board at once. Riders already on it MUST be carried to the end station, and then the lift MUST stop with its normal smooth stop. Visitors in its queue MUST leave it and pick another route. A lift that opens again MUST start with its normal smooth start. A closed lift MUST NOT wear, and mechanics MUST still be able to service or repair it.

#### Scenario: Close a running chairlift
- **GIVEN** a chairlift with 12 riders and 20 visitors in its queue
- **WHEN** the lift closes
- **THEN** nobody boards, the 12 riders get off at the top, then the lift stops, and the 20 visitors leave the queue

### Requirement: Visitors avoid closed slopes and lifts

Visitors SHALL leave closed slopes and lifts out of every route they plan and MUST NOT walk to, queue for, board or start skiing a closed slope or lift. A visitor already skiing a slope when it closes MUST finish it. A visitor with no open route MUST be handled as a stuck visitor (`visitor-movement`).

#### Scenario: Another way down
- **GIVEN** a lift top with a closed red slope and an open blue slope
- **WHEN** an intermediate visitor gets off the lift
- **THEN** the visitor skis the blue slope

#### Scenario: Skier on the slope
- **WHEN** a slope closes while 4 visitors are skiing it
- **THEN** the 4 visitors finish it and nobody new starts it

### Requirement: Closures update the network at once

Opening or closing a slope or lift SHALL update the routes visitors plan with from the next decision they make, without rebuilding anything the player built.

#### Scenario: Reopen during the day
- **WHEN** the player reopens the only lift out of the village at 11:00
- **THEN** visitors waiting in the village start using it

### Requirement: Selecting a slope

A built slope SHALL be selectable by tap or click on its surface, which MUST open the slope details panel and mark the slope by more than colour alone. Selection MUST work by touch alone and MUST NOT need hover or right-click. While a build tool is open, tapping a slope MUST NOT select it.

#### Scenario: Tap a slope
- **WHEN** the player taps a built slope
- **THEN** its outline is highlighted and its details panel opens

### Requirement: Slope details panel

The slope details panel SHALL use the details panel layout and show the slope's name ("Slope <number>"), its colour as word and icon, its length, its status with reason, and, for an exposed slope, "Avalanche terrain" with its area and effective danger. It MUST have the Open or Close button and the avalanche control controls. The panel MUST update while open, and every button MUST be at least 44×44 reference pixels.

#### Scenario: Exposed slope
- **WHEN** the player opens the panel of an exposed red slope in Summit at level 4
- **THEN** it shows "Slope 3", "Red", its length, "Open", "Avalanche terrain · Summit · 4 High", Close and Avalanche control

#### Scenario: Status updates
- **WHEN** an avalanche hits the slope while its panel is open
- **THEN** the status changes to "Closed: avalanche" without reopening the panel

### Requirement: Closures are saved

The player's closures and the other closure reasons of every slope and lift SHALL be saved and restored, and a closed lift MUST load stopped. A save from before this change MUST load with no closure reasons on any slope or lift.

#### Scenario: Closed lift after continue
- **GIVEN** the player closed a T-bar
- **WHEN** the player saves and continues
- **THEN** the T-bar is closed and standing still
