# lift-upgrades Specification

## Purpose

TBD - created by archiving change game-play-lift-upgrades. Update Purpose after archive.

## Requirements

### Requirement: Upgrade catalogue

The game SHALL define lift upgrades as data. Each upgrade MUST have a stable id that never changes between versions, a display name, a short effect text, the lift families it fits, its price as a share of the lift's line price, its work time in game days, the research node that unlocks it, and optionally an upgrade it needs first. The catalogue MUST contain at least these upgrades (values are tunable):

| Id | Name | Fits | Effect | Price | Work | Needs |
| --- | --- | --- | --- | --- | --- | --- |
| `upgrade.lift.extra-carriers` | Extra carriers | tow, fixed-grip, detachable, gondola | carrier spacing × 0.8, running cost × 1.1 | 15 % | 2 days | – |
| `upgrade.lift.stronger-drive` | Stronger drive | every lift | maximum line speed × 1.15, running cost × 1.1 | 20 % | 3 days | – |
| `upgrade.lift.heavy-duty-sheaves` | Heavy-duty sheaves | every lift | wear rate × 0.75 | 10 % | 1 day | – |
| `upgrade.lift.weather-covers` | Weather covers | detachable | covers fitted | 12 % | 2 days | – |
| `upgrade.lift.heated-seats` | Heated seats | detachable | comfort + 10 | 8 % | 2 days | Weather covers |

#### Scenario: Upgrades for a T-bar
- **WHEN** the upgrades that fit a T-bar are listed
- **THEN** they are Extra carriers, Stronger drive and Heavy-duty sheaves

#### Scenario: Upgrades for a cable car
- **WHEN** the upgrades that fit a Cable car 100 are listed
- **THEN** they are Stronger drive and Heavy-duty sheaves

#### Scenario: Upgrades for a detachable
- **WHEN** the upgrades that fit a Detachable Six are listed
- **THEN** all five upgrades are listed

### Requirement: Upgrade price

An upgrade's price SHALL be its share times the lift's line price: the lift type's station price times its stations plus its price per metre times its line length, as in `build-costs` "Lift price follows its length", without trees. The price MUST be rounded to whole Tl.

#### Scenario: Price follows the line
- **WHEN** the Stronger drive price is read for two T-bars of 400 m and 800 m
- **THEN** each price is 20 % of that T-bar's line price, so the longer lift's upgrade costs more

### Requirement: Upgrades section in the lift panel

The lift details panel SHALL show an **Upgrades** section with one row per upgrade that fits the lift. Each row MUST show the name, the effect text, the price and the work time in days, and exactly one state: **Fitted**; **Locked** with "Requires research: <node>" and an Open Research button when its node is not invented; **Needs <upgrade>** when its needed upgrade is not fitted; **Not enough money** when the balance is below the price; otherwise a **Buy** button. Rows MUST be readable and usable by click or tap alone, with controls of at least 44×44 px, and MUST update while the panel is open.

#### Scenario: Locked upgrade
- **GIVEN** `research.lifts.extra-carriers` is not invented
- **WHEN** the player opens a T-bar's panel
- **THEN** the Extra carriers row shows "Requires research: Extra carriers" and Open Research, and no Buy button

#### Scenario: Heated seats need covers
- **GIVEN** both detachable upgrade nodes are invented and a Detachable Quad has no covers
- **WHEN** its panel is open
- **THEN** the Heated seats row shows "Needs Weather covers" and the Weather covers row shows Buy

#### Scenario: Unlocked while the panel is open
- **WHEN** `research.operations.stronger-drive` is invented while a gondola's panel is open
- **THEN** the Stronger drive row changes from Locked to Buy without reopening the panel

### Requirement: Buying an upgrade

Choosing Buy SHALL ask for confirmation, showing the upgrade's name, price, and that the lift closes for its work time, with **Confirm** and **Cancel** buttons. Confirm MUST charge the price at once as a lift build expense and start the works for that upgrade, as `lift-works` describes. Cancel MUST change nothing. Buy MUST NOT be offered while the lift is broken down, closed for safety or already under works.

#### Scenario: Confirm a purchase
- **GIVEN** a running T-bar and enough money
- **WHEN** the player buys Heavy-duty sheaves and confirms
- **THEN** its price is taken from the balance and the lift starts upgrade works of 1 day

#### Scenario: Cancel a purchase
- **WHEN** the player buys an upgrade and chooses Cancel
- **THEN** the balance and the lift are unchanged

#### Scenario: Broken-down lift
- **WHEN** the panel of a broken-down lift is open
- **THEN** no upgrade row shows Buy, and the section says "Repair the lift first"

### Requirement: Upgrade effects on the lift

An upgrade SHALL take effect when its works finish, and from then on the lift is Fitted with it:

- **Extra carriers**: the lift's carrier spacing becomes 0.8 times its type's nominal spacing, so the number of carriers on the loop and its capacity grow by a quarter; the extra carriers MUST be shown on the line.
- **Stronger drive**: the lift's maximum line speed becomes 1.15 times its type's, rounded up to the next 0.1 m/s; the lift runs at the new maximum when it was at full speed, and speed settings keep their share of the range.
- **Heavy-duty sheaves**: the lift's wear rate is multiplied by 0.75, on top of the research wear multiplier.
- **Weather covers**: covers are fitted as `detachable-lift-operation` "Fitting and removing covers" describes, so comfort becomes 80 and the covers are shown on the chairs.
- **Heated seats**: the lift's comfort grows by 10, up to 100.

Running cost multipliers of fitted upgrades MUST multiply. The lift panel's capacity, maximum speed and comfort MUST show the upgraded values.

#### Scenario: Extra carriers on a T-bar
- **WHEN** Extra carriers finish on a T-bar with nominal spacing 20 m at 3.0 m/s
- **THEN** its spacing is 16 m, its capacity is 25 % higher than before, and the extra hangers are on the cable

#### Scenario: Stronger drive on a T-bar
- **WHEN** Stronger drive finishes on a T-bar
- **THEN** its maximum line speed is 3.5 m/s and its ride time at full speed is shorter

#### Scenario: Sheaves and research multiply
- **GIVEN** `research.operations.lift-maintenance` is invented
- **WHEN** a T-bar with Heavy-duty sheaves runs for 10 game hours from 100 %
- **THEN** its condition is 100 − 10 × 0.5 × 0.9 × 0.75 = 96.625 %

#### Scenario: Heated seats on a covered lift
- **WHEN** Heated seats finish on a Detachable Eight with covers
- **THEN** its comfort is 90

### Requirement: Fitted upgrades are saved

The fitted upgrades of every lift SHALL be saved by id and restored on load with their effects. A save without upgrade data MUST load with no upgrades fitted. A detachable that had covers before this change MUST load with Weather covers fitted.

#### Scenario: Round trip
- **GIVEN** a gondola with Extra carriers and Stronger drive
- **WHEN** the game is saved and loaded
- **THEN** both are Fitted, and its spacing and maximum speed are the upgraded values

#### Scenario: Older save
- **WHEN** a save without upgrade data is loaded
- **THEN** every lift has no upgrades fitted, except detachables that had covers, which have Weather covers fitted
