## ADDED Requirements

### Requirement: Bank button

The Finance panel SHALL have a **Bank** button with an icon and its label, at least 44×44 reference pixels, next to the period tabs. Choosing it MUST close the Finance panel and open the Bank panel. When the balance is negative, a bankruptcy warning runs or the resort is in administration, the button MUST carry the warning icon.

#### Scenario: Open the bank
- **WHEN** the player taps Bank in the Finance panel
- **THEN** the Finance panel closes and the Bank panel opens

#### Scenario: Marked while overdrawn
- **WHEN** the Finance panel is open with a negative balance
- **THEN** the Bank button shows the warning icon

### Requirement: Financing rows

For the selected period, below the expense rows, the panel SHALL show a **Financing** group with one row for Loan received and one for Loan repaid, hidden when both are zero. They MUST NOT be part of the income, expenses or result in the summary, and a caption MUST say that borrowing and repaying principal are not profit or loss.

#### Scenario: A month with a loan
- **GIVEN** this month the player took a loan of Tl 1,200,000 and Tl 97,729 of principal was repaid
- **WHEN** the This month tab is shown
- **THEN** the Financing group shows Loan received Tl 1,200,000 and Loan repaid Tl 97,729, and neither is in the income, expenses or result

#### Scenario: No financing
- **WHEN** a period has no loan payout and no principal repaid
- **THEN** no Financing group is shown
