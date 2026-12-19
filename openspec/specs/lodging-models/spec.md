# lodging-models Specification

## Purpose

TBD - created by archiving change game-play-chalets-guesthouses-hostels. Update Purpose after archive.

## Requirements

### Requirement: One model per design

Each of the 9 lodging designs SHALL have its own model at real scale (1 unit = 1 m). Its walls MUST fit the design's footprint, its roof overhang, including the Heavy snow lip, MUST reach no more than 1.2 m past the footprint on any side, and each level MUST be 2.8 to 3.2 m tall.

#### Scenario: Real size
- **WHEN** the Guesthouse Medium model is measured
- **THEN** its walls fit within 14 × 11 m, its roof reaches no more than 1.2 m past them, and it shows 3 levels each between 2.8 and 3.2 m tall

#### Scenario: Snow lip within the limit
- **WHEN** any lodging model is measured with Heavy snow
- **THEN** no part of its roof or roof snow reaches more than 1.2 m past its footprint

### Requirement: Types are told apart from outside

A player SHALL be able to tell the three types apart from the default game camera distance by outside features alone: a chalet is a single timber house on a stone plinth with a steep gable roof, a big glazed gable front, a large front balcony, a front terrace and a stone chimney; a guesthouse is a house with a light plastered ground floor, painted window surrounds, timber above, shutters, flower boxes and a hanging sign by its single entrance; a hostel is a longer, plainer block of plaster and painted panels with rows of identical small windows, simple metal balconies, a bike-and-ski rack, a noticeboard and a wide entrance. Within a type, the sizes MUST be told apart by footprint and number of levels.

#### Scenario: Side by side
- **WHEN** a Medium chalet, a Medium guesthouse and a Medium hostel stand side by side
- **THEN** each is recognisable as its type without opening its details panel

#### Scenario: From the game camera
- **WHEN** the three Medium designs are seen from the default game camera at 150 m
- **THEN** each type is recognisable by its roof pitch, materials and own features

### Requirement: Alpine style from the shared palette

Lodging models SHALL follow the look-and-feel detail standard: real proportions and construction, colour only from the shared palette atlas, surface detail only from the shared detail atlas, ambient occlusion and light weathering baked into the model, and the shared detail material and the shared snow-collecting roof material only. Chalets SHALL use the Luxurious finish (cut-stone plinth, carved balcony boards, larger glazing, more lanterns); guesthouses and hostels the Regular finish.

#### Scenario: Shared materials
- **WHEN** the materials of the 9 lodging models are listed
- **THEN** they use only the shared detail material and the shared snow-collecting roof material, and no model has a texture of its own

#### Scenario: Baked shading
- **WHEN** a lodging model is shown in daylight
- **THEN** corners, the area under the roof overhang and balconies, and the foot of the walls are darker than open wall faces

### Requirement: Triangle budgets and levels of detail

Each lodging model SHALL have a detailed level, a simplified level and a distant impostor, switched by distance. A detailed model MUST stay within 10,000 triangles for Small, 14,000 for Medium and 20,000 for Large, including snow geometry; the simplified level within 30 % of that; the impostor within 12 triangles. Props, bevels and the snow details (rolls, icicles, banks) MUST be part of the detailed level only.

#### Scenario: Budget check
- **WHEN** the detailed Hostel Large model is shown with heavy snow
- **THEN** it has no more than 20,000 triangles

#### Scenario: Simplified level
- **WHEN** the simplified Chalet Medium model is shown
- **THEN** it has no more than 4,200 triangles and shows its plinth, cladding, recessed windows, balcony and roof overhang, but no props

### Requirement: Snow levels

Every lodging building SHALL show one of the four snow levels None, Light, Moderate or Heavy, chosen from the snow depth by the same thresholds and with the same look as apartments, and settable directly for previews. At Heavy the detailed model MUST show a roof snow cap with a rounded, overhanging lip at the eaves, snow on balcony rails, window sills and flower boxes, icicles under the eaves and snow banks along the walls with gaps in front of every entrance.

#### Scenario: Start of game
- **WHEN** a chalet is placed in a new game before any snow has fallen
- **THEN** it shows Moderate snow

#### Scenario: Heavy snow
- **WHEN** a Guesthouse Large is shown with Heavy snow at close range
- **THEN** its roof snow overhangs the eaves in a rounded lip, its sills, flower boxes and rails carry snow, icicles hang under the eaves, and its entrance is free of the snow bank

### Requirement: Building details

Every lodging model SHALL carry, at its detailed level, the building details of the converted apartments at its own size: a plinth standing proud of the wall, timber cladding with visible boards and corner boards, windows set into real openings with the glass recessed behind the wall face, frames, a sill and trim, a door in a frame with a step, a lantern and a house number or name board at the entrance, a roof with a visible edge thickness, fascia, rafter ends, ridge cap, gutters and downpipes, and a chimney with a cap.

#### Scenario: Recessed windows
- **WHEN** any lodging model is seen close up at its detailed level
- **THEN** every window shows a frame and a sill, with its glass set back from the wall face

#### Scenario: Entrance
- **WHEN** the entrance of any lodging model is seen close up
- **THEN** it shows a framed door, a step and a lantern beside the door

### Requirement: Props say what the building is

Every lodging model SHALL have at least three props at its detailed level, chosen from the shared prop kit and placed within 1.5 m of its walls: chalets at least a firewood stack and a ski rack, and on Large a hot tub on the terrace; guesthouses at least flower boxes, a bench by the door and a ski rack; hostels at least a bike-and-ski rack, a noticeboard and wheelie bins. Props MUST NOT extend the footprint used for placement.

#### Scenario: Large chalet
- **WHEN** the Chalet Large model is shown at its detailed level
- **THEN** a hot tub stands on its terrace, whether or not the hot-tub option is booked

#### Scenario: Props within reach of the walls
- **WHEN** the props of any lodging model are measured
- **THEN** each lies within 1.5 m of the building's walls and inside its footprint

### Requirement: Entrance lights for the night look

Every lodging model SHALL carry its entrance lanterns as separate emissive parts that the night look can switch, and, at its detailed level, a soft light pool on the ground under each entrance lantern and canopy lamp. Lodging windows MUST keep working with the building night lights (lit share, staggered switching and impostor glow), and build thumbnails and placement previews MUST show no lit window, lantern or light pool.

#### Scenario: Lantern and pool at night
- **WHEN** a Hostel Medium is shown at 21:00 with the night look in place
- **THEN** its entrance lantern glows and a warm light pool lies on the snow below it, and no light pool lies under its windows

#### Scenario: Build card
- **WHEN** the build thumbnail of any lodging design is rendered
- **THEN** it shows no lit window, lantern or light pool
