# food-and-drink-models Specification

## Purpose

TBD - created by archiving change assets-restaurants-and-bars. Update Purpose after archive.

## Requirements

### Requirement: One model per design

Every food and drink design, the legacy design included, SHALL have exactly one model, at real scale (1 unit = 1 m), whose walls fit its building footprint and whose terrace, where it has one, fits the terrace part of its footprint.

#### Scenario: Model for every design
- **WHEN** the catalogue is checked against the venue models
- **THEN** each of the 26 designs has a model, and no model exists without a design

#### Scenario: Fits the footprint
- **WHEN** a model's walls and terrace deck are measured
- **THEN** the walls lie within the building footprint and the deck within the terrace footprint

### Requirement: Designs told apart from outside

From the default game camera distance, a player SHALL be able to tell all 25 buildable designs apart, and tell restaurants, bars and clubs, mountain restaurants and slopeside venues apart by their look. At least: the Schnitzel Paradise MUST carry a large schnitzel sign; each valley restaurant and bar MUST carry a sign or feature that shows its concept (for example a pizza oven chimney, a burger sign, red lanterns, an edelweiss sign, a striped awning, a harp sign, a microphone sign); the Igloo Bar MUST look built from snow and ice; the dancings MUST show a lit entrance or light effects; and each mountain restaurant MUST differ in size and style from the other two. Gasthof zur Post MUST look like a traditional inn and differ from the other valley restaurants.

#### Scenario: All designs side by side
- **WHEN** the 25 buildable designs stand side by side and are viewed from the default game camera distance
- **THEN** no two of them look the same

#### Scenario: Schnitzel sign
- **WHEN** the Schnitzel Paradise is viewed from the default game camera distance
- **THEN** its schnitzel sign is visible

#### Scenario: Igloo Bar
- **WHEN** the Igloo Bar is viewed from the default game camera distance
- **THEN** it reads as a dome of snow and ice blocks

### Requirement: Terraces and furniture

Every terrace SHALL be a level deck with a railing on its open sides and readable furniture: tables and benches or chairs on every terrace, and parasols on the mountain restaurant terraces. The Après-ski dancing's terrace MUST show long tables with benches and an outdoor DJ booth. A slopeside venue's wrap-around terrace MUST run around all four sides of the building, show standing tables and benches, keep an open dance area, and carry a DJ stage (Mountain Party Alm) or DJ booth (Snow Lounge) with disco light fittings on the terrace.

#### Scenario: Mountain restaurant terrace
- **WHEN** the Panorama restaurant is viewed from the default game camera distance
- **THEN** its terrace shows tables, seating and parasols behind a railing

#### Scenario: Après-ski dancing terrace
- **WHEN** the Après-ski dancing is viewed at close range
- **THEN** its terrace shows rows of long tables with benches and a DJ booth outside the building

#### Scenario: Party Alm terrace
- **WHEN** the Mountain Party Alm is viewed from the default game camera distance
- **THEN** a terrace runs around the whole building, with a DJ stage, light fittings, tables and an open dance area

### Requirement: Alpine style from the shared palette

Venue models SHALL follow the game's art direction: low-to-mid poly, real proportions, pitched roofs for the alpine buildings, timber, stone and plaster, and materials taken from the shared palette atlas and the shared snow-collecting roof materials rather than a unique texture per model.

#### Scenario: Shared materials
- **WHEN** the materials of all venue models are listed
- **THEN** they use only the shared palette atlas and the shared building roof materials

### Requirement: Triangle budgets and levels of detail

Every venue SHALL have a detailed level, a simplified level and a distant level, and switch between them by distance. The detailed level MUST stay within 12,000 triangles for a bar, 20,000 for a valley restaurant or dancing, 30,000 for a mountain design and 36,000 for a slopeside design, terrace furniture, DJ figure and light fittings included, poles excluded, with Heavy snow. The simplified level MUST stay within 25% of the detailed level, and the distant level within 24 triangles.

#### Scenario: Mountain lodge budget
- **WHEN** the Mountain lodge is shown with Heavy snow
- **THEN** its detailed level has no more than 30,000 triangles, poles excluded

#### Scenario: Party Alm budget
- **WHEN** the Mountain Party Alm is shown with Heavy snow and its party running
- **THEN** its detailed level has no more than 36,000 triangles, poles excluded

#### Scenario: Distance switch
- **WHEN** the camera moves away from a venue until it is a few dozen pixels tall
- **THEN** the venue is drawn at its distant level

### Requirement: Four snow levels

Every venue SHALL show exactly one of four snow levels at a time, None, Light, Moderate or Heavy, using the same looks and snow-depth thresholds as apartments and hotels. Snow appears only on upward-facing roof surfaces; walls stay clear at every level.

#### Scenario: Start of game
- **WHEN** a venue is placed in a new game before any snow has fallen
- **THEN** it shows Moderate snow

#### Scenario: Heavy snow
- **WHEN** a venue shows Heavy snow
- **THEN** its roof snow has visible thickness and overhangs the eaves, and its walls show no snow

#### Scenario: Set directly
- **WHEN** a preview sets a venue's snow level to None
- **THEN** it shows bare roofs regardless of the snow depth

### Requirement: Terrace decks stay clear

Terrace decks, their furniture and the DJ booth SHALL show no snow at any snow level, so the terrace stays readable.

#### Scenario: Heavy snow on a terrace
- **WHEN** a mountain restaurant shows Heavy snow
- **THEN** its roof carries heavy snow and its terrace deck, tables and benches show none
