## ADDED Requirements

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

## MODIFIED Requirements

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
