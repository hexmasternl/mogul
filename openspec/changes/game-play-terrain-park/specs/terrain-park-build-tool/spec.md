## ADDED Requirements

### Requirement: Terrain park option

The Slopes build category SHALL offer a *Terrain park* option next to Draw slope. Choosing it MUST start the park tool. While no slope is built, the option MUST be shown disabled with the reason "Build a slope first", reachable by tap or click.

#### Scenario: No slopes yet
- **GIVEN** a resort without slopes
- **WHEN** the player opens the Slopes category
- **THEN** Terrain park is disabled and tapping it shows "Build a slope first"

### Requirement: Choose a slope

The park tool's first step SHALL ask the player to tap or click a built slope. Slopes that cannot take a park (they already have one, or are narrower than 35 m) MUST be shown dimmed and, when tapped, say why. A suitable slope moves the tool to the lane step.

#### Scenario: Narrow slope
- **WHEN** the player taps a 30 m wide slope
- **THEN** the tool stays on the first step and says the slope is too narrow for a park

### Requirement: Lane step

In the lane step the tool SHALL show a preview of the lane on the chosen slope, starting 100 m long at the upper part of the slope, 25 m wide, on the right side. The player MUST be able to:

- move the start and end handles along the slope by dragging them; the handles move along the centre line only and have a hit area of at least 44 × 44 px at mobile scale;
- switch the side with Left / Right buttons;
- change the width in 5 m steps from 20 to 40 m with Smaller / Larger, the mouse wheel or `[` / `]`.

The preview MUST show the lane in the valid colour, or in the invalid colour with the reason (too steep, too little room left, too short).

#### Scenario: Drag the end handle
- **WHEN** the player drags the end handle 150 m further down the slope
- **THEN** the lane preview grows by 150 m and its length and price update

#### Scenario: Invalid reason shown
- **WHEN** the lane is stretched over a 27° section
- **THEN** the preview turns invalid and says "Too steep for a park"

### Requirement: Lane price and Confirm

The lane step SHALL show the price before Confirm: Tl 50,000 plus Tl 200 per metre of lane length. Confirm MUST be enabled only for a valid lane the player can afford; it builds the park through the build-cost flow and opens the feature step. Cancel MUST leave nothing behind and charge nothing; Back returns to the slope step.

#### Scenario: Confirm a 300 m lane
- **GIVEN** a valid 300 m lane and a balance of Tl 500,000
- **WHEN** the player confirms
- **THEN** the park is built, Tl 110,000 is charged and the feature step opens

#### Scenario: Cancel
- **WHEN** the player cancels in the lane step
- **THEN** no park exists and the balance is unchanged

### Requirement: Feature placement

The feature step SHALL show a picker with Kicker S, Kicker M, Kicker L, Box, Rail and Halfpipe, each card showing its minimum level and price. After choosing a card, the feature preview MUST sit on the lane's centre line and point downhill; with a mouse it follows the pointer along the lane, on touch it follows the point of the lane nearest the screen centre and can be dragged. The preview MUST show valid or invalid with the reason (outside the lane, too close to another feature, lane too narrow, wrong steepness, one halfpipe per park). Confirm places the feature and charges its price; Cancel removes the preview. The step stays open for the next feature until the player taps Done. The step can also be opened from the park's details panel with Add feature.

| Feature | Price |
| --- | --- |
| Box | Tl 8,000 |
| Kicker S | Tl 10,000 |
| Rail | Tl 12,000 |
| Kicker M | Tl 20,000 |
| Kicker L | Tl 35,000 |
| Halfpipe | Tl 250,000 |

#### Scenario: Place a kicker by touch
- **GIVEN** the feature step on a valid park, with Kicker M chosen
- **WHEN** the player pans the camera so the screen centre is over a free part of the lane and taps Confirm
- **THEN** a Kicker M is placed there pointing downhill and Tl 20,000 is charged

#### Scenario: Second halfpipe
- **GIVEN** a park that has a Halfpipe
- **WHEN** a second Halfpipe preview is shown
- **THEN** it is invalid with the reason "One halfpipe per park" and Confirm is disabled

### Requirement: Mouse, touch and keyboard

Every step of the park tool SHALL work with touch alone and with mouse and keyboard. No step may depend on hover or right-click. Enter MUST act as Confirm and Esc as Cancel where they are available; these keys are extras next to the on-screen buttons.

#### Scenario: Touch only
- **WHEN** a player using only touch builds a park lane and places three features
- **THEN** every step is completed with taps and drags on the slope and on-screen buttons

### Requirement: How parks look

A built park SHALL be drawn on the slope: the lane edges marked with low poles and banners in the park colour, and every feature as a low-poly model in the design system's style (snow kickers with a wooden lip, a box, a metal rail on snow supports, a halfpipe with snow walls). A closed park MUST show its lane markers crossed or dimmed. Previews MUST NOT be part of the world: they cast no shadows, are not selectable and are removed when the tool closes.

#### Scenario: Preview removed
- **WHEN** the player cancels the feature step with a preview showing
- **THEN** no feature model remains and nothing in the world can be selected at that spot
