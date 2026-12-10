# Proposal

> GitHub issue: [#106 [Game] - Show every lift type in the lift choice, with 'Not available' for locked lifts, and build chairlifts](https://github.com/hexmasternl/mogul/issues/106)

## Why

The "Choose a lift" box offers the Button lift, the T-bar, the gondolas and the cable cars, but none of the six chairlifts, although their catalogues, models, operation, prices, research nodes and save data already exist. The Double chairlift is a start lift (game plan §5) and the Triple chairlift is the MVP's first research item (§15), yet the player can't build either: there is no chairlift build tool. Locked cards also still show a price the player can't pay yet, and their lock overlay sits in the top-left corner instead of in the middle of the card.

## What Changes

- **Full lift line-up**: the lift type choice lists all 13 lift types from small to large: Button lift, T-bar; Double, Triple, Quad chairlift; Detachable Quad, Six, Eight; Gondola 8, Gondola 10; Cable car 80, 100, 150. Each is a build card with picture, name, riders per chair, capacity at full speed, length range and "from" price.
- **"Not available" on locked cards**: a research-locked build card shows "Not available" in the `invalid` colour in place of its price (no price, no "Not enough money"). This is a build-card rule, so it holds in every picker. Disabled cards (not locked by research) keep their price.
- **One locked caption for lifts**: every locked lift card reads "Requires research: <project name>", the `research-locks` text; the gondola-only "Needs research" caption goes.
- **Centred locked overlay**: the lock icon, caption and Open Research button are centred horizontally on the card.
- **Chairlift build tool**: choosing an available fixed-grip or detachable chairlift starts a three-step tool: base station → towers → end station, with the type's limits checked live (length, gradient, span, chair clearance, obstacles, trees, crossings), the game choosing each tower's height and head, **Fill in towers**, live figures and price, and Confirm / Back / Cancel. Confirm charges the price, builds the lift through a new build command, clears the trees in the corridor, registers it with its stations connected to the slope zones they stand in, and starts it.
- **Unlock while open**: chairlift cards lose their lock in place when their research is invented while the choice is open (already the rule for other lifts).

## Capabilities

### New Capabilities

- `chair-lift-build-tool`: how the player builds a fixed-grip or detachable chairlift: the three steps, the live checks and figures, Fill in towers, Confirm / Back / Cancel, the build command, and touch, mouse and keyboard.

### Modified Capabilities

- `tow-lift-build-tool`: "Start from the build menu" lists all 13 lift types in size order and sends chairlift choices to the chairlift build tool; "Locked lift types" uses one caption and "Not available" for every lift; "New game lift line-up" includes the Double chairlift as choosable and the five other chairlifts as locked.
- `build-cards`: "Disabled and locked cards" replaces a locked card's price with "Not available" in the `invalid` colour; a new "Locked overlay centred" requirement centres the lock overlay; "Price the player cannot afford" no longer applies to a locked card.

## Impact

- **Code**: `UI/Build/TowLift/TowLiftTypePicker.cs` (chair and detachable cards, order, unlocks), `UI/Build/BuildCard.cs` and `UI/Build/Build.uss` (locked price row, centred state band), `Tools/Lifts/TowLiftBuildTool.cs` (dispatch to the new tool), a new `Tools/Lifts/ChairLiftBuildTool.cs` with its preview and step bar, a chairlift line checker and build commands in `Simulation/Lifts/Chair` and `Simulation/Lifts/Detachable` (building on `ChairLineDesigner` / `DetachableLineDesigner`), `LiftRegistry` occupancy for chairlifts, slope-zone connection, build thumbnails for the six chairlift types, and tests.
- **Gameplay**: the Double chairlift is buildable from the start; researching the Triple chairlift now has a visible reward.
- **Saves**: chairlifts are already saved and restored; no format change expected.
- **Scope**: the Double and Triple chairlift are MVP (§15); the detachables come with the same tool at little extra cost.

## Assumptions & open questions

- **Assumption:** the issue's "15 lift types" is a miscount; its own list holds 13.
- **Assumption:** every locked lift card uses "Requires research: <project name>" (game plan §12, `research-locks`) rather than the bare "Needs research" the issue quotes, so the player sees which project to start. **Open question:** should it be "Needs research" everywhere instead?
- **Assumption:** "Not available" replaces the price on every research-locked card in every picker (one shared card), not only on lifts.
- **Assumption:** one tool serves both chairlift families, parameterised by the type's limits; the player places towers one by one like the gondola tool, the game picks heights and heads.
- **Assumption:** no mid-station for chairlifts; covers and heated seats are not chosen at build time.
- **Open question:** visitors' boarding and riding of chairlifts must work for a built chairlift to earn money; if the visitor simulation doesn't route to chairlifts yet, that is fixed here (task 6) or split off.
- **Open question:** the picker part (tasks 1–2) can ship on its own; if the build tool grows too large it can be split into a follow-up issue, as the issue allows.
- **Out of scope:** replacing a lift by a chairlift (`game-play-lift-upgrades`), new research nodes or prices, funiculars.
