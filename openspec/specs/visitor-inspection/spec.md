# visitor-inspection Specification

## Purpose

TBD - created by archiving change game-play-visitor-inspect. Update Purpose after archive.

## Requirements

### Requirement: Selecting a visitor

While no build tool is active, a click or tap SHALL select a drawn visitor when the tap lies within a 44×44 px target (at the current UI scale) around the visitor's drawn body. When several visitors qualify the one nearest to the tap MUST be chosen. A visitor MUST be chosen over a structure under the same tap. A camera drag MUST NOT select anything, and visitors inside buildings, who are not drawn, MUST NOT be selectable in the world.

#### Scenario: Tap a skier
- **WHEN** the player taps a skier on a slope with no build tool open
- **THEN** that skier's details panel opens

#### Scenario: Near miss
- **WHEN** the player taps 15 px beside a distant skier
- **THEN** that skier is selected

#### Scenario: Visitor in front of a lift
- **WHEN** the player taps a visitor queueing in front of a lift's base station
- **THEN** the visitor's panel opens, not the lift's

#### Scenario: Build tool open
- **WHEN** the slope creator is open and the player taps a skier
- **THEN** no details panel opens

### Requirement: Visitor details panel

The visitor details panel SHALL open in the right-edge details panel and show:

- the visitor's name, their sport and skill level, and whether they are a stay guest or day visitor;
- their mood band with a bar and an icon, never by colour alone;
- their group's budget;
- their current activity with the place it concerns, such as "Queueing at Dorfbahn", "Skiing Wiese", "In Hotel Alpenrose", "At Bar Edelweiss" or "Stuck near Wiese";
- their day plan: where they sleep or park, the day of their stay and their departure date (or that they leave today), and today's remaining steps;
- their spending this stay and today in Taler;
- their latest thoughts, newest first, each with its game time;
- the other members of their group as buttons.

The values MUST update while the panel is open. When the visitor leaves the resort the panel MUST close.

#### Scenario: Stay guest in a queue
- **WHEN** the player opens the panel of Lena K., an intermediate skier on day 3 of 7 in Hotel Alpenrose, queueing at the Dorfbahn
- **THEN** the panel shows "Lena K.", "Skier · Intermediate", "Stay guest", "Queueing at Dorfbahn", "Hotel Alpenrose", "Day 3 of 7" with the departure date, her budget, mood band and thoughts

#### Scenario: Activity changes
- **WHEN** the panel is open and the visitor boards the lift
- **THEN** the activity changes to "Riding Dorfbahn" without reopening the panel

#### Scenario: Switch to a group member
- **WHEN** the player taps the button of another group member in the panel
- **THEN** the panel shows that member

#### Scenario: Visitor leaves
- **WHEN** the panel of a day visitor is open and they leave the resort
- **THEN** the panel closes

### Requirement: Visitor panel works by touch alone

Every value in the visitor panel SHALL be visible without hovering, and every control MUST be a button of at least 44×44 px that works with a single tap or click. No action MUST need a right-click or a keyboard shortcut.

#### Scenario: Touch only
- **WHEN** the player uses only touch
- **THEN** they can select a visitor, read every value, follow them, stop following, switch to a group member and close the panel

### Requirement: Follow a visitor

The visitor panel SHALL have a Follow button that makes the camera follow the visitor (see `camera-navigation`). While following, a chip reading "Following <name>" with a Stop button MUST be shown at the top centre of the screen inside the safe area, also when the details panel is closed, and the panel's Follow button MUST read Stop following. Following MUST end when the player taps Stop or Stop following, pans the camera, presses Escape with no panel open, opens a build tool, selects something else, or when the visitor leaves the resort. While the visitor is inside a building the chip MUST read "<name> is in <building>".

#### Scenario: Start following
- **WHEN** the player taps Follow in Lena K.'s panel
- **THEN** the camera follows her and the chip "Following Lena K." with Stop is shown

#### Scenario: Stop with the chip
- **WHEN** the player taps Stop on the chip
- **THEN** the camera stays where it is and no longer follows, and the chip disappears

#### Scenario: Panel closed
- **WHEN** the player closes the details panel while following
- **THEN** the camera keeps following and the chip stays

#### Scenario: Visitor goes indoors
- **WHEN** the followed visitor enters Hotel Alpenrose
- **THEN** the camera holds at the hotel and the chip reads "Lena K. is in Hotel Alpenrose"
