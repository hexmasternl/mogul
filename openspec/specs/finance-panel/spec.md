# finance-panel Specification

## Purpose

Defines how the player sees the resort's finances: a Finances entry in the Resort menu and a Finance panel with totals per category for today, this month and the season year, a balance chart, a monthly result chart and a per-structure profit list, usable by mouse, touch and keyboard.

## Requirements

### Requirement: Finances menu entry

The Resort menu SHALL contain a **Finances** entry with an icon and its label, at least 44 reference pixels tall. Choosing it closes the menu and opens the Finance panel. The panel MUST NOT open on hover.

#### Scenario: Open the panel
- **WHEN** the player taps or clicks Finances in the Resort menu
- **THEN** the menu closes and the Finance panel opens on the Today tab

### Requirement: Period tabs

The panel SHALL have three tabs: **Today**, **This month** and **Season**. Each tab MUST be at least 44×44 reference pixels, and the selected tab MUST be marked by more than colour alone. Choosing a tab MUST switch the category rows, the summary and the structure list to that period.

#### Scenario: Switch to Season
- **WHEN** the player taps Season
- **THEN** Season is shown as selected and the panel shows the season year's totals

### Requirement: Totals per category

For the selected period the panel SHALL show a summary with total income, total expenses and the **result**, and below it one row per income category and one row per expense category with its amount. Amounts use the HUD money format with tabular figures. The result MUST carry a sign and the word "Profit" or "Loss", not colour alone. Categories with no booking in the period MUST be hidden.

#### Scenario: A day with sales
- **GIVEN** today Tl 12,000 of lift passes are sold and Tl 3,400 of running costs and Tl 460 of wages are booked
- **WHEN** the Today tab is shown
- **THEN** the panel shows Income Tl 12,000, Expenses Tl 3,860, "Profit +Tl 8,140", rows for Lift passes, Running costs and Wages, and no row for Rentals

### Requirement: Balance chart

The panel SHALL show a line chart of the closing balance per day of the current season year so far, with today's current balance as the last point. The y-axis MUST show at least 4 labelled values in short Taler format and the x-axis the month initials. A negative balance MUST be drawn below a visible zero line.

#### Scenario: Mid-season
- **WHEN** the panel is opened on 15 January
- **THEN** the balance chart shows one point per day from 1 November to 14 January plus today's balance

### Requirement: Result per month chart

The panel SHALL show a bar chart with one bar per month of the season year, November to October, whose height is that month's result. Losses MUST be drawn below the zero line with a pattern, so they are recognisable without colour. Months still to come show no bar.

#### Scenario: A loss month
- **GIVEN** November ended with a loss of Tl 31,200
- **WHEN** the chart is shown
- **THEN** November's bar is below the zero line with the loss pattern

### Requirement: Chart values without hover

Tapping or clicking a point or a bar SHALL show its date or month and value as text in a caption under that chart, such as "12 Jan · Tl 842,300" or "Nov · Loss −Tl 31,200". Every tap column MUST be at least 44 reference pixels wide; on the balance chart a tap picks the nearest day in that column. With keyboard focus on a chart, Left and Right MUST move the selection. No chart value MUST be reachable by hover only.

#### Scenario: Tap a bar
- **WHEN** the player taps November's bar
- **THEN** the caption under the chart reads "Nov · Loss −Tl 31,200"

#### Scenario: Hover does nothing
- **WHEN** the mouse pointer rests on a bar without clicking
- **THEN** the caption does not change

### Requirement: Per-structure list

The panel SHALL list every built structure that has income, running costs or a build cost in the selected period, with its name, its kind, its income, its costs, its profit and its build cost. The list MUST be sorted by profit, best first, and a sort button MUST flip it to worst first and back. A caption MUST say that lift-pass income is shared over the lifts at the end of each day.

#### Scenario: Sorted list
- **GIVEN** this month lift A made a profit of Tl 40,000, a hotel Tl 1,900 and lift B a loss of Tl 2,500
- **WHEN** the This month tab is shown
- **THEN** the list reads lift A, the hotel, lift B

#### Scenario: Flip the order
- **WHEN** the player taps the sort button
- **THEN** the list reads lift B, the hotel, lift A, and the button says the order is worst first

### Requirement: Selecting a structure from the list

Every row SHALL be a single button at least 44 reference pixels tall. Choosing a row MUST close the panel, select that structure in the world so its details panel opens, and move the camera smoothly so the structure is at the centre of the screen, keeping the heading, the same way Show me does.

#### Scenario: Tap a lift
- **WHEN** the player taps lift B's row
- **THEN** the Finance panel closes, lift B is selected with its details panel open, and the camera moves until lift B is at the centre of the screen

### Requirement: Panel layout and input

The panel SHALL be anchored to a screen edge inside the safe area and MUST scroll when its content does not fit. Every tab, row, chart column and button MUST have a hit target of at least 44×44 reference pixels. Charts MUST be at least 160 reference pixels tall and their labels at the `label` text size. The panel MUST close with its Close button, by tapping outside it, or with Escape. No action MUST need a right-click or a keyboard shortcut.

#### Scenario: Small window
- **WHEN** the panel is open in a 1280×720 window at the largest UI scale
- **THEN** all its content can be reached by scrolling, the chart labels do not overlap each other, and no HUD element overlaps the panel

#### Scenario: Close
- **WHEN** the player taps the Close button, taps outside the panel, or presses Escape
- **THEN** the panel closes

### Requirement: Live values

While the panel is open it SHALL update when money is booked or the day changes, at most once per real second, without reopening.

#### Scenario: Sales while open
- **WHEN** visitors buy lift passes while the Today tab is open
- **THEN** the Lift passes row and the summary rise within a second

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
