## ADDED Requirements

### Requirement: Station levelling is priced like a flatten

A lift's price SHALL include a **Terrain work** part when one or more of its stations is levelled. The part MUST be the sum, over every levelling, of the earth moved in m³ times the flatten price per m³, plus the reshaped ground in m² (levelled area and blend band) times the price per m², plus the price per tree and per rock for every tree, boulder and rock outcrop the levelling clears. Trees counted in the Terrain work part MUST NOT also be counted in the lift's clearing part. A lift without levelling MUST NOT show a Terrain work part. The step bar MUST show the part as text next to stations, line and clearing, included in the total and updated whenever the preview changes.

#### Scenario: Terrain work shown
- **WHEN** a tow lift's base station is levelled and the line is valid
- **THEN** the step bar shows a Terrain work part and the total is stations plus line plus clearing plus terrain work

#### Scenario: Steeper spot costs more
- **WHEN** the same base station is previewed on 15° and then on 25° ground
- **THEN** the Terrain work part is higher on the 25° ground

#### Scenario: Charged on confirm
- **WHEN** the player confirms a lift whose step bar total includes Terrain work
- **THEN** the balance drops by exactly that total
