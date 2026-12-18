# building-night-lights Specification

## Purpose

Warm interior light behind the windows of accommodation and evening venues after dark, following the sun and the clock, while daytime buildings stay dark, so the village reads as a lived-in place in the evening.

## Requirements

### Requirement: Buildings with night lights

Night lights SHALL apply to accommodation (apartments, hotels, chalets, guesthouses, hostels) and to food and drink buildings (restaurants, bars, dancings). Every other building and every lift station, including summit stations, ski schools, lift-pass offices, lockers, toilets, ski rentals, sports shops and service buildings, MUST show no lit window at any time.

#### Scenario: Evening village
- **WHEN** the game time is 20:00 on 1 November 2026
- **THEN** apartments, hotels, lodgings and valley restaurants show lit windows
- **AND** lift stations, ski schools, lift-pass offices, ski rentals, sports shops and service buildings show none

#### Scenario: Midday
- **WHEN** the game time is 12:00
- **THEN** no building shows a lit window

### Requirement: Lights follow the sun

Each lit building SHALL switch on when the sun sinks below its own switch-on elevation and off when the sun rises above it. The switch-on elevation MUST lie between 0° and 5° below the horizon, be seeded per building, and stay the same for that building for the whole game.

#### Scenario: Midwinter evening
- **WHEN** the game time is 17:30 on 21 December 2026
- **THEN** every lit building whose hours allow it shows lit windows

#### Scenario: Spring evening
- **WHEN** the game time is 19:30 on 28 March 2027
- **THEN** no building shows a lit window, because the sun is still above the horizon

#### Scenario: Morning
- **WHEN** the sun rises above 0° in the morning
- **THEN** no building shows a lit window

### Requirement: Staggered switching

Lit buildings SHALL NOT all switch on or off at the same moment. Within an accommodation building each window MUST have its own seeded offset, so the facade fills in over a few game minutes. Each window MUST fade in and out over about half a degree of sun elevation rather than switch instantly.

#### Scenario: Dusk across the village
- **GIVEN** a village with ten lit buildings
- **WHEN** the sun sinks from 0° to 5° below the horizon
- **THEN** the buildings switch on one after another, not in the same frame

#### Scenario: One window fading
- **WHEN** the sun passes a window's switch-on elevation
- **THEN** that window's light rises gradually to full over about half a degree of sun elevation

### Requirement: Accommodation lit share

An accommodation building SHALL light at most 70% of its windows after dark until 23:00. Between 23:00 and 00:00 its lit share MUST fall to 20%, and stay there until its lights switch off in the morning. Which windows stay lit MUST be a seeded, fixed pattern per building.

#### Scenario: Evening facade
- **WHEN** the game time is 20:00 on 1 November 2026
- **THEN** an apartment building has lit and unlit windows, with no more than 70% lit

#### Scenario: After midnight
- **WHEN** the game time is 01:00 during the night fast-forward
- **THEN** about 20% of an accommodation building's windows are lit

### Requirement: Venue closing times

Food and drink buildings SHALL be lit after dark until their closing time, then go dark, staggered over 30 game minutes. Mountain designs (Alpine hut, Panorama restaurant, Mountain lodge, Après-ski dancing) MUST close at 19:00, valley restaurants and bars at 23:00, and valley dancings (Disco, Nightclub) at 03:00. While open after dark all their windows MUST be lit.

#### Scenario: Mountain hut after the ski day
- **GIVEN** an Alpine hut
- **WHEN** the game time is 19:30 on 1 December 2026
- **THEN** the Alpine hut shows no lit window

#### Scenario: Village pub late evening
- **GIVEN** a Village pub
- **WHEN** the game time is 22:00 on 1 December 2026
- **THEN** the Village pub's windows are lit
- **AND** at 23:30 they are dark

#### Scenario: Nightclub after midnight
- **GIVEN** a Nightclub
- **WHEN** the game time is 01:00 during the night fast-forward
- **THEN** the Nightclub's windows are lit
- **AND** at 03:30 they are dark

### Requirement: Look of lit and unlit glazing

Lit windows SHALL glow with the design system's warm `gold` interior light and read at the default camera distance against the night ambient level. Unlit glazing on every building MUST show the daytime glass look, so no window looks lit in the day. The lights MUST NOT light the surroundings.

#### Scenario: Hotel windows at noon
- **WHEN** a hotel or valley venue is seen at 12:00
- **THEN** its windows show the glass look, not a lit gold

#### Scenario: Lit window at night
- **WHEN** a lit window is seen from the default camera distance at 20:30
- **THEN** it reads as a warm glowing window against the dim facade

### Requirement: Impostors glow

A lit building drawn as its distant impostor SHALL show a warm glow in proportion to its current lit share, and no glow while its lights are off.

#### Scenario: Village from afar at night
- **WHEN** the camera is zoomed out so lit buildings draw as impostors at 20:30
- **THEN** their impostors glow warm

#### Scenario: Village from afar at noon
- **WHEN** the same view is shown at 12:00
- **THEN** the impostors show no glow

### Requirement: Smooth and deterministic

The lights SHALL follow the lighting smoothly between simulation steps, including during the night fast-forward, and MUST NOT flicker from frame to frame or step to step. The lit pattern MUST depend only on the building, the window, the game date and time, so the same game time always shows the same lit windows.

#### Scenario: Night fast-forward
- **WHEN** the clock fast-forwards from 21:00 to 08:00
- **THEN** windows fade out over the night and at dawn without flicker or jumps

#### Scenario: Reload at night
- **GIVEN** a game saved at 20:00
- **WHEN** it is loaded
- **THEN** the same windows are lit as before saving, straight away

### Requirement: Previews stay dark

Placement previews, relocation previews, build card thumbnails and the debug model gallery SHALL show buildings with unlit glazing at any time of day.

#### Scenario: Placing a hotel at night
- **WHEN** the player previews a hotel placement at 20:00
- **THEN** the preview shows no lit window
- **AND** once confirmed, the built hotel lights up

### Requirement: Cheap with many buildings

Night lights SHALL use no real-time light per window or per building, add no draw calls, and need no per-building work each frame; the per-frame cost MUST NOT grow with the number of buildings. Nothing about the lights MUST be saved.

#### Scenario: Large village
- **GIVEN** a village of 200 lit buildings
- **WHEN** the lights switch on at dusk
- **THEN** no real-time lights are added, the draw call count is the same as at noon, and the per-frame light update does not depend on the building count

### Requirement: Debug override

The debug panel SHALL offer a night-light override that cycles Auto, On and Off. On MUST show every lit building at its full evening pattern, Off MUST show every building unlit, and Auto MUST follow the sun and clock.

#### Scenario: Screenshot at noon
- **WHEN** the override is set to On at 12:00
- **THEN** accommodation and food and drink buildings show their lit windows
- **AND** setting it back to Auto turns them off
