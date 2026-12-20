# shuttle-bus Specification

## Purpose

The ski shuttle bus: bus stops beside roads, shuttle lines the player draws stop by stop, the buses that run them, and the visitors who ride them between their accommodation or parking lot and the lifts.

## Requirements

### Requirement: Bus stop placement

The Services picker SHALL show a Bus stop card. Choosing it MUST start a preview of a 12 × 4 m stop with a shelter that snaps beside the nearest road, moved by mouse, touch and keyboard, with validity feedback and Confirm and Cancel buttons of at least 44 × 44 reference pixels. A stop MUST NOT overlap a building, lift station or slope.

#### Scenario: Place by touch
- **WHEN** the player taps Build, Services, Bus stop, drags the preview next to a road and taps Confirm
- **THEN** a bus stop is built beside that road and its price is taken from the balance

#### Scenario: No road nearby
- **WHEN** the preview is more than 10 m from any road
- **THEN** the preview shows as invalid with the reason "Must stand by a road" and Confirm is disabled

### Requirement: Drawing a shuttle line

The Services picker SHALL show a Shuttle line card. The player MUST pick built stops in order by click or tap; the chosen stops are listed in a panel with Undo last stop, Confirm and Cancel. Confirm MUST need at least two stops that are joined by roads.

#### Scenario: Two-stop line
- **GIVEN** two bus stops joined by roads
- **WHEN** the player chooses Shuttle line, taps both stops and confirms
- **THEN** a line serving both stops is created with one bus and the bus price is taken from the balance

#### Scenario: Stops not joined
- **WHEN** the player picks a stop that no road joins to the previous stop
- **THEN** the stop is not added and the panel says "No road between these stops"

### Requirement: Line route

A line's bus SHALL drive from each stop to the next along the shortest road route, and from the last stop back to the first, as a loop.

#### Scenario: Loop
- **GIVEN** a line with stops A, B and C
- **WHEN** its bus leaves C
- **THEN** it drives back to A along the shortest road route

### Requirement: Buses run the line

Buses SHALL run from 07:30 to 18:30 game time at up to 30 km/h, stop 30 s at every stop, and carry up to 40 visitors. A line MUST have 1 to 4 buses, spaced evenly along the loop. Outside service hours buses wait at the line's first stop.

#### Scenario: Service hours
- **WHEN** the clock passes 18:30
- **THEN** each bus finishes at its next stop, lets its passengers off, and then waits at the first stop until 07:30

#### Scenario: Full bus
- **GIVEN** a bus with 40 passengers
- **WHEN** it stops where visitors wait
- **THEN** nobody boards and the waiting visitors wait for the next bus

### Requirement: Visitors ride the bus between home and the lifts

A visitor going from home (accommodation or parking lot) to the first lift, or from the end of the day back home, SHALL take the bus when walking to a stop, the expected wait, the ride and the walk from the last stop together take less time than walking. Stops count only within 150 m of the start or the destination.

#### Scenario: Quicker by bus
- **GIVEN** a hotel 40 m from a stop, a lift base 900 m away on foot and 60 m from another stop on the same line
- **WHEN** a guest of that hotel goes out in the morning
- **THEN** the guest walks to the stop, rides the bus and walks from the other stop to the lift

#### Scenario: Quicker on foot
- **GIVEN** a hotel 100 m from a lift base
- **WHEN** a guest of that hotel goes out
- **THEN** the guest walks to the lift

### Requirement: The bus reaches lifts beyond the walking radius

A home that is too far from every lift to walk there SHALL be connected to a lift when a line has a stop within 150 m of that home and a stop within 150 m of that lift's base.

#### Scenario: Far-away apartment
- **GIVEN** an apartment outside the valley that no lift is within walking reach of
- **WHEN** a shuttle line with stops near the apartment and near a lift base is created
- **THEN** that lift is reachable for guests of that apartment by riding the bus

### Requirement: Waiting and riding visitors are drawn

Visitors waiting at a stop SHALL be drawn at the stop, and riding visitors MUST be hidden inside the bus and appear at the stop where they get off.

#### Scenario: Getting off
- **WHEN** a bus with riders for a stop arrives there
- **THEN** those riders appear at the stop and walk on

### Requirement: Shuttle costs

A bus stop SHALL cost its build price and each bus its purchase price from the price list, quoted before Confirm and charged on Confirm, and MUST NOT be bought when the balance cannot pay it. Every bus stop and every bus MUST have a running cost per game hour.

#### Scenario: Adding a bus
- **WHEN** the player adds a second bus to a line and confirms
- **THEN** the bus price is taken from the balance and the line's running cost doubles

### Requirement: Bus stop and line details

Selecting a bus stop SHALL open a details panel with the lines that serve it and the visitors waiting. Selecting a bus MUST open its line's panel with the stops, the number of buses with Add bus and Remove bus (1 to 4), passengers carried today, and Delete line, which asks for confirmation. Removing a bus or deleting a line MUST refund nothing.

#### Scenario: Remove a bus
- **GIVEN** a line with two buses
- **WHEN** the player taps Remove bus
- **THEN** the line has one bus and its running cost halves

#### Scenario: Delete line
- **WHEN** the player taps Delete line and confirms
- **THEN** the line and its buses are removed, its riders get off at the next stop, and the stops stay

### Requirement: Shuttle state is saved

Bus stops, lines, buses with their positions and riders, and the passengers carried today SHALL be saved with the game and restored on load.

#### Scenario: Round trip
- **WHEN** the player saves while a bus carries visitors between stops and loads the save
- **THEN** the bus is at the same point of its route with the same riders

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

### Requirement: Shuttle bus model

Every shuttle bus SHALL be drawn as a 12 m by 2.5 m coach-shaped bus in the resort's alpine blue (`brand`) with a white band along its sides and a light-grey roof, showing at its detailed level at least: a large windscreen, a row of side windows, a front and a middle door with visible seams, a destination board, wheel arches and a ski box at the back. Buses MUST stand on the road, face their direction of travel and stay as easy to select as before.

#### Scenario: Recognisable bus
- **WHEN** a bus stands at a stop and is viewed from the game camera at 40 m
- **THEN** its windscreen, side windows, door seams, destination board, ski box and wheel arches are visible, and it reads as a bus, not a car or a groomer

#### Scenario: Select by tap
- **WHEN** the player taps a bus on its line
- **THEN** its line's details panel opens

### Requirement: Bus levels of detail and budget

The shuttle bus SHALL have a detailed level within 4,000 triangles, a simplified level within 1,200 that keeps the body shape, the window band and the wheels, and a distant level within 150, chosen by distance to the camera, and MUST be drawn with the one shared detail material.

#### Scenario: Budget check
- **WHEN** the detailed bus is measured
- **THEN** it has no more than 4,000 triangles, and its simplified level no more than 1,200

#### Scenario: Level by distance
- **WHEN** the camera moves away from a bus until it is a few pixels long
- **THEN** the bus is drawn with its distant level

### Requirement: Bus lights in service

A bus SHALL show lit head lights, tail lights and destination board during service hours while the night lights are on, also while it stands at a stop. A bus waiting at the first stop outside service hours MUST show no lit lights, and no bus MUST show lit lights while the night lights are off. Bus lights MUST NOT add real-time lights.

#### Scenario: Evening service
- **WHEN** a bus runs its line at 17:45 in December after the night lights have come on
- **THEN** its head and tail lights and destination board are lit

#### Scenario: After service
- **WHEN** a bus waits at its first stop at 21:00
- **THEN** none of its lights are lit
