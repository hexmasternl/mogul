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

Every terrace SHALL be a level deck with a railing on its open sides, furnished with tables, chairs or benches, and parasols or heaters. Every valley restaurant MUST have a front terrace and a menu stand by the door. The Après-ski dancing's terrace MUST show long tables with benches and a DJ booth. A slopeside venue's terrace MUST wrap all four sides with standing tables, benches, string lights, umbrellas, an open dance area and a DJ stage under a truss (Party Alm) or booth (Snow Lounge).

#### Scenario: Mountain restaurant terrace
- **WHEN** the Panorama restaurant is viewed from the default game camera distance
- **THEN** its terrace shows tables, seating and parasols behind a railing

#### Scenario: Valley restaurant terrace
- **WHEN** the Pizzeria is viewed at close range
- **THEN** it shows a front terrace with tables, chairs and parasols or heaters, and a menu stand beside its door

#### Scenario: Après-ski dancing terrace
- **WHEN** the Après-ski dancing is viewed at close range
- **THEN** its terrace shows rows of long tables with benches and a DJ booth outside the building

#### Scenario: Party Alm terrace
- **WHEN** the Mountain Party Alm is viewed from the default game camera distance
- **THEN** a terrace runs around the whole building, with a DJ stage under a lighting truss, standing tables, string lights, umbrellas and an open dance area

### Requirement: Alpine style from the shared palette

Venue models SHALL follow the game's art direction at the look-and-feel detail level: real proportions, pitched alpine roofs, timber, stone and plaster. Colour MUST come from the shared palette atlas, surface detail from the shared detail atlas and material, signs from the shared sign atlas, and ambient occlusion and weathering MUST be baked into vertex colour. No venue model MAY use a unique texture or a per-instance material.

#### Scenario: Shared materials
- **WHEN** the materials of all venue models are listed
- **THEN** they use only the shared palette atlas, the shared detail atlas and material, the shared sign atlas and the shared building roof materials

#### Scenario: Baked shading
- **WHEN** a venue model is inspected up close by day
- **THEN** its corners, the undersides of its eaves and the foot of its walls are darker than open wall faces, without any dirt streaks or rust

### Requirement: Triangle budgets and levels of detail

Every venue SHALL have a detailed, a simplified and a distant level, switched by distance. With Heavy snow, furniture, props, DJ and light fittings included and poles excluded, the detailed level MUST stay within 20,000 triangles for a bar, 32,000 for a valley restaurant or dancing, 45,000 for a mountain and 55,000 for a slopeside design. The simplified level MUST stay within 25% of it and keep the building, terrace deck and parasols; the distant level within 24 triangles.

#### Scenario: Mountain lodge budget
- **WHEN** the Mountain lodge is shown with Heavy snow
- **THEN** its detailed level has no more than 45,000 triangles, poles excluded

#### Scenario: Party Alm budget
- **WHEN** the Mountain Party Alm is shown with Heavy snow and its party running
- **THEN** its detailed level has no more than 55,000 triangles, poles excluded

#### Scenario: Bar budget
- **WHEN** the Irish Pub is shown with Heavy snow
- **THEN** its detailed level has no more than 20,000 triangles

#### Scenario: Simplified level
- **WHEN** a valley restaurant is drawn at its simplified level
- **THEN** its building, terrace deck and parasols are shown as simple shapes, its terrace furniture and props are not, and it has no more than 25% of its detailed level's triangles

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

### Requirement: Building details at the detail level

At the detailed level every venue building SHALL show the building details of the look-and-feel standard: bevelled big edges, walls with real thickness, windows and doors set in real openings with the glazing recessed behind the frame, window trim and sills, fascia boards, gutters and downpipes where the roof has eaves, and capped chimneys or stacks. These details MUST NOT change the venue's footprint.

#### Scenario: Window up close
- **WHEN** a valley restaurant window is viewed at close range
- **THEN** the glass sits back behind a frame inside a wall opening with a visible reveal and sill

#### Scenario: Footprint unchanged
- **WHEN** a detailed venue model's walls, terrace and props are measured
- **THEN** they lie within the design's catalogue footprint

### Requirement: Name board and identifying props

Every venue SHALL carry a name board and, at the detailed level, at least three props that say what the place is, for example a pizza oven chimney, beer barrels, a lantern row, a grill stack, wine barrels or a DJ booth. Props MUST stand within 1.5 m of the walls or on the terrace and MUST NOT appear at the simplified level.

#### Scenario: Three props
- **WHEN** each venue is inspected at its detailed level
- **THEN** it shows a name board and at least three props that fit its concept

#### Scenario: Props dropped
- **WHEN** a venue is drawn at its simplified level
- **THEN** none of its props are drawn

### Requirement: Group looks

Each venue SHALL show its group's look. Valley restaurants: a large ground-floor window front. Bars and pubs: hanging signs, barrels or crates, string lights and frosted windows; the Igloo Bar of snow blocks with a visible block pattern and an ice bar. Night venues (Disco, Nightclub, Karaoke Bar): darker facades, neon strips, a lit sign or marquee and a rope barrier. Mountain venues: stone ground floors, dark weathered timber, deck chairs and ski racks.

#### Scenario: Panorama restaurant
- **WHEN** the Panorama restaurant is viewed from the default game camera distance
- **THEN** it shows a stone ground floor, a large glazed front towards its sun terrace, and deck chairs and ski racks outside

#### Scenario: Night venue entrance
- **WHEN** the Nightclub is viewed at close range
- **THEN** its facade is darker than the valley restaurants, and it shows neon strips, a lit marquee and a rope barrier at the door

#### Scenario: Igloo Bar blocks
- **WHEN** the Igloo Bar is viewed at close range
- **THEN** its dome shows a pattern of snow blocks and an ice bar

### Requirement: Neon only on night venues

Neon colours SHALL appear only on the night venues (Disco, Nightclub, Karaoke Bar), on their light strips and signs, and the party lights of the slopeside venues. Every other venue MUST use the palette's natural and clean colours only.

#### Scenario: No neon on a restaurant
- **WHEN** the colours used on the Gasthof zur Post and the Alpine hut are listed
- **THEN** none of them is a neon colour

### Requirement: Heavy snow details

At Heavy snow the detailed level of every venue SHALL show a rounded roof snow lip that overhangs the eaves, snow rolls on window sills and outer ledges, icicles under the eaves and snow banks against the walls, with gaps at doors and none on a terrace side. Terrace decks, terrace railings, furniture, the DJ stage and booth MUST stay clear of snow at every level.

#### Scenario: Heavy snow on a mountain lodge
- **WHEN** the Mountain lodge shows Heavy snow at close range
- **THEN** its roof shows an overhanging snow lip with icicles below, and its terrace deck and furniture show no snow

#### Scenario: Door kept clear
- **WHEN** a valley bar shows Heavy snow
- **THEN** snow banks lie against its walls but not in front of its door

### Requirement: Venue night look

While a venue is lit (`building-night-lights`), its lit windows SHALL show busy interior cells (a bar counter, people's silhouettes), and its name board, menu stand, terrace string lights, heaters and, on night venues, neon strips MUST glow. Entrance lanterns MUST show a light pool on the snow. All of these MUST come on with the venue's first windows and go dark at its closing time, and MUST stay dark in previews.

#### Scenario: Village pub at nine
- **WHEN** the Village Pub is seen at 21:00 on 1 December 2026
- **THEN** its windows show a lit bar interior, its hanging sign and string lights glow, and a warm light pool lies on the snow under its entrance lantern

#### Scenario: Closed hut
- **WHEN** the Alpine hut is seen at 19:30 on 1 December 2026
- **THEN** its windows, name board, string lights and heaters are all dark

#### Scenario: Preview at night
- **WHEN** the player places a Disco at 21:00
- **THEN** the placement preview and the build card show no lit window, sign, neon strip or light pool

### Requirement: Frame cost of detailed venues

Detailed venues SHALL keep the buildings frame budget: a village of 200 mixed venues in view MUST draw within the 4 ms terrain, trees and buildings budget on the Medium tier, by day and at night, and the night look MUST NOT add draw calls or real-time lights. If a venue breaks the budget, its detailed-level switch distance MUST move closer before the model is simplified.

#### Scenario: Two hundred venues at night
- **GIVEN** a test village of 200 venues of mixed designs on the Medium tier
- **WHEN** it is drawn at 12:00 and again at 21:00
- **THEN** both frames stay within the buildings budget, and the draw call count at 21:00 equals that at 12:00
