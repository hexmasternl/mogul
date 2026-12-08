## MODIFIED Requirements

### Requirement: Accommodation facts

An accommodation building's panel (apartment, hotel, chalet, guesthouse or hostel) SHALL show, besides the common facts, its type, its capacity in guests, its current occupation in guests, its star rating, its options and the visitor budgets it suits ("Suits: economy", "Suits: economy, standard", "Suits: premium, luxury"). While no guests have stayed there, occupation MUST show 0 with the text "No guests yet".

#### Scenario: Hotel panel
- **WHEN** the player opens a Small Regular hotel with 18 rooms and no guests
- **THEN** the panel shows capacity 36 guests, occupation 0 with "No guests yet", its stars, its options and "Suits: economy, standard"

#### Scenario: Hostel panel
- **WHEN** the player opens a Medium hostel with 12 guests staying
- **THEN** the panel shows type Hostel, capacity 48 guests, occupation 12, its stars, its four options and "Suits: economy"
