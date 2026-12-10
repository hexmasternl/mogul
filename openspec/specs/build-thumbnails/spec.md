# build-thumbnails Specification

## Purpose

Defines the square pictures that build cards show: one per buildable element, rendered from the element's own in-game model so the card shows what will be built, with a placeholder when a picture is missing.

## Requirements

### Requirement: A picture per buildable element

Every element a build picker offers SHALL have a square picture of at least 256 × 256 pixels that shows the element's own model as it stands in the game, from one shared three-quarter view, in Day light, without snow on its roof, on a sky background, framed so the whole element fits.

#### Scenario: Apartment picture
- **WHEN** the Luxurious Large apartment card is shown
- **THEN** its picture shows the Luxurious Large apartment model whole, seen from the front three-quarter view

#### Scenario: Lift picture
- **WHEN** the T-bar card is shown
- **THEN** its picture shows a T-bar station with its carrier, not a text icon

### Requirement: Pictures are made from the models

The pictures SHALL be rendered in the editor from the same models the game places, and stored with the game, so the pictures change when a model changes and are re-rendered by one editor command. The game MUST NOT render pictures while it runs.

#### Scenario: Model changed
- **WHEN** a model is changed and the editor command to render the pictures is run
- **THEN** the picture of that element shows the changed model

### Requirement: Placeholder for a missing picture

A build card whose element has no picture SHALL show a placeholder picture in the design-system colours with the category's icon, never an empty or transparent box.

#### Scenario: Missing picture
- **WHEN** a new element is offered in a picker before its picture is rendered
- **THEN** its card shows the placeholder picture

### Requirement: Missing pictures are caught

An automated check SHALL fail and name the element when an element offered by a build picker has no picture.

#### Scenario: Picture not rendered
- **WHEN** a design is added to a catalogue that a build picker offers and no picture is rendered for it
- **THEN** the check fails and names the design
