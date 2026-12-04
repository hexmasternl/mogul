# resort-identity Specification

## Purpose

Defines the resort's identity: its player-chosen name and the slug derived from it. The slug is a short, file-safe key that is unique among the player's saved resorts, and the save system uses it as the save file name.

## Requirements

### Requirement: Every game has a resort identity

Every running game SHALL have a resort identity made of a **name** and a **slug**. A new game MUST start with the name "New Resort" and the slug derived from it, made unique among the slugs of the player's saved resorts.

#### Scenario: New game, no saves
- **WHEN** the player starts a new game and no saved resorts exist
- **THEN** the resort is named "New Resort" with slug `new-resort`

#### Scenario: New game, name in use
- **WHEN** the player starts a new game and a saved resort already uses `new-resort`
- **THEN** the resort is named "New Resort" with slug `new-resort-2`

### Requirement: Name rules

A resort name SHALL be normalised before use:
- leading and trailing whitespace is removed
- runs of whitespace become one space
- control characters are removed

After normalising, a valid name MUST be 1 to 40 characters long, counting each user-perceived character (an accented letter or an emoji) as one. An invalid name MUST be rejected with its reason (empty or too long), and the identity must stay unchanged.

#### Scenario: Normalising
- **WHEN** the player applies the name "  Hotel   Alpenrose "
- **THEN** the resort's name is "Hotel Alpenrose"

#### Scenario: Forty characters
- **WHEN** the player applies a name of exactly 40 characters
- **THEN** it is accepted

#### Scenario: Rejected
- **WHEN** a rename to "   " is requested
- **THEN** it is rejected as empty and the name and slug are unchanged

### Requirement: Slug derivation

The slug SHALL be derived from the name as follows:
1. Accents are removed, and `ß`→`ss`, `æ`→`ae`, `ø`→`o`, `œ`→`oe`, `ł`→`l`, `đ`→`d`, `þ`→`th`.
2. The result is lowercased.
3. Every run of characters other than `a`–`z` and `0`–`9` becomes one hyphen, and leading and trailing hyphens are removed.
4. The result is cut to at most 40 characters, at a hyphen where one exists in the last 20 characters before the limit.
5. An empty result becomes `resort`.
6. A result equal to a reserved device name (`con`, `prn`, `aux`, `nul`, `com1`–`com9`, `lpt1`–`lpt9`) gets `-resort` appended.

The same name MUST always give the same slug.

#### Scenario: Accents and spaces
- **WHEN** the slug is derived from "Zürs am Arlberg"
- **THEN** it is `zurs-am-arlberg`

#### Scenario: Punctuation
- **WHEN** the slug is derived from "Mogul's Peak -- 2026!"
- **THEN** it is `mogul-s-peak-2026`

#### Scenario: Transliteration
- **WHEN** the slug is derived from "Großglockner Ærø"
- **THEN** it is `grossglockner-aero`

#### Scenario: Nothing usable
- **WHEN** the slug is derived from "★★★"
- **THEN** it is `resort`

#### Scenario: Reserved name
- **WHEN** the slug is derived from "CON"
- **THEN** it is `con-resort`

#### Scenario: Length cut at a hyphen
- **WHEN** the slug is derived from a name whose slug form is longer than 40 characters
- **THEN** the slug is at most 40 characters long, does not end with a hyphen, and is cut at a hyphen where one exists in the last 20 characters before the limit

### Requirement: Slugs are unique among saved resorts

When a slug is already used by another saved resort, ignoring case, the identity SHALL get the first free form of `<slug>-2`, `<slug>-3`, …. The base is shortened as needed so the whole slug stays within 40 characters. The resort's own current slug MUST NOT count as taken.

#### Scenario: Suffix
- **WHEN** the slugs `alpenrose` and `alpenrose-2` are taken by other saves and the player names the resort "Alpenrose"
- **THEN** the slug is `alpenrose-3`

#### Scenario: Own slug kept
- **WHEN** the resort has slug `alpenrose` and is renamed to "ALPENROSE"
- **THEN** the slug stays `alpenrose`

#### Scenario: Suffix within the limit
- **WHEN** a 40-character slug is taken by another save and the same slug is derived again
- **THEN** the unique slug ends in `-2` and is at most 40 characters long

### Requirement: Renaming

Renaming the resort with a valid name SHALL update the name and re-derive the slug under the rules above. A rename that changes the name or the slug MUST raise a **resort renamed** event carrying the old and the new name and slug. A rename that changes neither MUST NOT raise the event.

#### Scenario: Rename raises the event
- **WHEN** a resort named "New Resort" (slug `new-resort`) is renamed to "Alpenrose"
- **THEN** a resort renamed event is raised with old slug `new-resort` and new slug `alpenrose`

#### Scenario: No change, no event
- **WHEN** a resort named "Alpenrose" is renamed to " Alpenrose "
- **THEN** no resort renamed event is raised
