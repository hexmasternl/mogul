# parking-lots Specification

## Purpose

A buildable parking lot in the valley where day visitors arrive and leave, whose capacity limits how many day visitors can come.

## Requirements

### Requirement: Parking lot in the Services build row

The Services build row SHALL offer two parking lot types next to the service buildings: **Parking lot** and **Large parking lot**, each with its own build card, thumbnail, facts (spaces at its default size and its size range, and that it stands in the valley) and price. Choosing either MUST start the same placement flow as the service buildings: a preview on the terrain, move and rotate by mouse, touch and keyboard, with on-screen Rotate left and Rotate right buttons, validity feedback, trees to be removed marked, and explicit Confirm and Cancel buttons of at least 44 × 44 reference pixels. The preview MUST also show resize handles at its corners, of at least 44 × 44 reference pixels, that are dragged by mouse or touch.

#### Scenario: Place by touch
- **WHEN** the player taps Build, Services, Parking lot, drags the preview to a flat valley spot and taps Confirm
- **THEN** a parking lot is built there

#### Scenario: Two cards
- **WHEN** the player opens the Services build row
- **THEN** it shows a Parking lot card and a Large parking lot card, each with its own picture, price and facts

#### Scenario: Resize by touch
- **GIVEN** a parking lot preview of 40 × 25 m
- **WHEN** the player drags a corner handle outward by 20 m along the long side
- **THEN** the preview becomes 60 × 25 m and shows its new number of spaces and price

#### Scenario: Rotate by touch
- **GIVEN** a parking lot preview
- **WHEN** the player taps Rotate right twice
- **THEN** the preview, with its entry road, turns 30° clockwise

#### Scenario: Cancel
- **WHEN** the player cancels the parking lot preview
- **THEN** nothing is built and no tree is removed

### Requirement: Footprint, placement and capacity

A parking lot SHALL be sized by the player in 5 m steps within its type's range: a Parking lot 20 to 60 m per side, starting at 40 × 25 m; a Large parking lot 50 to 150 m per side, starting at 80 × 50 m. Both types MUST hold 0.06 car spaces per m² of area (one per 16⅔ m²), rounded down, and take up to 2.5 day visitors a day per space, rounded down. A lot, with its entry road, MUST stand fully inside the valley region on ground no steeper than 5°, and MUST NOT overlap another building, lift station, slope or bus stop. The lot surface MUST NOT overlap a road; its entry road MAY overlap a road.

#### Scenario: Default size
- **WHEN** the player places a Parking lot without resizing it
- **THEN** it is 40 × 25 m with 60 spaces and takes up to 150 day visitors a day

#### Scenario: Default large size
- **WHEN** the player places a Large parking lot without resizing it
- **THEN** it is 80 × 50 m with 240 spaces and takes up to 600 day visitors a day

#### Scenario: Size limits
- **WHEN** the player drags a corner handle of a Parking lot beyond 60 m or below 20 m on a side
- **THEN** that side stops at 60 m or 20 m

#### Scenario: Large size limits
- **WHEN** the player drags a corner handle of a Large parking lot beyond 150 m or below 50 m on a side
- **THEN** that side stops at 150 m or 50 m

#### Scenario: Too steep
- **WHEN** the player moves the preview onto ground steeper than 5°
- **THEN** the preview shows as invalid with the reason "Too steep" and Confirm is disabled

#### Scenario: Entry road onto a road
- **WHEN** the player places a lot whose entry road ends on top of a road
- **THEN** the preview is valid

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

### Requirement: Parking lot costs

Building a parking lot SHALL cost its type's fixed base price plus its type's price per space times its spaces, quoted before Confirm, and a built lot MUST have its type's running cost per space per game hour, booked as snow clearing. A Large parking lot MUST cost more to build than a Parking lot of its default size, and MUST have a higher running cost per space.

#### Scenario: Charged on confirm
- **WHEN** the player confirms a Parking lot
- **THEN** its price per space times its spaces is taken from the balance

#### Scenario: Large lot price
- **GIVEN** the balance file gives the Large parking lot a base of Tl 60,000 and Tl 650 per space
- **WHEN** the player confirms a default 80 × 50 m Large parking lot
- **THEN** Tl 216,000 is taken from the balance

#### Scenario: Bigger lot costs more to run
- **GIVEN** a 60-space Parking lot and a 120-space Parking lot
- **WHEN** the running costs of a game hour are booked
- **THEN** the 120-space lot costs twice as much as the 60-space lot

### Requirement: Parking lots are saved

Built parking lots SHALL be saved with the game, with their type, position, rotation and size, and restored on load. A lot from a save made before lots could be sized MUST load as a 40 × 25 m Parking lot with 60 spaces. A lot from a save made before lot types existed MUST keep its size and place, and load as a Large parking lot when a side is over 60 m, otherwise as a Parking lot, even when its size lies outside the range of its type.

#### Scenario: Round trip
- **WHEN** the player builds a 90 × 60 m Large parking lot, saves and loads
- **THEN** a Large parking lot stands at the same place with the same rotation and size

#### Scenario: Older save
- **WHEN** a save with a parking lot from before lots could be sized is loaded
- **THEN** the lot is a 40 × 25 m Parking lot with 60 spaces

#### Scenario: Older big lot
- **WHEN** a save from before lot types with a 100 × 40 m lot is loaded
- **THEN** the lot is a 100 × 40 m Large parking lot with 240 spaces

#### Scenario: Older small lot
- **WHEN** a save from before lot types with a 60 × 30 m lot is loaded
- **THEN** the lot is a 60 × 30 m Parking lot

### Requirement: Road connection

A parking lot SHALL be connected when the end of its entry road lies within 5 m of a road that is reachable by road from the map edge. While the lot is being placed, the preview MUST show the entry road in the valid tint with the hint "Connects to road" when it would be connected, and the hint "Not connected to a road" otherwise; the hint text MUST always be shown so colour is not the only signal. A lot that is not connected MUST still be buildable, but its details panel MUST say "Not connected to a road", and it takes no day visitors.

#### Scenario: Connects in the preview
- **WHEN** the player moves the preview so the end of its entry road is 3 m from a road reachable from the map edge
- **THEN** the entry road shows in the valid tint and the step bar shows "Connects to road"

#### Scenario: Wrong side
- **GIVEN** a lot preview whose back edge touches a road and whose entry road points away from it, 30 m from any road
- **WHEN** the player looks at the preview
- **THEN** it shows "Not connected to a road", and after tapping Rotate right twelve times (180°) it shows "Connects to road"

#### Scenario: Built away from the roads
- **WHEN** the player places a lot whose entry road ends 50 m from the nearest road
- **THEN** the preview shows "Not connected to a road" and Confirm stays enabled

#### Scenario: Connecting later
- **GIVEN** a lot that is not connected
- **WHEN** the player builds a road from the main road to the end of its entry road
- **THEN** the lot is connected and takes day visitors from the next morning

### Requirement: Older lots are connected on load

When a save from before lots could be connected is loaded, every parking lot that is not connected SHALL get a free road from the end of its entry road to the nearest point of the road network, when such a road meets the road placement rules. A lot that still cannot be connected MUST raise one Warning notification naming it, with Show me.

#### Scenario: Free road
- **GIVEN** an older save with a lot 80 m from the main road over flat open valley floor
- **WHEN** the save is loaded
- **THEN** a road joins the end of the lot's entry road to the main road and the balance is unchanged

#### Scenario: Cannot connect
- **GIVEN** an older save with a lot whose entry road is boxed in by hotels
- **WHEN** the save is loaded
- **THEN** one Warning notification says the lot is not connected to a road, with Show me at the lot

### Requirement: Parking lot details

Selecting a parking lot SHALL open a details panel with its type, its size, its spaces, the cars parked now, the day visitors it took today, whether it is connected to a road, its parking fee income today, and the cars that drove on today because of the fee. The panel MUST have a **Parking fee** button of at least 44 × 44 reference pixels that opens the Lift passes panel at its Parking section.

#### Scenario: Open by tap
- **WHEN** the player taps a connected 60-space Parking lot with 20 cars parked
- **THEN** the panel shows "Parking lot", 60 spaces, 20 cars parked and "Connected"

#### Scenario: Fee figures
- **GIVEN** a lot where 30 cars paid a Tl 3 fee today and 4 cars drove on because of the fee
- **WHEN** the player opens its details
- **THEN** the panel shows fee income Tl 90 today and 4 cars driven on because of the fee

#### Scenario: Parking fee button
- **WHEN** the player taps Parking fee in a lot's details panel
- **THEN** the Lift passes panel opens with the Parking section in view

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

### Requirement: Parked cars stand square in their bays

A parked car SHALL stand centred in its bay with its long axis along the bay's depth, square to its row of bays, with its nose towards the bay's back line (away from the lot's front edge). All parked cars in one row MUST face the same way. The facing MUST follow the lot's rotation, so it is the same in the lot's own frame whatever the lot's yaw. This MUST also hold for parked cars restored from a save and for cars added to a lot when an older save is loaded.

#### Scenario: Full lot
- **GIVEN** a lot where every bay holds a parked car
- **WHEN** the player looks at the lot
- **THEN** every car stands inside a marked bay, square to its row, and all cars face the lot's back edge

#### Scenario: Rotated lot
- **GIVEN** a lot built at a yaw of 0°, 15°, 45° or 90°
- **WHEN** cars park in its bays
- **THEN** each parked car faces along the lot's own −Z axis (its back edge), rotated with the lot

#### Scenario: Loaded from a save
- **GIVEN** a save with parked cars in a lot
- **WHEN** the game is loaded
- **THEN** the cars stand centred in their bays, square to their rows, facing the lot's back edge

### Requirement: Cars drive to their bay along the row

Inside a lot, a car SHALL drive from the entrance in straight legs parallel to the lot's edges: along the lot's centre line to the front line of its bay's row, along that front line to its bay, then straight into the bay. The last leg MUST run along the bay's depth and be at least 2 m long. A car leaving its bay MUST drive the same legs in reverse to the entrance. No leg of a car's route inside the lot may run diagonally to the lot's edges.

#### Scenario: Car parks in a back row
- **GIVEN** a lot with four rows of bays
- **WHEN** a car drives in to a bay in the back row
- **THEN** it drives from the entrance along the lot's centre line to the front line of the back row, along that line to its bay, and straight into the bay

#### Scenario: Car parks in the front row
- **WHEN** a car drives in to a bay in the front row
- **THEN** it drives from the entrance along the lot's front line to its bay and straight into it

#### Scenario: Car leaves
- **GIVEN** a parked car whose group has left the resort
- **WHEN** the car drives out
- **THEN** it drives the same legs in reverse order to the entrance and then follows the entry road

### Requirement: Drawn bays and car bays share one layout

The marked bays drawn on a lot and the bay positions cars park in SHALL come from one bay layout, so every bay a car can be given is a drawn bay and every parked car stands at the centre of a drawn bay. The number of drawn bays MUST equal the lot's spaces.

#### Scenario: Car on a drawn bay
- **GIVEN** a built lot of any allowed size and yaw
- **WHEN** a car parks in any of its bays
- **THEN** the car's position is the centre of a drawn bay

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

### Requirement: Parked cars use the detailed car models

Cars parked in a lot SHALL be drawn with their detailed car models, at the level of detail for their distance, square inside their bays and with their lights off at every hour. No parked car MUST overlap a neighbouring bay.

#### Scenario: Parked cars fit their bays
- **GIVEN** a lot with a parked Van next to a parked Hatchback
- **WHEN** the lot is viewed from above
- **THEN** both cars stand inside their 2.5 m wide bays without overlapping each other

#### Scenario: Dark at night
- **WHEN** a full lot is viewed at 21:00
- **THEN** none of its parked cars shows lit lights
