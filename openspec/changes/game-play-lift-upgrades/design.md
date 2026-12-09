# Design

## Context

See proposal.md for the motivation. Today:

- Each lift family has its own simulation and snapshot: `TowLift`/`TowLiftSystem` (`TowLiftType` with `MaxSpeed`, `NominalSpacing`), `ChairLift`, `DetachableLift` (covers via the "Fitting and removing covers" rule, comfort 60/80), `GondolaLift`, `CableCar`. Lifts share one id space (`SaveSnapshot.NextLiftId`) and register in `LiftRegistry`.
- `LiftCondition` (`Simulation/Maintenance`) holds condition and status (Running, BrokenDown, ClosedForSafety) per lift id, with wear rate × the research multiplier `lift.wear-rate`.
- Slope connections are derived from `LiftEnds.FromLine(liftId, name, baseGround, topGround)`, so keeping the station positions and the lift id keeps the connections.
- `PriceList` prices a lift line from its type's station price and price per metre (`build-costs`).
- Research nodes list catalogue item ids in `unlocks`; `ResearchItems.CatalogueIds()` feeds the tree check; `ResearchSystem.GrantBuilt` grants nodes for built items on load. Research effects are global multipliers only.
- The details panel builds a lift's content in `UI/Details/LiftDetailsContent.cs` (plus `GondolaDetailsBlock`, `CableCarDetailsBlock`).
- The open change `game-play-tbar-start-lift` rewrites the research-tree "First content" table and grants built items on every load. This change only adds a requirement and new nodes, so both merge cleanly; whichever is archived second checks the node list.

## Goals / Non-Goals

**Goals:**
- One per-lift upgrade model that works for every lift family through a small shared interface.
- Replacement that reuses the existing build tools' line solvers and checks instead of a second implementation.
- Deterministic works timing in game time, saved and restored.

**Non-Goals:**
- A boarding or fill-rate model (needed for gates and single-rider lanes).
- Manual tower editing in the replace preview.
- New 3D models: Extra carriers reuse the existing carriers, covers reuse the existing cover variant.

## Decisions

### 1. Upgrade catalogue as code data, upgrades as per-lift state

`LiftUpgradeCatalogue` (Simulation/Lifts) holds `LiftUpgrade` records: id, name, effect text, fitting families, price share, work days, research node id, needed upgrade id. A `LiftUpgrades` component keyed by lift id holds the fitted ids. The effective figures come from one place, `LiftModifiers.For(liftId)`: spacing factor, max-speed factor, wear factor, comfort bonus, running-cost factor. Each lift family reads them when it builds its loop (spacing, carrier count), clamps speed (max speed), and the condition and running-cost systems multiply their rates.

*Alternative:* research-style global effects. Rejected: upgrades are per lift.

### 2. Applying an upgrade rebuilds the lift's loop while it is stopped

Extra carriers and Stronger drive change the carrier count and the speed limit. Because works always end with the lift stopped and empty, the family rebuilds its carriers on the loop from the new spacing on finish, the same path used when a lift is built. No live re-spacing of a running loop is needed. Weather covers call the existing fit-covers operation.

### 3. Works as a state machine per lift

`LiftWorks` per lift id: `Emptying` (queue closed, lift running until riders = 0), `Working` (hours left, counted in game hours on the game clock), then finish. While a lift has works, `LiftCondition` skips wear and breakdown rolls, running costs skip it, and the open/close control refuses to open it. The status shown in the panel is derived: works status takes precedence over condition status. Replacement cancels the lift's mechanic job through the existing job board.

### 4. Replacement: remove and rebuild under the same id

The replace preview hands the current base and top station positions and facing to the target family's existing line solver (`TowLineSolver`, `GondolaLineChecker` with fill-in towers, `CableCarLineSolver` / `CableCarTowerSearch`) and its checks, with the old lift and its corridor excluded from the obstacle set. On Confirm the plan (target type, station positions, supports) is stored in the works record. On finish the old lift is removed from its family system and the new one is built from the stored plan with the same lift id and name; `LiftEnds` and slope connections are recomputed; queue statistics stay keyed by the id; `LiftCondition` is reset to 100 % with last maintenance = now; `LiftUpgrades` for the id is cleared.

Tree clearing is not charged and no trees are removed beyond the old corridor; if the new type's wider corridor holds trees, they are cleared without charge (the issue reuses the line, and tree costs are small next to a replacement).

### 5. Prices

`PriceList.LinePrice(type, stationCount, lengthMetres)` is factored out of the build price (without trees) and used for upgrade prices (share × line price) and replacement (new line price − 0.2 × old line price, floor 0). Expenses are booked as lift build expenses.

### 6. Research

New nodes in `research-tree.json` list upgrade ids in `unlocks`. `ResearchItems.CatalogueIds()` adds `LiftUpgradeCatalogue` ids so the tree check enforces reachability. `ResearchSystem.IsUnlocked(upgradeId)` works unchanged. `GrantBuilt` gets the fitted upgrade ids too, and a detachable that has covers in an older save counts as having Weather covers.

### 7. Saving

A new save format version adds `LiftUpgradeSnapshot { LiftId, UpgradeIds[] }` and `LiftWorksSnapshot { LiftId, Kind, UpgradeId | ReplacePlan, Phase, HoursLeft }`. The replace plan stores the target type id, station positions and support positions so loading doesn't re-solve the line. The upgrade step from older formats creates no upgrades and no works, except Weather covers for covered detachables.

## Risks / Trade-offs

- **Cross-family replacement touches every lift system.** Mitigated by the remove-and-rebuild approach, which only needs each family's existing remove and build-from-plan paths.
- **Larger stations may not fit**: the preview reports it; there is no station move in this change.
- **Capacity growth may unbalance queues**: the values are data and tunable.
- **Overlap with #65 (demolish, move and sell)**: both need a "remove lift" path and a resale value; the 20 % salvage credit should be aligned when that change is written.

## Migration Plan

New save format version with an upgrade step (Decision 7). No data migration beyond that.

## Open Questions

- Should works finish instantly or cheaper in the off-season build phase once it exists?
- Should the replace preview get a manual tower step?
- Should a lift under works show a works sign in the world and "Works" on its wait badge?
- Do the upgrade values (capacity × 1.25, speed × 1.15, wear × 0.75, comfort + 10) feel right in play?
