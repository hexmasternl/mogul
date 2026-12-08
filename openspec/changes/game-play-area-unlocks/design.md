# Design

## Context

See proposal.md for the motivation. These parts of the current code shape the approach:

- `Mogul.Simulation.Viewing.PlayArea` holds the areas and the revealed set. It has `Reveal`, `RevealNext`, `ResetToStart`, `Contains`, `ClosestPointInside` and a reveal event. It is created by `PlayAreaHost` (presentation) from `PlayAreaSettings.asset` and published as the static `PlayArea.Current`. `CameraRig` clamps to it, and `GameSession.InPlayArea` reads it for slope planning and flattening. The revealed set is not part of the save.
- Lift, building and parking placement don't ask `InPlayArea`.
- Money changes only through `Ledger`. `Charge(Quote)` takes exactly the quote when `CanAfford` says Ok, and refuses when the price exceeds the balance or the balance is negative.
- Reputation is 0–100 (`resort-reputation`), updated nightly. `ResortValueService` notes that no daily visitor peak is recorded yet.
- Saving uses `SaveSnapshot` / `SaveFormat` (current version 12) and a `[NotSaved]` reflection test, which catches state that is neither saved nor declared not saved.
- The UI is UI Toolkit. The Resort menu (`ResortMenuController`) already enforces one top popup at a time, and `player-notifications` provides the drawer.

## Goals / Non-Goals

**Goals:**
- Unlock rules live in the simulation, are deterministic and can be tested in edit mode without a scene.
- One settings asset holds all offers and level titles, so designers can tune them without code changes.
- The play area becomes session state that is saved like every other piece of game state.

**Non-Goals:**
- Fog or desaturation of locked ground, and the locked-areas overlay (#59).
- A general objectives system (#37). The requirement evaluator is written so #37 can reuse it, but this change builds no objectives UI.
- New areas or changes to the area outlines.

## Decisions

### 1. The session owns the play area

`GameSession` creates and owns the `PlayArea` from the play-area definition it receives at start, as it already does for its other registries. `PlayAreaHost` turns into an adapter: it loads the settings asset, hands the definition to the session, and points the camera at `session.PlayArea`. The static `PlayArea.Current` stays only as a read-only shortcut to the active session's play area during the transition, and is removed once nothing uses it.
*Why:* saving, purchases and tests all need the play area inside the simulation. A static owned by a MonoBehaviour leaks between tests and can't be saved.
*Alternative:* keep the static and save it from the presentation layer. Rejected, because it splits game state across layers and breaks the `[NotSaved]` reflection check.

### 2. Offers as data, requirements as small evaluators

`AreaUnlockSettings` (a ScriptableObject in `Content/Settings/`) lists `AreaOffer { AreaId, PriceTaler, Requirements[] }` and `LevelTitles[]`. A requirement is `{ Kind, Target, Filter }`, where `Filter` is a lift family or building kind id. A pure `RequirementEvaluator` maps each kind to a read of session state:

| Kind | Reads |
|---|---|
| Lifts | `session.Lifts` count, filtered by family |
| Slopes | slope network count |
| DailySkiers | `DailySkierRecord.Best` |
| Reputation | `Reputation.Value` |
| Buildings | building registry count by kind id |
| Research | always 0 until a research service exists, then its "done" query |

Validation at load: every reveal-order area has an offer, ids exist, targets are above 0, and the number of titles is at least the number of areas.
*Why:* the issue asks for one tunable table, and #37 can later reuse the same evaluator for objectives.

### 3. Daily skier record

`DailySkierRecord` keeps a `HashSet<VisitorId>` of visitors who boarded a lift today. Visitor ids are already stable. At day rollover (the same hook that closes the reputation day) it compares the count with `Best`, keeps the higher one, and clears the set. Lift boarding events feed it. Today's set is saved as a count plus the ids, so a save in the middle of a day continues exactly.
*Alternative:* sample the visitors pill count at its peak. Rejected, because that counts people in the resort, not skiers, and depends on the sampling moment.

### 4. Purchase as a session command

`GameSession.BuyNextArea(string expectedAreaId)` returns `AreaPurchaseResult { Ok, NotOnOffer, RequirementsNotMet, TooExpensive }`. It checks that `expectedAreaId` is still the offered area (this guards against the double-purchase case where a second confirm arrives after the reveal), re-evaluates the requirements, calls `Ledger.Charge(Quote.Single("land", price))`, and calls `PlayArea.Reveal` only when the charge is Ok. All of this happens in one simulation step, so there is no window between charging and revealing.

### 5. Resort level is derived

`ResortLevel.Value = PlayArea.RevealedCount`. The title comes from `LevelTitles[Value-1]`. The level-changed event is raised from the play area's reveal event, and is not raised by a load (the session suppresses reveal notices while it restores state, and then raises a single refresh for the UI).
*Why:* derived state can't get out of step with the play area and needs no save field.

### 6. Progress events and the ready notification

`AreaUnlockService` listens to the lift, slope and building registry change events, reputation updates, day rollover and reveals. On each of these it re-evaluates the offered area and raises `ProgressChanged`. When it is ready and the area isn't in `NotifiedAreas`, it raises the notification through the notification service and adds the area. Evaluation is cheap (a handful of counts), so there is no throttling.

### 7. Placement checks

The lift, building and parking placement validators get the session's `InPlayArea` predicate, as `FlattenCheck` already has. They test every footprint corner and every lift pole and station position, and report a new `PlacementIssue.OutsidePlayArea` with the text "Outside your land". Areas may touch, so a footprint across the edge of two revealed areas is valid when all its corners are inside the union.

### 8. UI

- **Expansion panel:** a UI Toolkit document anchored to the right edge, collapsible, built from the design system's panel and progress-bar styles. Size comes from `AreaDefinition.Area` (m² ÷ 10,000 = ha). The height range is sampled once from the height field on a 32 m grid inside the outline, and cached per area.
- **Confirm step:** an inline confirmation inside the panel (not a modal over the world), with Confirm and Cancel. The panel holds the area id it showed, and passes it as `expectedAreaId`.
- **Lock marker:** a screen-space button placed at the projection of the point on the play-area edge closest to the offered area's centroid. It is hidden when that point is off-screen.
- **Dashed outline:** a world-space line renderer draped on the terrain, sampled every 8 m, with a dash material from the design system's `ember` token. It is only active while the panel is open.
- **Show on map / fly-over:** `CameraRig` gets a scripted "look at" mode that lifts the play-area clamp until it ends. The fly-over is a 3–4 s eased move from the current view to a view framing the new area. Input during it only skips it.
- **Resort pill badge and Land entry:** they are added to `GameHud.uxml` and `ResortMenuController`. The Land entry's ready marker is a dot plus the text "Ready".

### 9. Saving

A new `ProgressionSnapshot` holds the revealed area ids, `DailySkierRecord` (best, today's ids) and `NotifiedAreas`. `SaveFormat.Current` goes from 12 to the next free version. Migration from older versions gives only the start area, best 0, today empty and no notified areas. On load, the play area is restored before the camera view is applied, so a saved view inside a bought area isn't clamped back.

## Risks / Trade-offs

- [Other open changes also bump the save format] → whichever lands later takes the next free number and chains its migration. This is noted in tasks.
- [Moving `PlayArea.Current` into the session touches the camera, the slopes and the debug panel] → keep the static as a forwarding property until every caller is moved. Existing play-area tests guard the behaviour.
- [Default prices may be wrong for the economy] → they are tunable values in one asset. Play-testing tunes them. This is an open question in the proposal.
- [Requirements re-evaluated live could flicker the ready state when the player demolishes and rebuilds] → the notification fires only once per area. The panel just shows the current state.
- [The lock marker might be hidden behind HUD panels] → it is placed inside the safe area and is skipped when it would overlap a HUD element's bounds.

## Migration Plan

The save format migration is in §9. No rollback is needed beyond the usual `.bak`. A save made with the new format can't be read by older builds, as with every format bump.

## Open Questions

- An early purchase at a premium can be added later as a second price per offer, without changing the specs here.
- Whether the finance panel (#46) shows land purchases on their own line can be decided when that panel is built. The ledger charge carries the "land" quote line already.
