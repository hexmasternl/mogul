# build-cards Specification

## Purpose

Defines the build card: the one card every build picker uses to offer a buildable element, with its name, picture, key facts and price, its disabled and locked states, and how mouse, touch and keyboard choose it.

## Requirements

### Requirement: One card for every build picker

Every build picker SHALL show each buildable element it offers as a build card. The lift type choice, the accommodation choice and the Services picker MUST all use it, and a build picker added later MUST use it too.

#### Scenario: Same card in every picker
- **WHEN** the player opens the lift type choice, the accommodation choice and the Services picker in turn
- **THEN** every element in each of them is shown as a build card with the same parts in the same order

### Requirement: Same size everywhere

Every build card SHALL have the same width and height in every picker, 200 × 280 reference pixels scaled with the UI scale, whatever the length of its texts. A name too long for the header MUST be cut off with an ellipsis instead of growing the card.

#### Scenario: Short and long names
- **WHEN** the Button lift card and the Luxurious Large apartment card are laid out
- **THEN** both cards have the same width and height

#### Scenario: Name too long
- **WHEN** an element's name is wider than the card header
- **THEN** the name ends with an ellipsis and the card keeps its size

### Requirement: Card layout

A build card SHALL show, from top to bottom: a header with the element's name, a square picture of the element, and the price row. The picture MUST be as wide as the card.

#### Scenario: Card parts
- **WHEN** the T-bar card is shown
- **THEN** it shows "T-bar" in its header, below that a square picture of a T-bar lift, and below the picture its price

### Requirement: Facts overlay

A build card SHALL show the element's key facts on a band over the bottom of the picture, at most three lines of `snow` text on `dusk` at about 85 % opacity, so the text reaches at least 4.5:1 contrast on any picture. Facts that don't fit the last line MUST end with "+N more", N being the facts left out.

#### Scenario: Legible on a bright picture
- **WHEN** a card's picture is pure white behind the overlay band
- **THEN** the overlay text has a contrast of at least 4.5:1 against the band

#### Scenario: Too many facts
- **WHEN** an element has more features than fit the last overlay line
- **THEN** the line shows the features that fit, followed by "+N more"

### Requirement: Facts per category

The overlay SHALL show, per category: for lifts, riders per carrier, capacity in persons per hour and length range; for accommodation, guests, levels and footprint, and included services; for service buildings, food & drink, retail, the ski garden, the ski school and the parking lot, their capacity or offer, footprint and where they may stand.

#### Scenario: Lift facts
- **WHEN** the Button lift card is shown
- **THEN** its overlay shows its riders per carrier, its capacity at full speed and its length range

#### Scenario: Accommodation facts
- **WHEN** the Hostel Medium card is shown
- **THEN** its overlay shows 48 guests, 3 levels and 18 × 12 m, and shared kitchen and common room

#### Scenario: Service facts
- **WHEN** the Rescue station card is shown
- **THEN** its overlay shows 12 × 16 m, its snowmobiles and that it may stand anywhere on the map

### Requirement: Price on the card

The price row SHALL show the element's price from the build price list. A building MUST show its build cost, as "Tl 120,000". A lift MUST show the price of its shortest valid line, two stations plus its minimum length with no trees, as "from Tl 85,000".

#### Scenario: Building price
- **WHEN** the Ski rental card is shown
- **THEN** its price row reads the Ski rental build cost from the price list, for example "Tl 250,000"

#### Scenario: Lift minimum price
- **WHEN** the T-bar card is shown
- **THEN** its price row reads "from" followed by two T-bar station prices plus the T-bar minimum length times its price per metre

#### Scenario: Same price list as placement
- **WHEN** the price list entry of a design changes
- **THEN** its card and its placement price both follow the new entry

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

### Requirement: Cards in a wrapping grid

A build picker SHALL lay its cards out in rows that wrap to the width of the picker and scroll by drag, wheel and focus when they don't fit the screen. A picker with sections MUST keep its section headings, each with its own wrapping row of cards.

#### Scenario: Narrow window
- **WHEN** the accommodation choice is shown in a 1280 × 720 window
- **THEN** each section's cards wrap onto as many rows as needed and the choice scrolls to show them all

### Requirement: Mouse, touch and keyboard

A build card SHALL be one button: a click, a tap and keyboard or controller Submit choose it. Nothing on a card MUST be shown only on hover. Focus navigation MUST move between cards in grid order, and Cancel MUST still close the picker.

#### Scenario: Tap a card
- **WHEN** the player taps the Small chalet card on a touch screen
- **THEN** placement of the Small chalet starts

#### Scenario: Keyboard choice
- **WHEN** the player moves focus to the T-bar card with the arrow keys and presses Enter
- **THEN** step 1 of the tow lift build tool starts

### Requirement: Locked overlay centred

On a research-locked card, the lock icon, the caption and the Open Research button SHALL be centred horizontally on the card, in every picker.

#### Scenario: Locked overlay centred
- **WHEN** a locked card is shown
- **THEN** the horizontal centres of the lock-and-caption line and of the Open Research button lie on the horizontal centre of the card
