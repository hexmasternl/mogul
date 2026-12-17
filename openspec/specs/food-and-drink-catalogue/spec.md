# food-and-drink-catalogue Specification

## Purpose

TBD - created by archiving change assets-restaurants-and-bars. Update Purpose after archive.

## Requirements

### Requirement: Placement class per design

Each design SHALL have exactly one placement class: valley, mountain or slopeside. The Alpine hut, the Panorama restaurant, the Mountain lodge and the legacy Après-ski dancing MUST be mountain designs. The Mountain Party Alm and the Snow Lounge MUST be slopeside designs. All other designs MUST be valley designs.

#### Scenario: Mountain designs
- **WHEN** the designs with the mountain placement class are listed
- **THEN** they are exactly the Alpine hut, the Panorama restaurant, the Mountain lodge and the Après-ski dancing

#### Scenario: Slopeside designs
- **WHEN** the designs with the slopeside placement class are listed
- **THEN** they are exactly the Mountain Party Alm and the Snow Lounge

#### Scenario: Bars are valley only
- **WHEN** the placement class of each design of kind bar is read
- **THEN** all 8 bars are valley designs

### Requirement: Footprint with terrace

Each design SHALL have a fixed rectangular building footprint, and MAY have an outside terrace. A terrace is either a front terrace, which extends the footprint at the front of the building, or a wrap-around terrace, a ring of equal width on all four sides. Every mountain design MUST have a front terrace, and every slopeside design MUST have a wrap-around terrace. The full footprint, building and terrace together, is what placement checks. Footprints exclude roof overhangs.

#### Scenario: Mountain designs have a terrace
- **WHEN** the footprints of the 4 mountain designs are read
- **THEN** each has a terrace in front of the building, and its full footprint is deeper than its building footprint

#### Scenario: Slopeside wrap-around terrace
- **WHEN** the Mountain Party Alm's footprint is read
- **THEN** its full footprint is wider and deeper than its building footprint by twice the terrace width

#### Scenario: Full footprint
- **WHEN** a design's full footprint is read
- **THEN** it covers the building footprint and the terrace

### Requirement: Seat counts

Each design SHALL record how many guests it holds indoors and on its terrace. A design without a terrace MUST have 0 terrace places. Every mountain and slopeside design MUST have more than 0 terrace places. Each slopeside design MUST have more terrace places than any mountain design. Seat counts are the venue's capacity.

#### Scenario: Terrace places follow the terrace
- **WHEN** the seat counts of all 26 designs are read
- **THEN** every design without a terrace has 0 terrace places, and every mountain and slopeside design has at least 1

#### Scenario: Slopeside terraces are the largest
- **WHEN** the terrace places of the Snow Lounge and the Mountain lodge are compared
- **THEN** the Snow Lounge has more

### Requirement: Fixed design

A placed venue's design, footprint and seat counts SHALL NOT change after it is built. There MUST be no way to add or remove a terrace on a design.

#### Scenario: No terrace toggle
- **WHEN** a player inspects a built Village pub
- **THEN** no action is offered that adds a terrace or changes its size

### Requirement: Twenty-six food and drink designs

The game SHALL offer 26 food and drink designs, of which 25 are buildable and 1 is a legacy design:

- 10 valley restaurants: Pizzeria Bella Neve, Bierstube, Schnitzel Paradise, Käsestube, Burger Shack, Gasthof zur Post, Steakhouse Grill, Asia Noodle Bar, Gourmet Restaurant "Edelweiss", Crêperie & Café
- 10 valley bars and clubs: Village Pub, Lounge Bar, Après-ski Bar, Schnapps Hütte, Wine Bar "Vinothek", Irish Pub, Igloo Bar, Karaoke Bar (kind bar), Disco and Nightclub (kind dancing)
- 3 mountain restaurants: Alpine hut, Panorama restaurant, Mountain lodge
- 2 slopeside après-ski venues of kind dancing: Mountain Party Alm and Snow Lounge
- 1 legacy design: Après-ski dancing

Each design MUST have a unique, stable identifier that does not change between game versions. Every identifier of the previous version MUST still be in the catalogue. The Regular restaurant MUST keep its identifier and be named Gasthof zur Post.

#### Scenario: Full catalogue
- **WHEN** the food and drink catalogue is read
- **THEN** it contains 26 designs, 25 of them buildable and 1 legacy

#### Scenario: Old identifiers resolve
- **WHEN** each of the 11 identifiers of the previous game version is looked up
- **THEN** each resolves to a design, and the Regular restaurant's identifier resolves to Gasthof zur Post

#### Scenario: Stable identifiers
- **WHEN** the identifiers of all designs are listed
- **THEN** they are all different

### Requirement: Legacy design

The Après-ski dancing SHALL be a legacy design: it MUST NOT be offered for building, but a placed Après-ski dancing MUST keep loading, showing and working.

#### Scenario: Not in the picker
- **WHEN** the player browses the food and drink build tool
- **THEN** no build card for the Après-ski dancing is shown

#### Scenario: Old save
- **GIVEN** a save with a placed Après-ski dancing
- **WHEN** it is loaded
- **THEN** the venue stands where it was, with its model, and can be selected

### Requirement: Build group per design

Each buildable design SHALL belong to exactly one build group: Restaurants (the 10 valley restaurants), Bars & clubs (the 10 valley bars and clubs) or Mountain (the 3 mountain restaurants and the 2 slopeside venues).

#### Scenario: Groups
- **WHEN** the buildable designs are grouped
- **THEN** Restaurants has 10, Bars & clubs has 10 and Mountain has 5
