# hotel-layout Specification

## Purpose

Defines how a hotel is put together from modules: a central entrance block, two wings of repeatable sections and an end cap on each side, in a Straight or Angled shape, and how its room capacity follows from that layout.

## Requirements

### Requirement: Hotel made of modules

Every hotel SHALL consist of, from left to right: a left end cap, the left wing's sections, one entrance block in the middle, the right wing's sections, and a right end cap. The main entrance MUST be in the entrance block. A hotel with no sections still has both end caps and the entrance block.

#### Scenario: Smallest hotel
- **WHEN** a hotel is laid out with no sections on either wing
- **THEN** it consists of a left end cap, the entrance block and a right end cap, and its entrance is in the middle

### Requirement: Straight shape

A Straight hotel SHALL have all its modules on one straight line, with the front of every module facing the same direction.

#### Scenario: Straight front
- **WHEN** a Straight hotel with 3 sections on each wing is laid out
- **THEN** the fronts of all modules lie on one straight line

### Requirement: Angled shape

An Angled hotel SHALL bend once, at the entrance block: each wing runs straight from the entrance block, and the two wings meet at a 30° angle to each other (each turned 15° from the entrance front), with the front of the hotel on the inside of the bend. All modules of one wing MUST lie on one straight line.

#### Scenario: Bend angle
- **WHEN** an Angled hotel with 2 sections on each wing is laid out
- **THEN** the direction of the left wing differs from the direction of the right wing by 30°, and the bend is at the entrance block

#### Scenario: Wings stay straight
- **WHEN** sections are added to a wing of an Angled hotel
- **THEN** the new sections continue that wing in a straight line, and the end cap moves to the new end of the wing

### Requirement: Wings widened independently

While a hotel is being placed, the player SHALL be able to add or remove sections on the left and right wing independently, from none up to the size's section limit. Adding or removing a section MUST keep the end cap at the end of its wing. The two wings MAY have different numbers of sections.

#### Scenario: Add to one wing
- **WHEN** the player adds a section to the right wing of a Small hotel with 1 section on each wing
- **THEN** the right wing has 2 sections, the left wing still has 1, and the right end cap is at the end of the right wing

#### Scenario: Limit reached
- **WHEN** the player tries to add a section to a wing of a Small hotel that already has 4 sections on that wing
- **THEN** no section is added and the wing keeps 4 sections

#### Scenario: Remove to none
- **WHEN** the player removes the only section from a wing
- **THEN** that wing has no sections and its end cap joins the entrance block directly

### Requirement: Layout fixed after building

Once a hotel is built, its shape, its sections per wing and its number of stories SHALL NOT change.

#### Scenario: Built hotel
- **WHEN** a player inspects a built hotel
- **THEN** no action is offered that adds or removes sections, changes its shape or changes its stories

### Requirement: Rooms from the layout

A hotel's room count SHALL be the number of guest floors times the rooms per guest floor. Guest floors are all stories except the ground floor. Per guest floor, each end cap has 2 rooms, the entrance block 2 rooms and each section 4 rooms. Shape and variant MUST NOT change the room count.

#### Scenario: Smallest Small hotel
- **WHEN** the rooms of a Small hotel with no sections are counted
- **THEN** it has 18 rooms: 3 guest floors × 6 rooms

#### Scenario: Widest Large hotel
- **WHEN** the rooms of a Large hotel with 8 sections on each wing are counted
- **THEN** it has 1,330 rooms: 19 guest floors × 70 rooms

#### Scenario: Shape does not matter
- **WHEN** a Straight and an Angled Medium hotel with 2 sections on the left and 3 on the right are counted
- **THEN** both have 182 rooms

### Requirement: Guest capacity from rooms

A hotel's maximum number of guests SHALL be 2 per room.

#### Scenario: Capacity
- **WHEN** the maximum guests of a Small hotel with no sections are read
- **THEN** it sleeps 36 guests

### Requirement: Layout result is deterministic

A hotel's module positions, footprint and room count SHALL depend only on its design, shape and sections per wing, and MUST be the same every time for the same inputs.

#### Scenario: Repeat layout
- **WHEN** the same design, shape and sections per wing are laid out twice
- **THEN** both give the same module positions, footprint and room count
