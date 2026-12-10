## MODIFIED Requirements

### Requirement: Warnings that allow Confirm

The step bar SHALL show a warning, without disabling Confirm, when the end zone connects to no lift and to no walkway that leads to a lift base station or a building or parking lot ("Dead end: no lift at the bottom"), when a stretch of 100 m or more is flatter than 3° ("Long flat stretch"), or when the slope crosses a built slope At grade ("Slopes cross: skiers from both meet here", see the `slope-crossings` capability).

#### Scenario: Dead end warning
- **WHEN** the end zone contains no lift entrance and no walkway end
- **THEN** the step bar shows "Dead end: no lift at the bottom" and Confirm stays enabled if nothing else is wrong

#### Scenario: Walkway to a lift
- **GIVEN** a walkway that runs from inside the planned end zone to a T-bar's base station
- **WHEN** the end zone contains no lift entrance
- **THEN** the step bar shows no Dead end warning

#### Scenario: Crossing another slope
- **WHEN** the strip crosses a built slope and the crossing is At grade
- **THEN** the step bar shows "Slopes cross: skiers from both meet here" and Confirm stays enabled if nothing else is wrong

### Requirement: Cost panel

In step 3 the step bar SHALL show the slope's total price and its parts: slope length, trees and rocks cleared (with their counts), ground smoothed (in m²) and each Footbridge, Walkway tunnel, Ski bridge or Ski tunnel crossing (with its type and span), formatted like the HUD balance. The panel MUST update whenever the slope or a crossing type changes and MUST follow the build-costs rules for unaffordable builds.

#### Scenario: Price parts
- **WHEN** a 600 m slope crosses 120 trees and needs 2,000 m² smoothed
- **THEN** the step bar shows the length, "120 trees", "2,000 m²" with their prices and the total

#### Scenario: Ski bridge part
- **WHEN** a slope crosses a road with a Ski bridge of 10 m span at Tl 4,000 per metre
- **THEN** the step bar shows a "Ski bridge, 10 m" part of Tl 40,000 and the total includes it
