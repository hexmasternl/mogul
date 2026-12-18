## ADDED Requirements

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

## MODIFIED Requirements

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
