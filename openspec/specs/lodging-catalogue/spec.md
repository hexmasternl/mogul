# lodging-catalogue Specification

## Purpose

TBD - created by archiving change game-play-chalets-guesthouses-hostels. Update Purpose after archive.

## Requirements

### Requirement: Nine lodging designs

The game SHALL offer exactly 9 lodging designs: a Small, Medium and Large **chalet**, a Small, Medium and Large **guesthouse**, and a Small, Medium and Large **hostel**. Each design MUST have a unique, stable identifier of the form `chalet.<size>`, `guesthouse.<size>` or `hostel.<size>` that does not change between game versions.

#### Scenario: Full catalogue
- **WHEN** the lodging catalogue is read
- **THEN** it contains 9 designs: Small, Medium and Large, each once as chalet, guesthouse and hostel

#### Scenario: Stable identifiers
- **WHEN** the identifiers of the 9 designs are listed
- **THEN** they are all different, and `chalet.small`, `guesthouse.medium` and `hostel.large` are among them

### Requirement: Capacity, footprint and levels

Each design SHALL have the guest capacity, footprint (excluding roof overhangs) and number of levels below.

| Design | Units | Guests | Footprint | Levels |
| --- | --- | --- | --- | --- |
| Chalet Small | 1 house | 6 | 10 × 8 m | 2 |
| Chalet Medium | 1 house | 8 | 12 × 9 m | 2 |
| Chalet Large | 1 house | 12 | 14 × 11 m | 3 |
| Guesthouse Small | 6 rooms | 12 | 12 × 10 m | 2 |
| Guesthouse Medium | 10 rooms | 20 | 14 × 11 m | 3 |
| Guesthouse Large | 15 rooms | 30 | 18 × 12 m | 3 |
| Hostel Small | 24 beds | 24 | 14 × 10 m | 2 |
| Hostel Medium | 48 beds | 48 | 18 × 12 m | 3 |
| Hostel Large | 80 beds | 80 | 24 × 12 m | 4 |

#### Scenario: Chalet capacities
- **WHEN** the guests of the three chalets are read
- **THEN** Small sleeps 6, Medium 8 and Large 12

#### Scenario: Hostel Large
- **WHEN** the Hostel Large design is read
- **THEN** it has 80 beds, a 24 × 12 m footprint and 4 levels

### Requirement: Included services by type

Every chalet SHALL include a private kitchen and a fireplace. Every guesthouse SHALL include breakfast. Every hostel SHALL include a shared kitchen and a common room. Included services are fixed by the type; the player cannot turn them on or off.

#### Scenario: Guesthouse breakfast
- **WHEN** the included services of any guesthouse are read
- **THEN** they are breakfast and nothing else

### Requirement: Where each type may stand

A chalet SHALL be placeable in the valley and on the mountain. A guesthouse and a hostel SHALL be placeable only in the valley.

#### Scenario: Types and regions
- **WHEN** the allowed regions of the three types are read
- **THEN** chalets allow valley and mountain, guesthouses and hostels the valley only

### Requirement: Budget mix by type

Each type SHALL have a fixed mix of the visitor budgets it attracts, summing to 100 %: hostel 100 % economy; guesthouse 40 % economy and 60 % standard; chalet 50 % premium and 50 % luxury.

#### Scenario: Chalet budgets
- **WHEN** the budget mix of any chalet is read
- **THEN** it is 50 % premium and 50 % luxury, with no economy or standard share

### Requirement: Lodging in the price list

The price list SHALL give every lodging design a build cost and a running cost per game hour, found by its stable id, in whole Taler:

| Design | Build cost | Running cost / hour |
| --- | --- | --- |
| Chalet Small / Medium / Large | 700,000 / 1,000,000 / 1,600,000 | 30 / 45 / 70 |
| Guesthouse Small / Medium / Large | 500,000 / 800,000 / 1,200,000 | 20 / 35 / 50 |
| Hostel Small / Medium / Large | 600,000 / 1,100,000 / 1,800,000 | 25 / 45 / 70 |

A lodging building's build price MUST be its build cost plus the price per tree for every tree removed under it, with the same affordability rule as other builds, and it MUST cost its running cost for every game hour it stands.

#### Scenario: Bigger costs more
- **WHEN** the three hostels are looked up in the price list
- **THEN** each has a build and running cost, and Large costs more than Medium, which costs more than Small

#### Scenario: Running cost
- **WHEN** a Small chalet stands for one game hour
- **THEN** Tl 30 is booked as its running cost
