## ADDED Requirements

### Requirement: Car types told apart by shape

The Hatchback and Estate (the small types) and the Van (the large type) SHALL each be recognisable by shape alone at the default game camera distance: a short bonnet and steep tail for the Hatchback, a long roof to an upright tailgate for the Estate, and a tall one-box body for the Van. The models MUST look like everyday cars without any real brand, badge or lettering.

#### Scenario: Told apart by shape
- **WHEN** a Hatchback, an Estate and a Van in the same colour stand side by side and are viewed from the default game camera
- **THEN** each can be named from its silhouette alone

### Requirement: Detailed car models

Every car model SHALL show at its detailed level at least: a bonnet, wheel arches, a windscreen and side windows in dark, slightly reflective glass, head and tail lights, front and rear bumpers, door mirrors and four separate wheels with tyres and rims, with bevelled body edges. Every model MUST keep its type's length, width and roof height and stand on the ground at the centre of its footprint, facing its direction of travel.

#### Scenario: Parts up close
- **WHEN** a parked Estate is viewed from the game camera at 40 m
- **THEN** its bonnet, windscreen, side windows, mirrors, bumpers, lights and four wheels with rims are visible

#### Scenario: Same size as before
- **WHEN** the Van model is measured
- **THEN** it is 5.4 m long, 2.0 m wide and 2.4 m high, with its origin on the ground at the centre of its footprint

### Requirement: Car levels of detail and budgets

Every car model SHALL have a detailed level, a simplified level that keeps the body shape, the window band and the wheels, and a distant level, chosen per car by its distance to the camera. The detailed level MUST stay within 2,500 triangles including a roof load, the simplified level within 750 and the distant level within 120.

#### Scenario: Budget check
- **WHEN** the detailed Van with a roof box is measured
- **THEN** it has no more than 2,500 triangles, and its simplified level no more than 750

#### Scenario: Level by distance
- **WHEN** the camera moves away from a parked car until it is a few pixels long
- **THEN** the car is drawn with its distant level

### Requirement: Paint from the car palette

The body of every car SHALL be painted in the car's palette colour, while its glass, tyres, bumpers, lights and trim keep their own colours. All cars, whatever their colour or model, MUST be drawn with the one shared detail material and by instancing, with no material per colour and no unique texture.

#### Scenario: Paint and trim
- **WHEN** a red Hatchback is viewed up close
- **THEN** its body is `car-red`, its windows are dark and its tyres black

#### Scenario: One material
- **WHEN** cars in all eight palette colours and all three models are on screen
- **THEN** every car body is drawn with the same shared detail material

### Requirement: Roof loads

Some cars SHALL carry a roof box or a ski rack with skis, and none MUST carry both. A Van MAY carry a roof box but MUST NOT carry a ski rack. A car's roof load MUST follow from the car itself, so the same car shows the same roof load from arrival to departure and after a save is loaded, without being saved.

#### Scenario: Some cars loaded
- **WHEN** 100 cars have spawned on a season day
- **THEN** some carry a roof box, some carry a ski rack, and most carry neither

#### Scenario: Same load after loading
- **GIVEN** a parked Estate with a ski rack
- **WHEN** the player saves and loads the game
- **THEN** the same car still shows a ski rack

### Requirement: Car lights at night

A car SHALL show lit head lights in warm white at its front and lit tail lights in red at its back while it drives in, out or through and the night lights are on. A parked car MUST show no lit lights, and no car MUST show lit lights while the night lights are off. Car lights MUST NOT add real-time lights.

#### Scenario: Driving at night
- **WHEN** a car drives out of its lot at 18:30 in December after the night lights have come on
- **THEN** its head and tail lights are lit

#### Scenario: Parked at night
- **WHEN** a car stands in its bay at 21:00
- **THEN** none of its lights are lit

#### Scenario: Day
- **WHEN** a car drives in at 09:00
- **THEN** none of its lights are lit

### Requirement: Car and bus frame budget with full car parks

A scene with about 1,000 parked and driving cars and a shuttle line with 4 buses in view SHALL draw its cars and buses within 1.0 ms CPU and 1.0 ms GPU on the Medium quality tier, by day and at night, from the game camera at 150 m and at 350 m. The measured times, draw calls, batches and triangles MUST be recorded with the test results.

#### Scenario: Full car parks at night
- **GIVEN** four full Large parking lots of 240 bays, 40 cars on the road and a line with 4 buses
- **WHEN** the scene is drawn at 21:00 from the game camera at 150 m on the Medium tier
- **THEN** the cars and buses take no more than 1.0 ms CPU and 1.0 ms GPU, and the numbers are written to the test results
