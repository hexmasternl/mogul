# visitor-character-catalogue Specification

## Purpose

Defines the visitor characters as data: the 20 base characters with their sex, sport and outfit style, the colour regions and palettes every visitor's look is made from, and the generator that turns a visitor's sex, sport and a seed into a look.

## Requirements

### Requirement: Twenty base characters

The game SHALL have exactly 20 visitor characters: 10 male and 10 female. Of each sex, 7 MUST be skiers and 3 snowboarders. Every character MUST have a fixed id that never changes between versions, a sex, a sport (ski or snowboard) and an outfit style (two-piece, one-piece or baggy). Most snowboarders MUST wear the baggy style, and at least one character of each sex MUST wear a one-piece suit.

#### Scenario: Character counts
- **WHEN** the catalogue is read
- **THEN** it holds 7 male skiers, 3 male snowboarders, 7 female skiers and 3 female snowboarders, 20 in total, each with a unique id

#### Scenario: Ids are stable
- **WHEN** a character's id is saved and the game is loaded in a later version
- **THEN** the id still refers to the same character

### Requirement: Colour regions

Every character SHALL have the same seven colour regions: jacket, trousers, headwear (helmet or hat), accent (gloves and backpack), equipment (skis or board), skin and hair. A visitor's look MUST hold one palette colour per region. Character parts outside these regions (goggles, boots, bindings, poles) MUST use fixed colours.

#### Scenario: Same regions for every character
- **WHEN** any two characters are given the same colour per region
- **THEN** their jackets, trousers, headwear, accents, equipment, skin and hair show the same colours

### Requirement: Clothing palettes

Clothing colours SHALL come from four palettes: **Classic** (navy, black, red, white, grey), **Bright** (lemon yellow, turquoise, pink, orange, lime), **Earth** (olive, sand, rust, brown, black) and **Rental** (fixed resort colours). Skin and hair colours MUST come from their own lists with a natural range of tones. All colours MUST be swatches of the shared palette texture.

#### Scenario: Colours from the palette
- **WHEN** any generated look is read
- **THEN** every region's colour is a swatch of the shared palette texture, clothing from one of the four palettes and skin and hair from their own lists

### Requirement: Appearance generator

The game SHALL generate a visitor's look from the visitor's sex, sport, whether they wear rental clothing, and a seed. The look MUST name a character of that sex and sport, a clothing palette, a colour per region and a height scale between 0.94 and 1.06. The same inputs MUST always give the same look.

#### Scenario: Matching character
- **WHEN** a look is generated for a female snowboarder
- **THEN** its character is one of the 3 female snowboarders

#### Scenario: Deterministic
- **WHEN** two looks are generated with the same sex, sport, rental flag and seed
- **THEN** they are identical

#### Scenario: Varied crowd
- **WHEN** 100 looks are generated for male skiers with different seeds
- **THEN** every one of the 7 male skier characters is used, and no colour set (all seven regions together) appears more than twice

### Requirement: Palette rules

The generator SHALL pick the clothing palette as follows. A visitor in rental clothing MUST get the Rental palette for jacket and trousers. Otherwise snowboarders MUST mostly get Earth or Bright, and skiers mostly Classic or Bright. The jacket MUST be a bright or strong colour and MUST differ from the trousers, so the visitor stays easy to follow on white snow.

#### Scenario: Rental clothing
- **WHEN** a look is generated for a visitor in rental clothing
- **THEN** jacket and trousers use the Rental colours

#### Scenario: Snowboarders lean Earth
- **WHEN** 1,000 looks are generated for snowboarders without rental clothing
- **THEN** at least 70% of them use the Earth or Bright palette

#### Scenario: Readable jacket
- **WHEN** any look is generated
- **THEN** its jacket colour is not white and not the same as its trousers colour

### Requirement: Design extras per character

Each of the 20 characters SHALL have a fixed design that sets its cut, headwear, hair and extras, while its colours keep coming from the visitor's look. The cut MUST be one of two-piece, quilted down (a two-piece variant, not a new outfit style), one-piece or baggy, and extras MUST be chosen from beard, sunglasses, goggles and backpack. The designs MUST be:

| Character | Cut, headwear | Extras |
| --- | --- | --- |
| female.ski.01 | Two-piece, helmet | — |
| female.ski.02 | Quilted down, beanie | Sunglasses |
| female.ski.03 | One-piece, helmet | — |
| female.ski.04 | One-piece, beanie | Goggles |
| female.ski.05 | Two-piece, cap | Sunglasses, backpack |
| female.ski.06 | Quilted down, hood | Sunglasses |
| female.ski.07 | One-piece, hood | — |
| female.snowboard.01 | Baggy, beanie | Goggles |
| female.snowboard.02 | Baggy, hood | Sunglasses, backpack |
| female.snowboard.03 | Baggy, helmet | — |
| male.ski.01 | Two-piece, helmet | Backpack |
| male.ski.02 | Quilted down, beanie | Sunglasses |
| male.ski.03 | Two-piece, cap | Sunglasses |
| male.ski.04 | Quilted down, hood | — |
| male.ski.05 | One-piece, helmet | — |
| male.ski.06 | One-piece, beanie | Goggles |
| male.ski.07 | Baggy, helmet | Backpack |
| male.snowboard.01 | Baggy, beanie | Goggles |
| male.snowboard.02 | Baggy, cap | Sunglasses |
| male.snowboard.03 | Baggy, hood | Goggles, backpack |

Every helmet MUST carry goggles. Hair, beards and builds MUST stay as they were before the redesign, and a character's id, outfit style, colour regions and the look generated for a given seed MUST NOT change.

#### Scenario: Design per id
- **WHEN** the character `visitor.female.ski.05` is shown
- **THEN** it wears a two-piece suit, a cap, sunglasses and a backpack

#### Scenario: Looks unchanged by the redesign
- **WHEN** a look is generated with the same sex, sport, rental flag and seed before and after the redesign
- **THEN** it names the same character, the same colour per region and the same height scale

#### Scenario: Colours still vary per visitor
- **WHEN** eight visitors share one character with different seeds
- **THEN** they show the same cut, headwear and extras, and their jacket, trousers, headwear, accent and equipment colours come from their own looks, so not all eight look alike
