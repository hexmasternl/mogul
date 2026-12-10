# Proposal

> GitHub issue: [#36 [Game] - Grow the play area: unlock the next mountain area through requirements and a land purchase](https://github.com/hexmasternl/mogul/issues/36)

## Why

The play area never grows during play. `play-area-bounds` divides the map into named areas, reveals only the start area and can reveal the next one, but only the development buttons call the reveal, and the revealed set is not even saved. The core loop (game plan §4) ends in "unlock new areas", §11 says areas open through milestones and a land and permit purchase, and MVP item 8 (§15) asks for one area unlock. This change gives the player that step: meet an area's requirements, buy the land, and the mountain opens up.

## What Changes

- **Unlock offers:** one tunable table gives every area in the reveal order a list of requirements and a one-off land and permit price in Taler. The requirement kinds are lift count (optionally one lift family), slope count, best daily skier count, minimum reputation (0–100) and building count of a kind. A research kind is defined for later; the default table doesn't use it. Defaults cover all 5 lockable areas, from Lower slopes (Tl 750,000) to Summit (Tl 6,000,000).
- **Only the next area is offered:** that is the first unrevealed area in the reveal order. After the last area there is no offer.
- **Daily skier record:** the game counts the distinct visitors who ride at least one lift each game day, and keeps the best day as a record that never goes down.
- **Ready notification:** the first time all requirements of the offered area are met, an info notification says "<area> is ready to buy". It is sent once per area.
- **Expansion panel:** it opens from a new **Land** entry in the Resort menu and from a lock marker on the map. It shows the next area's name, size and height range, a requirement checklist with live progress, the price and **Buy land**. While it is open, the area's outline is drawn as a dashed line, and **Show on map** moves the camera there.
- **Buying:** Buy land works only when every requirement is met and the ledger can pay the price. It asks for Confirm / Cancel, charges the price once, reveals that area, and plays a skippable camera fly-over. Buying twice changes nothing.
- **Build tools follow the play area:** lift, building and parking placement now refuse ground outside the play area, as slope planning and flattening already do. Everything accepts a newly revealed area at once.
- **Resort level:** level = number of revealed areas (1–6), with a title per level. The Resort pill shows the level number and the Resort menu shows the title. Other systems can read the level and are told when it changes.
- **Saving:** the revealed areas, the daily skier record and the sent notifications are saved. The save format goes up one version, and older saves load with only the start area revealed.

Out of scope: desaturating all locked areas and the locked-areas overlay (#59), the general milestones and objectives panel (#37), research requirements in the default table (#34, #35), early purchase at a premium, extra map areas for other villages or mountains, and systems that use the level.

## Capabilities

### New Capabilities

- `area-unlocks`: unlock offers per area (requirements and price), requirement evaluation and the daily skier record, the ready notification, buying the next area, and saving this state.
- `expansion-panel`: the Expansion panel UI, the map lock marker and the dashed outline of the next area, the Confirm / Cancel purchase flow and the reveal fly-over.
- `resort-level`: the resort level and level titles derived from the revealed areas, its change notice, and how it is shown.

### Modified Capabilities

- `play-area-bounds`: the revealed areas are game state that is saved and restored, and every build tool refuses ground outside the play area.
- `resort-menu`: the Resort menu gets a **Land** entry, and the Resort pill shows the resort level.

## Impact

- **Code (simulation):** `Mogul.Simulation.Viewing.PlayArea` becomes owned by `GameSession` instead of the static `PlayArea.Current` set by `PlayAreaHost`, so it can be saved and is the same in tests. New `Mogul.Simulation.Progression` namespace with the offer table, the requirement evaluator, the daily skier record, `ResortLevel` and a `GameSession.BuyNextArea()` command charged through `Ledger.Charge`. Lift, building and parking placement checks get the `InPlayArea` test.
- **Content:** a new `AreaUnlockSettings` asset (offers and level titles), next to `PlayAreaSettings.asset`.
- **UI:** a new Expansion panel (uxml, uss, cs), a Land entry in `ResortMenuController`, a level badge on the Resort pill (`GameHud.uxml` / `.uss`), a lock marker and a dashed outline renderer in the presentation layer, and a camera fly-over in `CameraRig`.
- **Saving:** a new snapshot section, `SaveFormat.Current` 12 → next free version, with a migration.
- **Tests:** edit-mode tests for evaluation, purchase, double purchase, too little money, the final area, the level and saving; UI tests for the panel; one play-mode scenario.
- **Docs:** `docs/game-plan.md` §11 stays as it is. `docs/engine.md` "Limits and the play area" describes the session-owned play area and the unlock flow.
- **Related work:**
  - #37 (milestones panel) may later list the area requirements as objectives, and can read them from this capability.
  - #59 (map overlays) owns the locked-areas overlay and the desaturation of locked ground.
  - #34 and #35 (research) can add research requirements to the table once they exist.
  - #46 (finance panel) may show land purchases as their own line.
  - `game-camera-start-bounds` changes the camera's start bounds; this change doesn't touch them.
  - Other open changes (`game-play-open-to-public`, `game-hud-time-controls`) also bump the save format. Whichever lands later takes the next free version.

## Assumptions & open questions

- **Assumption:** the issue's star thresholds use the existing 0–100 reputation scale instead (2★ ≈ 40, 3★ ≈ 60), because the game has no stars.
- **Assumption:** the 6 levels follow the 6 areas of the current map: Bunny hill, Lower mountain, West flank, East flank, Upper mountain, Full mountain. The issue's "Linked ski area" (§11 step 6) needs more mountains on the map and is left out.
- **Assumption:** "daily skiers" is the best number of distinct visitors who rode a lift on one game day, kept as a record that never decreases.
- **Assumption:** requirements are checked live and again at purchase. Demolishing a lift can make an offer unready again, and the ready notification is not sent a second time.
- **Assumption:** the default table has no research requirement until the research tree lands.
- **Assumption:** buying works at any game speed, also while paused.
- **Assumption:** this change draws only the next area's dashed outline and a lock marker. Desaturating locked ground belongs to #59.
- **Open question:** should areas also be buyable early at a premium, skipping the requirements?
- **Open question:** should land purchases have their own line in the finance panel (#46)?
- **Open question:** are the default prices right for the Tl 1,000,000 starting balance? Tune them in play-testing.
