## MODIFIED Requirements

### Requirement: Looks like a parking lot

A built parking lot SHALL be shown as a paved area of its size with marked parking bays and an entrance sign, in the design system's palette, with a parked car in one bay for every day visitor group parked there. The surface MUST lie at least 0.5 m above the ground everywhere under it, with a kerb along its edge down to the ground, so no terrain shows through it on any ground the lot may stand on. An entry road, drawn like a road, MUST lead 8 m out of the middle of the lot's front edge, with a ramp from the ground at the road up to the surface. Cars MUST drive in and out over the ramp and stand at surface height. The kerb and ramp MUST carry snow like the ground around them.

At the look-and-feel level (`docs/look-and-feel.md` §7.13, §7.14):

- **Surface:** the surface MUST show the shared `asphalt` surface detail. Snow lies on it as packed snow: the asphalt shows through along the driving lanes, and the painted bay lines stay readable at every snow amount.
- **Kerb:** the kerb MUST show a `concrete` face with a darker contact strip where it meets the ground.
- **Lamp posts:** the lot MUST have lamp posts along its edges, at least two and about one per 30 m of edge, each with a mast, an arm and a lamp head.
- **Pay machine:** a pay machine MUST stand beside the entrance.
- **Entrance sign:** the sign MUST be a board with a blue "P" on two posts.
- **Placement of furniture:** lamp posts, the pay machine and the sign MUST stand on the lot's kerb or surface edge, never in a bay or on the entry road or ramp.
- **Materials:** lamp posts, the pay machine and the sign MUST use only the shared materials, be drawn instanced, and never catch a click or tap.

#### Scenario: Built lot
- **WHEN** a parking lot is built
- **THEN** a raised, kerbed area of its size with marked bays, an entrance sign, an entry road and a ramp is shown at the placed spot

#### Scenario: No terrain through the surface
- **GIVEN** a 100 × 60 m Large parking lot built on uneven ground of up to 5°
- **WHEN** the surface is checked against the ground at every 1 m
- **THEN** the surface is at least 0.5 m above the ground at every point

#### Scenario: Over the ramp
- **WHEN** a car drives from the road to its bay
- **THEN** it drives along the entry road, up the ramp and stands in its bay at surface height

#### Scenario: Cars in the bays
- **GIVEN** a lot where 12 day visitor groups have parked
- **WHEN** the player looks at the lot
- **THEN** 12 cars stand in its bays

#### Scenario: Lot furniture
- **GIVEN** a 100 × 60 m Large parking lot
- **WHEN** it is built
- **THEN** at least 10 lamp posts stand along its edges, a pay machine stands beside the entrance and an entrance sign with a blue "P" stands by the entry road, and none of them stands in a bay

#### Scenario: Bay lines under snow
- **WHEN** 20 cm of new snow have fallen on a lot
- **THEN** the lot shows packed snow, asphalt shows along its driving lanes, and its bay lines are still readable from the default camera

#### Scenario: Tap through a lamp post
- **WHEN** the player taps a lamp post of a lot
- **THEN** the lot is selected as if the lamp post were not there

## ADDED Requirements

### Requirement: Parking lot lamps at night

The lamp heads of a parking lot SHALL glow warm white at night and MUST cast a soft light pool on the lot surface beneath them. They work like the entrance lights of accommodation (`building-night-lights`, `docs/look-and-feel.md` §6.1): each lamp comes on with the dusk switch at its own moment from its own seed and stays on all night until the morning switch-off. The pool lights nothing else. There MUST be no real-time light and no draw call per lamp, and build previews MUST show the lamps dark.

#### Scenario: Lot at night
- **WHEN** a lot is viewed at 22:00
- **THEN** its lamp heads glow and each casts a soft warm pool on the surface below it

#### Scenario: Lot at noon
- **WHEN** a lot is viewed at 12:00
- **THEN** no lamp glows and no light pool shows

#### Scenario: Preview at night
- **WHEN** the player places a parking lot at 22:00
- **THEN** the preview shows its lamps dark
