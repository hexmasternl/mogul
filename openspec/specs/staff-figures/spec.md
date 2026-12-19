# staff-figures Specification

## Purpose

TBD - created by archiving change game-art-detail-staff-uniforms. Update Purpose after archive.

## Requirements

### Requirement: Staff share the visitor figure

Ski instructors, workers (mechanics and other workers) and medical staff SHALL be drawn with the visitor figure, rig and animation clips, with a male and a female figure for each kind of staff. Instructors MUST have a skier variant holding skis and poles and a snowboarder variant holding a board; medical staff MUST carry skis and poles; workers carry no gear.

#### Scenario: Staff characters listed
- **WHEN** the staff characters are listed
- **THEN** there are male and female instructors, workers and medics, all on the visitor rig, and the instructors come with skis or a board

#### Scenario: Existing clips
- **WHEN** an instructor leads a lesson group down a slope
- **THEN** the instructor plays the visitor skiing or boarding clip with the gear on the feet and no body part or gear passes through another

### Requirement: Instructor uniform colours and marks

An instructor figure SHALL wear a bright orange (`instructor-orange`) two-piece suit, jacket and trousers the same colour, with a white (`snow`) stripe all round the waist and a white panel across the upper back, a white helmet with goggles, black mittens and white skis or board.

#### Scenario: Instructor from the back
- **WHEN** an instructor is seen from behind at the closest zoom
- **THEN** the orange suit shows the white waist stripe and the white panel across the upper back, under a white helmet

### Requirement: Worker uniform colours and marks

A worker figure SHALL wear a bright red (`signal-red`) one-piece work suit with silver reflective bands round the chest, both upper arms and both shins, a black belt with a tool pouch on the right hip, a black collar, a black beanie, sunglasses, black mittens and grey boots.

#### Scenario: Worker at the station
- **WHEN** a mechanic works at a top station at the closest zoom
- **THEN** the figure wears the red one-piece suit with silver bands on chest, arms and shins, the black belt and the black beanie

### Requirement: Medic uniform colours and marks

A medic figure SHALL wear a white (`snow`) two-piece ski suit without the coloured shoulder yoke, with a large red (`signal-red`) cross on the back of the jacket, a red helmet with goggles, red mittens and red skis.

#### Scenario: Medic from the back
- **WHEN** the medic figure is seen from behind
- **THEN** the white jacket shows a large red cross, and the helmet, mittens and skis are red

### Requirement: Only skin, hair and height vary

Two staff members of the same kind SHALL differ only in sex, skin tone, hair colour and height, taken from the visitor tables (6 skin tones, 6 hair colours, height 0.94 to 1.06). The uniform colours MUST NOT vary. A staff member's look MUST be derived from their identity, so it is the same after saving and loading.

#### Scenario: Two mechanics
- **WHEN** two mechanics are shown side by side
- **THEN** their suits, bands, belts and beanies have the same colours, and only their skin, hair, height or sex may differ

#### Scenario: Same look after loading
- **WHEN** a game with instructors is saved and loaded
- **THEN** every instructor has the same skin, hair and height as before

### Requirement: Staff stand out from visitors

From the default game camera, an instructor, a worker and a medic SHALL each be told apart from one another and from visitors in random looks. The suit colour MUST survive every level of detail: the distant levels keep the orange, red or white suit, and the medic keeps the red helmet.

#### Scenario: Staff in a crowd
- **WHEN** an instructor, a worker and a medic stand among 36 visitors in random looks at the default camera distance
- **THEN** a player can point out each of the three staff members and say which kind they are

#### Scenario: Far away
- **WHEN** an instructor is drawn at its lowest level of detail
- **THEN** it is still orange

### Requirement: Staff budgets and levels of detail

Every staff figure with its gear SHALL stay within the visitor budgets: 3,000 triangles at LOD0, 900 at LOD1 and 250 at LOD2, with a card beyond. LOD0 and LOD1 MUST keep the uniform marks (stripe, back panel, bands, belt, cross).

#### Scenario: Budget
- **WHEN** the triangles of each staff figure with its gear are counted per level of detail
- **THEN** LOD0 has at most 3,000, LOD1 at most 900 and LOD2 at most 250

#### Scenario: Marks at normal play
- **WHEN** a worker is drawn at LOD1
- **THEN** the silver bands on chest, arms and shins are still shown

### Requirement: No new materials for staff

Staff figures SHALL share the visitor material and set their colours per instance, so drawing staff adds no material or texture.

#### Scenario: Staff drawn
- **WHEN** a ski school with 10 instructors and a garage with 4 working mechanics are in view
- **THEN** the number of materials in use is the same as without them

### Requirement: Staff at night

Staff figures SHALL NOT light up at night. The worker's reflective bands MUST stay silver, without glow.

#### Scenario: Mechanic at night
- **WHEN** a mechanic works at a top station at 21:00
- **THEN** no part of the figure glows and the bands look silver under the night lighting

### Requirement: Medic figure ready for rescue

The medic figure SHALL be available to the game and shown in the model gallery. This capability MUST NOT place medics in the world; placing them is up to the ski patrol and rescue features.

#### Scenario: Gallery
- **WHEN** the model gallery lists the staff figures
- **THEN** the male and female medic figures are listed next to the instructors and workers
