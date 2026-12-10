## ADDED Requirements

### Requirement: Locked overlay centred

On a research-locked card, the lock icon, the caption and the Open Research button SHALL be centred horizontally on the card, in every picker.

#### Scenario: Locked overlay centred
- **WHEN** a locked card is shown
- **THEN** the horizontal centres of the lock-and-caption line and of the Open Research button lie on the horizontal centre of the card

## MODIFIED Requirements

### Requirement: Price the player cannot afford

When the player's balance is below the price on a card that is not research-locked, the price SHALL be shown in the `invalid` colour together with the caption "Not enough money", never by colour alone. The card MUST still be choosable, and MUST update when the balance changes while the picker is open. A research-locked card MUST NOT show "Not enough money"; it shows "Not available" as "Disabled and locked cards" describes.

#### Scenario: Too expensive
- **WHEN** the balance is Tl 100,000, the Cable car is invented and the Cable car 150 card is shown
- **THEN** its price is shown in the `invalid` colour with "Not enough money", and choosing it still starts its build tool

#### Scenario: Money comes in while open
- **WHEN** the picker is open and the balance rises above a card's price
- **THEN** that card's price loses the `invalid` colour and the caption

#### Scenario: Locked and too expensive
- **WHEN** the balance is Tl 100,000 and the Cable car research is not invented
- **THEN** the Cable car 150 card shows "Not available" and no "Not enough money"

### Requirement: Disabled and locked cards

A disabled card SHALL keep its picture and price, be shown dimmed, and show its reason as a caption, never by colour alone. A research-locked card MUST be shown dimmed with a lock icon, its reason as a caption and an Open Research button of at least 44 × 44 reference pixels, and MUST show "Not available" in the `invalid` colour in its price row instead of its price. Choosing the body of a disabled or locked card MUST NOT start a build tool. When a locked card is unlocked, it MUST show its price again, checked against the balance.

#### Scenario: Disabled ski school
- **WHEN** the resort has no ski garden and the Services picker is shown
- **THEN** the Ski school card is dimmed, shows "Place a ski garden first" and its price, and choosing it does nothing

#### Scenario: Locked cable car
- **WHEN** the Cable car research is not invented and the lift type choice is shown
- **THEN** the Cable car 100 card shows a lock icon, "Requires research: Cable car" and an Open Research button, and its price row reads "Not available" in the `invalid` colour with no price

#### Scenario: Unlocked card shows its price
- **WHEN** the Triple chairlift card is locked and `research.lifts.triple-chair` is invented while the picker is open
- **THEN** "Not available" is replaced by the card's "from" price
