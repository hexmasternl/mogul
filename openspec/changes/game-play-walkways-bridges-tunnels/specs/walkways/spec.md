## ADDED Requirements

### Requirement: Walkway card in the Services picker

The Services picker SHALL show a Walkway card. Choosing it MUST start the walkway tool; Cancel in the tool MUST end it and leave no walkway behind.

#### Scenario: Start the tool
- **WHEN** the player opens the Services picker and chooses Walkway
- **THEN** the walkway tool starts with an empty preview

### Requirement: Drawing a walkway point by point

The walkway tool SHALL add a point at each click or tap on the terrain and draw a 3 m wide preview through the points, with each segment marked valid or invalid with a text reason. The first point MAY lie anywhere valid; a point within 5 m of a built walkway MUST snap onto it. An **Undo last point** button MUST remove the last point and be disabled when there are none. Adding points MUST NOT require dragging.

#### Scenario: Three points
- **WHEN** the player taps three valid points on the valley floor
- **THEN** the preview shows a 3 m wide walkway through the three points with two valid segments

#### Scenario: Snap to a walkway
- **WHEN** the player taps 3 m from a built walkway
- **THEN** the point lies on that walkway and the new walkway joins it there

#### Scenario: Undo
- **GIVEN** a preview with three points
- **WHEN** the player chooses Undo last point
- **THEN** the preview has two points

### Requirement: Walkway placement rules

Every walkway segment SHALL lie inside the play area and be no steeper than 12° along its length. It MUST NOT pass through a building, a parking lot, a bus stop, a lift station, a lift tower or a tow lift's track. Walkways MAY cross and join roads and other walkways at grade. Where a segment crosses a built slope, the crossing rules of the `slope-crossings` capability MUST apply.

#### Scenario: Too steep
- **WHEN** the player adds a point that makes a segment steeper than 12° along its length
- **THEN** that segment is invalid with the reason "Too steep for a walkway" and Confirm is disabled

#### Scenario: Building in the way
- **WHEN** a segment crosses a hotel
- **THEN** that segment is invalid with the reason "A building is in the way" and Confirm is disabled

#### Scenario: Crossing a road
- **WHEN** a segment crosses a built road
- **THEN** the segment stays valid and the walkway joins the road at the crossing

### Requirement: Walkway ends connect

A walkway point within 10 m of the entrance of a building, a parking lot or a lift base station SHALL connect the walkway to it, and a walkway point inside a slope zone MUST connect it to that zone. The preview MUST mark each connection with an icon and the name of what it connects to.

#### Scenario: Hotel to lift
- **WHEN** the player draws a walkway from 6 m in front of a hotel's entrance to 4 m from a T-bar's base station entrance and confirms
- **THEN** the walkway connects the hotel and the T-bar and the preview showed both connections before Confirm

#### Scenario: To a slope zone
- **WHEN** a walkway ends inside a slope's end zone
- **THEN** the walkway connects to that end zone

### Requirement: Confirm and Cancel

The walkway tool SHALL show Confirm and Cancel buttons of at least 44 × 44 reference pixels. Confirm MUST be enabled only when the preview has at least two points, every segment and every crossing is valid, and the balance can pay the price; it builds the walkway and its crossings. Cancel MUST discard the preview. Keyboard shortcuts MAY exist but every action MUST be reachable through the on-screen buttons.

#### Scenario: Confirm
- **GIVEN** a valid preview of 120 m with no crossings and a balance that can pay it
- **WHEN** the player confirms
- **THEN** a 120 m walkway is built and its price is taken from the balance

#### Scenario: Cancel
- **WHEN** the player cancels a preview
- **THEN** no walkway is built and the balance is unchanged

### Requirement: Walkway costs

A walkway SHALL cost its length in whole metres times the walkway price per metre from the price list, plus the price of its crossings, quoted in the step bar before Confirm and charged on Confirm, following the build-costs rules for builds the balance cannot pay. Every built walkway MUST have a running cost per metre per game hour from the price list, booked as snow clearing and lighting.

#### Scenario: Price quoted
- **WHEN** the preview is 200 m long with no crossings at Tl 80 per metre
- **THEN** the step bar shows Tl 16,000

#### Scenario: Not enough money
- **GIVEN** a balance below the quoted price of a valid preview
- **WHEN** the player tries to confirm
- **THEN** no walkway is built and the tool says the money is short

### Requirement: Walkways look like cleared, lit paths

Built walkways SHALL be shown as a 3 m wide cleared, packed surface following the ground, in the design system's palette, with a lamp post about every 25 m along their length. The lamps MUST be lit from sunset to sunrise as the daylight cycle gives them, and unlit in daylight.

#### Scenario: Evening
- **GIVEN** a built 100 m walkway
- **WHEN** the game clock passes sunset
- **THEN** its lamp posts (about four) light up and stay lit until sunrise

### Requirement: Walkway details

A click or a tap on a built walkway, with no build tool active, SHALL select it and open the details panel with its name, length, build date, running cost per game hour, what it connects to and the number of visitors walking on it now. The panel MUST follow the structure-details touch rules.

#### Scenario: Inspect a walkway
- **WHEN** the player taps a walkway that joins a hotel and the Dorfbahn
- **THEN** the panel shows its length, build date, running cost, "Connects: Hotel Alpenrose, Dorfbahn" and the visitors on it

### Requirement: Walkways are saved

Saving SHALL store every walkway (points, joins and connections), and loading MUST restore them with their connections and their look. Saves from before this change MUST load with no walkways and an unchanged balance.

#### Scenario: Round trip
- **WHEN** the player builds two joined walkways, saves and loads
- **THEN** both walkways, their join and their connections are back

#### Scenario: Older save
- **WHEN** a save from before this change is loaded
- **THEN** the resort has no walkways and visitors walk as before
