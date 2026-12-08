# Proposal

> GitHub issue: [#19 [GAME] Lift wear, breakdowns and mechanics](https://github.com/hexmasternl/mogul/issues/19)

## Why

Lifts in the game run forever without cost or risk. The design (game plan §6, `docs/lifts.md` §8, `docs/emergency-services.md` §3) has lifts wear out, break down, and depend on mechanics who travel to them. That makes growth a trade-off: every new lift adds maintenance work, and the player has to hire mechanics (wages) or live with breakdowns. The maintenance garage from `game-play-build-service-buildings` has no purpose yet, and this change gives it one.

## What Changes

- **Lift condition and wear.** Every built lift (tow, fixed-grip chair, detachable) has a condition from 0 to 100%. It starts at 100% and drops for every game hour the lift runs, at a rate per lift type. The bands are Good, Worn, Poor and Critical (`emergency-services.md` §3).
- **Breakdowns.** A running lift can break down at random, with a chance per hour that depends on its band. The random stream is seeded and saved, so the result is deterministic. A broken-down lift stops smoothly and stays stopped until it is repaired. Below 25% (Critical) a lift closes for safety until it is serviced.
- **Mechanics.** The player hires mechanics at a placed maintenance garage, at most 4 per garage. Each mechanic costs Tl 230 per game day and comes with a snowmobile parked on the garage forecourt. Dismissing a mechanic removes both.
- **Mechanic rounds.** Idle mechanics check for work every 15 game minutes. Repairs come before services, nearer jobs before farther ones, and each job is claimed by one mechanic. The mechanic rides the snowmobile to the lift's top station in a straight line over the terrain, steps off, works for the lift type's service time (a repair takes 30 minutes longer), and steps back on. The lift is restored to 100% and restarted. The mechanic then chains to the nearest lift below 90%, or returns to the garage.
- **Mechanic visuals.** A visible mechanic figure on a snowmobile follows the simulated route over the terrain, gets off and on at the station, and plays a working pose while servicing.
- **Details panels.** With no build tool active, a click or tap on a lift or a service building selects it and opens an edge-anchored details panel:
  - The **lift panel** shows the lift's condition and status.
  - The **maintenance garage panel** lists its mechanics and their activities, with **Hire mechanic** and **Dismiss** buttons (Dismiss asks for confirmation).
- **Notifications** are raised when a lift breaks down, when it closes at Critical, when it is back in service after a repair, and once when a lift turns Worn while the resort has no mechanics.
- **Saving.** Lift condition and breakdown state, the mechanics, their snowmobiles and their round state, and the breakdown random stream are saved. Older saves load with all lifts at 100% and no mechanics.

Assumptions carried over from the issue:
- **Wear rates are tuned for play, not taken from the docs.** `emergency-services.md` §3's "1% a week for a T-bar" would make maintenance irrelevant within a season. The rates here bring a lift to Worn in a few game days. They are data and can be tuned.
- A routine service and a repair both restore the lift to 100%. There are no fault severities yet.
- A routine service does not stop the lift. Only breakdowns and Critical condition stop it.
- Mechanics drive in a straight line over the terrain at about 30 km/h. There is no piste network or road to route over yet.
- Mechanics work whenever game time runs. There is no 8-hour shift yet.
- The wage is charged on hiring and then at the start of every game day. The balance may go negative; the full economy is #17.
- The mechanic figure reuses the visitor character rig from `assets-visitor-characters` in a work colour scheme. Until that lands, a simple placeholder figure is used.
- This change introduces world selection: tapping an object to open its details panel. Later changes, such as the ski school hire button, can reuse it.

Open questions for the team:
- Should a routine service close the lift while the mechanic works, as `emergency-services.md` §3 says?
- Should mechanics follow an 8-hour shift, and should their routes follow the piste network once it exists?
- How should the wear rates fit the day length and time speed that #16 settles?

## Capabilities

### New Capabilities

- `lift-condition`: condition, wear per lift type, bands, random deterministic breakdowns, closing at Critical, and restoring after service or repair.
- `maintenance-mechanics`: hiring and dismissing mechanics at a maintenance garage, wages, their snowmobiles, job selection and claiming, travel, work and chaining, and saving.
- `mechanic-visuals`: how a mechanic and their snowmobile appear and move in the world.
- `object-details-panel`: selecting a lift or service building with a click or tap, and the edge-anchored details panel with the lift and maintenance garage contents.

### Modified Capabilities

None. Stopping and restarting a lift use the existing "Starting and stopping" behaviour of `tow-lift-operation`, `chair-lift-operation` and `detachable-lift-operation` unchanged. Lift notifications use the `player-notifications` capability of the open `game-player-hud` change, which is not in `openspec/specs/` yet.

## Impact

- **Simulation** (`Mogul.Simulation`):
  - New `Maintenance/` types: lift condition state, a wear table per lift type, the breakdown roller on a named random stream, `Mechanic` and `MechanicRegistry`, and the job planner.
  - `GameSession` gets a maintenance step in the fixed-step update, the commands `HireMechanicCommand` and `DismissMechanicCommand`, and events for breakdowns, closures, repairs and mechanic state.
  - Save snapshot entries and a `SaveFormat` bump.
- **Presentation** (`Mogul.Presentation`): `MechanicView` (figure and snowmobile following the simulated position and heading), and a selection raycast on lifts and service buildings.
- **UI** (`Mogul.UI`): a `DetailsPanel` shell (UXML/USS, token colours) with `LiftDetails` and `GarageDetails` contents, a confirm dialog for Dismiss, and notification texts fed into the HUD notification feed.
- **Content**: a mechanic colour scheme (or placeholder figure) and a snowmobile prefab reused from `service-vehicle-models`.
- **Depends on**:
  - `game-play-build-service-buildings` (#10): the maintenance garage, the snowmobile model and the service building registry.
  - `game-player-hud`: the notifications and HUD layout.
  - `game-save-game`: saving.
  - Optionally, `assets-visitor-characters` for the mechanic rig.
  - The day boundary for wages comes from the calendar of #16. Until that exists, a game day is 24 game hours of the session clock.
- **Related issues in this triage run**:
  - #16 (time of day and date): wages and wear are tied to game time.
  - #17 (money, running costs): the mechanic wage is a running cost.
  - #18 (resort value): breakdowns will later lower visitor satisfaction.
