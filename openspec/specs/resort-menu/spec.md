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
- an **Open to public** switch showing the resort's current open state
- **Apply** and **Cancel** buttons, each at least 44×44 reference pixels

#### Scenario: Open settings
- **WHEN** the resort is named "Alpenrose" and the player chooses Settings in the Resort menu
- **THEN** the Resort menu closes and the Resort settings panel shows "Alpenrose" in the name field and "Save file: alpenrose.mgl"

#### Scenario: Switch shows the open state
- **WHEN** the resort is closed to the public and the player opens the Resort settings panel
- **THEN** the Open to public switch is off and reads "Closed"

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

### Requirement: Open to public switch

The **Open to public** switch SHALL open the resort when turned on and close it when turned off, and the change MUST take effect at once, without Apply. Cancel and Escape MUST NOT undo it. The switch MUST show its state as text ("Open" / "Closed") as well as colour. It MUST work by click, tap, and Space or Enter when focused, with a hit target of at least 44×44 reference pixels.

#### Scenario: Open the resort
- **GIVEN** a closed resort
- **WHEN** the player taps the Open to public switch
- **THEN** the switch reads "Open" and the resort is open to the public, without pressing Apply

#### Scenario: Cancel keeps the open state
- **GIVEN** a closed resort and the Resort settings panel open
- **WHEN** the player turns the switch on and then taps Cancel
- **THEN** the panel closes and the resort stays open

#### Scenario: Works while paused
- **GIVEN** game time is paused
- **WHEN** the player turns the switch on
- **THEN** the resort is open to the public

#### Scenario: Keyboard
- **WHEN** the switch has keyboard focus and the player presses Space
- **THEN** the switch toggles, and the name field does not change

### Requirement: Not-ready hint

When the resort is open but not ready, the Resort settings panel SHALL show a text hint saying that no guests will come until the resort has a ski loop and an apartment, hotel or parking lot. A resort is not ready when it lacks a ski loop, or has no apartment, hotel or parking lot. The hint MUST NOT stop the resort from opening, and MUST NOT show while the resort is closed or ready.

#### Scenario: Open without a slope
- **GIVEN** a resort with a tow lift and an apartment but no slope
- **WHEN** the player turns the Open to public switch on
- **THEN** the resort is open and the panel shows the not-ready hint

#### Scenario: Ready resort
- **GIVEN** a resort with a ski loop and an apartment
- **WHEN** the player turns the Open to public switch on
- **THEN** no not-ready hint is shown

### Requirement: Resort pill shows the resort status

The Resort pill's resort icon SHALL be coloured by the resort status: **red** while the resort is closed and game time runs, **orange** while game time is paused whatever the open state, and **green** while the resort is open and game time runs. The colours MUST come from the design tokens `invalid`, `ember` and `valid`, in their day or night variant. The icon MUST update as soon as the status changes.

#### Scenario: New game
- **WHEN** a new game starts closed with game time running
- **THEN** the Resort pill's icon is red

#### Scenario: Open and running
- **WHEN** the resort is open and game time runs
- **THEN** the Resort pill's icon is green

#### Scenario: Paused
- **WHEN** game time is paused, whether the resort is open or closed
- **THEN** the Resort pill's icon is orange

#### Scenario: Immediate update
- **GIVEN** a closed resort with game time running
- **WHEN** the player turns the Open to public switch on
- **THEN** the Resort pill's icon turns green before the panel is closed

### Requirement: Resort status as text

The Resort menu SHALL show the resort status as text at its top, above Settings: "Closed to public" or "Open to public", followed by " · Paused" while game time is paused. This line MUST be information only and MUST NOT be a menu entry. Colour MUST never be the only way to tell the status.

#### Scenario: Status line
- **WHEN** the resort is open, game time is paused and the player opens the Resort menu
- **THEN** the menu's top line reads "Open to public · Paused", and Settings is still the first entry

### Requirement: Land entry

The Resort menu SHALL have a **Land** entry with an icon and its label, directly below Settings, at least 44 reference pixels tall. Choosing it closes the menu and opens the Expansion panel. While an area is ready to buy, the entry MUST show a marker that is not colour alone (for example a dot with the text "Ready").

#### Scenario: Open the Expansion panel
- **WHEN** the player opens the Resort menu and taps Land
- **THEN** the Resort menu closes and the Expansion panel opens

#### Scenario: Ready marker
- **WHEN** every requirement of the offered area is met
- **THEN** the Land entry shows the ready marker

### Requirement: Resort pill shows the level

The Resort pill SHALL show the resort level as a small number badge next to its caption. With the badge, the HUD MUST still fit as the "HUD still fits with the Resort pill" requirement says.

#### Scenario: Level badge
- **WHEN** a new game starts
- **THEN** the Resort pill shows the badge 1

#### Scenario: Still fits
- **WHEN** the window is 1440×1080 at the largest UI scale and the level is 6
- **THEN** no HUD element overlaps another
