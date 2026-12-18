# statistics-panel Specification

## Purpose

Defines how the player sees the resort's history: a Statistics entry in the Resort menu and a Statistics panel with Visitors, Satisfaction, Lifts and Slopes tabs, a range selector, charts whose values are read by tap or click, and sortable lift and slope tables, usable by mouse, touch and keyboard.

## Requirements

### Requirement: Statistics menu entry

The Resort menu SHALL contain a **Statistics** entry with an icon and its label, at least 44 reference pixels tall. Choosing it MUST close the menu and open the Statistics panel. The panel MUST NOT open on hover.

#### Scenario: Open the panel
- **WHEN** the player taps or clicks Statistics in the Resort menu
- **THEN** the menu closes and the Statistics panel opens on the Visitors tab with the This season range

### Requirement: Tabs and range selector

The panel SHALL have four tabs, **Visitors**, **Satisfaction**, **Lifts** and **Slopes**, and a range selector with **This week** (the last 7 days, today so far included), **This season** (one point per day since 1 November) and **All seasons** (one point per week over every kept season year). Every tab and range button MUST be at least 44×44 reference pixels, and the selected one MUST be marked by more than colour alone. The chosen range MUST apply to every tab until the panel is closed.

#### Scenario: Switch range
- **GIVEN** the Visitors tab with This season
- **WHEN** the player taps This week and then the Lifts tab
- **THEN** both tabs show the last 7 days

### Requirement: Visitors tab

The Visitors tab SHALL show a bar chart of arrivals per point, split into stay guests and day visitors as stacked parts that differ by pattern as well as colour; a line chart of the peak visitors present in the resort per point; and the skill-level mix of the range's arrivals as labelled shares.

#### Scenario: Season so far
- **WHEN** the Visitors tab is opened with This season on 15 January
- **THEN** the arrivals chart has one bar per day from 1 November to today, and the skill mix shares add up to 100 %

### Requirement: Satisfaction tab

The Satisfaction tab SHALL show a line chart of reputation and resort value per point, told apart by line style and a legend; a line of the average visitor day rating only when the range has ratings; and the **top complaints** of the range: up to 5 rows of complaint kind, place and count, highest count first. With no complaints the list MUST say so in words.

#### Scenario: Complaints listed
- **GIVEN** this week 42 long wait complaints at the Dorfbahn and 12 lift stopped complaints at the Gipfellift
- **WHEN** the Satisfaction tab is shown with This week
- **THEN** the first row reads the Dorfbahn long wait with 42 and the second the Gipfellift lift stopped with 12

#### Scenario: No ratings
- **GIVEN** no visitor day ratings in the range
- **WHEN** the Satisfaction tab is shown
- **THEN** there is no day rating line and no zero line pretending to be one

### Requirement: Lifts tab

The Lifts tab SHALL show a bar chart of total lift rides per point and a table with one row per existing lift: name, rides, average wait, peak wait, uptime and complaints over the range. The table MUST start sorted by rides, highest first.

#### Scenario: Ranked by use
- **GIVEN** the Dorfbahn has 900 rides and the Gipfellift 300 in the range
- **WHEN** the Lifts tab is shown
- **THEN** the Dorfbahn row is above the Gipfellift row

### Requirement: Slopes tab

The Slopes tab SHALL show a bar chart of total slope runs per point and a table with one row per existing slope: name, colour (as a symbol and word, not colour alone), runs and complaints over the range. The table MUST start sorted by runs, highest first.

#### Scenario: Unused slope
- **GIVEN** a slope nobody skied in the range
- **WHEN** the Slopes tab is shown
- **THEN** the slope is listed with 0 runs at the bottom of the table

### Requirement: Sortable tables

Every table column header SHALL be a button of at least 44×44 reference pixels. Tapping a header MUST sort the table by that column; tapping the sorted column again MUST flip the order. The sorted column and its direction MUST be shown by a glyph, not colour alone.

#### Scenario: Rank by complaints
- **WHEN** the player taps the Complaints header on the Lifts tab
- **THEN** the lift with the most complaints is first, and tapping again puts it last

### Requirement: Rows open the structure

Tapping or clicking a lift or slope row SHALL close the panel, select that lift or slope and move the camera to it as Show me does.

#### Scenario: Tap a lift
- **WHEN** the player taps the Dorfbahn row
- **THEN** the panel closes, the Dorfbahn is selected with its details panel open, and the camera moves to it

### Requirement: Chart values by tap

Every chart SHALL let the player read a value by tapping or clicking: the point or bar in the column under the pointer, a column at least 44 reference pixels wide, MUST be selected and its date and values shown in a caption under the chart. A chart MUST be keyboard-focusable, and Left and Right MUST move the selection. Hovering MUST NOT show or change anything.

#### Scenario: Tap a bar
- **WHEN** the player taps the arrivals bar of Tuesday 14 January
- **THEN** the caption shows that date with total, stay guest and day visitor arrivals

#### Scenario: Hover does nothing
- **WHEN** the mouse moves over a chart without clicking
- **THEN** no caption appears and the selection does not change

### Requirement: Empty history

When the range has no entries yet, each chart SHALL show a short message in words (for example "No history yet: the first day is recorded tonight") instead of an empty axis.

#### Scenario: First day of a new game
- **WHEN** the Statistics panel is opened on the first day of a new game
- **THEN** the charts show the no-history message and today so far where the range includes today

### Requirement: Panel layout and input

The panel SHALL be anchored to a screen edge inside the safe area and scale with the UI scale. It MUST scroll when its content does not fit. It MUST close with its Close button, by tapping outside it, or with Escape, and follows the one-top-popup rule of the Resort menu. No action in the panel MUST need right-click or a keyboard shortcut.

#### Scenario: Small window
- **WHEN** the panel is open in a 1280×720 window at the largest UI scale
- **THEN** all its content can be reached by scrolling, and no HUD element overlaps it

#### Scenario: Close
- **WHEN** the player taps Close, taps outside the panel, or presses Escape
- **THEN** the panel closes

### Requirement: Live updates

While the panel is open it SHALL update today's figures at least once per game hour and add the new day's point when a night passes, keeping the selected tab, range, sort order and selected chart point.

#### Scenario: Night passes while open
- **GIVEN** the panel is open on This week with a chart point selected
- **WHEN** a night passes
- **THEN** the new day appears as the last point and the tab, range and sort order are unchanged
