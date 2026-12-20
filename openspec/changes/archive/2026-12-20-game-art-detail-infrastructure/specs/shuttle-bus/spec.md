## ADDED Requirements

### Requirement: Bus stops look like bus stops

A built bus stop SHALL be shown at the look-and-feel level (`docs/look-and-feel.md` §7.13, §7.14):

- **Platform:** a kerbed `concrete` platform of the stop's size, meeting the ground with a short skirt and a darker contact strip.
- **Shelter:** a shelter on the side away from the road, in one of two designs:
  - timber: a timber frame, a plank back wall and a shingle roof;
  - glass: a steel frame, glass panes and a flat roof.
- **Inside:** a bench in the shelter.
- **Signs:** a sign post at the road end with a plate showing the numbers of the shuttle lines that serve the stop (the line's id, as in "Shuttle line <id>"; up to three, lowest first), and a timetable board on a side wall of the shelter. A stop on no line shows a blank plate.

The design MUST be chosen from the stop's id, so the same stop always shows the same design and roughly half the stops show each design. With Heavy snow the shelter roof MUST carry a rounded snow cap with a lip, and the sign top a snow roll. The shelter's ceiling light MUST glow warm white at night with a light pool on the platform, on all night like a parking lot lamp, and MUST be dark in build previews. The stop MUST use only the shared materials and be drawn instanced. Waiting visitors MUST still be drawn at the stop.

#### Scenario: Built stop
- **WHEN** a bus stop is built beside a road
- **THEN** it shows a kerbed platform, a timber or glass shelter with a bench on the side away from the road, a line sign post at the road end and a timetable board

#### Scenario: Same design after load
- **WHEN** a game with six bus stops is saved and loaded
- **THEN** each stop shows the same shelter design as before

#### Scenario: Line number
- **GIVEN** a stop served by shuttle line 2
- **WHEN** the player looks at the stop's sign post
- **THEN** the plate shows "2"

#### Scenario: Stop at night
- **WHEN** a bus stop is viewed at 22:00
- **THEN** its shelter light glows and casts a soft warm pool on the platform

#### Scenario: Shared materials
- **WHEN** the materials used to draw bus stops are listed
- **THEN** they are the shared detail materials only
