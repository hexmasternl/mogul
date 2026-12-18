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

The panel SHALL list every requirement of the offered area as a row with its goal sentence, a progress bar, the text "current / target", and a met or unmet icon. Status MUST NOT be shown by colour alone. Rows MUST update while the panel is open, without closing and reopening it.

#### Scenario: Live update
- **GIVEN** the panel is open and shows "1 / 2" for lifts
- **WHEN** the player finishes building a second lift
- **THEN** the row shows "2 / 2" with the met icon

#### Scenario: Goal sentence shown
- **WHEN** the panel is opened at the start of a new game
- **THEN** the lift row reads "Build 2 lifts (tow, chair or detachable)" and the reputation row reads "Reach a reputation of 40 (out of 100)"

### Requirement: Buy land button

The panel SHALL have a **Buy land** button of at least 44×44 reference pixels. It is enabled only when the purchase would be accepted. When it is disabled, the panel MUST show the reason as text: "Still needed:" followed by the missing phrase of every unmet requirement, or, with every requirement met, how much money is missing.

#### Scenario: Missing money
- **GIVEN** every requirement is met and the balance is Tl 700,000 against a price of Tl 750,000
- **WHEN** the panel is shown
- **THEN** Buy land is disabled and the panel says Tl 50,000 is missing

#### Scenario: Missing requirements named
- **GIVEN** Lower slopes is offered with 2 of 2 lifts, 2 of 3 slopes, 40 of 150 best daily skiers and reputation 31 of 40
- **WHEN** the panel is shown
- **THEN** Buy land is disabled and the panel says "Still needed: 1 more slope, 110 more daily skiers, reputation +9"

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

### Requirement: Offered area outline and Show on map

While the Expansion panel is open, the offered area's outline SHALL be drawn on the terrain as a dashed line. A **Show on map** button MUST move the camera's focus point to the area's centre. Closing the panel MUST leave the camera where it is.

#### Scenario: Show on map
- **WHEN** the panel is open and the player presses Show on map
- **THEN** the camera looks at the offered area and its dashed outline is visible

#### Scenario: Camera stays on close
- **WHEN** the player closes the panel after Show on map
- **THEN** the camera's focus point stays at the offered area and the dashed outline is no longer drawn

### Requirement: Expandable requirement help

Tapping or clicking a requirement row SHALL expand it to show the requirement's hint, and tapping or clicking it again MUST collapse it. At most one row is expanded at a time, and every row starts collapsed when the panel opens. Rows MUST NOT expand on hover, and each row header MUST be a hit target of at least 44×44 reference pixels.

#### Scenario: Expand
- **WHEN** the player taps the reputation row
- **THEN** it shows the reputation hint

#### Scenario: Collapse
- **GIVEN** the reputation row is expanded
- **WHEN** the player taps it again
- **THEN** the hint is hidden

#### Scenario: One at a time
- **GIVEN** the reputation row is expanded
- **WHEN** the player taps the slopes row
- **THEN** the slopes row is expanded and the reputation row is collapsed

#### Scenario: No hover
- **WHEN** the mouse pointer rests on a row without clicking
- **THEN** no row expands

### Requirement: Requirement action button

An expanded row SHALL show one action button of at least 44×44 reference pixels: **Open Build menu** for lift, slope and building requirements, and **Open Statistics** for daily skier and reputation requirements. Pressing it MUST close the Expansion panel and open that panel. Research requirements MUST show no action button.

#### Scenario: Slopes row opens the Build menu
- **GIVEN** the slopes row is expanded
- **WHEN** the player presses Open Build menu
- **THEN** the Expansion panel closes and the Build menu opens

#### Scenario: Reputation row opens Statistics
- **GIVEN** the reputation row is expanded
- **WHEN** the player presses Open Statistics
- **THEN** the Expansion panel closes and the Statistics panel opens

### Requirement: Live context in rows

The daily skiers row SHALL also show today's count of different visitors who rode a lift so far ("Today: 87"). The reputation row SHALL also show the reputation trend in words (rising, steady or falling). Both MUST update while the panel is open.

#### Scenario: Today's skiers
- **GIVEN** the best daily skier count is 120 and 87 different visitors rode a lift today
- **WHEN** the panel is shown
- **THEN** the daily skiers row shows "120 / 150" and "Today: 87"

#### Scenario: Reputation trend
- **GIVEN** the reputation is more than 1 point higher than 7 nights ago
- **WHEN** the panel is shown
- **THEN** the reputation row shows that the trend is rising

### Requirement: Panel fits with expanded rows

With a row expanded, the panel SHALL stay inside the screen and its body MUST scroll so that every row, the price and the buttons can be reached, at every window size from 1280×720 to 3840×2160 and every UI scale the settings allow.

#### Scenario: Small window
- **GIVEN** a 1280×720 window at the largest UI scale
- **WHEN** the player expands the last requirement row
- **THEN** the panel stays on screen and the Buy land button can be reached by scrolling
