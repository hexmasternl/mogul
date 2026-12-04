# lift-pass-pricing Specification

## Purpose

Defines the four lift pass types the player prices, the limits on those prices, the Lift passes panel in the Resort menu, and how prices are saved, so the visitor simulation can sell passes at the player's prices.

## Requirements

### Requirement: Four lift pass types

The resort SHALL offer exactly four lift pass types: **1 day**, **3 days**, **5 days** and **7 days**. Each has a stable id that never changes between versions, a display name and a price in whole Taler that the player sets. A new game starts with the default prices Tl 45 (1 day), Tl 120 (3 days), Tl 190 (5 days) and Tl 250 (7 days).

#### Scenario: New game
- **WHEN** a new game starts
- **THEN** the four pass types exist with prices Tl 45, Tl 120, Tl 190 and Tl 250

### Requirement: Price limits

A pass price SHALL be a whole number of Taler from 0 to 999. A price of 0 means the pass is free. The game MUST NOT require longer passes to cost more, but the Lift passes panel MUST show each pass's price per day next to it so the player can compare.

#### Scenario: Price per day
- **WHEN** the 5-day pass costs Tl 190
- **THEN** the panel shows `Tl 38 / day` next to it

#### Scenario: Out of range
- **WHEN** the player types 1500 into a price field
- **THEN** the field shows 999 and the price is limited to Tl 999

### Requirement: Lift passes panel from the Resort menu

The Resort menu SHALL have a **Lift passes** entry, below Settings, with an icon and its label, that opens the **Lift passes** panel by click or tap. The panel MUST list the four pass types, each with its name, a price field, a − and a + button that change the price by Tl 1 per tap, and the price per day. The panel MUST have **Apply** and **Cancel** buttons. Every button MUST be at least 44 × 44 reference pixels. Nothing in the panel MAY depend on hover, right-click or a keyboard shortcut.

#### Scenario: Open the panel
- **WHEN** the player taps the Resort pill and then Lift passes
- **THEN** the Lift passes panel opens with the four passes and their current prices

#### Scenario: Touch only
- **WHEN** the player raises the 1-day price from Tl 45 to Tl 48 with three taps on + and taps Apply
- **THEN** the 1-day pass costs Tl 48

#### Scenario: Cancel
- **WHEN** the player changes prices and taps Cancel
- **THEN** the panel closes and all prices are as they were before it opened

### Requirement: Game shortcuts suspended while typing a price

While a price field has keyboard focus, game keyboard shortcuts (camera keys, build shortcuts) SHALL NOT act on the keys typed.

#### Scenario: Typing digits
- **WHEN** the player types into the 3-day price field
- **THEN** the camera does not move and no tool starts

### Requirement: Prices are saved

The pass prices SHALL be saved with the game and restored on load. A save made before pass prices existed MUST load with the default prices.

#### Scenario: Round trip
- **WHEN** the player sets the 7-day pass to Tl 230, saves and loads the game
- **THEN** the 7-day pass costs Tl 230

#### Scenario: Older save
- **WHEN** a save from before this change is loaded
- **THEN** the four passes have the default prices
