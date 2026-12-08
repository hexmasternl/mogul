## MODIFIED Requirements

### Requirement: Money pill shows the balance

The money pill SHALL show the player's current balance in Taler as `Tl` followed by a whole number with comma thousands separators, in the `figure` style with tabular digits. Balances of 100,000,000 or more MUST be shortened to one decimal and `M`.

#### Scenario: Starting balance
- **WHEN** a new game starts with a balance of 2,000,000 Taler
- **THEN** the money pill shows `Tl 2,000,000`

#### Scenario: Very large balance
- **WHEN** the balance is 123,456,789 Taler
- **THEN** the money pill shows `Tl 123.5 M`
