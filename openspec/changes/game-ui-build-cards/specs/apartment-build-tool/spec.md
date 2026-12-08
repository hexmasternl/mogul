## MODIFIED Requirements

### Requirement: Choose one of all apartment designs

The tool SHALL first show an accommodation choice with every design in the apartment catalogue (8) and the lodging catalogue (9), grouped under the headings Apartments, Chalets, Guesthouses and Hostels, in that order, plus a Cancel button. Each design MUST be a build card (`build-cards`) with the design's name, picture, maximum guests, number of levels, footprint, included services and build price; lodging cards MUST also show where the design may stand ("Valley only" or "Valley and mountain"). Included services that don't fit the overlay MUST end with "+N more". The choice MUST scroll when it does not fit the screen. Choosing a card MUST start placement of that design; Cancel MUST end the tool.

#### Scenario: All designs offered
- **WHEN** the accommodation choice is shown
- **THEN** it has 8 apartment cards under Apartments and 3 cards each under Chalets, Guesthouses and Hostels, 17 in all

#### Scenario: Card content
- **WHEN** the Luxurious Large apartment card is shown
- **THEN** it reads 18 guests, 4 levels, 15 × 11 m and its build price, and lists sauna, extra bathroom, breakfast, whirlpool, private indoor pool and butler in that order as far as they fit, followed by "+N more" for the rest

#### Scenario: Lodging card content
- **WHEN** the Hostel Medium card is shown
- **THEN** it reads 48 guests, 3 levels, 18 × 12 m, lists shared kitchen and common room, and reads "Valley only"

#### Scenario: Cancel the choice
- **WHEN** the player chooses Cancel in the accommodation choice
- **THEN** the tool ends, nothing is built and the Build button is shown again
