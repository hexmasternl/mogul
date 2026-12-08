## MODIFIED Requirements

### Requirement: Nightly price per accommodation

Every apartment, hotel, chalet, guesthouse and hostel SHALL have a nightly price per guest in whole Taler, from 0 to 9,999, that the player sets. A newly built accommodation MUST start at its nightly value rounded to whole Taler.

#### Scenario: New hotel
- **WHEN** the player builds a hotel whose nightly value is Tl 75 per guest
- **THEN** its nightly price is Tl 75

#### Scenario: New chalet
- **WHEN** the player builds a chalet with no options, whose nightly value is Tl 50 per guest
- **THEN** its nightly price is Tl 50
