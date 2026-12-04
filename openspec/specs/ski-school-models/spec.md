# ski-school-models Specification

## Purpose

TBD - created by archiving change assets-ski-school. Update Purpose after archive.

## Requirements

### Requirement: Real scale

The ski garden, the ski school building and the instructors SHALL be modelled at real scale (1 unit = 1 m). The garden MUST fill its 40 × 20 m footprint, the school's walls MUST fit its 16 × 10 m footprint, a male instructor MUST be 1.75 to 1.85 m tall and a female instructor 1.63 to 1.73 m tall.

#### Scenario: Garden size
- **WHEN** a placed ski garden is measured along its netting
- **THEN** the netted area is 40 m long and 20 m wide

### Requirement: Garden parts

A ski garden SHALL show orange safety netting on posts around its whole footprint with one entrance opening at the bottom end, a 30 m conveyor belt with a loading and an unloading ramp along one long side inside the netting, and at least 3 decorated upright wooden boards, each with a hole at least 1.0 m wide and 1.2 m high, standing inside the garden.

#### Scenario: Netting all round
- **WHEN** a ski garden is viewed from above
- **THEN** orange netting runs along all four sides, broken only by the entrance at the bottom end

#### Scenario: Conveyor inside the netting
- **WHEN** a ski garden is viewed from above
- **THEN** the conveyor belt lies inside the netting along one long side and is 30 m long

#### Scenario: Ski-through boards
- **WHEN** the boards of a ski garden are measured
- **THEN** each has a hole at least 1.0 m wide and 1.2 m high, starting at ground level

### Requirement: Garden on the terrain

The netting posts, boards and conveyor of a placed ski garden SHALL stand on the terrain: post and board feet MUST reach the ground, and the conveyor MUST follow the slope without floating more than 0.3 m above or cutting more than 0.1 m into the ground.

#### Scenario: Garden on a 25 % slope
- **WHEN** a ski garden is placed on uneven ground of up to 25 %
- **THEN** no post, board leg or conveyor support floats above the ground

### Requirement: Ski school building

The ski school building SHALL be a two-storey alpine building with a visible "SKI SCHOOL" sign, orange accents, a covered meeting point at the entrance and ski and board racks, so a player can tell it from apartments and hotels at the default game camera distance.

#### Scenario: Recognisable
- **WHEN** a ski school stands next to a Regular Small apartment at the default game camera distance
- **THEN** the sign, the orange accents and the racks set the ski school apart

### Requirement: Instructor uniform

Every instructor figure SHALL wear a bright orange suit with a white stripe around the waist. There MUST be a male and a female instructor, each in a ski variant holding skis and a snowboard variant holding a board.

#### Scenario: Four variants
- **WHEN** the instructor figures are listed
- **THEN** there are male with skis, male with a board, female with skis and female with a board, all in the orange suit with a white waist stripe

### Requirement: Alpine style from the shared palette

The ski school models SHALL follow the game's art direction: low-to-mid poly, real proportions, no cartoon exaggeration, and materials taken only from the shared palette atlas and the shared building roof materials.

#### Scenario: Shared materials
- **WHEN** the materials of all ski school models are listed
- **THEN** they use only the shared palette atlas and the shared building roof materials

### Requirement: Triangle budgets and levels of detail

Each model SHALL have a detailed level, a simplified level and a distant level and switch between them by distance. The detailed level MUST stay within 12,000 triangles for the garden including netting and boards, 6,000 for the school and 1,500 for an instructor with its skis or board; the simplified level within 30 % of the detailed level.

#### Scenario: Instructor budget
- **WHEN** a male instructor with a board is shown at the detailed level
- **THEN** it has no more than 1,500 triangles

#### Scenario: Distance switch
- **WHEN** the camera moves away from a ski school until it is a few dozen pixels tall
- **THEN** the school is drawn at its distant level

### Requirement: Snow levels

The ski school building SHALL show the four building snow levels (None, Light, Moderate, Heavy) on its roof with the same thresholds as apartments. The ski garden MUST show the same level on its board tops and conveyor skirts, while the conveyor belt itself stays clear of snow.

#### Scenario: Heavy snow
- **WHEN** a ski school and a ski garden stand in 35 cm of snow
- **THEN** the school roof and the board tops show Heavy snow and the conveyor belt shows none
