# parking-lots Specification

## Purpose

A buildable parking lot in the valley where day visitors arrive and leave, whose capacity limits how many day visitors can come.

## Requirements

### Requirement: Parking lot in the Services build row

The Services build row SHALL offer a **Parking lot** next to the service buildings. Choosing it MUST start the same placement flow as the service buildings: a preview on the terrain, move and rotate by mouse, touch and keyboard, validity feedback, trees to be removed marked, and explicit Confirm and Cancel buttons of at least 44 × 44 reference pixels. The preview MUST also show resize handles at its corners, of at least 44 × 44 reference pixels, that are dragged by mouse or touch.

#### Scenario: Place by touch
- **WHEN** the player taps Build, Services, Parking lot, drags the preview to a flat valley spot and taps Confirm
- **THEN** a parking lot is built there

#### Scenario: Resize by touch
- **GIVEN** a parking lot preview of 40 × 25 m
- **WHEN** the player drags a corner handle outward by 20 m along the long side
- **THEN** the preview becomes 60 × 25 m and shows its new number of spaces and price

#### Scenario: Cancel
- **WHEN** the player cancels the parking lot preview
- **THEN** nothing is built and no tree is removed

### Requirement: Footprint, placement and capacity

A parking lot SHALL be sized by the player: each side 20 to 100 m in 5 m steps, starting at 40 × 25 m. It MUST hold 0.06 car spaces per m² of area (one per 16⅔ m²), rounded down, and take up to 2.5 day visitors a day per space, rounded down. It MUST stand fully inside the valley region on ground no steeper than 5°, and MUST NOT overlap another building, lift station, slope, road or bus stop.

#### Scenario: Default size
- **WHEN** the player places a parking lot without resizing it
- **THEN** it is 40 × 25 m with 60 spaces and takes up to 150 day visitors a day

#### Scenario: Size limits
- **WHEN** the player drags a corner handle beyond 100 m or below 20 m on a side
- **THEN** that side stops at 100 m or 20 m

#### Scenario: Too steep
- **WHEN** the player moves the preview onto ground steeper than 5°
- **THEN** the preview shows as invalid with the reason "Too steep" and Confirm is disabled

### Requirement: Looks like a parking lot

A built parking lot SHALL be shown as a flat cleared area of its size that follows the ground, with marked parking bays and an entrance sign, in the design system's palette, and with a parked car in one bay for every day visitor group parked there. It MUST carry snow like the ground around it.

#### Scenario: Built lot
- **WHEN** a parking lot is built
- **THEN** a flat area of its size with marked bays and an entrance sign is shown at the placed spot

#### Scenario: Cars in the bays
- **GIVEN** a lot where 12 day visitor groups have parked
- **WHEN** the player looks at the lot
- **THEN** 12 cars stand in its bays

### Requirement: Parking lot costs

Building a parking lot SHALL cost its price per space from the price list times its spaces, quoted before Confirm, and a built lot MUST have a running cost per space per game hour, booked as snow clearing.

#### Scenario: Charged on confirm
- **WHEN** the player confirms a parking lot
- **THEN** its price per space times its spaces is taken from the balance

#### Scenario: Bigger lot costs more to run
- **GIVEN** a 60-space lot and a 120-space lot
- **WHEN** the running costs of a game hour are booked
- **THEN** the 120-space lot costs twice as much as the 60-space lot

### Requirement: Parking lots are saved

Built parking lots SHALL be saved with the game, with their position, rotation and size, and restored on load. A lot from a save made before lots could be sized MUST load as 40 × 25 m with 60 spaces.

#### Scenario: Round trip
- **WHEN** the player builds a 60 × 30 m parking lot, saves and loads
- **THEN** the parking lot stands at the same place with the same rotation and size

#### Scenario: Older save
- **WHEN** a save with a parking lot from before this change is loaded
- **THEN** the lot is 40 × 25 m with 60 spaces

### Requirement: Road connection

A parking lot SHALL be connected when its entrance lies within 5 m of a road that is reachable by road from the map edge. A lot that is not connected MUST still be buildable, but its preview and details panel MUST say "Not connected to a road", and it takes no day visitors.

#### Scenario: Built away from the roads
- **WHEN** the player places a lot whose entrance is 50 m from the nearest road
- **THEN** the preview shows "Not connected to a road" and Confirm stays enabled

#### Scenario: Connecting later
- **GIVEN** a lot that is not connected
- **WHEN** the player builds a road from the valley road to its entrance
- **THEN** the lot is connected and takes day visitors from the next morning

### Requirement: Older lots are connected on load

When a save from before this change is loaded, every parking lot that is not connected SHALL get a free road from its entrance to the nearest point of the road network, when such a road meets the road placement rules. A lot that still cannot be connected MUST raise one Warning notification naming it, with Show me.

#### Scenario: Free road
- **GIVEN** an older save with a lot 80 m from the valley road over flat open valley floor
- **WHEN** the save is loaded
- **THEN** a road joins the lot's entrance to the valley road and the balance is unchanged

#### Scenario: Cannot connect
- **GIVEN** an older save with a lot whose entrance is boxed in by hotels
- **WHEN** the save is loaded
- **THEN** one Warning notification says the lot is not connected to a road, with Show me at the lot

### Requirement: Parking lot details

Selecting a parking lot SHALL open a details panel with its size, its spaces, the cars parked now, the day visitors it took today, and whether it is connected to a road.

#### Scenario: Open by tap
- **WHEN** the player taps a connected 60-space lot with 20 cars parked
- **THEN** the panel shows 60 spaces, 20 cars parked and "Connected"

### Requirement: No parking lot warning

When a day visitor car drives through because no parking lot is connected to the road, the game SHALL raise a Warning notification titled "No parking lot", at most once per game day. When the resort has no parking lot, its message MUST say that day visitors are driving past because there is nowhere to park, and suggest building a parking lot by the main road. When the resort has lots but none is connected, the message MUST say that none of its parking lots is connected to a road. The notification MUST carry a world location for Show me: the main road point inside the play area nearest the centre of the start area.

#### Scenario: No lots at all
- **GIVEN** a resort with a lift and slope loop and no parking lot
- **WHEN** the first day visitor car of a season day drives through
- **THEN** one Warning "No parking lot" is raised, and Show me moves the camera to the main road in the start area

#### Scenario: Lots but none connected
- **GIVEN** a resort with one parking lot that is not connected to a road
- **WHEN** the first day visitor car of a season day drives through
- **THEN** one Warning "No parking lot" is raised, saying that no parking lot is connected to a road

#### Scenario: Once a day
- **GIVEN** a "No parking lot" warning was raised this morning
- **WHEN** twenty more cars drive through on the same day
- **THEN** no further "No parking lot" warning is raised that day, and one is raised again the next day when a car drives through

### Requirement: Parking full warning

When a day visitor car drives through because every connected parking lot is full, the game SHALL raise a Warning notification titled "Parking full", at most once per game day. Its message MUST say that every parking lot is full and arriving visitors are driving away, and suggest a bigger or another lot. The notification MUST carry the location of a full connected lot for Show me.

#### Scenario: All lots full
- **GIVEN** a resort with one connected 60-space lot and a busy day
- **WHEN** the lot is full and the next day visitor car enters
- **THEN** the car drives through, and one Warning "Parking full" is raised with Show me at the lot

#### Scenario: Room left
- **GIVEN** two connected lots, one full and one with free bays
- **WHEN** a day visitor car enters
- **THEN** it parks at the lot with free bays and no "Parking full" warning is raised

### Requirement: Warnings are saved per day

Whether the "No parking lot" and "Parking full" warnings were raised on the current game day SHALL be saved with the game, so loading a save mid-day MUST NOT raise them a second time that day.

#### Scenario: Load after a warning
- **GIVEN** a "Parking full" warning was raised at 09:00 and the game was saved at 09:30
- **WHEN** the save is loaded and more cars drive through before midnight
- **THEN** no further "Parking full" warning is raised that day
