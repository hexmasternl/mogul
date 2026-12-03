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

Neighbouring modules SHALL join with no gap, overlap, step or visible break in the facade, the story lines, the windows rhythm or the roof, at every number of sections and in both shapes. In an Angled hotel the entrance block MUST close the 30° bend on both the front and the back.

#### Scenario: Wide Straight hotel
- **WHEN** a Straight Medium hotel with 6 sections on each wing is viewed from the front at close range
- **THEN** the story lines and roof run continuously from one end cap to the other with no visible seam

#### Scenario: Angled bend closed
- **WHEN** an Angled hotel is viewed from the back at close range
- **THEN** the bend at the entrance block is closed, with no gap or overlapping walls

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

Hotel models SHALL follow the game's art direction: low-to-mid poly, real proportions, pitched roofs, timber and plaster upper floors on a stone or plastered base, and materials taken from the shared palette atlas rather than a unique texture per model.

#### Scenario: Shared materials
- **WHEN** the materials of all hotel pieces are listed
- **THEN** they use only the shared palette atlas and the shared snow-collecting roof material

### Requirement: Triangle budgets and levels of detail

Every hotel SHALL have a detailed level, a simplified level and a distant level, and switch between them by distance. The detailed level of the widest Large hotel MUST stay within 120,000 triangles including snow; the simplified level within 25% of the detailed level; the distant level within 64 triangles per module.

#### Scenario: Widest Large budget
- **WHEN** a Large hotel with 8 sections on each wing is shown with Heavy snow
- **THEN** its detailed level has no more than 120,000 triangles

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
