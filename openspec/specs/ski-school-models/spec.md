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

A ski garden SHALL show these parts inside its netting:

- orange safety netting on timber posts around its whole footprint, with one entrance opening at the bottom end. The net MUST visibly sag between posts.
- a 30 m conveyor belt with a loading and an unloading ramp along one long side;
- at least 3 painted plywood ski-through boards, each with a hole at least 1.0 m wide and 1.2 m high.

#### Scenario: Netting all round
- **WHEN** a ski garden is viewed from above
- **THEN** orange netting runs along all four sides, broken only by the entrance at the bottom end

#### Scenario: Netting sags
- **WHEN** the netting between two posts is viewed from the side
- **THEN** its top edge is lower at mid-span than at the posts

#### Scenario: Conveyor inside the netting
- **WHEN** a ski garden is viewed from above
- **THEN** the conveyor belt lies inside the netting along one long side and is 30 m long

#### Scenario: Ski-through boards
- **WHEN** the boards of a ski garden are measured
- **THEN** each has a hole at least 1.0 m wide and 1.2 m high, starting at ground level

### Requirement: Garden on the terrain

The parts of a placed ski garden SHALL stand on the terrain:

- the feet of posts, poles, boards and figures MUST reach the ground;
- the conveyor MUST follow the slope without floating more than 0.3 m above the ground or cutting more than 0.1 m into it;
- its walls, hoops and canopy MUST follow the conveyor.

#### Scenario: Garden on a 25 % slope
- **WHEN** a ski garden is placed on uneven ground of up to 25 %
- **THEN** no post, pole, board leg, figure, conveyor support or canopy leg floats above the ground

### Requirement: Ski school building

The ski school building SHALL be a two-storey alpine building with:

- a large "SKI SCHOOL" sign with orange lettering;
- orange shutters;
- a sheltered meeting point at the entrance: a canopy on braced posts, benches, ski and board racks with equipment, and the instructors' notice board.

A player MUST be able to tell it from apartments and hotels at the default game camera distance.

#### Scenario: Recognisable
- **WHEN** a ski school stands next to a Regular Small apartment at the default game camera distance
- **THEN** the sign, the orange accents and the racks set the ski school apart

#### Scenario: Meeting point
- **WHEN** the entrance of the detailed ski school is viewed close up
- **THEN** a covered meeting point with at least one bench, ski and board racks holding equipment and the instructors' notice board is visible

### Requirement: Instructor uniform

Every instructor figure SHALL be the instructor of the `staff-figures` capability: a bright orange two-piece suit with a white stripe around the waist and a white panel across the upper back, a white helmet with goggles, black mittens and white skis or board. There MUST be a male and a female instructor, each in a ski variant holding skis and a snowboard variant holding a board, and the separate instructor models of the first ski school release MUST no longer be used.

#### Scenario: Four variants
- **WHEN** the instructor figures are listed
- **THEN** there are male with skis, male with a board, female with skis and female with a board, all in the orange two-piece suit with a white waist stripe and a white back panel

#### Scenario: Instructors in the garden
- **WHEN** a ski school's instructors stand in its ski garden
- **THEN** they are drawn with the staff instructor figure on the visitor rig, not with the old one-piece instructor model

### Requirement: Alpine style from the shared palette

The ski school models SHALL follow the game's art direction and the look-and-feel standard: real proportions, no cartoon exaggeration, bevelled edges and modelled depth where it reads. Colour MUST come only from the shared palette atlas. Surface detail MUST come only from the shared detail atlas and baked ambient occlusion, never from a unique texture or material per model.

#### Scenario: Shared materials
- **WHEN** the materials of the ski school building and the ski garden are listed
- **THEN** they use only the shared palette atlas, the shared detail materials and the shared snow-collecting roof material, and no material belongs to one model only

#### Scenario: Baked shading
- **WHEN** the ski school is seen in daylight from the default game camera
- **THEN** corners, the area under the roof overhang and the meeting-point canopy, and the foot of the walls are darker than open wall faces

### Requirement: Triangle budgets and levels of detail

The ski school and the ski garden SHALL each have a detailed, a simplified and a distant level, and switch between them by distance. Their budgets are:

- detailed level: at most 14,000 triangles for the school and 20,000 for the garden, including props, figures and Heavy snow;
- simplified level: within 30 % of the detailed level;
- school impostor: at most 12 triangles.

Props MUST appear on the detailed level only. Instructors follow the `staff-figures` budgets.

#### Scenario: School budget
- **WHEN** the detailed ski school is shown with Heavy snow
- **THEN** it has no more than 14,000 triangles

#### Scenario: Garden budget
- **WHEN** the detailed ski garden is shown with Heavy snow
- **THEN** it has no more than 20,000 triangles including netting, conveyor, boards and figures

#### Scenario: Simplified level
- **WHEN** the simplified level of the ski school is shown
- **THEN** it has no more than 30 % of the detailed level's triangles, shows recessed windows, the meeting-point canopy and the roof with its overhang, and shows no props

#### Scenario: Instructor budget
- **WHEN** a male instructor with a board is shown at the detailed level
- **THEN** it stays within the staff figure budget of the `staff-figures` capability (3,000 triangles), not a ski school model budget

#### Scenario: Distance switch
- **WHEN** the camera moves away from a ski school until it is a few dozen pixels tall
- **THEN** the school is drawn at its distant level

### Requirement: Snow levels

The ski school building SHALL show the four building snow levels (None, Light, Moderate, Heavy) on its roof and meeting-point canopy, with the same thresholds as apartments.

At Heavy, the building MUST also show:

- a rounded snow cap with an uneven, drooping lip;
- snow on rails and sills;
- icicles under the eaves;
- snow banks at the foot of the walls, with a gap at the entrance.

The garden MUST show the same level on its board and figure tops, skirts and canopy; its belt stays clear.

#### Scenario: Heavy snow
- **WHEN** a ski school and a ski garden stand in 35 cm of snow
- **THEN** the school roof shows a snow cap with a drooping lip, icicles hang under its eaves, the board tops and the conveyor canopy show Heavy snow and the conveyor belt shows none

#### Scenario: No icicles below Heavy
- **WHEN** a ski school is shown with Moderate snow
- **THEN** it shows no icicles and no snow banks

### Requirement: Detailed ski school parts

The detailed ski school SHALL show at least:

- a plinth standing proud of the wall;
- a roughcast ground floor and a timber plank upper floor with corner boards;
- windows recessed into the wall with a frame, a mullion, a sill and trim;
- a panelled entrance door with a step and a lantern;
- a roof with rafter ends, a fascia, a ridge cap, gutters, downpipes and a chimney.

#### Scenario: Recessed windows
- **WHEN** a window of the detailed ski school is measured
- **THEN** its glass lies at least 10 cm behind the outer wall face, inside a frame with a mullion, above a sill

#### Scenario: Roof parts
- **WHEN** the ski school is viewed from below its eaves
- **THEN** rafter ends, a fascia board and a gutter with a downpipe are visible

### Requirement: Magic carpet detail

The ski garden's conveyor SHALL have side walls along both sides of the belt, arched hoops spanning the belt along its length, and a solid canopy over its loading end. The rest of the belt MUST stay visible from above.

#### Scenario: Walls and canopy
- **WHEN** the conveyor of the detailed ski garden is viewed from the game camera at 40 m
- **THEN** side walls and hoops line the belt, a canopy covers its loading end, and the belt beyond the canopy is visible

### Requirement: Slalom poles and fun figures

The ski garden SHALL show at least 6 slalom poles, at least 2 arches and a tunnel in its skiing area, beside the conveyor and away from the entrance.

#### Scenario: Gates and figures
- **WHEN** the detailed ski garden is viewed from the game camera at 40 m
- **THEN** slalom poles, arches and a tunnel stand in the skiing area beside the conveyor

### Requirement: No faces in the ski garden

Boards and figures in the ski garden SHALL be painted plywood and plastic shapes without faces. No board or figure may show eyes, a nose or a mouth. A snowman MAY show a hat, a scarf and buttons.

#### Scenario: Faceless boards
- **WHEN** every board and figure of the detailed ski garden is viewed from the front
- **THEN** none shows eyes, a nose or a mouth

### Requirement: Ski school snow banks never float

A Heavy snow bank SHALL be shown only on a side of the ski school where the floor stands no more than 0.5 m above the terrain.

#### Scenario: Raised side
- **WHEN** a ski school stands with one side's floor 1 m above the terrain and shows Heavy snow
- **THEN** no snow bank is shown along that side

### Requirement: Props and decoration do not block

Props around the ski school SHALL stand within 1.5 m of its walls. These parts MUST NOT change the footprint of the school or the garden, or whether a placement is valid:

- props, snow banks and the meeting-point canopy of the school;
- the slalom poles, arches and tunnel of the garden.

#### Scenario: Placement unchanged
- **WHEN** a ski school or a ski garden is placed next to another building
- **THEN** whether the placement is valid is the same as for the models without props and decoration
