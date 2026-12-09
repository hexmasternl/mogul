# Design

## Context

- Trees come from the base map's fixed cover (`MapFeatures.Trees`, `TreePlacement`), generated once and committed. Everything refers to a tree by its **index** into that list. `GameSession` keeps one `ISet<int>` of removed trees that `MapTowTerrain`, `CoverToClear` (flatten), the building placements (`ApartmentPlacement`, `LodgingPlacement`, `ServiceBuildingPlacement`, ski school) and the gondola and cable car line checkers read. `TreeGridIndex` buckets the trunk positions in 16 m cells and is built once, read-only. `TerrainTreeRenderer` draws the cover and hides removed trees. The save stores `RemovedTrees` as ascending indices (`SaveSnapshot`). `SaveFormat.Current` is 21.
- Clearing is priced through `CostCalculator` with `PriceList.PerTreeTaler` (Tl 400 in `DefaultPrices`).
- The terrain editor (`UI/Build/Terrain`) has Draw slope and Flatten surface. The flatten mask, its pinning and its input are the pattern the two new options reuse.
- Slopes save their control points, width and zones (`Slope`). Colour comes from `SlopeProfile`. Visitors choose slopes in `VisitorSystem.ChooseOnMountain` through `SlopeAllowed` (`CanSki` + `CanGetDown`) and weigh `VisitorSkills.Enjoys`. Routing helpers (`EasiestWayDown`, `CanGetDown`) live on the network.
- The season year starting on 1 November is already computed for the research budget (`ResearchSystem.Budget`).

## Goals / Non-Goals

**Goals:** one forest model that base-map and planted trees share, so every existing clearing path handles planted trees without its own code. Deterministic thinning and planting, so preview equals result and save round trips are exact.

**Non-Goals:** per-tree simulation (health, felling time), deciduous or shrub cover, a new tree renderer, a slope details panel.

## Decisions

### 1. A `Forest` owns all trees, with planted trees appended

`Simulation/Terrain/Forest` holds the tree positions and kinds: the base-map cover first, then planted trees in planting order. A planted tree's index is `cover count + n` and is never reused. The existing removed set keeps working for both kinds. `TreeGridIndex` gets an `Add(position)` that appends to the bucket, so it stays the one spatial index. Every reader that now takes `MapCover.Trees` + removed set takes the `Forest` instead (positions, `IsStanding(i)`, `Query`). `TreesCleared` keeps its signature, and a new `TreesPlanted` event lets the renderer add instances.

*Alternative:* a separate planted-tree list with its own index and removed set. Rejected: every clearing path (lifts, slopes, five building placements, flatten) would need a second query and a second removal, which is exactly the duplication that lets a path forget planted trees.

### 2. Growth is derived, not ticked

A planted tree stores its planting date. Its stage is the number of 1 November dates passed since then (0 sapling, 1 young, 2 or more grown), using the same season-year helper as the research budget, moved to a shared calendar utility. The renderer asks for the stage when the date changes (once per game day) and rescales instances whose stage changed. Nothing about growth is saved beyond the date.

### 3. Clear trees and Plant trees reuse the flatten mask

The flatten mask's controller (size steps, pinning, drag-on-square, wheel capture, touch centre start, Smaller/Larger, keyboard) is pulled into a shared `SquareMaskInput` used by all three square options. The blend band is drawn only for Flatten. `ClearTreesPlan` lists standing trees in the square (ascending indices). `PlantTreesPlan` walks a 6 m grid over the square aligned to the map grid (so a moved mask doesn't reshuffle spots), offsets each spot by up to 1 m from a hash of its grid cell and the map seed, and keeps spots that pass the planting rules. The kind also comes from the cell hash, so preview and result match without consuming a random stream. Both are re-planned on Confirm and charged through `Ledger.Charge`, like `GameSession.Flatten`.

Planting rules reuse the existing checks: altitude and steepness from the height field, roads, paths and shacks from `MapFeatures`, slope outlines and zones from the slope network, lift corridors and station footprints from the built lifts, building footprints from `BuildingFootprint`. A planted spot must also be at least 4 m from any standing tree, including spots already accepted in the same plan.

### 4. Glades are a slope flag with a deterministic thinning pass

`Slope.IsGlade` (saved). `SlopePlanner` computes the trees in the outline as now. For a glade: remove trees within 3 m of the centre line and inside the zones, then walk the remaining candidates in ascending index and keep a tree when no kept tree is within 10 m (using a local grid), removing the rest. Ascending index order makes the result stable. The forest share for the switch is the outline area within 5 m of a standing tree, sampled on a 2 m grid. A glade skips `SlopeSmoothing` entirely. The cost panel gets a "trees kept" line.

*Alternative:* glades as free-standing thinned areas skied off-network. Rejected: visitors only move on the slope network, and off-piste is a later feature (game plan §7).

### 5. Glade routing through an edge skill floor

Network slope edges get a `MinSkill` (Beginner for normal slopes, Advanced for glades). `SlopeAllowed` and the routing helpers (`CanGetDown`, `EasiestWayDown`) also require `skill >= MinSkill`. `Enjoys` is checked per edge: a glade counts as enjoyed for Advanced and Expert when they can ski its colour. The displayed colour stays the steepness colour, so the design constraint that difficulty comes from steepness holds.

### 6. Look

The slope renderer draws a glade's outline with a dotted edge line and puts a small tree icon decal at the start zone, in the slope's colour. Planted trees use the existing tree meshes and LODs at 0.3, 0.6 or 1.0 scale. Sapling previews use the build-preview material, and clearing marks reuse the existing tree highlight (`TerrainTreeRenderer.Highlight`).

### 7. Saving

New `PlantedTrees` snapshot section: one record per planted tree ever made (position, kind, planting date) in index order, so indices rebuild exactly. Removed planted trees stay in the list and appear in `RemovedTrees` like base-map trees. Slope records get `IsGlade`. `SaveFormat.Current` goes up by one (the next free version when this lands), and the migration adds an empty `PlantedTrees` and `IsGlade = false`.

## Risks / Trade-offs

- [Planted trees keep growing the index space and the save] → One record per tree is about 20 bytes. Even 10,000 planted trees stay well under the save-size budget, and the save-size test covers it.
- [Changing many tree readers to `Forest` touches lots of placement code] → The change is mechanical. The existing tests for each placement keep guarding behaviour, and one new test per path checks that a planted tree is marked and removed.
- [Glade thinning in ascending index order can leave uneven gaps] → It is acceptable for a first version, because the spacing rule is what the spec guarantees.
- [Edge skill floor changes routing for everyone] → Normal slopes get `MinSkill = Beginner`, so routing is unchanged unless a glade exists. The existing routing tests guard this.
- [Conflict with `game-play-terrain-park`, which also adds a Slopes option] → Whichever change lands second merges the options bar order. The terrain-editor delta here only appends two options.

## Migration Plan

Save migration as in decision 7. There is no rollback concern beyond the version bump, because older builds refuse newer saves as they do today.

## Open Questions

- Should forest above a slope lower avalanche exposure? This is for `game-play-avalanche-control`, which can read `Forest` directly.
- Should a glade's kept trees count toward the slope's shelter value once shelter exists?
- Should existing slopes be convertible into glades? That would be a later slope-editing change.
