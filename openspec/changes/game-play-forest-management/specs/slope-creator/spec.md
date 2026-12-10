## MODIFIED Requirements

### Requirement: Cost panel

In step 3 the step bar SHALL show the slope's total price and its parts: slope length, trees and rocks cleared (with their counts) and ground smoothed (in m²), formatted like the HUD balance. For a glade it MUST also show the number of trees kept, and it shows no smoothing part. The panel MUST update whenever the slope changes, the Glade switch included, and MUST follow the build-costs rules for unaffordable builds.

#### Scenario: Price parts
- **WHEN** a 600 m slope crosses 120 trees and needs 2,000 m² smoothed
- **THEN** the step bar shows the length, "120 trees", "2,000 m²" with their prices and the total

#### Scenario: Glade price parts
- **WHEN** the player turns Glade on for a slope whose outline holds 300 trees, of which the glade keeps 110
- **THEN** the step bar shows the length, "190 trees" with their price, "110 trees kept", no smoothing part, and the total drops accordingly
