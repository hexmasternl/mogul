# retail-models Specification

## Purpose

TBD - created by archiving change game-play-ski-rental-and-shop. Update Purpose after archive.

## Requirements

### Requirement: One model per design at real scale

Each of the 4 retail designs SHALL have its own model at real scale (1 unit = 1 m). The building and its forecourt MUST fit within the design's catalogue footprint, with a roof overhang of no more than 1.2 m past the walls, and the entrance door MUST face the front edge of the footprint.

#### Scenario: Fits its footprint
- **WHEN** the Ski rental model is measured
- **THEN** its walls and forecourt fit within 16 × 12 m, its roof reaches no more than 1.2 m past its walls, and its door is on the front

### Requirement: Rental and shop told apart

A player SHALL be able to tell a rental from a shop, and both from the other buildings, at the default game camera distance by outside features only. Rentals MUST show a ski and snowboard rack by the entrance and a rental name board; shops MUST show a different shop name board and a striped awning. Village designs MUST show wide display windows, slope-side designs a counter window, and each slope-side design MUST read as the smaller sibling of its village design.

#### Scenario: Side by side
- **WHEN** the four retail designs, a ski school and a rescue station stand side by side and are viewed at the default game camera distance
- **THEN** each can be named from its shape and markings alone

#### Scenario: Counter window on the slopes
- **WHEN** the Slope-side rental is viewed from the front
- **THEN** it shows a counter window with a counter board and an open shutter, and a rack of rental skis beside it

### Requirement: Alpine style from the shared palette

Retail models SHALL follow the game's art direction and the look-and-feel standard: real proportions, pitched roofs, timber and plaster on a stone or roughcast base, bevelled edges and modelled depth where it reads. Colour MUST come only from the shared palette atlas; surface detail, signs and lettering only from the shared detail atlas, the shared sign atlas, modelled palette geometry and baked ambient occlusion, never from a unique texture or material per model.

#### Scenario: Shared materials
- **WHEN** the materials of the four retail models are listed
- **THEN** they use only the shared palette atlas, the shared detail materials and the shared snow-collecting roof material, and no material belongs to one model only

#### Scenario: Baked shading
- **WHEN** a retail building is seen in daylight from the default game camera
- **THEN** corners, the area under the roof overhang and the awning, and the foot of the walls are darker than open wall faces

### Requirement: Triangle budgets, levels of detail and snow

Each retail model SHALL have a detailed level, a simplified level and a distant impostor, and switch between them by distance. The detailed level MUST stay within 10,000 triangles for the village designs and 6,000 for the slope-side designs, including props and snow geometry; the simplified level within 30% of that; the impostor within 12 triangles. Props and display items MUST appear on the detailed level only. Each model MUST show the four building snow levels like the other buildings.

#### Scenario: Budget check
- **WHEN** the detailed Ski rental is shown with Heavy snow
- **THEN** it has no more than 10,000 triangles

#### Scenario: Slope-side budget
- **WHEN** the detailed Slope-side shop is shown with Heavy snow
- **THEN** it has no more than 6,000 triangles, and its simplified level no more than 1,800

#### Scenario: Distance switch
- **WHEN** the camera moves away from a retail building until it is a few pixels tall
- **THEN** the building is drawn as its impostor

### Requirement: Detailed retail parts

Every detailed retail model SHALL show at least: a plinth standing proud of the wall; timber plank or plaster walls with corner boards; windows recessed into the wall with a frame, a sill and trim; an entrance door with a step and a lantern; a name board; and a roof with rafter ends, a fascia, a ridge cap, gutters and downpipes.

#### Scenario: Roof parts
- **WHEN** the Sports shop is viewed from below its eaves
- **THEN** rafter ends, a fascia board and a gutter with a downpipe are visible

#### Scenario: Name board
- **WHEN** any detailed retail model is viewed from the front
- **THEN** a name board with the rental or shop sign is visible on its front

### Requirement: Display windows with depth

The display windows of the village designs SHALL have their glass at least 10 cm behind the outer wall face, inside a frame with mullions, and behind the glass a display set further back showing skis and boards on the Ski rental and jackets and skis on the Sports shop. The display MUST read as a bright, coloured shop interior by day and MUST NOT be emissive.

#### Scenario: Depth
- **WHEN** a display window of the Sports shop is measured
- **THEN** its glass lies at least 10 cm behind the wall face and its display lies behind the glass

#### Scenario: What is on display
- **WHEN** the Ski rental and the Sports shop are viewed close up from the front by day
- **THEN** skis are visible behind the Ski rental's display window and jackets behind the Sports shop's

### Requirement: Props around the building

Every detailed retail model SHALL show at least three props that say what it is, such as ski and snowboard racks with skis and boards, a boot rack, a boot-drying sign, a bench, an A-frame sign board or a rubbish bin; the Ski rental MUST show a boot-drying sign. Props MUST stand within 1.5 m of the walls and MUST NOT change the design's footprint or placement rules.

#### Scenario: Rental props
- **WHEN** the detailed Ski rental is viewed from the front
- **THEN** a rack with skis and snowboards, a boot-drying sign and at least one other prop stand near its walls

#### Scenario: Props do not block
- **WHEN** a retail building is placed next to another building
- **THEN** whether the placement is valid is the same as for the same design without props, and props and snow banks never count as part of the footprint

### Requirement: Heavy snow on retail

At Heavy snow, retail models SHALL show a thick, rounded roof cap whose uneven lip droops over the eaves, rounded snow on window sills, awning tops, counter boards and rack rails, icicles under the eaves and snow banks along the walls, with gaps in front of doors, counter windows and racks. Below Heavy they MUST show no icicles and no banks.

#### Scenario: Heavy has volume
- **WHEN** the Sports shop is shown with Heavy snow
- **THEN** its roof snow has visible thickness with a lip hanging over the eaves, its awning carries rounded snow, icicles hang under its eaves and banks lie along its walls with a gap in front of the door

#### Scenario: No icicles below Heavy
- **WHEN** a retail building is shown with Moderate snow
- **THEN** it shows no icicles and no snow banks

### Requirement: Retail stays dark at night

Retail models SHALL show no lit window, display, sign, lantern or light pool at any hour, and their impostors and build thumbnails MUST never glow.

#### Scenario: Shop at night
- **WHEN** the four retail designs are seen at 21:00
- **THEN** none of their glass, displays, signs or lanterns is lit, and their impostors do not glow
