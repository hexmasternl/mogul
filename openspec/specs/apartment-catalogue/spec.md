# apartment-catalogue Specification

## Purpose

Defines the apartments the player can build to house stay guests: the four sizes, the Regular and Luxurious variants, how many guests each sleeps, and which services each includes.

## Requirements

### Requirement: Eight apartment designs

The game SHALL offer exactly 8 apartment designs, one for every combination of size (Small, Medium, Double, Large) and variant (Regular, Luxurious). Each design MUST have a unique, stable identifier that does not change between game versions, so saves and later systems can refer to it.

#### Scenario: Full catalogue
- **WHEN** the apartment catalogue is read
- **THEN** it contains 8 designs: Small, Medium, Double and Large, each once as Regular and once as Luxurious

#### Scenario: Stable identifiers
- **WHEN** the identifiers of the 8 designs are listed
- **THEN** they are all different, and each is the same as in the previous game version

### Requirement: Guest capacity by size

Each design SHALL sleep at most the number of guests set by its size, whatever its variant: Small 6, Medium 8, Double 16 (two families of 8), Large 18.

#### Scenario: Capacities
- **WHEN** the maximum guests of each design are read
- **THEN** Small sleeps 6, Medium 8, Double 16 and Large 18, for both Regular and Luxurious

#### Scenario: Double holds two families
- **WHEN** the Double design is read
- **THEN** it has 2 units of up to 8 guests each, 16 in total

### Requirement: Living levels and footprint by size

Each size SHALL have a fixed number of living levels and a footprint: Small 1 level on 9 × 8 m, Medium 1 level on 12 × 9 m, Double 2 levels on 12 × 9 m, Large 3 levels on 15 × 11 m. The footprint excludes roof overhangs.

#### Scenario: Double shares the Medium footprint
- **WHEN** the footprints of the Medium and Double designs are compared
- **THEN** they are the same, and the Double has one more living level

#### Scenario: Levels per size
- **WHEN** the living levels of the Regular designs are read
- **THEN** Small and Medium have 1, Double 2 and Large 3

### Requirement: Luxurious adds a garage level

A Luxurious design SHALL have the same footprint, living levels and maximum guests as the Regular design of its size, plus one garage level at its base beneath the living levels.

#### Scenario: Luxurious Large
- **WHEN** the Regular and Luxurious Large designs are compared
- **THEN** both have a 15 × 11 m footprint, 3 living levels and 18 guests, and only the Luxurious one has a garage level, making 4 levels in total

### Requirement: Included services by variant

Every Regular design SHALL include a sauna, an extra bathroom and breakfast. Every Luxurious design SHALL include those three plus a whirlpool, a private indoor swimming pool and a butler. The included services are fixed by the variant; the player cannot turn them on or off.

#### Scenario: Regular services
- **WHEN** the included services of any Regular design are read
- **THEN** they are sauna, extra bathroom and breakfast, and nothing else

#### Scenario: Luxurious services
- **WHEN** the included services of any Luxurious design are read
- **THEN** they are sauna, extra bathroom, breakfast, whirlpool, private indoor pool and butler
