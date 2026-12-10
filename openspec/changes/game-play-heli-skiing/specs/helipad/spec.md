## ADDED Requirements

### Requirement: Helipad design

The game SHALL have one Helipad design with id `service.helipad`. Its footprint is 30 × 20 m: a 20 × 20 m landing pad and a 10 × 20 m hangar with a guest lounge. Its provisional prices are Tl 2,500,000 to build and Tl 400 per game hour to run. Each helipad SHALL own exactly one helicopter that carries 4 guests and a guide.

#### Scenario: Design in the catalogue
- **WHEN** the helipad design is read
- **THEN** its id is `service.helipad`, its footprint is 30 × 20 m, and the price list holds Tl 2,500,000 build and Tl 400 per hour

#### Scenario: One helicopter
- **WHEN** a helipad is built
- **THEN** it has one helicopter at the pad with 4 guest seats

### Requirement: Helipad placement

A helipad SHALL be placed with the valley placement rules: inside the map in a revealed area, ground no steeper than 5° and at most 1.5 m relief under the footprint, set level on a plinth, not overlapping other buildings, lifts or slopes. Trees under the footprint MUST be removed when it is built. It is placed through the Services picker with the service build tool flow: preview, Rotate left / Rotate right, validity with reason, price, and **Place / Back / Cancel**.

#### Scenario: Valid valley spot
- **GIVEN** the heli-skiing research is invented and the balance is Tl 3,000,000
- **WHEN** the player previews a helipad on flat valley ground and taps Place
- **THEN** a helipad is built and the balance is Tl 500,000

#### Scenario: Too steep
- **WHEN** the player previews a helipad on 9° ground
- **THEN** the preview is invalid with the reason "too steep" and Place is disabled

#### Scenario: Cancel leaves nothing behind
- **GIVEN** a helipad preview over a forest
- **WHEN** the player taps Cancel
- **THEN** no helipad is built, every tree remains, and the balance is unchanged

### Requirement: Helipad is locked until researched

The Helipad card SHALL be shown in the Services picker while it is locked, marked as locked with the research it needs, and MUST NOT be placeable until `research.infrastructure.heli-skiing` is invented.

#### Scenario: Locked card
- **GIVEN** a game where `research.infrastructure.heli-skiing` is not invented
- **WHEN** the player opens the Services picker
- **THEN** the Helipad card is shown as locked and cannot start a placement

#### Scenario: Unlocked by research
- **WHEN** `research.infrastructure.heli-skiing` is invented while the picker is open
- **THEN** the Helipad card becomes placeable without reopening the picker

### Requirement: Helipad model and helicopter

The helipad SHALL be drawn with a model from the shared palette: a marked pad with an "H", a hangar and lounge, a wind sock, and the four snow levels. The helicopter SHALL be drawn parked on the pad, and in flight along its route at 150 m above the terrain, with turning rotors.

#### Scenario: Helicopter in flight
- **GIVEN** a heli drop flight in progress
- **WHEN** the camera looks at the route
- **THEN** the helicopter is drawn on the line between the pad and the drop point, and is back on the pad after the return leg

### Requirement: Helicopter job queue

Each helicopter SHALL run jobs from a first-in, first-out queue, one at a time. A job has a kind; this change defines only the kind heli drop. The helicopter state (at pad, loading, outbound, unloading, returning) and position SHALL be derived from the job start time and distances only, so the result is the same at every game speed.

#### Scenario: Two jobs in order
- **GIVEN** two heli drop jobs queued at 10:00 and 10:05
- **WHEN** the game runs
- **THEN** the second job starts only after the helicopter is back at the pad from the first

#### Scenario: Speed independent
- **GIVEN** the same save
- **WHEN** it runs one game hour at 1× and once at 3×
- **THEN** the helicopter has flown the same jobs and is in the same state

### Requirement: Helipads are saved

Helipads (design, position, rotation, build date), their helicopter state and job queue, and the heli-skiing fee SHALL be saved and restored. A save from before this change MUST load with no helipads and the default fee.

#### Scenario: Round trip
- **GIVEN** a helipad with a flight in the air
- **WHEN** the game is saved and loaded
- **THEN** the helipad stands in the same place and the flight continues from where it was

#### Scenario: Older save
- **WHEN** a save from the previous format is loaded
- **THEN** there are no helipads and the fee is Tl 300
