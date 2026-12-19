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

Every character SHALL have three modelled levels of detail and a card for overview distances. With its equipment, a character MUST stay within 3,000 triangles at LOD0, 900 at LOD1 and 250 at LOD2; the card MUST be at most 2 triangles. LOD1 MUST keep head, headwear, jacket, trousers, boots and gear as separate coloured shapes. LOD2 MUST keep the colour regions of jacket, trousers and headwear, and the card MUST show the jacket colour, so a distant visitor keeps its colours. With 3,000 animated visitors in view, the level switch distances MUST be chosen so the drawing budget of the visitor-character-animation capability is still met; when it is not, the LOD0 switch distance MUST move closer before a model is simplified.

#### Scenario: Budget
- **WHEN** the triangles of any character with its equipment are counted per level of detail
- **THEN** LOD0 has at most 3,000, LOD1 at most 900, LOD2 at most 250 and the card at most 2

#### Scenario: Colours at distance
- **WHEN** a visitor is drawn at LOD2
- **THEN** its jacket, trousers and headwear still show their own colours

#### Scenario: Card at overview distance
- **WHEN** a visitor is drawn beyond the card distance
- **THEN** it is drawn as a card in its jacket colour, scaled to its height

#### Scenario: Drawing budget kept
- **WHEN** 3,000 animated visitors are in view at mixed levels of detail on the Medium quality tier
- **THEN** drawing them takes at most 1.5 ms of CPU and 1.5 ms of GPU per frame

### Requirement: Alpine style

Visitor models SHALL follow the look-and-feel standard (grounded realism with a soft edge): adult proportions, no cartoon exaggeration and no modelled facial features. Fabric MUST be smooth-shaded and matte; fixed parts and equipment MUST be flat-shaded with sharp edges, and equipment, helmets and lenses MUST be glossy. All of this MUST come from the one shared visitor material and the shared palette texture, with no texture unique to a character and no snow build-up on the characters.

#### Scenario: Shared palette only
- **WHEN** the materials and textures used by all visitor characters are listed
- **THEN** they are the one shared visitor material and the shared palette texture, with no texture unique to a character

#### Scenario: Glossy gear, matte fabric
- **WHEN** a visitor in a helmet with goggles and skis is lit by the low sun at LOD0
- **THEN** the helmet, lens and ski tops show a specular highlight and the jacket and trousers do not

### Requirement: Winter clothing and gear detail

At LOD0 every visitor character SHALL show real winter clothing and gear as separate shapes, so its colour regions land on recognisable parts. Each character MUST have: a jacket wider than the body with a hem, cuffs, a stand-up collar, a shoulder yoke in the accent colour and a zip; trousers looser than the legs that gather over the boots (wider for the baggy cut); mittens with a thumb in the accent colour; boots with a shell, a cuff and a sole, with buckles on ski boots; a head with a rounded skull, a neck, a jaw line, a nose and ears and no other modelled facial features; and its headwear with thickness (a helmet with goggles, a beanie with a turn-up and a bobble, a cap with a peak, or an open hood). Skis MUST have a raised tip and tail and bindings, poles a grip and a basket, and a snowboard a raised nose and tail and two bindings with highbacks and straps.

#### Scenario: Clothing parts at close range
- **WHEN** any character is rendered at LOD0 from 40 m in random colours
- **THEN** its collar, shoulder yoke, mittens, boots, headwear and gear show as separate shapes in their own colours

#### Scenario: No faces
- **WHEN** a character's head is inspected at LOD0
- **THEN** it has a jaw, a nose and ears but no modelled eyes, mouth or brows

#### Scenario: Snowboard gear
- **WHEN** a snowboarder's board is rendered at LOD0
- **THEN** the nose and tail rise from the base and each binding has a highback and straps
