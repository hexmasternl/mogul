# slope-creator Specification

## Purpose

Defines the Draw slope tool: how the player places a slope's start and end zones, bends and widens it, sees its difficulty, validity and price, and confirms or cancels it, by mouse, touch or keyboard.

## Requirements

### Requirement: Draw slope steps

Draw slope SHALL run in three steps: **1. Start zone**, **2. End zone**, **3. Shape**. The step bar MUST show the current step's name and a **Back** button from step 2 on that returns to the previous step, keeping the zones placed so far.

#### Scenario: Steps in order
- **WHEN** the player selects Draw slope
- **THEN** the step bar shows "Start zone" and no slope preview is drawn

#### Scenario: Back from shape
- **WHEN** the player is in step 3 and chooses Back
- **THEN** the tool returns to step 2 with the start zone still placed and the end zone following the pointer again

### Requirement: Zone preview follows the pointer

In steps 1 and 2 a round zone preview SHALL lie on the ground and follow the mouse pointer. On a device with touch and no mouse it MUST start at the ground point at the centre of the screen. A click or tap on the ground MUST place the zone there.

#### Scenario: Place the start zone by tap
- **WHEN** a touch-only player is in step 1 and taps the ground
- **THEN** the start zone is placed at the tapped point and the tool moves to step 2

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

### Requirement: Zones snap to lifts and existing zones

A start zone preview that contains a built lift's top-station exit, or an end zone preview that contains a built lift's base-station entrance, SHALL be shown as connected, with the lift's name in the step bar and a link icon on the zone. A preview whose centre lies inside an existing slope zone MUST snap to that zone, take its size, and join it when placed.

#### Scenario: Start at a lift top
- **WHEN** the start zone preview covers the exit of a T-bar's top station
- **THEN** the zone shows the link icon and the step bar says "Connected to T-bar 1"

#### Scenario: Join an existing zone
- **WHEN** the player places a start zone with its centre inside an existing slope's start zone
- **THEN** the new slope uses that same zone and its size cannot be changed

### Requirement: End zone lies below the start

An end zone SHALL only be placeable where its centre is lower than the start zone's centre. Otherwise the preview MUST be shown as invalid with the reason "The end must be lower than the start." and a click or tap MUST NOT place it.

#### Scenario: End above start
- **WHEN** the player taps a point 20 m higher than the start zone in step 2
- **THEN** no end zone is placed and the step bar shows "The end must be lower than the start."

### Requirement: Slope preview look

From step 3 on, the tool SHALL draw the slope as a white strip on the ground from start zone to end zone, with a translucent blue mask over it that marks it as not built, and a blue centre line from top to bottom. The initial centre line MUST be the straight line between the zone centres, draped over the ground.

#### Scenario: Preview after placing the end
- **WHEN** the player places the end zone
- **THEN** a white strip with a blue mask and a blue centre line runs from the start zone to the end zone

### Requirement: Bend the centre line

In step 3, dragging from a point on the centre line SHALL add a bend point there and move it with the drag; dragging an existing bend point MUST move it. The line MUST pass smoothly through its bend points, and the strip MUST follow the line. A drag that starts away from the line and its bend points MUST move the camera as usual.

#### Scenario: Curve the slope
- **WHEN** the player drags the middle of the centre line 80 m sideways
- **THEN** the line and strip bend through the new point and the length and price update

#### Scenario: Pan elsewhere
- **WHEN** the player drags on the terrain away from the slope in step 3
- **THEN** the camera pans and the slope does not change

### Requirement: Remove a bend point

Tapping or clicking a bend point SHALL select it, and a **Remove point** button MUST remove the selected point. The selected point MUST be marked by more than colour alone.

#### Scenario: Remove by button
- **WHEN** the player taps a bend point and then Remove point
- **THEN** the point is gone and the line runs smoothly through the remaining points

### Requirement: Slope width

The slope SHALL have one width, from 15 m to 80 m in 5 m steps, starting at 30 m. **Narrower** and **Wider** buttons MUST change it by one step and the step bar MUST show it, e.g. "Width 30 m".

#### Scenario: Widen
- **WHEN** the player taps Wider twice on a 30 m slope
- **THEN** the strip is 40 m wide and the price updates

### Requirement: Undo

An **Undo** button SHALL undo the last change in the current Draw slope session: a placed zone, a zone size, a zone move, a bend, a removed point, a width change or a merge. Undo MUST be disabled when there is nothing to undo.

#### Scenario: Undo a bend
- **WHEN** the player bends the line and then taps Undo
- **THEN** the line returns to its shape before the bend

#### Scenario: Undo a zone move
- **WHEN** the player drags the start zone 40 m sideways in step 3 and then taps Undo
- **THEN** the start zone and the top of the line are back where they were

#### Scenario: Undo a merge
- **WHEN** the player merges a slope into slope 3 and then taps Undo
- **THEN** the slope runs to the shared end zone again with its bend points and price from before the merge

### Requirement: Difficulty shown while drawing

In step 3 the step bar SHALL show the slope's difficulty colour as a swatch, an icon shape and the colour name, and the place and steepness of its steepest stretch, e.g. "Steepest: 22° at 420 m: red". The steepest stretch MUST also be marked on the preview. The edges of the strip MUST show each 10 m segment's colour.

#### Scenario: Red because of one pitch
- **WHEN** the drawn slope is gentle except one 22° stretch
- **THEN** the step bar shows the red swatch and icon with "Red" and marks the 22° stretch on the slope

### Requirement: Steepness overlay while drawing

While Draw slope is active, the map's steepness overlay SHALL be shown, replacing any other map overlay. When Draw slope ends, the overlay that was on before Draw slope opened MUST be restored, or no overlay when none was on. If the player turns on a different overlay while drawing, that overlay MUST stay on when Draw slope ends.

#### Scenario: Overlay on open
- **WHEN** the player selects Draw slope
- **THEN** the steepness overlay is shown on the terrain

#### Scenario: Previous overlay restored
- **GIVEN** the guest density overlay is on
- **WHEN** the player opens Draw slope and then cancels it
- **THEN** the steepness overlay is shown while drawing, and the guest density overlay is on again afterwards

#### Scenario: Nothing on before
- **GIVEN** no overlay is on
- **WHEN** the player confirms a slope and Draw slope ends
- **THEN** no overlay is shown

#### Scenario: Player picks another overlay while drawing
- **GIVEN** Draw slope is active with the steepness overlay shown
- **WHEN** the player turns on the snow depth overlay and then ends Draw slope
- **THEN** the snow depth overlay stays on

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

### Requirement: Warnings that allow Confirm

The step bar SHALL show a warning, without disabling Confirm, when the end zone connects to no lift ("Dead end: no lift at the bottom") or when a stretch of 100 m or more is flatter than 3° ("Long flat stretch").

#### Scenario: Dead end warning
- **WHEN** the end zone contains no lift entrance
- **THEN** the step bar shows "Dead end: no lift at the bottom" and Confirm stays enabled if nothing else is wrong

### Requirement: Cost panel

In step 3 the step bar SHALL show the slope's total price and its parts: slope length, trees and rocks cleared (with their counts) and ground smoothed (in m²), formatted like the HUD balance. The panel MUST update whenever the slope changes and MUST follow the build-costs rules for unaffordable builds.

#### Scenario: Price parts
- **WHEN** a 600 m slope crosses 120 trees and needs 2,000 m² smoothed
- **THEN** the step bar shows the length, "120 trees", "2,000 m²" with their prices and the total

### Requirement: Confirm builds the slope

Confirm SHALL charge exactly the price shown, build the slope as described in slope-network, end the Draw slope session and start a new one at step 1. Cancel MUST end the session without changing the balance, the ground, the trees or the slopes.

#### Scenario: Confirm
- **WHEN** the player confirms a valid slope priced Tl 35,000 with a balance of Tl 500,000
- **THEN** the balance is Tl 465,000, the slope is drawn as built and the tool is back at step 1

#### Scenario: Cancel
- **WHEN** the player cancels in step 3
- **THEN** the preview disappears and money, terrain, trees and slopes are unchanged

### Requirement: Floating spent amount

When a slope is built, the amount spent SHALL appear as red text, e.g. "−Tl 35,000", above the middle of the slope's centre line, rise and fade out over 2 seconds, and then disappear. It MUST NOT take input.

#### Scenario: Amount floats up
- **WHEN** the player confirms a slope costing Tl 35,000
- **THEN** "−Tl 35,000" appears in red above the slope's middle, rises and is gone after 2 seconds

### Requirement: Mouse, touch and keyboard

Every Draw slope action SHALL be reachable by mouse or touch alone through on-screen controls of at least 44×44 reference pixels, with no hover or right-click. On a keyboard, Escape MUST step back (Back, then close), Enter MUST confirm a valid slope, `[` and `]` MUST resize the zone, `-` and `=` MUST change the width, and Ctrl+Z MUST undo.

#### Scenario: Touch only
- **WHEN** a player with only a touch screen uses Draw slope
- **THEN** they can place and resize both zones, bend the line, change the width, undo, confirm and cancel with taps and drags

### Requirement: Previews are not part of the world

Zone previews, the preview strip, mask, centre line and markers SHALL NOT block camera rays, change the ground, appear in saves, or be seen by any other build tool.

#### Scenario: Save during drawing
- **WHEN** the game is saved while a slope preview is shown
- **THEN** the save contains no trace of the preview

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

### Requirement: Merge button

In step 3, while the new slope has a merge candidate (slope-junctions), the step bar SHALL show a **Merge into Slope N** button of at least 44×44 reference pixels and mark the merge point on the preview. Tapping or clicking it MUST merge the new slope, or first ask for confirmation when merging would raise its colour. Without a candidate the button MUST NOT be shown.

#### Scenario: Button appears
- **WHEN** the player places the end zone in the end zone of slope 3 and the new line runs into slope 3's strip 300 m above its end
- **THEN** the step bar shows "Merge into Slope 3" and the merge point is marked on the preview

#### Scenario: No candidate
- **WHEN** the new slope ends in a zone no built slope ends in
- **THEN** no Merge button is shown

### Requirement: Merged preview

After a merge, the preview SHALL end at the junction zone, drop the bend points below the merge point, show the junction zone as shared and not movable or resizable, and the step bar MUST say "Joins Slope N". The steepness checks, difficulty, warnings and price MUST be recalculated for the shortened slope; the dead-end warning MUST NOT be shown when the way on reaches a lift.

#### Scenario: Shortened preview
- **WHEN** the player merges a slope into slope 3
- **THEN** the preview ends in a junction zone on slope 3, the step bar says "Joins Slope 3" and the length and price drop

### Requirement: Merge price

A merged slope's price SHALL cover its own run and the clearing and smoothing of its outline outside the host's outline only; ground inside the host's outline MUST NOT be priced or worked again.

#### Scenario: Overlap not charged
- **GIVEN** a 30 m wide new slope priced Tl 60,000 down to the shared end zone
- **WHEN** the player merges it into slope 3 halfway down
- **THEN** the price shown is lower and contains no trees or smoothing inside slope 3's outline

### Requirement: Confirm a raised colour

When the new slope's steepness colour is easier than the candidate's way-on colour, tapping Merge SHALL first open a confirmation naming the new colour, e.g. "This slope will become red, because the slope it joins is red below the junction.", with **Merge** and **Cancel** buttons of at least 44×44 reference pixels. Merge MUST apply the merge; Cancel MUST leave the slope unmerged and unchanged.

#### Scenario: Blue into red, confirmed
- **WHEN** the player taps Merge for a blue slope whose candidate's way on is red, and then Merge in the confirmation
- **THEN** the slope is merged and the step bar shows the red swatch and icon with "Red (joins Slope 3)" and its own steepness

#### Scenario: Blue into red, cancelled
- **WHEN** the player taps Cancel in the confirmation
- **THEN** the slope still runs to the shared end zone, unmerged, at its old price

#### Scenario: Red into blue
- **WHEN** the player taps Merge for a red slope whose candidate's way on is blue
- **THEN** the slope is merged at once with no confirmation and stays red
