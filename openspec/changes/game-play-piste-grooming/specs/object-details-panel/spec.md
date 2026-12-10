## ADDED Requirements

### Requirement: Groomers in the garage panel

The maintenance garage panel SHALL also list the garage's 2 groomers with their kind ("Standard groomer" or "Winch groomer") and activity: "At the garage", "Driving to <slope>", "Grooming <slope>" or "Returning". The rows MUST update while the panel is open.

#### Scenario: Groomers in the panel
- **WHEN** the player opens a garage at night while one groomer grooms Slope 3 and the other is at the garage
- **THEN** the panel lists "Standard groomer: Grooming Slope 3" and "Standard groomer: At the garage"

### Requirement: Make winch groomer

Once `research.snow.winch-groomer` is invented, each standard groomer row in the garage panel SHALL have a "Make winch groomer" button of at least 44×44 reference pixels that shows the price and asks for Confirm or Cancel. Confirm MUST convert the groomer; Cancel MUST change nothing. Before the invention the button MUST NOT be shown.

#### Scenario: Winch conversion offered
- **GIVEN** `research.snow.winch-groomer` is invented
- **WHEN** the player opens a garage with 2 standard groomers at home
- **THEN** each groomer row has a "Make winch groomer" button showing Tl 40,000

#### Scenario: No conversion before research
- **WHEN** the player opens a garage before the winch groomer is invented
- **THEN** no "Make winch groomer" button is shown
