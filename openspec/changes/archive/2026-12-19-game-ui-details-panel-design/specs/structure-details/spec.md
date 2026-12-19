## MODIFIED Requirements

### Requirement: Panel works by touch alone

Every value in the details panel SHALL be visible without hovering, and every control MUST be a button or switch of at least 44×44 px that works with a single tap or click. Read-only fact rows are text, not controls: they MUST NOT react to a tap and need no 44×44 px hit target. No action in the panel MUST need a right-click or a keyboard shortcut.

#### Scenario: Touch only
- **WHEN** the player uses only touch
- **THEN** they can open the panel, read every value, use every control and close it

#### Scenario: Fact rows are not tap targets
- **WHEN** the player taps a read-only fact row such as the build date or running cost
- **THEN** nothing happens and the panel stays open
