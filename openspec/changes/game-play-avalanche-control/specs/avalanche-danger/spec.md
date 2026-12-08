# Spec Delta

## Purpose

Rates the avalanche danger of each map area every day from the weather, decides which slopes and lifts it affects, and turns high danger on open terrain into a risk the player has to manage.

## ADDED Requirements

### Requirement: Daily danger level per area

Every game day at 06:00 each revealed map area SHALL get an avalanche danger level from 1 to 5, named Low, Moderate, Considerable, High and Very high. Areas that are not revealed MUST NOT be rated. A new game MUST start with every area at level 1.

#### Scenario: Morning rating
- **WHEN** the game clock reaches 06:00
- **THEN** every revealed area has a level from 1 to 5 for that day, and it does not change until the next 06:00

#### Scenario: New game
- **WHEN** the player starts a new game
- **THEN** every area is at level 1 (Low)

### Requirement: Level from new snow, wind and warming

An area's raw level SHALL be 1 plus: +1, +2 or +3 for at least 20, 40 or 70 cm of new snow in the last 72 hours at the area's highest point; +1 when the mean wind there reached 40 km/h with at least 10 cm of new snow in the last 24 hours; +1 when the air there rose above 0 °C in the last 24 hours with at least 20 cm of new snow in 72 hours. The raw level MUST be capped at 5.

#### Scenario: Heavy snowfall
- **WHEN** 45 cm of snow fell at an area's top in the last 72 hours, with calm wind and frost
- **THEN** the area's raw level is 3 (Considerable)

#### Scenario: Snow, wind and warming
- **WHEN** 75 cm fell in 72 hours, 15 cm of it in the last 24 hours with 50 km/h wind, and the air rose to +2 °C
- **THEN** the area's raw level is 5 (Very high)

#### Scenario: No new snow
- **WHEN** no snow fell at an area's top in the last 72 hours
- **THEN** the area's raw level is 1

### Requirement: Danger falls one step a day

An area's new level SHALL be its raw level, except that it MUST NOT be more than one step below the previous day's level.

#### Scenario: Settling snow
- **GIVEN** an area at level 4 yesterday
- **WHEN** its raw level today is 1
- **THEN** its level today is 3, and with raw level 1 again tomorrow it is 2

#### Scenario: Rising danger
- **GIVEN** an area at level 2 yesterday
- **WHEN** its raw level today is 5
- **THEN** its level today is 5

### Requirement: Exposed slopes and lifts

A slope or lift SHALL be exposed when terrain steeper than 30° lies within 50 m of its centre line, or of its line and stations for a lift. A slope or lift MUST belong to the area that contains its highest point. Exposure MUST be worked out again when the slope or lift is built or changed, or the terrain under it changes.

#### Scenario: Slope under a steep face
- **WHEN** a blue slope runs 30 m below a 35° rock face
- **THEN** the slope is exposed

#### Scenario: Valley tow lift
- **WHEN** a tow lift has no ground steeper than 30° within 50 m
- **THEN** it is not exposed

### Requirement: Effective danger of a slope or lift

The effective danger of an exposed slope or lift SHALL be its area's level, lowered by 2 (to at least 1) while it is controlled. A slope or lift that is not exposed MUST have no effective danger and MUST never be closed or hit by the avalanche rules.

#### Scenario: Controlled slope
- **GIVEN** an exposed slope in an area at level 4
- **WHEN** avalanche control on it is done
- **THEN** its effective danger is 2

#### Scenario: Unexposed lift
- **WHEN** a lift that is not exposed stands in an area at level 5
- **THEN** it shows no danger and is never closed by auto-close or hit by an incident

### Requirement: Auto-close setting

The resort SHALL have an auto-close setting, on in a new game. At each morning rating, with auto-close on, every open exposed slope or lift with effective danger 4 or more MUST close with the reason "Avalanche danger". A slope or lift closed this way MUST reopen at a morning rating, or when control on it is done, once its effective danger is below 4. Slopes and lifts the player closed MUST NOT be reopened by auto-close.

#### Scenario: Morning closure
- **GIVEN** auto-close is on and an open exposed slope's area rises to level 4
- **WHEN** the morning rating runs
- **THEN** the slope is closed with the reason "Avalanche danger"

#### Scenario: Reopen after settling
- **GIVEN** a slope closed by auto-close at level 4
- **WHEN** a later morning rating puts its area at level 3
- **THEN** the slope opens again

#### Scenario: Player closure kept
- **GIVEN** the player closed an exposed lift
- **WHEN** its area falls from level 4 to 3
- **THEN** the lift stays closed

#### Scenario: Auto-close off
- **GIVEN** auto-close is off
- **WHEN** an exposed lift's area reaches level 5
- **THEN** the lift stays open

### Requirement: Opening at high danger asks first

When the player opens an exposed slope or lift whose effective danger is 4 or more, the game SHALL ask for Confirm or Cancel, naming the danger level. Cancel MUST leave it closed.

#### Scenario: Opening at level 4
- **WHEN** the player taps Open on an exposed slope at effective danger 4
- **THEN** a confirmation says the danger is 4 (High) and the slope opens only after Confirm

### Requirement: Avalanche incidents

During lift opening hours, each open exposed slope or lift with effective danger 4 or more SHALL have a chance of an avalanche every game hour: 1% at level 4 and 4% at level 5. A closed slope or lift, or one with effective danger below 4, MUST never have an incident.

#### Scenario: Closed slope is safe
- **WHEN** an exposed slope at effective danger 5 is closed for a whole day
- **THEN** no incident happens on it

#### Scenario: Low danger is safe
- **WHEN** an exposed lift is open all day at effective danger 3
- **THEN** no incident happens on it

#### Scenario: Risky slope
- **GIVEN** an open exposed slope at effective danger 5 with a fixed random seed
- **WHEN** many opening hours pass
- **THEN** incidents happen on it in about 4% of those hours

### Requirement: Consequences of an incident

An incident SHALL close the slope or lift at once with the reason "Avalanche", end the day of every visitor on it or in its queue with the lowest day rating (they go home), lower reputation by 5 at once (not below 0), and raise a critical notification "Avalanche on <name>" with Show me. It MUST stay closed, and Open MUST be unavailable, until avalanche control on it is done.

#### Scenario: Incident on a slope
- **GIVEN** reputation 50 and 6 visitors on an exposed slope
- **WHEN** an avalanche hits it
- **THEN** the slope closes with "Avalanche", the 6 visitors go home with the lowest day rating, reputation is 45, and a critical notification appears

#### Scenario: Cannot reopen
- **WHEN** the player opens the panel of a slope closed by an avalanche
- **THEN** Open is disabled with the reason "Avalanche control needed"

### Requirement: Danger warnings

At the morning rating, when one or more areas are at level 3 or more, the game SHALL raise one warning notification that names the highest level and the areas at level 3 or more. Level 4 or more MUST be a warning of higher severity than level 3.

#### Scenario: Two areas considerable
- **WHEN** the morning rating puts Upper slopes and Summit at level 3 and the rest lower
- **THEN** one notification says avalanche danger 3 (Considerable) in Upper slopes and Summit

#### Scenario: Quiet day
- **WHEN** all areas are at level 2 or less
- **THEN** no avalanche warning is raised

### Requirement: Avalanche section in the weather panel

The weather panel SHALL have an avalanche section that lists each revealed area with its level as a number and word, the auto-close switch, and a button that toggles the avalanche overlay. The level MUST NOT be shown by colour alone. The section MUST update while the panel is open, and every control MUST be at least 44×44 reference pixels.

#### Scenario: Reading the danger
- **WHEN** the player opens the weather panel by tap
- **THEN** the avalanche section lists every revealed area with its level, for example "Summit: 4 High"

#### Scenario: Switching auto-close
- **WHEN** the player taps the auto-close switch
- **THEN** auto-close turns off and the switch shows the new state

### Requirement: Avalanche danger overlay

When the avalanche overlay is on, the map SHALL shade each revealed area by its level and show the level number in the area, and mark every exposed slope and lift with its effective danger. The overlay MUST be turned on and off with an on-screen button and MUST NOT rely on hover.

#### Scenario: Overlay on
- **WHEN** the player turns the overlay on
- **THEN** each revealed area is shaded by level with its number, and exposed slopes and lifts carry a marker with their effective danger

#### Scenario: Overlay off
- **WHEN** the player turns the overlay off
- **THEN** the shading and markers disappear

### Requirement: Avalanche danger is saved

The area levels, the previous levels needed for the one-step fall, the auto-close setting and which slopes and lifts were closed by auto-close or by an avalanche SHALL be saved and restored. A save from before this change MUST load with every area at level 1, auto-close on, and nothing closed.

#### Scenario: Save and continue
- **GIVEN** Summit at level 4 and a slope closed by auto-close
- **WHEN** the player saves and continues
- **THEN** Summit is at level 4 and the slope is still closed with the reason "Avalanche danger"

#### Scenario: Older save
- **WHEN** a save from before this change is loaded
- **THEN** every area is at level 1, auto-close is on and no slope or lift is closed by the player, auto-close or an avalanche
