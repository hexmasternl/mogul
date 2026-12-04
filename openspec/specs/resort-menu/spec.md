# resort-menu Specification

## Purpose

Defines the Resort pill in the HUD, the drop-down Resort menu it opens, and the Resort settings panel where the player names the resort. All of it works by mouse, touch and keyboard.

## Requirements

### Requirement: Resort pill

The HUD SHALL show a **Resort pill** in the top-right group, directly left of the weather pill. It uses the same pill style as the other HUD pills. The pill MUST show the caption "Resort" and a down-chevron icon. The whole pill MUST be a single button with a hit target of at least 44×44 reference pixels.

#### Scenario: Pill placement
- **WHEN** the HUD is shown at 1920×1080
- **THEN** the Resort pill is directly left of the weather pill, on the same row, and the weather pill is still directly left of the visitors pill

#### Scenario: Pill content
- **WHEN** the HUD is shown
- **THEN** the Resort pill shows the caption "Resort" and a down-chevron

### Requirement: HUD still fits with the Resort pill

With the Resort pill added, every HUD element SHALL stay fully visible and MUST NOT overlap any other element. This holds at every window size from 1280×720 to 3840×2160, at every aspect ratio from 4:3 to 21:9, and at every UI scale the settings allow.

#### Scenario: Narrow window
- **WHEN** the window is 1440×1080 (4:3) at the largest UI scale
- **THEN** these are all fully visible and none of their bounds intersect:
  - the money pill
  - the Resort pill
  - the weather pill
  - the visitors pill
  - the notification bar
  - the Build button

### Requirement: Resort menu opens downward

Clicking or tapping the Resort pill SHALL open the **Resort menu** as a list directly below the pill, inside the safe area. While the menu is open the chevron MUST point up and the pill MUST look selected. The first entry SHALL be **Settings**, with an icon and its label. Every entry MUST be at least 44 reference pixels tall. The menu MUST NOT open on hover.

#### Scenario: Open the menu
- **WHEN** the player clicks or taps the Resort pill while the menu is closed
- **THEN** the Resort menu is shown below the pill with Settings as its first entry, and the chevron points up

#### Scenario: No hover
- **WHEN** the mouse pointer rests on the Resort pill without clicking
- **THEN** the Resort menu stays closed

### Requirement: Resort menu closes

The Resort menu SHALL close when any of these happens:
- the player clicks or taps the Resort pill again
- the player chooses an entry
- the player clicks or taps anywhere outside the menu
- the player presses Escape

A click or tap outside the menu that closes it MUST NOT also act on the game world.

#### Scenario: Toggle closed
- **WHEN** the Resort menu is open and the player taps the Resort pill
- **THEN** the menu closes and the chevron points down

#### Scenario: Tap outside
- **WHEN** the Resort menu is open and the player taps the terrain
- **THEN** the menu closes and nothing in the world is selected or built

#### Scenario: Escape
- **WHEN** the Resort menu is open and the player presses Escape
- **THEN** the menu closes

### Requirement: One top popup at a time

At most one of these SHALL be open at a time: the Resort menu, the expanded notification drawer and the build row. Opening one MUST close any other that is open.

#### Scenario: Menu closes the drawer
- **WHEN** the notification drawer is expanded and the player opens the Resort menu
- **THEN** the drawer collapses and the Resort menu is shown

#### Scenario: Build closes the menu
- **WHEN** the Resort menu is open and the player taps Build
- **THEN** the Resort menu closes and the build row opens

### Requirement: Resort settings panel

Choosing **Settings** SHALL open the **Resort settings** panel, centred in the safe area. The panel MUST show:
- the title "Resort settings"
- a **Resort name** text field holding the current name, focused with its text selected
- a caption showing the save file name the entered name would get, in the form `Save file: <slug>.mgl`
- **Apply** and **Cancel** buttons, each at least 44×44 reference pixels

#### Scenario: Open settings
- **WHEN** the resort is named "Alpenrose" and the player chooses Settings in the Resort menu
- **THEN** the Resort menu closes and the Resort settings panel shows "Alpenrose" in the name field and "Save file: alpenrose.mgl"

### Requirement: Live save-file preview

The save-file caption SHALL update as the player types. It MUST show exactly the slug that Apply would give, including any uniqueness suffix.

#### Scenario: Preview follows typing
- **WHEN** the player changes the name field to "Zürs am Arlberg"
- **THEN** the caption reads "Save file: zurs-am-arlberg.mgl" without pressing Apply

#### Scenario: Preview shows the suffix
- **WHEN** another saved resort already uses `alpenrose` and the player types "Alpenrose"
- **THEN** the caption reads "Save file: alpenrose-2.mgl"

### Requirement: Apply and Cancel

Apply SHALL rename the resort to the entered name, close the panel and update the slug. Cancel SHALL close the panel without changing anything. The keyboard MUST offer the same actions: Enter applies and Escape cancels. These keys are shortcuts only, because both buttons are always on screen.

#### Scenario: Apply a new name
- **WHEN** the player enters "Alpenrose" and taps Apply
- **THEN** the panel closes, the resort's name is "Alpenrose" and its slug is `alpenrose` (or the unique form of it)

#### Scenario: Cancel keeps the name
- **WHEN** the resort is named "New Resort", the player types "Alpenrose" and presses Escape
- **THEN** the panel closes and the resort is still named "New Resort" with an unchanged slug

### Requirement: Invalid names cannot be applied

If the entered name, after trimming and collapsing spaces, is empty or longer than 40 characters, Apply SHALL be disabled. A message MUST say why: "Enter a name" or "Use at most 40 characters". The message MUST be text, not colour alone.

#### Scenario: Empty name
- **WHEN** the player clears the name field
- **THEN** Apply is disabled and the panel shows "Enter a name"

#### Scenario: Too long
- **WHEN** the player enters a name of 41 characters
- **THEN** Apply is disabled and the panel shows "Use at most 40 characters"

#### Scenario: Enter on an invalid name
- **WHEN** the name field is empty and the player presses Enter
- **THEN** nothing is renamed and the panel stays open

### Requirement: Game shortcuts suspended while typing

While the Resort name field has keyboard focus, keys typed into it MUST NOT trigger game shortcuts, such as camera movement or rotation.

#### Scenario: Typing does not move the camera
- **WHEN** the name field is focused and the player types "wasd"
- **THEN** the field contains "wasd" and the camera has not moved
