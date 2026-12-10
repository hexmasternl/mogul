## ADDED Requirements

### Requirement: Select and move a placed zone

In step 3, tapping or clicking inside a zone that is not on the centre line or a bend point SHALL select that zone, marked by more than colour alone and with a centre handle of at least 44×44 reference pixels. Dragging the handle MUST move the zone, and the centre line's end MUST follow its centre. A zone joined from an existing slope MUST NOT be movable.

#### Scenario: Move the start zone onto a lift
- **WHEN** the player selects the start zone in step 3 and drags its handle until the zone covers a T-bar's top-station exit
- **THEN** the zone and the line's top end move with the drag, and the step bar says "Connected to T-bar 1"

#### Scenario: Joined zone stays put
- **WHEN** the player selects a start zone that was joined from an existing slope
- **THEN** no move handle is shown and the step bar says the zone is shared

#### Scenario: End dragged above the start
- **WHEN** the player drags the end zone to a point higher than the start zone's centre
- **THEN** the zone stops at its last valid place below the start and the step bar shows "The end must be lower than the start."

### Requirement: End sections shown on the preview

From step 3 on, the preview SHALL mark the official start and end points across the strip and show the end sections differently from the middle section, by pattern as well as colour, and the step bar's legend MUST name them "Lift crossing allowed" and "Keep clear of lifts". The marks MUST move whenever the slope or its zones change.

#### Scenario: Sections after placing the end
- **WHEN** the player places the end zone of a 600 m slope
- **THEN** lines across the strip mark the official start and end points, and the first and last 50 m of the run are shown as "Lift crossing allowed"

### Requirement: Lift clearance reasons

A slope that breaks its middle section's tow lift clearance SHALL show "The slope comes too close to a tow lift." and one that breaks the clearance of an aerial lift's station or tower MUST show "The slope comes too close to a lift station or tower.".

#### Scenario: Tower too close
- **WHEN** the strip's middle section passes 3 m from a chairlift tower
- **THEN** Confirm is disabled and the step bar says "The slope comes too close to a lift station or tower."

#### Scenario: Tow track too close
- **WHEN** the strip's middle section crosses a T-bar's track
- **THEN** Confirm is disabled and the step bar says "The slope comes too close to a tow lift."

### Requirement: Lifts and slopes allowed near the ends

Lift stations, towers and tow tracks in a slope's zones or end sections, and other slopes and zones anywhere, SHALL NOT disable Confirm.

#### Scenario: Zone over the lift it serves
- **WHEN** the start zone covers a T-bar's top station and the last 20 m of its track
- **THEN** the lift does not disable Confirm

#### Scenario: Strip over a tow track near the end
- **WHEN** the strip crosses a T-bar's track 30 m before the slope's official end point on a 600 m run
- **THEN** the lift does not disable Confirm

#### Scenario: Zone over another slope
- **WHEN** the end zone covers part of another built slope's strip
- **THEN** the other slope does not disable Confirm

## MODIFIED Requirements

### Requirement: Zone size

A zone's diameter SHALL run from 40 m to 160 m in 10 m steps and start at 60 m. One mouse-wheel notch up or down MUST change it by one step, and on-screen **Smaller** and **Larger** buttons MUST do the same. The step bar MUST show the size, e.g. "Zone 60 m". While a zone preview is shown, or a placed zone is selected in step 3, the wheel over the terrain MUST resize that zone and MUST NOT zoom the camera. A zone joined from an existing slope MUST NOT be resizable.

#### Scenario: Wheel resizes the zone
- **WHEN** the start zone preview is 60 m and the player scrolls one notch up
- **THEN** it becomes 70 m, the step bar shows "Zone 70 m" and the camera does not zoom

#### Scenario: Buttons resize without a wheel
- **WHEN** the player taps Smaller three times on a 60 m zone
- **THEN** the zone is 40 m and Smaller is disabled

#### Scenario: Resize a placed zone
- **WHEN** the player selects the placed end zone in step 3 and taps Larger twice on its 60 m size
- **THEN** the end zone is 80 m, the official end point moves up the line and the price updates

### Requirement: Undo

An **Undo** button SHALL undo the last change in the current Draw slope session: a placed zone, a zone size, a zone move, a bend, a removed point or a width change. Undo MUST be disabled when there is nothing to undo.

#### Scenario: Undo a bend
- **WHEN** the player bends the line and then taps Undo
- **THEN** the line returns to its shape before the bend

#### Scenario: Undo a zone move
- **WHEN** the player drags the start zone 40 m sideways in step 3 and then taps Undo
- **THEN** the start zone and the top of the line are back where they were

### Requirement: Invalid slopes cannot be confirmed

Confirm SHALL be disabled, with a warning icon and a text reason in the step bar and the offending part of the slope marked, when the slope:
- goes uphill anywhere along its centre line
- has a stretch steeper than 38°
- has its strip over a building that is not part of a lift (a zone may cover buildings beside the strip, such as a pass office by a lift; their ground keeps its height)
- breaks its middle section's lift clearance (slope-network)
- leaves the play area with its strip or a zone

#### Scenario: Uphill stretch
- **WHEN** the player bends the line over a ridge so part of it climbs
- **THEN** Confirm is disabled and the step bar says "The slope cannot go uphill."

#### Scenario: Building in the way
- **WHEN** the strip covers an apartment
- **THEN** Confirm is disabled and the step bar says the slope crosses a building

#### Scenario: Tow track mid-slope
- **WHEN** the strip's middle section passes 6 m from a Button lift's track
- **THEN** Confirm is disabled and the spot is marked on the strip
