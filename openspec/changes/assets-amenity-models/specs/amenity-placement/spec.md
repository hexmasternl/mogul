## MODIFIED Requirements

### Requirement: Amenity cards in the Services picker

The Services picker SHALL show a card for each amenity after the retail cards, each with the picture of its model, its name, footprint, its capacity in words ("Sells lift passes, 120 per hour", "80 lockers", "6 at once"), "Anywhere" and its build price. Choosing a card MUST start placement of that amenity.

#### Scenario: Cards offered
- **WHEN** the Services picker is shown
- **THEN** it has cards for Lift pass office, Locker room and Toilet block after the retail cards

#### Scenario: Card pictures
- **WHEN** the Services picker is shown
- **THEN** the Lift pass office, Locker room and Toilet block cards each show a render of that amenity's model, not the placeholder picture
