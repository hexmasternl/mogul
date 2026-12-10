# Spec Delta

## Purpose

How the player picks the mountain range for a new game: the New game screen, its map cards, and starting a game on the chosen map.

## ADDED Requirements

### Requirement: New game opens the New game screen

Choosing **New game** on the main menu SHALL open the New game screen instead of starting a game straight away. The screen has **Start** and **Back** buttons; Back returns to the main menu without starting a game.

#### Scenario: Open and leave
- **WHEN** the player chooses New game and then Back
- **THEN** the New game screen opens, then closes, and the main menu is shown with no game started

### Requirement: One card per map

The New game screen SHALL show one card for every map in the catalogue. Each card shows the map's preview image, name, description, climate, difficulty hint, valley floor altitude and summit altitude as visible text, never only on hover.

#### Scenario: Cards listed
- **WHEN** the New game screen opens
- **THEN** there is one card per catalogue map, each showing its preview, name, description, climate, difficulty hint and its valley and summit altitudes

### Requirement: Choosing a map

Exactly one card SHALL be selected at a time. When the screen opens, the base map is selected. A tap or click on a card selects it; the selection is shown by more than colour alone.

#### Scenario: Default selection
- **WHEN** the New game screen opens
- **THEN** the base map's card is selected and no other card is

#### Scenario: Select another map
- **WHEN** the player taps the glacier range's card
- **THEN** that card is selected, the base map's card is not, and the selection is shown with a ring or check mark as well as colour

### Requirement: Start begins a game on the chosen map

**Start** SHALL begin a new game on the selected map: that map's terrain, start area and start view are loaded, and the new resort's save records that map.

#### Scenario: Start on the low range
- **WHEN** the player selects the low range and chooses Start
- **THEN** the Game scene shows the low range from its start view with only its start area revealed, and the first save of that resort names the low range's map id

### Requirement: The New game screen works with touch and keyboard

Every action on the New game screen SHALL be reachable by tap or click on targets of at least 44 × 44 px. The card list scrolls when the cards don't fit. Arrow keys, Enter and Escape (move selection, Start, Back) are optional extras.

#### Scenario: Touch only
- **WHEN** a player using touch alone opens the screen in a 1280 × 720 window
- **THEN** they can scroll to every card, select it and start the game without a keyboard, mouse hover or right-click

#### Scenario: Keyboard extras
- **WHEN** the player presses the right arrow and then Enter on the New game screen
- **THEN** the next card is selected and a game starts on it
