## MODIFIED Requirements

### Requirement: Stars set the nightly value

Each accommodation SHALL expose a nightly value per guest that follows its stars, read from the nightly value tables in the balance file: one table per accommodation type, and for chalets one per size. More stars MUST mean guests are willing to pay more. The panel MUST show this value, labelled as per guest.

#### Scenario: More stars, higher value
- **WHEN** an apartment goes from 2 to 3 stars
- **THEN** its shown nightly value rises

#### Scenario: Hostel value
- **WHEN** a hostel goes from 1 to 2 stars
- **THEN** its shown nightly value goes from Tl 35 to Tl 45

#### Scenario: Value from the balance file
- **GIVEN** the balance file gives a 3-star hotel a nightly value of Tl 75 per guest
- **WHEN** the file is changed to Tl 85 and a new game is started
- **THEN** a 3-star hotel shows a nightly value of Tl 85 per guest
