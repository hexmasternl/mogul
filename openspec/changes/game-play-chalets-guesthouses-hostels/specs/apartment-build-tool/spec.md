## MODIFIED Requirements

### Requirement: Choose one of all apartment designs

The tool SHALL first show an accommodation choice with every design in the apartment catalogue (8) and the lodging catalogue (9), grouped under the headings Apartments, Chalets, Guesthouses and Hostels, in that order, plus a Cancel button. Each card MUST show the design's name, maximum guests, number of levels, footprint and included services; lodging cards MUST also show where the design may stand ("Valley only" or "Valley and mountain"). The choice MUST scroll when it does not fit the screen. Choosing a card MUST start placement of that design; Cancel MUST end the tool.

#### Scenario: All designs offered
- **WHEN** the accommodation choice is shown
- **THEN** it has 8 apartment cards under Apartments and 3 cards each under Chalets, Guesthouses and Hostels, 17 in all

#### Scenario: Card content
- **WHEN** the Luxurious Large apartment card is shown
- **THEN** it reads 18 guests, 4 levels, 15 × 11 m and lists sauna, extra bathroom, breakfast, whirlpool, private indoor pool and butler

#### Scenario: Lodging card content
- **WHEN** the Hostel Medium card is shown
- **THEN** it reads 48 guests, 3 levels, 18 × 12 m, lists shared kitchen and common room, and reads "Valley only"

#### Scenario: Cancel the choice
- **WHEN** the player chooses Cancel in the accommodation choice
- **THEN** the tool ends, nothing is built and the Build button is shown again

### Requirement: Placement preview on the terrain

During placement the tool SHALL show a preview of the chosen design standing on the terrain exactly as it would be built: floor height, rotation and poles as its placement check gives them (`apartment-placement` for apartments, `lodging-placement` for chalets, guesthouses and hostels). The step bar MUST show "Place the apartment", "Place the chalet", "Place the guesthouse" or "Place the hostel" for the chosen type, the design's name, a **Place** button, **Rotate left** and **Rotate right** buttons, a **Back** button that returns to the accommodation choice, and a **Cancel** button.

#### Scenario: Preview matches the build
- **WHEN** the preview of an apartment stands on a valid 8° slope
- **THEN** its floor is level at the highest terrain point under its footprint and its poles reach down into the ground, as in apartment-placement

#### Scenario: First position
- **WHEN** the player chooses the Small chalet
- **THEN** the preview appears at the terrain point in the centre of the screen and the step bar shows "Place the chalet" with the design's name

### Requirement: Validity feedback

The tool SHALL show at all times whether the current spot is valid, with a colour, an icon and a text, never by colour alone. An invalid preview MUST be tinted with the invalid colour, Place MUST be disabled, and the step bar MUST show the reason: "Ground too steep here.", "Ground too uneven here.", "Outside the map.", "Outside the valley." or "Space taken by another building."

#### Scenario: Valid spot
- **WHEN** the preview stands on a valid spot
- **THEN** it is shown in its own colours, the step bar shows the valid icon with "Good spot for the <type>." (apartment, chalet, guesthouse or hostel) and Place is enabled

#### Scenario: Too steep
- **WHEN** the preview stands where part of the ground is 20° steep
- **THEN** the preview is tinted invalid, the step bar shows the warning icon with "Ground too steep here." and Place is disabled

#### Scenario: Space taken
- **WHEN** the preview overlaps a built apartment
- **THEN** the step bar shows "Space taken by another building." and Place is disabled

#### Scenario: Hostel outside the valley
- **WHEN** a hostel preview stands on the mountain
- **THEN** the step bar shows "Outside the valley." and Place is disabled

### Requirement: Placing builds the apartment

Placing SHALL build the chosen design at once at the previewed position and rotation: it is added to the game, its build price is charged, it appears in the world on its poles as the preview showed, the marked trees are removed, and the tool ends with the Build button shown again.

#### Scenario: Build
- **WHEN** the player places a Regular Medium apartment on a valid spot
- **THEN** a Regular Medium apartment stands there in the world, the trees under it are gone, and the Build button is shown again

#### Scenario: Build a guesthouse
- **WHEN** the player places a Small guesthouse on a valid valley spot
- **THEN** a Small guesthouse stands there, its build price is taken from the balance and the Build button is shown again

#### Scenario: Built apartment blocks the next
- **WHEN** the player builds an apartment and then tries to place another on the same spot
- **THEN** the second preview is invalid with "Space taken by another building."
