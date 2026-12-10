# expansion-panel Specification

## Purpose

The Expansion panel and its map cues: where the player sees the next area's requirements and price, and buys the land with an explicit Confirm / Cancel step, by mouse, touch or keyboard.

## Requirements

### Requirement: Opening the Expansion panel

The Expansion panel SHALL open from the **Land** entry in the Resort menu and from the lock marker on the map. It MUST NOT open on hover. It is an edge-anchored panel that the player can close with its close button or Escape. Opening it closes any other top popup, as the Resort menu's one-popup rule requires.

#### Scenario: From the Resort menu
- **WHEN** the player taps Resort and then Land
- **THEN** the Resort menu closes and the Expansion panel opens

#### Scenario: Close
- **WHEN** the Expansion panel is open and the player presses Escape
- **THEN** the panel closes

### Requirement: Panel shows the offered area

The panel SHALL show the offered area's name, its size in hectares, its height range in metres (lowest to highest terrain point inside the outline), the price in Taler and the current balance. When no area is on offer, it MUST say that the whole mountain is open and show no Buy land button.

#### Scenario: New game
- **WHEN** the panel is opened at the start of a new game
- **THEN** it shows Lower slopes, its size and height range, and the price Tl 750,000

#### Scenario: Everything bought
- **GIVEN** every area in the reveal order is revealed
- **WHEN** the panel is opened
- **THEN** it says the whole mountain is open and shows no Buy land button

### Requirement: Requirement checklist with live progress

The panel SHALL list every requirement of the offered area as a row with a label, a progress bar, the text "current / target", and a met or unmet icon. Status MUST NOT be shown by colour alone. Rows MUST update while the panel is open, without closing and reopening it.

#### Scenario: Live update
- **GIVEN** the panel is open and shows "1 / 2" for lifts
- **WHEN** the player finishes building a second lift
- **THEN** the row shows "2 / 2" with the met icon

### Requirement: Buy land button

The panel SHALL have a **Buy land** button of at least 44×44 reference pixels. It is enabled only when the purchase would be accepted. When it is disabled, the panel MUST show the reason as text: which requirements are missing, or how much money is missing.

#### Scenario: Missing money
- **GIVEN** every requirement is met and the balance is Tl 700,000 against a price of Tl 750,000
- **WHEN** the panel is shown
- **THEN** Buy land is disabled and the panel says Tl 50,000 is missing

### Requirement: Purchase asks for Confirm or Cancel

Pressing Buy land SHALL show a confirmation naming the area and the price, with **Confirm** and **Cancel** buttons of at least 44×44 reference pixels. Only Confirm buys. Cancel, Escape or closing the panel MUST leave the money and the play area unchanged.

#### Scenario: Cancel
- **WHEN** the player presses Buy land and then Cancel
- **THEN** no money is charged and no area is revealed

#### Scenario: Confirm
- **WHEN** the player presses Buy land and then Confirm with every requirement met and enough money
- **THEN** the price is charged once and the area is revealed

### Requirement: Reveal fly-over

After a purchase, the camera SHALL make a short fly-over of the new area of at most 4 seconds and end with its focus point inside the new area. A tap, a click or Escape MUST skip it and leave the camera at its end view. The player's input MUST NOT act on the game world while the fly-over runs.

#### Scenario: Skip
- **WHEN** the fly-over is running and the player taps the screen
- **THEN** the fly-over ends at once with the focus point inside the new area, and the tap does not select or build anything

### Requirement: Lock marker on the map

While an area is on offer, the map SHALL show a lock marker at the edge of the play area next to the offered area. The marker MUST be a tap target of at least 44×44 reference pixels at every zoom level, and tapping or clicking it opens the Expansion panel. With no area on offer, no marker is shown.

#### Scenario: Tap the lock
- **WHEN** the player taps the lock marker
- **THEN** the Expansion panel opens for the offered area

### Requirement: Outline of the offered area

While the Expansion panel is open, the offered area's outline SHALL be drawn on the terrain as a dashed line. A **Show on map** button MUST move the camera's focus point to the area's centre, which the camera allows even though it is outside the play area, and returns into the play area when the panel closes.

#### Scenario: Show on map
- **WHEN** the panel is open and the player presses Show on map
- **THEN** the camera looks at the offered area and its dashed outline is visible

#### Scenario: Back inside on close
- **WHEN** the player closes the panel after Show on map
- **THEN** the camera's focus point is moved back to the nearest point inside the play area
