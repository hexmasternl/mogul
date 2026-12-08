# weather-forecast Specification

## Purpose

The weather forecast the player plans with, and the weather panel that shows it together with the current conditions: three days ahead by half day, with a confidence that drops further ahead.

## Requirements

### Requirement: Three-day forecast by half day

The forecast SHALL cover the next three game days after today, each split into morning (08:00 to 13:00) and afternoon (13:00 to 21:00). Each half day gives the sky condition, the temperature range in the village and at the summit, the mean wind, and the expected fresh snow at the top in whole centimetres.

#### Scenario: Forecast content
- **WHEN** the forecast is read on Monday
- **THEN** it holds Tuesday, Wednesday and Thursday, each with a morning and an afternoon, and every half day shows sky, village and summit temperatures, wind and fresh snow

### Requirement: Forecast confidence

Each forecast day SHALL carry a confidence shown as a word: High for the first day, Medium for the second and Low for the third.

#### Scenario: Confidence drops ahead
- **WHEN** the forecast is shown
- **THEN** the first day is labelled High, the second Medium and the third Low

### Requirement: Forecast is issued once a day

The forecast SHALL be issued at 08:00 each game day and stay the same until the next 08:00. It MUST be generated from the weather seed plus a seeded forecast error, so the same game always gets the same forecast for the same day.

#### Scenario: Stable during the day
- **WHEN** the forecast is opened at 09:00 and again at 17:00 on the same day
- **THEN** both show the same forecast

#### Scenario: Reload gives the same forecast
- **WHEN** a game is saved and loaded again on the same day
- **THEN** the forecast is the same as before the save

### Requirement: Forecast error grows with distance

The forecast SHALL be wrong in believable ways: a pattern change can arrive half a day early or late, and snow amounts can be off. Averaged over a season, the error of the first day MUST be smaller than that of the second, and the second smaller than that of the third.

#### Scenario: Tomorrow is most reliable
- **WHEN** the forecasts of a whole generated season are compared with the weather that actually happened
- **THEN** the average error in village temperature and fresh snow is smallest for the first day and largest for the third

### Requirement: Weather panel opens from the weather pill

Tapping or clicking the weather pill SHALL open the weather panel. Opening it closes any other top popup (Resort menu, notification drawer, build row), so only one is open at a time. Tapping or clicking the pill again closes the panel.

#### Scenario: Open by tap
- **WHEN** the player taps the weather pill while the Resort menu is open
- **THEN** the Resort menu closes and the weather panel opens

### Requirement: Weather panel shows the current conditions

The weather panel SHALL show the current conditions: sky condition as an icon with its name in text, the temperature in the village and at the summit, the feels-like temperature in the village, the wind with speed in km/h and compass direction at the village and the summit, the visibility category, the snow depth at the Top and in the Valley, and the fresh snow at the top in the last 24 hours.

#### Scenario: Snowy morning
- **WHEN** the panel is opened during frontal snow
- **THEN** it shows the snow icon with the word Snow, both temperatures, the feels-like temperature, both winds with directions, the visibility, both snow depths and the last 24 hours of fresh snow

### Requirement: Weather panel shows the forecast

Below the current conditions, the weather panel SHALL show the three forecast days, each with its weekday, its confidence and its morning and afternoon values. Every sky icon MUST come with its condition name in text, so the forecast is readable without hover and without relying on colour.

#### Scenario: Reading the forecast
- **WHEN** the player opens the weather panel
- **THEN** the three forecast days are listed with weekday, confidence and both half days, each sky icon with its name

### Requirement: Weather panel layout and input

The weather panel SHALL be anchored to the top-right screen edge below the HUD row, inside the safe area. It MUST scroll when its content does not fit. Every button MUST have a hit target of at least 44×44 reference pixels. The panel MUST close with its Close button, by tapping outside it, or with Escape.

#### Scenario: Small window
- **WHEN** the panel is open in a 1280×720 window at the largest UI scale
- **THEN** all its content can be reached by scrolling, and no HUD element overlaps it

#### Scenario: Close
- **WHEN** the player taps the Close button, taps outside the panel, or presses Escape
- **THEN** the panel closes

### Requirement: Weather panel stays current

While the weather panel is open, its current conditions SHALL update every game hour, and its forecast SHALL update when a new forecast is issued at 08:00.

#### Scenario: Morning forecast
- **WHEN** the panel is open while the night fast-forward ends at 08:00
- **THEN** the forecast shows the next three days from the new date without reopening the panel

### Requirement: Weather panel follows the theme

The weather panel SHALL take its colours, type and spacing from the design tokens and switch with the Day and Night themes in the same frame as the rest of the HUD.

#### Scenario: Theme switch
- **WHEN** the theme switches from Day to Night while the panel is open
- **THEN** the panel switches in the same frame as the HUD pills
