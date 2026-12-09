# Proposal

> GitHub issue: [#71 [Game] - Forest management: clear and plant trees, glade slopes](https://github.com/hexmasternl/mogul/issues/71)

## Why

The forest on the mountain is only an obstacle today. Building a lift, slope, building or flatten through it marks and charges the trees it removes, but the player can't clear trees for their own sake, can't plant any, and every slope cuts the forest bare. `docs/slopes.md` §2 and §5 already treat trees as something the player removes per tree and that regrows over seasons, and game plan §7 plans freeride terrain for later. Forest management lets the player shape the landscape and adds **glade slopes**: skiing between trees, which gives advanced and expert visitors something of their own.

## What Changes

- **Clear trees** (new terrain editor option after Flatten surface): the Flatten square mask (4–80 m, pin, preview, Confirm / Cancel) marks every tree inside it. The step bar shows the count and the price (count × the existing price per tree). Confirm charges that and removes exactly those trees. Rocks and the ground are untouched.
- **Plant trees** (new option after Clear trees): the same mask previews saplings on free spots (about one per 36 m², at least 4 m from any tree) where trees may grow: below 2,200 m, not steeper than 40°, not on roads, paths, slopes, zones, lift corridors or building footprints. The step bar shows the count and the price (Tl 150 per tree). Confirm charges that and plants them.
- **Growth:** a planted tree is a sapling (30% size), becomes young (60%) at the next season start (1 November) and grown (100%) at the one after. Kinds are spruce, pine and larch, chosen from a seeded stream.
- **Planted trees are trees everywhere:** lift corridors, slopes, buildings, flattens and Clear trees mark, charge and remove them like base-map trees, from the day they are planted.
- **Glade slopes:** a **Glade** switch in step 3 of Draw slope. A glade clears a 6 m lane along the centre line and thins the rest of the outline so that kept trees stand at least 10 m apart. Rocks inside the outline are cleared as usual, and the ground is not smoothed. The cost panel shows trees removed and trees kept. The colour still comes from steepness. The switch is disabled, with the reason, when less than 30% of the outline is forest.
- **Who skis glades:** only Advanced and Expert visitors, who count a glade as enjoyed. It must still be a colour they can ski. Lower levels never route over one.
- **Look:** glade slopes get a dotted edge and a tree mark, so they can be told apart without colour. Planted trees show their growth stage by size.
- **Saving:** planted trees and each slope's glade flag are saved. The save format goes up by one version, and older saves load with no planted trees and no glades.

Out of scope: the environmental rating and permits (#72), avalanche protection by forest (`game-play-avalanche-control`), wind shelter and flat-light effects, clearing that takes construction time, deciduous trees and shrubs, rock clearing in Clear trees, converting existing slopes into glades, off-piste and freeride zones, and a research lock. This is outside the MVP scope (game plan §15). It is specced because it was asked for.

### Assumptions and open questions (from triage)

- **Assumption:** a glade is a slope option, not a free-standing thinned area, because visitors only ski slopes in the network.
- **Assumption:** clearing and planting happen at once on Confirm, like every other build. The issue's "takes time" waits for construction time.
- **Assumption:** clearing uses the existing price per tree (`DefaultPrices.PerTreeTaler`, Tl 400). Planting costs Tl 150 per tree. Density, spacing, the 30% forest share and the growth timing are first, tunable values.
- **Assumption:** growth steps at each season start (1 November). A planted tree blocks building from day one.
- **Assumption:** planting is allowed on the valley floor, although the base map leaves it empty.
- **Assumption:** glades and both tools are available from the start. A research node can lock them later.
- Open: should forest, glades included, above a slope lower its avalanche exposure (`game-play-avalanche-control`)?
- Open: should a slope's shelter value (`docs/slopes.md` §1) count the trees kept in a glade?
- Open: convert an existing slope into a glade and back?
- Open: how should #72's eco rating weigh trees cleared against trees planted?

## Capabilities

### New Capabilities

- `forest-management`: the Clear trees and Plant trees options, planting rules, tree growth, planted trees taking part in every clearing, and saving planted trees.
- `glade-slopes`: the Glade option on slopes: thinning rules, the forest-share check, which visitors ski glades, how glades look, and saving the glade flag.

### Modified Capabilities

- `terrain-editor`: the options bar gets Clear trees and Plant trees after Flatten surface.
- `slope-network`: building a glade thins the trees instead of clearing them all and skips smoothing. The glade flag is saved with the slope.
- `slope-creator`: the cost panel shows trees kept for a glade.

## Impact

- **Code:** `Simulation/Terrain` gets a forest store: base-map trees plus planted trees, with planted trees getting indices after the base-map cover, so the removed-tree set and `TreeGridIndex` handle both. There are clear and plant plans and growth on the season start. `GameSession` gets ClearTrees and PlantTrees commands. `Simulation/Slopes` (`Slope.IsGlade`, glade thinning in `SlopePlanner`, no smoothing for glades), `Simulation/Network` / `Simulation/Visitors` (glade edges allowed only for Advanced and Expert, enjoyed by both), `Simulation/Economy` (`DefaultPrices.PerPlantedTreeTaler`, `CostCalculator` quotes for clear and plant). UI: two options in `UI/Build/Terrain` and a Glade toggle in the Draw slope step bar. Presentation: `TerrainTreeRenderer` draws planted trees at their stage size, preview marks for saplings, and the glade edge style.
- **Saving:** a new `PlantedTrees` section and `IsGlade` on slope records. `SaveFormat.Current` goes up by one (the next free version), with a migration that adds empty state.
- **Docs:** `docs/slopes.md` (§2 forest management, §4 glades, §9 the open question on forest consequences).
- **Related changes:** `game-play-avalanche-control` (forest exposure question), `game-play-terrain-park` (also adds a Slopes option; the options bar order must be merged), #72 (environmental rating reads cleared and planted trees later).
