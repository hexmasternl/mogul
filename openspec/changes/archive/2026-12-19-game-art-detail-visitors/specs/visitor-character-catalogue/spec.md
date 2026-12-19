## ADDED Requirements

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
