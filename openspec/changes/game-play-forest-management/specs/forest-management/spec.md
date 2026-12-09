## Purpose

Lets the player manage the forest directly: clear trees anywhere for a price, plant new trees that grow over the seasons, and have planted trees take part in every build exactly like the base map's trees.

## ADDED Requirements

### Requirement: Clearing and planting masks

With **Clear trees** or **Plant trees** active, the terrain editor SHALL show the same square mask as Flatten surface, without a blend band: 4 m to 80 m in the same steps, starting at 16 m, resized by the wheel and by **Smaller** / **Larger** buttons. It MUST follow the mouse, start at the screen centre on touch, and be pinned, moved and dragged exactly like the Flatten mask, with every other drag moving the camera.

#### Scenario: Pin a clearing mask by touch
- **WHEN** a player with only a touch screen chooses Clear trees, taps Larger twice and taps the forest
- **THEN** the mask is 20 × 20 m, pinned where they tapped, and Confirm and Cancel are shown

### Requirement: Mask input belongs to the tool

While Clear trees or Plant trees is active, the mouse wheel over the terrain SHALL resize the mask and MUST NOT zoom the camera; the on-screen zoom buttons and pinch MUST keep working. On a keyboard, `[` and `]` MUST resize the mask, Escape MUST unpin it and close the editor when nothing is pinned, and Enter MUST confirm.

#### Scenario: Wheel resizes, buttons zoom
- **WHEN** Plant trees is active and the player scrolls one notch up, then taps the camera's zoom-in button
- **THEN** the mask grows one step and the camera zooms in once

### Requirement: Clear trees preview

While a Clear trees mask is pinned, every standing tree whose base lies inside the square, base-map or planted, SHALL be marked with a cross, and the step bar MUST show the size, the number of trees and the price: that number times the price per tree, formatted like the HUD balance.

#### Scenario: Trees marked
- **WHEN** the player pins a 20 m mask over 14 base-map trees and 2 planted saplings
- **THEN** all 16 are marked with a cross and the step bar shows "16 trees" with the price for 16 trees

### Requirement: Confirm clears the trees

Confirm SHALL charge exactly the Clear trees price shown, remove exactly the marked trees, unpin the mask and keep the editor open. Boulders, rock outcrops and the ground MUST NOT change. Confirm MUST be disabled with the reason "No trees here" when no tree is marked, and MUST follow the build-costs rules when the balance does not cover the price. Cancel MUST unpin the mask without changing anything.

#### Scenario: Clear a forest patch
- **WHEN** the player pins a 20 m mask over 14 trees and a boulder and confirms, with the price per tree at Tl 400
- **THEN** the balance drops by Tl 5,600, those 14 trees are gone, the boulder and the ground are unchanged and trees outside the square remain

#### Scenario: Nothing to clear
- **WHEN** the player pins the mask on open meadow
- **THEN** the step bar shows "0 trees" and Confirm is disabled with "No trees here"

#### Scenario: Cancel
- **WHEN** the player pins a mask over trees and chooses Cancel
- **THEN** every tree still stands and the balance is unchanged

### Requirement: Where trees can be planted

Plant trees SHALL only place a tree on a spot that is at or below 2,200 m, on ground of 40° or flatter, at least 4 m from any standing tree, and not on a road, a path, within 6 m of a shack, inside a slope outline or slope zone, inside a lift corridor or station footprint, or inside a building footprint.

#### Scenario: Above the treeline
- **WHEN** the player pins a planting mask that lies wholly above 2,200 m
- **THEN** no sapling is previewed and Confirm is disabled with "Trees don't grow here"

#### Scenario: Next to a slope
- **WHEN** the player pins a planting mask that half covers a built slope
- **THEN** saplings are previewed only on the half outside the slope outline

### Requirement: Plant trees preview

While a Plant trees mask is pinned, the editor SHALL preview saplings on the allowed spots of a grid with one spot per 6 × 6 m inside the square, each moved by a small seeded offset, and the step bar MUST show the size, the number of saplings and the price: that number times the planting price per tree (Tl 150 to start), formatted like the HUD balance. The same pin on the same ground MUST give the same spots.

#### Scenario: Same spots every time
- **WHEN** the player pins a planting mask, cancels and pins it again at the same spot and size
- **THEN** exactly the same sapling spots are previewed

### Requirement: Confirm plants the trees

Confirm SHALL charge exactly the planting price shown, plant exactly the previewed saplings as spruce, pine or larch from a seeded stream, unpin the mask and keep the editor open. Confirm MUST be disabled with the reason "Trees don't grow here" when no sapling is previewed, and MUST follow the build-costs rules when the balance does not cover the price. Cancel MUST change nothing.

#### Scenario: Plant a cleared patch
- **WHEN** the player pins a 24 m mask on cleared, gentle ground below the treeline and confirms
- **THEN** about 16 saplings are planted where the preview showed them and the balance drops by their count times Tl 150

#### Scenario: Preview is not part of the world
- **WHEN** a planting preview is shown and the game is saved
- **THEN** the save contains no previewed saplings and no other tool sees them

### Requirement: Planted trees grow

A planted tree SHALL be a **sapling** (shown at 30% of full size) when planted, become **young** (60%) at the first season start (1 November) after it was planted, and become **grown** (100%) at the next season start.

#### Scenario: Two seasons to grow
- **WHEN** a tree is planted on 15 January 2027 and the clock passes 1 November 2027 and then 1 November 2028
- **THEN** the tree is young from 1 November 2027 and grown from 1 November 2028

### Requirement: Planted trees are trees everywhere

From the moment it is planted, a planted tree SHALL count as a tree for every build that marks, prices or removes trees: lift corridors and stations, slopes, buildings, flattens and Clear trees. It is marked and priced at the same price per tree as a base-map tree, whatever its growth stage.

#### Scenario: Lift through a young plantation
- **WHEN** the player plans a T-bar line through 20 planted saplings
- **THEN** the 20 saplings are marked, the price includes 20 times the price per tree, and after Confirm they are gone

### Requirement: Planted trees are saved

Saving SHALL store every standing planted tree with its position, kind and planting date (its growth stage follows from that date), and which trees (base-map or planted) have been removed. Loading MUST give the same forest. Saves from before planting existed MUST load with no planted trees and the removed base-map trees they held.

#### Scenario: Round trip
- **WHEN** the player plants 30 trees, clears 5 of them, saves and loads
- **THEN** the same 25 planted trees stand in the same places with the same kind and stage, and the save made after loading is identical in content

#### Scenario: Older save
- **WHEN** a save from before this change is loaded
- **THEN** no planted trees exist and the base-map trees it had removed are still gone
