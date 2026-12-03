# hotel-catalogue Specification

## Purpose

Defines the hotels the player can build: the three sizes and their fixed number of stories, the Regular and Luxurious variants, how wide each size may grow, and which optional add-ons each variant allows.

## Requirements

### Requirement: Six hotel designs

The game SHALL offer exactly 6 hotel designs, one for every combination of size (Small, Medium, Large) and variant (Regular, Luxurious). Each design MUST have a unique, stable identifier that does not change between game versions, so saves and later systems can refer to it.

#### Scenario: Full catalogue
- **WHEN** the hotel catalogue is read
- **THEN** it contains 6 designs: Small, Medium and Large, each once as Regular and once as Luxurious

#### Scenario: Stable identifiers
- **WHEN** the identifiers of the 6 designs are listed
- **THEN** they are all different, and each is the same as in the previous game version

### Requirement: Stories fixed by size

Each hotel size SHALL have a fixed number of stories, including the ground floor: Small 4, Medium 8, Large 20. Both variants of a size MUST have the same number of stories. There MUST be no way to add or remove stories on a hotel, before or after it is built.

#### Scenario: Stories per size
- **WHEN** the stories of each design are read
- **THEN** Small has 4, Medium 8 and Large 20, for both Regular and Luxurious

#### Scenario: No extra stories
- **WHEN** a player edits a hotel's layout while placing it, or inspects a built hotel
- **THEN** no action is offered that changes its number of stories

### Requirement: Section limit by size

Each size SHALL limit how many wing sections may be added to each wing: Small up to 4, Medium up to 6, Large up to 8. A wing MAY have no sections.

#### Scenario: Limits per size
- **WHEN** the section limits of the designs are read
- **THEN** Small allows 4 sections per wing, Medium 6 and Large 8, for both variants

### Requirement: Regular add-ons

A Regular hotel SHALL allow exactly four optional add-ons: swimming pool, sauna, bar and restaurant. Each add-on is chosen on or off per hotel, independently of the others.

#### Scenario: Regular add-on list
- **WHEN** the add-ons allowed for any Regular design are read
- **THEN** they are swimming pool, sauna, bar and restaurant, and nothing else

#### Scenario: Luxury-only add-on refused
- **WHEN** a nightclub is requested for a Regular hotel
- **THEN** the request is refused and the hotel's add-ons are unchanged

### Requirement: Luxurious add-ons

A Luxurious hotel SHALL allow the four Regular add-ons plus spa, massage salon, nightclub and sushi restaurant: eight optional add-ons, each chosen on or off independently.

#### Scenario: Luxurious add-on list
- **WHEN** the add-ons allowed for any Luxurious design are read
- **THEN** they are swimming pool, sauna, bar, restaurant, spa, massage salon, nightclub and sushi restaurant

### Requirement: Add-ons do not change the look

Choosing or removing add-ons SHALL NOT change a hotel's model, size, shape or capacity.

#### Scenario: Pool added
- **WHEN** a swimming pool is added to a built Regular Medium hotel
- **THEN** the hotel looks the same as before and its number of rooms is unchanged
