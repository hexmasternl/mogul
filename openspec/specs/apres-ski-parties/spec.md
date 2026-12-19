# apres-ski-parties Specification

## Purpose

TBD - created by archiving change game-play-food-drink-catalogue-expansion. Update Purpose after archive.

## Requirements

### Requirement: Party slopes and the valley connection

A slopeside venue's party slopes SHALL be the built slopes whose path edge lies within 30 m of its full footprint and that run to the valley (`food-and-drink-placement`). The venue is connected while it has at least one party slope. The party slopes and the connection MUST be updated whenever a slope or venue is added or removed.

#### Scenario: Slope deleted
- **GIVEN** a Mountain Party Alm with one party slope
- **WHEN** the player deletes that slope
- **THEN** the venue is no longer connected

#### Scenario: Connection restored
- **GIVEN** an unconnected Snow Lounge
- **WHEN** the player builds a slope beside it that ends in the valley
- **THEN** the Snow Lounge is connected and that slope is its party slope

### Requirement: Party from 16:00 to 19:00

A connected slopeside venue SHALL be a party bar from 16:00 to 19:00. Between 16:00 and 18:30, a skier coming down one of its party slopes SHALL have a chance (tunable) to stop and party there instead of skiing on, when the venue has a free seat and the skier's budget covers the spend per visit. A partygoer pays on arrival.

#### Scenario: Stopping for the party
- **GIVEN** a connected Mountain Party Alm beside a busy slope
- **WHEN** skiers come down that slope between 16:00 and 18:30
- **THEN** some of them stop at the venue, pay, and join the party

#### Scenario: Not before four
- **WHEN** a skier passes the venue at 15:30
- **THEN** they may stop only for a meal (lunch hours aside), not for the party

### Requirement: Partygoers are seen on the terrace

During the party, partygoers SHALL be drawn on the venue's terrace, up to its terrace places, at fixed seeded spots, each looping a dancing or drinking pose without gear. Partygoers beyond the terrace places are inside and are not drawn.

#### Scenario: Visible party
- **GIVEN** a connected Snow Lounge with 50 partygoers at 17:00
- **WHEN** the player looks at it from the default camera distance
- **THEN** figures are seen dancing and drinking on the terrace

### Requirement: Last ones down by 19:00

Each partygoer SHALL leave the party between 45 minutes after arriving and 19:00, and no earlier than 17:00. At 19:00 every partygoer left MUST leave. A leaving partygoer puts their skis or board on at a party slope and skis down slopes to the valley end zone nearest their accommodation or parking lot, then walks home or to their car as usual. A day visitor leaves the resort after coming down.

#### Scenario: Empty at seven
- **WHEN** the clock passes 19:00 at a busy Party Alm
- **THEN** every partygoer has left the venue and is skiing down or already in the valley

#### Scenario: Day visitor partygoer
- **GIVEN** a day visitor group partying at a Snow Lounge
- **WHEN** they leave at 18:15
- **THEN** they ski down to the valley, walk to their car, and the car drives off

### Requirement: No party without the valley connection

A slopeside venue that is not connected SHALL keep its daytime restaurant hours but MUST NOT open its party, and its status MUST read "Party closed: no slope to the valley" during the party hours. Partygoers who were already there when the connection broke finish their visit and leave as usual. If no slope route to the valley is left, they walk down to the nearest valley point.

#### Scenario: Unconnected venue at five
- **GIVEN** a Snow Lounge whose only party slope was deleted at noon
- **WHEN** the clock reaches 17:00
- **THEN** no skier stops for a party there, and its panel status reads "Party closed: no slope to the valley"

### Requirement: DJ and disco lights during the party

During the party hours of a connected slopeside venue, an animated DJ figure SHALL play at its DJ stage or booth, and disco lights on the terrace MUST change colour in a loop. Both MUST be visible at every level of detail: the detailed and simplified levels show the DJ and the lights, and the distant level shows a simplified coloured glow. Outside the party hours, and while the venue is not connected, the DJ and the lights MUST be off. The show MUST NOT use real-time lights or add work per venue per frame on the CPU.

#### Scenario: Show at five
- **WHEN** a connected Party Alm is viewed at 17:00
- **THEN** the DJ is animated and the terrace lights change colour

#### Scenario: Show from afar
- **WHEN** the camera is far enough that the venue is drawn at its distant level during the party
- **THEN** a coloured glow is seen at the venue

#### Scenario: Off at noon
- **WHEN** the same venue is viewed at 12:00
- **THEN** no DJ is shown and the lights are off

### Requirement: Parties are deterministic and saved

Who stops, when they leave and where they stand on the terrace SHALL depend only on the save and the simulated time. Partygoers, their leaving times and the venue's connection MUST be saved and loaded.

#### Scenario: Saved mid-party
- **WHEN** a game is saved at 17:30 with 30 partygoers at a venue and then loaded
- **THEN** the same 30 partygoers are at the venue and leave at the same times

### Requirement: Party show on the detailed terrace

The party show SHALL sit on the slopeside venue's detailed terrace: the DJ MUST stand at the DJ stage (Mountain Party Alm) or booth (Snow Lounge), the disco lamps MUST hang from the lighting truss or stand on the terrace's light fittings, and partygoers MUST stand in the open dance area and at the standing tables, never inside furniture, the stage or the building. The terrace string lights MUST glow during the party hours.

#### Scenario: Lamps on the truss
- **WHEN** a connected Mountain Party Alm is viewed at close range at 17:00
- **THEN** the colour-changing lamps hang from the lighting truss over the stage and the DJ stands behind the decks on the stage

#### Scenario: Partygoers clear of furniture
- **GIVEN** a connected Snow Lounge with its terrace places full at 17:30
- **WHEN** the terrace is viewed at close range
- **THEN** every drawn partygoer stands on the deck in the dance area or at a standing table, and none overlaps a table, bench, the DJ booth or a wall

#### Scenario: String lights during the party
- **WHEN** a connected slopeside venue is viewed at 16:30, before sunset
- **THEN** its terrace string lights glow while the party runs
