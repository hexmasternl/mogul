# debt-rules Specification

## Purpose

Defines what a negative balance costs and leads to: daily overdraft interest, counting the days below zero with warnings, the bank's forced rescue loan, the bankruptcy warning and bank administration, without ever ending the game.

## Requirements

### Requirement: Overdraft interest

At each game day change where the closing balance is below zero, the game SHALL charge overdraft interest of the closing balance's absolute value times the overdraft rate divided by 365, rounded to whole Taler, as a Loans expense. The default overdraft rate MUST be 18 % a year. A closing balance of zero or more MUST NOT be charged.

#### Scenario: A day below zero
- **WHEN** a day closes with a balance of −Tl 250,000
- **THEN** Tl 123 of overdraft interest is booked as a Loans expense

#### Scenario: Positive day
- **WHEN** a day closes with a balance of Tl 10
- **THEN** no overdraft interest is booked

### Requirement: Days below zero

The game SHALL count the consecutive game days whose closing balance was below zero. A day that closes at zero or above MUST reset the count to zero. The count MUST be shown to the player as "Days below zero".

#### Scenario: Counting
- **WHEN** three days in a row close below zero
- **THEN** the count is 3

#### Scenario: Reset
- **GIVEN** the count is 12
- **WHEN** a day closes with a balance of Tl 5,000
- **THEN** the count is 0

### Requirement: Debt warnings

When the count becomes 1, the player SHALL get one Warning notification saying the balance is negative, overdraft interest is charged and building is blocked. When the count reaches 20, the player SHALL get one Warning notification saying the bank will force a loan in 10 days. Both MUST carry an **Open Bank** action.

#### Scenario: First negative day
- **WHEN** the first day closes below zero
- **THEN** exactly one Warning notification about the negative balance appears, with an Open Bank action

#### Scenario: Ten days left
- **WHEN** the count reaches 20
- **THEN** a Warning notification says the bank will force a loan in 10 days

### Requirement: Forced rescue loan

When the count reaches 30, the bank SHALL force a **rescue loan** if the principal owed after it stays within the bank ceiling (starter credit plus collateral value). Its amount MUST be the balance's shortfall plus the top-up (Tl 100,000), rounded up to Tl 10,000; its term 2 seasons; its rate the 2-season rate plus 6 points. It is paid out as a financing movement, resets the count, and raises a Critical notification with an Open Bank action.

#### Scenario: Rescue on day 30
- **GIVEN** a balance of −Tl 340,000, a collateral value of Tl 1,000,000 and nothing owed
- **WHEN** the count reaches 30
- **THEN** a rescue loan of Tl 440,000 at 11.5 % over 2 seasons is taken, the balance is Tl 100,000, the count is 0, and a Critical notification explains it

#### Scenario: Rescue loans ignore the voluntary limit
- **GIVEN** 3 voluntary loans are active and the credit limit is Tl 0, but the bank ceiling allows the rescue loan
- **WHEN** the count reaches 30
- **THEN** the rescue loan is still taken

### Requirement: Bankruptcy warning

When the count reaches 30 and the bank ceiling does not allow the rescue loan, a **bankruptcy warning** of 30 game days SHALL start, with a Critical notification and an Open Bank action. While it runs, no voluntary loan can be taken. A day that closes at zero or above MUST end the warning with an Info notification. With 10 days left, another Critical notification MUST appear.

#### Scenario: No rescue possible
- **GIVEN** a balance of −Tl 900,000, a collateral value of Tl 300,000 and Tl 600,000 owed
- **WHEN** the count reaches 30
- **THEN** no rescue loan is taken, a bankruptcy warning with 30 days left starts and a Critical notification appears

#### Scenario: Recovered in time
- **GIVEN** a bankruptcy warning with 12 days left
- **WHEN** a day closes with a balance of Tl 20,000
- **THEN** the warning ends and an Info notification says so

### Requirement: Administration

When a bankruptcy warning runs out and the last day closed below zero, the bank SHALL put the resort **in administration**: the remaining principal of every loan plus the shortfall becomes one administration loan at 15 % over 5 seasons, all other loans close, the balance becomes Tl 0, and a Critical notification explains it. The game MUST continue.

#### Scenario: Administration
- **GIVEN** a bankruptcy warning ends with a balance of −Tl 700,000 and loans with Tl 600,000 remaining
- **WHEN** the warning runs out
- **THEN** one administration loan of Tl 1,300,000 at 15 % over 5 seasons is listed, no other loans remain, the balance is Tl 0, and the game keeps running

### Requirement: Rules while in administration

While an administration loan is active, no voluntary loan SHALL be taken. The administration loan MUST take monthly payments and allow early repayment like any loan. When it is repaid, administration MUST end with an Info notification. The negative-day count, warnings and rescue rules MUST keep applying.

#### Scenario: No new loans
- **WHEN** the resort is in administration and the player opens the New loan form
- **THEN** the form says no loans are possible during administration and Take loan is disabled

#### Scenario: Leaving administration
- **WHEN** the last payment of the administration loan is taken
- **THEN** administration ends and an Info notification says the resort is free of the bank's administration

### Requirement: Existing blocks stay

While the balance is below zero, every build SHALL stay blocked as `build-costs` defines and research SHALL pause as `research-budget` defines. Neither rule MUST wait for the count to reach 30.

#### Scenario: Building on the first negative day
- **WHEN** the balance is −Tl 1,500 and the count is 1
- **THEN** Confirm is disabled in every build tool with the negative-balance reason

### Requirement: Debt state survives saving

The negative-day count, the debt status (normal, bankruptcy warning with its days left, administration) and which notifications of the current episode were already raised SHALL be saved and restored. A save from before this change MUST load with a count of zero and a normal status.

#### Scenario: Round trip during a warning
- **WHEN** a game under a bankruptcy warning with 17 days left is saved and loaded
- **THEN** the warning has 17 days left and no notification is raised again

### Requirement: Same debt results at any game speed

Overdraft interest, the count, rescue loans, warnings and administration SHALL depend only on simulated time, never on the frame rate or the game speed.

#### Scenario: Fast forward through 31 days below zero
- **WHEN** the same overdrawn resort runs for 31 game days once at normal speed and once at the highest game speed
- **THEN** the balance, the loans and the debt status are the same in both runs
