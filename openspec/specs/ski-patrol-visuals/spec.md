# ski-patrol-visuals Specification

## Purpose

TBD - created by archiving change game-play-ski-patrol-rescue. Update Purpose after archive.

## Requirements

### Requirement: Parked sled snowmobiles

Each employed patroller's snowmobile with rescue sled SHALL be shown in their parking spot on their rescue station's forecourt while the patroller is idle there, using the snowmobile with rescue sled model. A parking spot without a patroller MUST show the station's included vehicle for that spot, as before this change.

#### Scenario: One patroller hired
- **GIVEN** a rescue station with one patroller, idle
- **WHEN** the station is drawn
- **THEN** one parking spot shows the patroller's snowmobile with rescue sled and the other shows the station's included vehicle for that spot

### Requirement: Riding

While a patroller rides, a patroller figure seated on their snowmobile with rescue sled SHALL move along the simulated route, sitting on the terrain surface and facing the direction of travel. The figure's position MUST be interpolated between simulation steps so it moves smoothly at any frame rate.

#### Scenario: Smooth ride
- **WHEN** a patroller rides to an injured visitor at the fastest game speed
- **THEN** the snowmobile moves along the route without jumps, on the terrain surface, facing where it goes

### Requirement: Treating and carrying the patient

At the injured visitor the patroller figure SHALL get off, kneel beside the visitor while treating them, and get back on. The snowmobile MUST stay beside the visitor meanwhile. From loading until the hand-over, the patient MUST be shown lying on the sled behind the snowmobile.

#### Scenario: Patient on the sled
- **WHEN** a patroller rides to the medical centre with a patient
- **THEN** the patient is drawn lying on the sled and moves with it

### Requirement: Injured visitor in the snow

A visitor with a moderate injury who is waiting for rescue or being treated on the spot SHALL be drawn lying in the snow at the injury point, with their skis or board beside them. A visitor with a minor injury MUST be drawn skiing or boarding at half speed until the end of the slope, then walking with their skis or board.

#### Scenario: Waiting for rescue
- **WHEN** a visitor gets a moderate injury
- **THEN** they are drawn lying in the snow where they fell until the patroller loads them

### Requirement: Recognisable as ski patrol

The patroller figure SHALL wear the medical uniform (a white ski suit with a large red cross on the back of the jacket, red helmet with goggles, red mittens) that tells it apart from visitors and from mechanics at the default camera distance. The figure MUST NOT be hidden when the camera is near enough to see visitors.

#### Scenario: Telling staff apart
- **GIVEN** a mechanic and a patroller riding near each other
- **WHEN** the camera is at its default distance
- **THEN** the two figures have clearly different colours, and both differ from visitors
