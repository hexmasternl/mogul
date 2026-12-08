# Spec Delta

## MODIFIED Requirements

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

## ADDED Requirements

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
