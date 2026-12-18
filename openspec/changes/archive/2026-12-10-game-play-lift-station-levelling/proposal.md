# Proposal

> GitHub issue: [#110 [Game] - Automatically level steep ground under lift stations, clear the surroundings and charge the terrain work](https://github.com/hexmasternl/mogul/issues/110)

## Why

A lift station on ground that is a little too steep or uneven makes the whole lift invalid ("Ground too steep for the base station."). The player then has to leave the lift tool, open the terrain editor, flatten a square that may not line up with the station, and come back. Real resorts grade the ground under a station as part of building the lift. Doing that automatically, and charging it visibly, makes more of the mountain usable (game plan §7: steepness decides what can be built where) without hiding the cost, and keeps the MVP drag-lift build flow (§4, §15) in one tool.

## What Changes

- **Station levelling (new):** when a station's footprint fails its type's ground check, the build tool plans a levelling instead of the error: the footprint plus an 8 m approach apron (in front of a base station, beyond a top station, on both sides of a mid-station) is set to the average height of the ground under it, and a blend band eases it back into the slope by the terrain editor's band rules. Ground that already passes the check is left alone.
- **Limits:** a levelling that would raise or lower any ground point by more than 8 m is refused with "Ground too steep to level for the base station." (top / mid station). The levelled area and its band must not touch a built lift, building, road, parking lot or built slope, and must stay inside the revealed play area. Rocks, the road, buildings and other lifts in the footprint or apron still make the station invalid as today.
- **Line checks unchanged:** the steepest-gradient, downhill, clearance and span checks keep their limits and read the levelled ground, so levelling never makes a too-steep line valid.
- **Preview:** the levelled area and blend band are drawn like the terrain editor's mask for each station that needs it; trees and rocks in the band are marked for clearing.
- **Price:** the lift's price gets a **Terrain work** part (earthworks plus clearing for the levelling), priced with the existing flatten prices; the total includes it and updates live.
- **Build:** Confirm applies the levelling, clears its trees and rocks and builds the lift in one step; the reshaped ground is saved like any terrain edit. Cancel and Back change nothing.
- Applies to tow lifts (base and top), the cable car base station, and gondola base, mid and end stations. The cable car top station keeps its rock plinth.

## Capabilities

### New Capabilities

- `lift-station-levelling`: when a lift station is levelled, the levelled area, apron, blend band, flat height, limits, conflicts, clearing, preview, price part, apply-on-confirm and saving.

### Modified Capabilities

- `tow-lift-line`: "Track checks" and "Base station on its own" level a steep station instead of failing it, with the new "too steep to level" reason, and the track checks read the levelled ground.
- `tow-lift-build-tool`: "Step 1 places the base station", "Confirm builds the lift" and "Lift price in step 2" show, price and apply the levelling.
- `cable-car-line`: "Station and tower ground" and "Base station on its own" level the base station; the top station plinth and tower rules stay.
- `cable-car-build-tool`: "Confirm builds the cable car" and "Price in step 2" include the levelling.
- `gondola-build-tool`: "Step 1 places the base station", "Live figures and price" and "Confirm builds the gondola" include the levelling for base, mid and end stations.
- `build-costs`: new requirement "Station levelling is priced like a flatten" (added rather than modifying "Price shown before confirming", which the open `game-economy-balance-parameters` change already modifies).

## Impact

- **Code:** a station levelling planner in `Simulation/Terrain/Editing` built on `TerrainFlatten` (oriented rectangle instead of the axis-aligned square), used by `TowLineSolver.CheckStationGround`, `CableCarLineSolver` and `GondolaLineChecker`; the solvers sample a terrain view that includes the planned levellings; `FlattenOperation` / build commands apply levelling and lift together; `FlattenMaskView` / `FlattenPreview` reused for the station preview; price parts in the tow, cable car and gondola step bars and their issue texts (`TowLineIssueText`, `CableCarLineIssueText`, `GondolaLineIssueText`); tests.
- **Chairlifts:** the open change `game-play-chairlift-build-and-lift-picker` adds the chairlift / detachable build tool. Whichever lands second wires its `ChairLineChecker` station ground check to the same levelling.
- **Saves:** levellings are stored as terrain edits (height differences), no new format.
- **Docs:** `docs/game-plan.md` §4 mentions automatic station levelling and its cost.
- **Scope:** an improvement to the MVP drag-lift build flow; no new research, no new UI panels.

## Assumptions & open questions

- **Assumption:** stations covered are tow lift base and top, cable car base, gondola base, mid and end (and chairlift / detachable stations once their tool exists). The cable car top station keeps its rock plinth and is never levelled.
- **Assumption:** support poles and towers are not levelled; their checks stay.
- **Assumption:** the limit is the terrain editor's 8 m maximum raise or lower. **Open question:** should stations allow more?
- **Assumption:** the approach apron is 8 m deep and as wide as the footprint. **Open question:** different per lift type?
- **Assumption:** the blend band may not overlap a built slope, so levelling never changes an existing slope's difficulty. **Open question:** allow it and re-derive the slope's difficulty instead?
- **Assumption:** levelled ground stays when the lift is later demolished or replaced.
- **Assumption:** the Terrain work part uses the existing flatten prices; no new price list entries.
