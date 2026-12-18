## MODIFIED Requirements

### Requirement: Step 1 places the base station

In step 1 the tool SHALL show a preview of the base station on the terrain, facing uphill along the steepest direction of the ground under it, and whether the spot is valid, with the reason if it is not (tow-lift-line "Base station on its own"). When the station needs levelling, the preview MUST also show its levelled area and blend band (`lift-station-levelling`). The step bar MUST show "Place the base station", a **Confirm** button that is disabled while the spot is invalid, and a **Cancel** button.

#### Scenario: Valid base spot
- **WHEN** the player taps a gentle snow slope in step 1
- **THEN** the base station preview moves there, faces uphill, is shown as valid, and Confirm is enabled

#### Scenario: Levelled base spot
- **WHEN** the player taps a 20° bank with nothing in the way
- **THEN** the preview is shown as valid with the levelled area and blend band drawn, and Confirm is enabled

#### Scenario: Invalid base spot
- **WHEN** the player taps ground where levelling would need more than 8 m of cut or fill
- **THEN** the preview is shown as invalid with "Ground too steep to level for the base station." and Confirm is disabled

### Requirement: Confirm builds the lift

Confirming a valid line in step 2 SHALL build the tow lift at once: the lift's price is taken from the balance, any planned station levelling is applied, the stations, poles, cable and carriers appear in the world, the trees in the corridor and the levelled areas are removed, the lift starts running, and the tool ends.

#### Scenario: Build
- **WHEN** the player confirms a valid Button lift line
- **THEN** the lift appears with the previewed stations and poles, the marked trees are gone, the cable and carriers are moving, and the Build button is shown again

#### Scenario: Build is paid
- **WHEN** the step bar shows `Tl 684,000` for a valid T-bar line and the player confirms it
- **THEN** the balance drops by exactly Tl 684,000

#### Scenario: Build with a levelled station
- **WHEN** the player confirms a valid line whose base station shows a levelling
- **THEN** the ground under the base station and its apron is levelled and blended as previewed, and the lift stands on it

#### Scenario: Cancel in step 2
- **WHEN** the player chooses Cancel in step 2
- **THEN** nothing is built, no ground is changed, all previews are removed, the balance is unchanged, and the tool ends

### Requirement: Lift price in step 2

While the line is valid in step 2, the step bar SHALL show the lift's price and its parts (stations, line, trees cleared, and Terrain work when a station is levelled) as build-costs defines. Confirm MUST be disabled, with the reason in the step bar, when the price is more than the balance or the balance is negative.

#### Scenario: Not enough money
- **WHEN** the line is valid but its price is more than the balance
- **THEN** Confirm is disabled and the step bar shows "Not enough money" with the price needed

#### Scenario: Terrain work part
- **WHEN** the line is valid and its top station is levelled
- **THEN** the step bar shows a Terrain work part and the total includes it
