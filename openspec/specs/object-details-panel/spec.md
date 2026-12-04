# object-details-panel Specification

## Purpose

Defines how the player opens information about built objects: selecting a lift or service building with a click or tap, and the edge-anchored details panel that shows the lift's condition and status or the maintenance garage's mechanics with hire and dismiss controls.

## Requirements

### Requirement: Selecting an object

While no build tool is active, a click or a tap on a lift (station, pole or cable) or on a service building SHALL select it and open its details panel. A camera drag MUST NOT select anything. Selecting another object MUST replace the panel's contents.

#### Scenario: Tap a lift
- **WHEN** the player taps a lift's pole with no build tool open
- **THEN** that lift's details panel opens

#### Scenario: Dragging the camera
- **WHEN** the player drags across a lift to pan the camera
- **THEN** no panel opens

#### Scenario: Build tool active
- **WHEN** the apartment build tool is open and the player taps a lift
- **THEN** no details panel opens

### Requirement: Details panel layout

The details panel SHALL be anchored to the right screen edge, scale with the UI scale, and MUST NOT overlap the HUD pills, notification drawer or Build button at 1280×720. Every control in it MUST be at least 44×44 px. It MUST have a close button, and Escape MUST also close it.

#### Scenario: Close
- **WHEN** the player taps the panel's close button
- **THEN** the panel closes and nothing is selected

### Requirement: Lift details

The lift panel SHALL show the lift's name or type and its condition as a whole percentage with its band (Good, Worn, Poor, Critical). It MUST also show the lift's status: Running, Broken down, Closed for safety, Mechanic on the way, or Being serviced. The panel MUST update while open.

#### Scenario: Mechanic arrives
- **WHEN** the panel of a broken-down lift is open and the claiming mechanic starts working
- **THEN** the status changes from "Mechanic on the way" to "Being serviced" without reopening the panel

### Requirement: Maintenance garage details

The maintenance garage panel SHALL list each mechanic based there with their activity: "At the garage", "Riding to <lift>", "Servicing <lift>", "Repairing <lift>" or "Returning". It MUST also show the wage per mechanic per day, the number of lifts needing a repair or service, a Hire mechanic button and a Dismiss button per mechanic.

#### Scenario: Garage panel
- **WHEN** the player opens a garage with one mechanic servicing the Dorfbahn
- **THEN** the panel lists "Servicing Dorfbahn", shows Tl 230 per day, and offers Hire mechanic and Dismiss

### Requirement: Confirming dismissal

Dismiss SHALL ask for confirmation with on-screen Confirm and Cancel buttons before the mechanic is dismissed. Cancel MUST change nothing.

#### Scenario: Cancelled
- **WHEN** the player taps Dismiss and then Cancel
- **THEN** the mechanic is still employed

### Requirement: Other service buildings

Selecting a rescue station or a medical centre SHALL open a details panel with the building's name and the vehicles based there, and no hire controls.

#### Scenario: Rescue station
- **WHEN** the player taps a rescue station
- **THEN** the panel shows "Rescue station" with its snowmobile and snowmobile with rescue sled
