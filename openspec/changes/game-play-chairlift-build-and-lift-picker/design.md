# Design

## Context

- `TowLiftTypePicker` builds the lift type choice from `TowLiftCatalogue.All`, `GondolaLiftCatalogue.All` and `CableCarCatalogue.All`. Gondola cards lock with "Needs research", cable car cards with "Requires research: <name>". `TowLiftBuildTool` owns the picker and starts the gondola and cable car tools from its `GondolaChosen` / `CableCarChosen` events.
- `BuildCard.SetLocked` adds a state band at the top of the picture (`.build-card__state`) with the lock icon, caption and Open Research button; the button is `align-self: flex-start`, so the overlay hugs the left edge. The price row stays as it was.
- Chairlifts: `ChairLiftCatalogue` (Double, Triple, Quad; 300–2,000 m, 45°, span 250 m) and `DetachableLiftCatalogue` (Quad, Six, Eight; 800–3,000 m, 45°, span 300 m), models, operation, `ChairLineDesigner` / `DetachableLineDesigner` (stand-in line layout for the sandboxes), `LiftRegistry.ChairLifts` / `DetachableLifts` (not in the occupancy yet), save/restore, maintenance and resort value all exist. Prices are in `DefaultPrices`. Research nodes `research.lifts.triple-chair` … `detachable-eight` exist; the Double is in the start set.
- Missing: a player build tool, a build command that charges and registers a chairlift, occupancy and slope-zone connection for chairlifts, and build thumbnails for the six types.

## Goals / Non-Goals

**Goals:** every lift type in the choice in size order; "Not available" on locked cards; a centred lock overlay; a chairlift build tool for both chairlift families following base station → towers → end station with Confirm / Cancel.

**Non-Goals:** mid-stations on chairlifts, choosing covers or heated seats at build time, moving or demolishing chairlifts, replacing lifts by chairlifts, new research or prices.

## Decisions

### 1. Picker order and dispatch

`TowLiftTypePicker` takes the chair and detachable catalogues too and adds cards in this order: tow lifts, fixed-grip chairlifts, detachables, gondolas, cable cars. Keys: `chair-double`, `chair-triple`, `chair-quad`, `detachable-quad`, `detachable-six`, `detachable-eight`. Facts: "N riders per chair", nominal capacity at full speed (catalogue figures), "min–max m long". New events `ChairChosen(ChairLiftType)` and `DetachableChosen(DetachableLiftType)`; `TowLiftBuildTool` starts the chairlift tool for both.

*Alternative:* a separate picker per family (sections). Rejected: the issue asks for one list, and the build-cards spec keeps one wrapping grid.

### 2. One lock path for every lift

`ApplyUnlocks` loops over all five catalogues and locks every type that `ILiftUnlocks` refuses with "Requires research: <project name>", the project name coming from the research tree (`ResearchName`). The gondola "Needs research" constant goes. This matches `research-locks` and game plan §12. If the team prefers "Needs research", only the caption text changes.

### 3. "Not available" lives in `BuildCard`

`BuildCard.SetLocked` hides the price text and the "Not enough money" caption and shows "Not available" in the price row with the `build-card__price--invalid` class; `ApplyBalance` skips a locked card. `SetUnlocked` restores the price and re-applies the balance. Because every picker uses `BuildCard`, locked hotels and other locked items follow too; `SetDisabled` (ski school without ski garden) is unchanged and keeps the price.

### 4. Centred overlay

`.build-card__state` gets `align-items: center`, `.build-card__state-line` `justify-content: center`, the caption `-unity-text-align: middle-center`, and `.build-card__open-research` `align-self: center`. The band keeps its position at the top of the picture; only the horizontal alignment changes.

### 5. One chairlift build tool for both families

`ChairLiftBuildTool` follows `GondolaBuildTool` (gondola design §4) without the mid-station: step 1 base station with rotate control, step 2 towers one by one on a straight line (the first fixes the heading), step 3 end station with the whole line checked live, **Fill in towers**, Back, Cancel. It is parameterised by an `IChairLineSpec` (length range, max gradient, max span, gauge, seats, spacing) built from either catalogue type, so fixed-grip and detachable share the code.

- **Tower height and head**: reuse the clearance search of `ChairLineDesigner` (raise a tower until every seat clears the ground by `SeatClearance`, choose support or compression head by the cable's bend) for each placed tower, and its even-spread logic for Fill in towers. `DetachableLineDesigner` provides the detachable equivalent.
- **Checks**: a `ChairLineChecker` (like `GondolaLineChecker`) reports length below min / above max, a span above max, the steepest gradient above 45°, chairs below clearance, station ground too steep or uneven, buildings, other lifts' corridors (occupancy) and the play area, each with a reason text and a marked place.
- **Build**: `BuildChairLiftCommand` / `BuildDetachableLiftCommand` validate the line again (and the research lock), charge the price (stations + length × price per metre + clearing), remove the trees in the corridor, add the lift to `LiftRegistry` (and its corridor to the occupancy), connect its stations to the slope start and end zones they stand in, and start it. They raise a chairlift build event the tutorial and the HUD can listen to.

*Alternative:* the cable car tool's flow (place both stations, game suggests towers). Rejected: the game plan and the issue ask for base station → support poles → end station, which the gondola tool already follows.

### 6. Pictures

The six chairlift types get build thumbnails from their models with the existing editor command; until then the card shows the lift placeholder (`build-thumbnails`).

## Risks / Trade-offs

- **Visitor riding**: built chairlifts only earn money if visitors board them. `ChairLift` and `DetachableLift` hold riders already, but the visitor routing may only know tow lifts and gondolas. Task 6 checks and fixes this; if it is large, it becomes its own change.
- **Occupancy**: chairlift corridors are not in the occupancy yet (`LiftRegistry` comment), so today other lifts would not see them. The build command adds them, and restore must add them for saved chairlifts too.
- **"Not available" in every picker** changes the look of locked hotels as well; consistent, but worth a glance in review.
- **Card count**: 13 cards make the box taller; the existing wrapping, scrolling grid handles it.

## Open Questions

- Caption "Requires research: <project>" vs. "Needs research" (decision 2).
- Should the picker group the families under section headings? Not asked for; left out.
