# bank-panel Specification

## Purpose

Defines the Bank panel where the player sees the resort's credit, debt status and loans, takes a new loan and repays one early, usable by mouse, touch and keyboard.

## Requirements

### Requirement: Opening the Bank panel

The Bank panel SHALL open from the **Bank** button in the Finance panel and from the **Open Bank** action of a debt notification. Opening it MUST close the Finance panel, so only one top popup is open. The panel MUST NOT open on hover.

#### Scenario: From the Finance panel
- **WHEN** the player taps Bank in the Finance panel
- **THEN** the Finance panel closes and the Bank panel opens

#### Scenario: From a notification
- **WHEN** the player taps Open Bank in a debt notification
- **THEN** the drawer closes and the Bank panel opens

### Requirement: Credit summary

The panel SHALL show the collateral value, the principal owed on all loans, the available credit (the credit limit) and the next payment date with the total of all payments due that day, in the HUD money format with tabular figures.

#### Scenario: Summary with one loan
- **GIVEN** one loan with a monthly payment of Tl 102,729 and a credit limit of Tl 300,000
- **WHEN** the panel is open on 20 January
- **THEN** it shows Available credit Tl 300,000 and Next payment 1 Feb · Tl 102,729

### Requirement: Debt status

The panel SHALL show the debt status as an icon and text, never colour alone: **Healthy**; **Overdrawn** with "Days below zero: N of 30"; **Bankruptcy warning** with the days left; or **In administration**. Overdrawn and the warning MUST also say that building is blocked while the balance is negative.

#### Scenario: Overdrawn
- **GIVEN** the balance is negative and the count is 8
- **WHEN** the panel is open
- **THEN** it shows the warning icon, "Overdrawn", "Days below zero: 8 of 30" and that building is blocked

#### Scenario: Bankruptcy warning
- **GIVEN** a bankruptcy warning with 12 days left
- **WHEN** the panel is open
- **THEN** it shows the critical icon, "Bankruptcy warning" and "12 days left to get above zero"

### Requirement: Loan list

The panel SHALL list every active loan with its kind (Loan, Rescue loan or Administration), the amount taken, the yearly rate, the monthly payment, the remaining principal and the payments left. With no loans it MUST say "No loans".

#### Scenario: Two loans
- **GIVEN** a voluntary loan and a rescue loan
- **WHEN** the panel is open
- **THEN** both are listed with their kind, rate, monthly payment, remaining principal and payments left

### Requirement: New loan form

The panel SHALL have a New loan form with the amount, − and + buttons that change it by Tl 50,000 within Tl 50,000 and the available credit, and one button per term (1, 2, 3, 5 seasons). It MUST show the yearly rate, the monthly payment and the total interest for the chosen amount and term as text, updated on every change.

#### Scenario: Preview
- **WHEN** the player sets the amount to Tl 1,200,000 and picks 1 season
- **THEN** the form shows 5 %, a monthly payment of Tl 102,729 and total interest of Tl 32,747

#### Scenario: Limits of the stepper
- **GIVEN** an available credit of Tl 300,000
- **WHEN** the amount is Tl 300,000
- **THEN** the + button is disabled

### Requirement: Taking a loan needs confirmation

Tapping **Take loan** SHALL show a confirmation with the amount, term, rate, monthly payment and total interest, and **Confirm** and **Cancel** buttons. Only Confirm takes the loan. When no loan can be taken (no credit, 3 loans active, bankruptcy warning or administration), Take loan MUST be disabled with the reason as text.

#### Scenario: Confirm
- **WHEN** the player taps Take loan and then Confirm
- **THEN** the loan is taken, the balance rises by the amount, and it appears in the loan list

#### Scenario: Cancel
- **WHEN** the player taps Take loan and then Cancel
- **THEN** no loan is taken and the form keeps its values

#### Scenario: Disabled with a reason
- **GIVEN** 3 voluntary loans are active
- **WHEN** the panel is open
- **THEN** Take loan is disabled and the form says at most 3 loans can run at a time

### Requirement: Early repayment from the list

Every loan row SHALL have a **Repay** button that shows the amount needed (remaining principal plus any fee) and asks for **Confirm** or **Cancel**. When the balance is too low, Repay MUST be disabled and the row MUST show the amount needed as text.

#### Scenario: Repay a loan
- **WHEN** the player taps Repay on a loan with Tl 1,102,271 remaining and then Confirm
- **THEN** the loan is repaid and leaves the list

#### Scenario: Not enough money
- **GIVEN** a balance of Tl 500,000
- **WHEN** a loan with Tl 1,102,271 remaining is listed
- **THEN** its Repay button is disabled and the row says Tl 1,102,271 is needed

### Requirement: Bank panel layout and input

The panel SHALL be anchored to a screen edge inside the safe area and MUST scroll when its content does not fit. Every button, stepper and term choice MUST be at least 44×44 reference pixels, and the chosen term MUST be marked by more than colour. The panel MUST close with Close, by tapping outside it, or with Escape. No action MUST need hover, a right-click or a keyboard shortcut.

#### Scenario: Small window
- **WHEN** the panel is open in a 1280×720 window at the largest UI scale
- **THEN** all its content can be reached by scrolling and no HUD element overlaps the panel

#### Scenario: Keyboard
- **WHEN** the player focuses the + button and presses Submit
- **THEN** the amount rises by Tl 50,000 as if it had been tapped

### Requirement: Bank panel live values

While the panel is open it SHALL update when money is booked, a loan changes or the day changes, at most once per real second, without reopening.

#### Scenario: Payment while open
- **WHEN** the 1st of the month passes while the panel is open
- **THEN** the remaining principal and payments left of every loan update within a second
