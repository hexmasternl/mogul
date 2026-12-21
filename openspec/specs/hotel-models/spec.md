# hotel-models Specification

## Purpose

Defines how hotels look in the world: modular pieces in the game's alpine style that join without seams at any width and in both shapes, a distinct facade for Luxurious hotels, levels of detail for distance, and the four snow levels.

## Requirements

### Requirement: Real scale

Hotels SHALL be modelled at real scale (1 unit = 1 m). The ground floor MUST be 4.0 to 5.0 m tall and every other story 3.0 to 3.4 m tall. The building depth MUST be the same for every module, so wings and the entrance block line up front and back.

#### Scenario: Large height
- **WHEN** a Large hotel is measured
- **THEN** its 20 stories, without the roof, are between 61 and 70 m tall

### Requirement: Seamless joints

Neighbouring modules SHALL join with no gap, overlap, step or visible break in the facade, the story lines, the windows rhythm or the roof, at every number of sections and in both shapes. The cladding, balconies, gutters, eaves, roof snow, icicles and snow banks MUST continue across module joints without a break or doubled part. In an Angled hotel the entrance block MUST close the 30° bend on both the front and the back.

#### Scenario: Wide Straight hotel
- **WHEN** a Straight Medium hotel with 6 sections on each wing is viewed from the front at close range
- **THEN** the story lines and roof run continuously from one end cap to the other with no visible seam

#### Scenario: Angled bend closed
- **WHEN** an Angled hotel is viewed from the back at close range
- **THEN** the bend at the entrance block is closed, with no gap or overlapping walls

#### Scenario: Detail continues across joints
- **WHEN** an Angled Large hotel with 3 sections on each wing is viewed at 40 m with Heavy snow
- **THEN** the cladding, balconies, gutters, eaves, roof snow lip, icicles and snow banks run across every module joint, including the 15° joints at the entrance block, with no gap, step or doubled part

### Requirement: Parts told apart from outside

From the default game camera distance, a player SHALL be able to see where the entrance is and tell the end caps from the wing sections. The entrance block MUST show the main entrance on the ground floor, and each end cap MUST visibly close its wing.

#### Scenario: Entrance visible
- **WHEN** any hotel is viewed from the front at the default game camera distance
- **THEN** the main entrance is visible in the middle of the hotel

### Requirement: Luxurious facade

A Luxurious hotel SHALL have the same shape, size and stories as the Regular hotel of the same layout, but a visibly grander facade, so the two variants can be told apart from the default game camera distance. At least the entrance and the ground floor MUST differ.

#### Scenario: Side by side
- **WHEN** a Regular and a Luxurious Small hotel with the same layout stand side by side
- **THEN** they have the same outline and height, and the Luxurious one has a grander entrance and ground floor

### Requirement: Sizes told apart

A player SHALL be able to tell Small, Medium and Large hotels apart from the default game camera distance by their number of stories.

#### Scenario: Stories readable
- **WHEN** a Small, a Medium and a Large hotel are viewed from the default game camera distance
- **THEN** each shows its stories through rows of windows

### Requirement: Alpine style from the shared palette

Hotel models SHALL follow the game's art direction and the look-and-feel standard: real proportions, pitched roofs, timber and plaster upper floors on a stone or plastered base, and materials taken from the shared palette and the shared detail materials rather than a unique texture per model. Every piece MUST carry the shared detail finish (surface detail at real-world scale and baked ambient occlusion).

#### Scenario: Shared materials
- **WHEN** the materials of all hotel pieces are listed
- **THEN** they use only the shared palette, the shared detail materials and the shared snow-collecting roof material

#### Scenario: Real-scale surface detail
- **WHEN** a hotel and an apartment building stand side by side at 40 m
- **THEN** their timber boards, shingles and plaster show the same size and look

### Requirement: Triangle budgets and levels of detail

Every hotel SHALL have a detailed level, a simplified level and a distant level, and switch between them by distance. The detailed level of the widest Large hotel MUST stay within 200,000 triangles including Heavy snow, snow banks and props; the simplified level within 25% of the detailed level; the distant level within 64 triangles per module.

#### Scenario: Widest Large budget
- **WHEN** a Large hotel with 8 sections on each wing is shown with Heavy snow
- **THEN** its detailed level has no more than 200,000 triangles and its simplified level no more than 25% of that

#### Scenario: Distance switch
- **WHEN** the camera moves away from a hotel until it is a few dozen pixels tall
- **THEN** the hotel is drawn at its distant level

### Requirement: Four snow levels

Every hotel SHALL show exactly one of four snow levels at a time, None, Light, Moderate or Heavy, using the same looks and the same snow-depth thresholds as apartments. Snow appears only on upward-facing surfaces; walls stay clear at every level. All modules of one hotel MUST show the same level.

#### Scenario: Start of game
- **WHEN** a hotel is placed in a new game before any snow has fallen
- **THEN** every module shows Moderate snow

#### Scenario: Heavy snow
- **WHEN** a hotel shows Heavy snow
- **THEN** its roof snow has visible thickness and overhangs the eaves along the whole length, including over the bend of an Angled hotel, and its walls show no snow

#### Scenario: Set directly
- **WHEN** a preview sets a hotel's snow level to None
- **THEN** it shows bare roofs regardless of the snow depth

### Requirement: Detail at close range

At the detailed level, every hotel module SHALL show the wall details of an apartment building, repeated per module: a plinth with depth against the wall above, timber cladding with boards at real scale, corner boards on the end caps, windows recessed into the wall with a frame, sill and trim, shutters on the guest floors of Regular hotels, and balconies with a slab edge, brackets and a balustrade.

#### Scenario: Recessed windows
- **WHEN** any hotel is viewed at 40 m from the side at a low angle
- **THEN** its windows sit visibly behind the wall face with a sill below each

### Requirement: Roof detail

At the detailed level, every hotel roof SHALL show shingles, a soffit and fascia, rafter ends under the overhang, a ridge cap, gutters, downpipes and chimneys.

#### Scenario: Roof detail
- **WHEN** any hotel is viewed at 40 m from the default camera pitch
- **THEN** its roof shows shingles, rafter ends under the eaves, gutters and chimneys

### Requirement: Luxurious details

At close range a Luxurious hotel SHALL show a cut-stone base, copper roof trim, larger glazing than the Regular hotel, dormers in the roof above the top floor, a porte-cochère at the entrance and a glazed wellness look on the ground floor of its end caps. The wellness look MUST NOT depend on which add-ons are switched on.

#### Scenario: Luxurious details up close
- **WHEN** a Luxurious Medium hotel is viewed at 40 m
- **THEN** it shows a stone base, copper roof trim, dormers on the roof above the top floor, a porte-cochère over the entrance and tall glazing on the ground floor of both end caps

#### Scenario: Add-ons don't change the wellness look
- **WHEN** a Luxurious hotel without the pool, sauna or spa add-on is compared with one that has them
- **THEN** both end caps look the same

### Requirement: Simplified and distant looks

The simplified level of a hotel SHALL keep the module shapes, balconies and recessed windows. The distant level MUST be one box per module with the windows and story bands shown on its walls, and a roof.

#### Scenario: Distant level shows its stories
- **WHEN** a Large hotel is seen at its distant level
- **THEN** its walls show rows of windows and story bands, and it has at most 64 triangles per module

### Requirement: Heavy snow details

At Heavy snow, a hotel's roof snow SHALL end in a rounded, drooping lip at the eaves, snow MUST lie on window sills and balcony rails, icicles MUST hang under the eaves and snow banks MUST lie along the walls with gaps in front of the entrance. None of these MUST show at the other snow levels.

#### Scenario: Heavy details
- **WHEN** a hotel shows Heavy snow at 40 m
- **THEN** it shows a drooping snow lip, snow on sills and rails, icicles under the eaves and snow banks along the walls, with the entrance kept clear

#### Scenario: No icicles below Heavy
- **WHEN** a hotel shows Moderate snow
- **THEN** it shows no icicles and no snow banks

### Requirement: Clear entrance

The entrance block SHALL show, at the detailed level, a canopy (Regular) or a porte-cochère (Luxurious) over glass entrance doors, a name board, lanterns beside the entrance, and a luggage trolley or a doorman's desk outside, so the entrance can be found at a glance.

#### Scenario: Entrance at 40 m
- **WHEN** a Regular Small hotel is viewed from the front at 40 m
- **THEN** its entrance shows a canopy, glass doors, a name board, lanterns and a luggage trolley or doorman's desk

#### Scenario: Entrance at the default distance
- **WHEN** any hotel is viewed from the front at the default game camera distance
- **THEN** the entrance is recognisable in the middle of the hotel by its canopy or porte-cochère

### Requirement: Facade variation

Along a hotel's facade, balconies SHALL NOT all look the same: some MUST carry chairs, a ski bag or a towel on the rail, and the choice MUST vary between floors and modules. The same hotel MUST look the same every time it is shown, including after saving and loading. Variation MUST NOT change the windows, the joints or the triangle budget.

#### Scenario: Varied balconies
- **WHEN** a Medium hotel with 4 sections on each wing is viewed from the front at 40 m
- **THEN** some balconies are empty and others show chairs, a ski bag or a towel, with no visible repeating pattern across neighbouring floors

#### Scenario: Stable after load
- **WHEN** a game with a hotel is saved and loaded again
- **THEN** every balcony of that hotel shows the same props as before

### Requirement: Entrance lights as separate parts

A hotel's entrance lanterns, canopy or porte-cochère lamps and name board SHALL be separate light parts of the model, each lantern and lamp with a soft light pool on the ground below it, so the night look can switch them apart from the windows. Lit windows MUST keep a different pattern on every floor. Build pictures and placement previews MUST show no lit part.

#### Scenario: Lit at night
- **WHEN** a hotel is seen at 21:00 with night lights enabled
- **THEN** its windows on different floors show different lit patterns, and its entrance lanterns and name board are lit with a light pool on the snow

#### Scenario: Preview unlit
- **WHEN** a player previews a hotel placement at 21:00
- **THEN** no window, lantern, name board or light pool of the preview is lit
