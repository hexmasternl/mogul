# performance-overlay Specification

## Purpose

A development-only overlay that shows the game's live frame rate, frame and thread times, CPU load, memory use and rendering statistics, so developers can see while playing whether the game stays within its performance budget.

## Requirements

### Requirement: Overlay follows the camera read-out

The editor and development builds SHALL show a performance overlay while the Camera (debug) read-out is open, and hide it when the read-out is closed. The overlay MUST start hidden when a game is entered. Release builds MUST NOT include the overlay or the code that measures it.

#### Scenario: Open the camera read-out
- **WHEN** a developer opens the Camera (debug) read-out by click or tap in a development build
- **THEN** the performance overlay appears

#### Scenario: Close the camera read-out
- **WHEN** a developer closes the Camera (debug) read-out
- **THEN** the performance overlay is hidden

#### Scenario: Release build
- **WHEN** the game is built as a release build
- **THEN** the performance overlay is not present

### Requirement: Frame figures shown

The overlay SHALL show the frame rate (fps) and the average and worst frame time (ms) over the last second, the CPU main thread and render thread time (ms) and the GPU frame time (ms). A figure the platform does not report MUST show "n/a" instead of a number.

#### Scenario: Frame figures present
- **WHEN** the overlay is shown in a development build
- **THEN** it shows the frame rate, average and worst frame time, main thread, render thread and GPU time, each with its unit

#### Scenario: GPU time not reported
- **WHEN** the graphics API does not report GPU frame time
- **THEN** the GPU line shows "n/a" and the other figures still show values

### Requirement: CPU and memory figures shown

The overlay SHALL show the game process's CPU load as a percentage of all processor cores, the total memory used by the game, the managed heap in use and reserved, graphics memory, and the managed memory allocated in the last frame. A figure the platform does not report MUST show "n/a".

#### Scenario: CPU and memory figures present
- **WHEN** the overlay is shown in a development build
- **THEN** it shows the CPU load in % and each memory figure in MB, with the last frame's allocation in KB

### Requirement: Rendering and screen figures shown

The overlay SHALL show the draw calls or batches, set-pass calls and triangles per frame, and the screen resolution, quality level, VSync setting and target frame rate, so readings from different machines can be compared.

#### Scenario: Rendering and screen figures present
- **WHEN** the overlay is shown in a development build
- **THEN** it shows the rendering counts and the resolution, quality level, VSync setting and target frame rate

### Requirement: Live refresh

While shown, the overlay SHALL refresh its figures at least twice a second. While hidden, it MUST NOT measure or refresh anything.

#### Scenario: Frame rate changes
- **WHEN** the frame rate drops from about 60 fps to about 30 fps while the overlay is shown
- **THEN** the frame rate and frame time figures show the new values within one second

#### Scenario: Hidden overlay
- **WHEN** the overlay is hidden
- **THEN** no performance counters are recording and no figure is updated

### Requirement: Over-budget highlighting

The frame rate and frame time figures SHALL be shown in amber when the frame time is above 16.7 ms (below 60 fps) and in red when it is above 33.3 ms (below 30 fps), and in the normal text colour otherwise.

#### Scenario: Frame time over budget
- **WHEN** the average frame time is 20 ms
- **THEN** the frame rate and average frame time figures are amber

#### Scenario: Frame time far over budget
- **WHEN** the worst frame time in the last second is 40 ms
- **THEN** the worst frame time figure is red

### Requirement: Unobtrusive overlay

The overlay SHALL be a compact panel with a black, semi-transparent background and light text, anchored to the top-left of the safe area below the HUD's top bar, so it covers neither the debug stack nor the camera controls. It MUST be read-only and MUST NOT take pointer or touch input: clicks, taps and drags on it reach the map underneath. A refresh that changes no value MUST NOT rewrite any label.

#### Scenario: Tap through the overlay
- **WHEN** a developer taps or drags on the map where the overlay is drawn
- **THEN** the map receives the input as if the overlay were not there

#### Scenario: Unchanged values
- **WHEN** the overlay refreshes and no figure's text has changed
- **THEN** no label is rewritten
