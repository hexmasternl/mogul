# Proposal

> GitHub issue: [#66 [Game] - Lift upgrades and replacement on an existing line](https://github.com/hexmasternl/mogul/issues/66)

## Why

Game plan §6 says lifts can be upgraded, repaired and replaced, and `docs/lifts.md` §8 and §10 put *upgrade* and *replace* in the lift details panel. Repair exists (`lift-condition`, `maintenance-mechanics`) and the line speed can be set (`lift-speed-control`), but a lift that has become too small, too slow or too worn can only stay as it is. A growing resort needs a way to improve the lifts it already has without tearing them down and losing their name, queue and slope connections.

## What Changes

- **Lift upgrades** as data: Extra carriers, Stronger drive, Heavy-duty sheaves, Weather covers and Heated seats, each with the lift types it fits, its effect, its price as a share of the lift's line price, its work time in days, its research node and an optional upgrade it needs.
- **Upgrades section** in the lift details panel: one row per upgrade for the lift's type, with effect, price, work days and a state (Fitted, Buy, Locked with Open Research, Not enough money). Buying asks for **Confirm / Cancel** and charges at once.
- **Replace** in the lift details panel: a type choice with every unlocked step-up type, then a preview of the new lift on the same base and top stations with automatic supports and the new type's line checks, and **Confirm / Cancel**. The price is the new line price without tree clearing, minus a 20 % salvage credit. The lift keeps its id, name, opening hours, queue statistics and slope connections; its upgrades are dropped and its condition starts at 100 %.
- **Works**: confirming an upgrade or a replacement closes the queue at once, lets the riders on the line unload, then stops the lift for the work time. During works there is no wear, no breakdown and no running cost. The lift reopens on its own with a notification.
- **Research**: five new nodes unlock the upgrades (`research.lifts.extra-carriers`, `research.lifts.weather-covers`, `research.lifts.heated-seats`, `research.operations.stronger-drive`, `research.operations.heavy-duty-sheaves`). Nodes may now unlock lift upgrade ids, and the tree check covers them.
- **Saving**: fitted upgrades per lift and running works are saved; saves without them load with no upgrades and no works.

Out of scope: single-rider lane, automatic gates and ticket scanners (no boarding model yet; `research.operations.ticket-gates` stays planned), snowmaking along drag-lift tracks, removing upgrades, cancelling works, moving stations or placing towers by hand during a replacement, replacing by fixed-grip or detachable chairlifts (no build picker yet), and downgrades. This is beyond the MVP scope (game plan §15).

## Capabilities

### New Capabilities

- `lift-upgrades`: the upgrade catalogue, which upgrades fit which lift, their effects on capacity, speed, wear, comfort and running cost, the Upgrades section in the lift panel, buying with Confirm / Cancel, and saving fitted upgrades.
- `lift-replacement`: the Replace flow, eligible target types, the preview on the existing stations, line checks, price with salvage credit, and what the replaced lift keeps or loses.
- `lift-works`: closing a lift for works, the works status and days left, no wear, breakdowns or running costs during works, automatic reopening with a notification, one job at a time, and saving running works.

### Modified Capabilities

- `research-tree`: adds a requirement for the lift upgrade nodes, and lets nodes unlock lift upgrade ids that the tree check must reach.

## Impact

- Simulation: a new `LiftUpgradeCatalogue` and per-lift upgrade state, effective spacing, maximum speed, wear and comfort per lift; a works state on every lift kind; a replace command that rebuilds a lift of another kind under the same lift id. Touches `Simulation/Lifts/*`, `Simulation/Maintenance/LiftCondition.cs`, `Simulation/Economy/PriceList.cs`, `Simulation/Research/*`.
- UI: `UI/Details/LiftDetailsContent.cs` and the details panel styles; a replace preview reusing the lift build tools' line preview.
- Data: `Content/Resources/Research/research-tree.json` gains five nodes.
- Saves: a new format version with upgrades and works per lift.
- Docs: `docs/lifts.md` §8 and `docs/game-plan.md` §11 (new nodes) once implemented.

## Assumptions & open questions

- Upgrade list, effects, prices and work times are assumptions from triage and tunable data. Heavy-duty sheaves is new, so that tow lifts, gondolas and cable cars each have three upgrades.
- A replacement is always a step up and needs no research of its own beyond the target type being unlocked.
- Salvage credit 20 %; work days per target family: tow 3, fixed-grip 5, detachable 7, gondola 8, cable car 10.
- Upgrades are dropped on replacement, not carried over.
- Open: should works finish instantly or cheaper in the off-season build phase once that exists?
- Open: should the replace preview get a manual tower step (the issue's "asking for new pole positions where needed")? This change places supports automatically.
- Open: should a lift under works show a works sign in the world and "Works" on its wait badge?
- Related: #65 (demolish, move and sell) will set resale values; the salvage credit should line up with it.
