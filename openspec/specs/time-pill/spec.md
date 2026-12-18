# time-pill Specification

## Purpose

The HUD read-out of the game date and time: where it sits, what it shows, how it shows day and night, and how it fits with the other HUD pills.

## Requirements

### Requirement: Time pill placement

The HUD SHALL show a time pill in the top-right group, between the Resort pill and the weather pill. The group then runs Resort, Time, Weather, Visitors from left to right, on one row, with the visitors pill nearest the right edge. The time pill MUST use the same pill style as the other HUD pills.

#### Scenario: Order of the top-right group
- **WHEN** the HUD is shown at 1920×1080
- **THEN** the time pill is directly right of the Resort pill and directly left of the weather pill, and the weather pill is still directly left of the visitors pill

### Requirement: Time pill content

The time pill SHALL show the game date as abbreviated weekday, day and abbreviated month, and the game time as 24-hour `HH:mm`, separated by a middle dot, for example `Sun 1 Nov · 08:00`. The time MUST use tabular digits so the pill does not change width as the minutes change.

#### Scenario: New game
- **WHEN** a new game starts
- **THEN** the time pill shows `Sun 1 Nov · 08:00`

#### Scenario: Afternoon
- **WHEN** the game clock reads Wednesday 9 December 2026, 14:37
- **THEN** the time pill shows `Wed 9 Dec · 14:37`

### Requirement: Day and night indicator

The time pill SHALL show a sun icon while the sun is above the horizon and a moon icon while it is below. The icon MUST tell day from night without relying on colour or hover.

#### Scenario: Night
- **WHEN** the game clock reads 20:00 on 1 November 2026
- **THEN** the time pill shows the moon icon

#### Scenario: Day
- **WHEN** the game clock reads 12:00 on 1 November 2026
- **THEN** the time pill shows the sun icon

### Requirement: Time pill stays current

The time pill SHALL show the current game minute within half a second of real time, at every game speed and during the night fast-forward.

#### Scenario: Minute ticks
- **WHEN** the game runs at Play for four real seconds from 10:00
- **THEN** the time pill shows `10:01` within half a second

#### Scenario: Minute ticks at Fastest
- **WHEN** the game runs at Fastest for one real second from 10:00
- **THEN** the time pill shows `10:05` within half a second

### Requirement: Time pill is a read-out

The time pill SHALL show information only. Clicking, tapping or hovering MUST NOT open anything, and the pill MUST NOT block input to the game world outside its own bounds.

#### Scenario: Tap the pill
- **WHEN** the player taps the time pill
- **THEN** no menu or panel opens and the game carries on

### Requirement: HUD still fits with the time pill

With the time pill added, every HUD element SHALL stay fully visible and MUST NOT overlap any other element. This holds at every window size from 1280×720 to 3840×2160, at every aspect ratio from 4:3 to 21:9, and at every UI scale the settings allow. Every interactive pill MUST keep a hit target of at least 44×44 reference pixels.

#### Scenario: Narrow window
- **WHEN** the window is 1440×1080 (4:3) at the largest UI scale
- **THEN** none of these elements' bounds intersect and each is fully visible:
  - the money pill
  - the Resort pill
  - the time pill
  - the weather pill
  - the visitors pill
  - the notification bar
  - the Build button

### Requirement: Time pill follows the theme

The time pill SHALL take its colours from the design tokens and MUST switch with the Day and Night themes in the same frame as the rest of the HUD.

#### Scenario: Theme change
- **WHEN** the theme changes to Night while the HUD is shown
- **THEN** the time pill switches to its Night token colours in the same frame as the other pills
