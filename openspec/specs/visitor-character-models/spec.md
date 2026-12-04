# visitor-character-models Specification

## Purpose

Defines how visitors look in the world: 20 distinct characters at real scale in the game's alpine style, the equipment for each sport, clothing whose colours are set per visitor without extra materials, and levels of detail for distance.

## Requirements

### Requirement: Real scale and proportions

Visitor characters SHALL be modelled at real scale (1 unit = 1 m) with real adult proportions and no cartoon exaggeration. At a height scale of 1.0, women MUST stand 1.58 to 1.78 m tall and men 1.70 to 1.92 m, measured without helmet or hat. Skis MUST be 1.50 to 1.85 m long, poles 1.10 to 1.30 m, and a snowboard 1.45 to 1.65 m long.

#### Scenario: Height range
- **WHEN** every character is measured standing at height scale 1.0
- **THEN** each woman is between 1.58 and 1.78 m tall and each man between 1.70 and 1.92 m

### Requirement: Distinct characters

Characters of the same sex SHALL be told apart by their shape, not only by colour: build, hair or headwear (helmet, beanie, cap, hood), and outfit cut (two-piece, one-piece, baggy) MUST vary so that no two characters of the same sex share all three.

#### Scenario: Neutral line-up
- **WHEN** the 10 characters of one sex stand side by side in the same neutral colours at close range
- **THEN** a viewer can tell each of them apart

### Requirement: Equipment per sport

Skiers SHALL have a pair of skis and a pair of poles. Snowboarders SHALL have a snowboard with two bindings. Equipment MUST use the equipment colour region for the skis or board, and fixed colours for poles and bindings.

#### Scenario: Snowboarder gear
- **WHEN** a snowboarder is shown riding
- **THEN** both feet are in the bindings of one board and no poles are shown

### Requirement: Recolouring without materials

All visitor characters SHALL share one material. A visitor's colours MUST be set per instance from its look, so that changing one visitor's colours changes no other visitor and creates no new material or texture.

#### Scenario: One visitor recoloured
- **WHEN** one visitor's jacket colour is changed while 500 others are visible
- **THEN** only that visitor's jacket changes, and the number of materials in use stays the same

### Requirement: Readable from the game camera

From the default game camera distance, a visitor SHALL read as a small person in a coloured jacket, and a skier MUST be told apart from a snowboarder by their stance and gear.

#### Scenario: Skier and boarder
- **WHEN** a skier and a snowboarder come down a piste side by side at the default game camera distance
- **THEN** a player can tell which is which

### Requirement: Levels of detail and budgets

Every character SHALL have at least three levels of detail. With its equipment, a character MUST stay within 1,500 triangles at LOD0, 500 at LOD1 and 150 at LOD2. Each level MUST keep the colour regions of jacket, trousers and headwear, so a distant visitor keeps its colours.

#### Scenario: Budget
- **WHEN** the triangles of any character with its equipment are counted per level of detail
- **THEN** LOD0 has at most 1,500, LOD1 at most 500 and LOD2 at most 150

#### Scenario: Colours at distance
- **WHEN** a visitor is drawn at its lowest level of detail
- **THEN** its jacket, trousers and headwear still show their own colours

### Requirement: Alpine style

Visitor models SHALL follow the game's art direction: low-to-mid poly, flat or lightly shaded palette colours, no unique textures per character, and no snow build-up on the characters.

#### Scenario: Shared palette only
- **WHEN** the materials and textures used by all visitor characters are listed
- **THEN** they are the one shared visitor material and the shared palette texture, with no texture unique to a character
