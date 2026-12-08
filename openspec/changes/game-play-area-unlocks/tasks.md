# Tasks

## 1. Play area owned by the session and saved

- [ ] 1.1 Move the `PlayArea` into `GameSession` (created from the play-area definition at start), turn `PlayAreaHost` into an adapter that hands over the definition and points `CameraRig` and `CameraDebugPanel` at the session's play area, and keep `PlayArea.Current` only as a forwarding property (design §1). Verify that the existing play-area and camera-bounds tests pass unchanged, and add an edit-mode test showing that two sessions in a row don't share revealed areas.
- [ ] 1.2 Add `ProgressionSnapshot` with the revealed area ids, bump `SaveFormat.Current` to the next free version, and migrate older saves to the start area only. Restore the play area before the camera view, and skip and log unknown ids (design §9). Verify with tests: a round trip with Lower slopes revealed loads with Lower slopes, and a saved camera focus inside it is not clamped; a previous-format save loads with only the start area; an unknown id is skipped; the `[NotSaved]` reflection test passes.

## 2. Build tools respect the play area

- [ ] 2.1 Pass the session's `InPlayArea` predicate to the tow, chair and detachable lift placement checks (stations and poles), and to the apartment, hotel, food and drink, service building, ski school and parking placement checks, with a new `OutsidePlayArea` issue shown as "Outside your land" (design §7). Verify with edit-mode tests: an end station in Lower slopes is refused while only the start area is revealed and allowed after `Reveal("lower-slopes")`; a parking lot with one corner outside is refused; a footprint across two revealed, touching areas is accepted.

## 3. Unlock offers and requirement evaluation

- [ ] 3.1 Add `AreaUnlockSettings` (offers, requirements, level titles) with load-time validation, and the default asset with the values from `specs/area-unlocks` "Default offer values" and `specs/resort-level` "Level titles" (design §2). Verify with edit-mode tests: the default asset loads; each of the 5 offers matches the spec; settings missing an offer for a reveal-order area fail with an error naming that area; no default requirement is of the research kind.
- [ ] 3.2 Add `RequirementEvaluator` for all requirement kinds, and the offered-area query (first unrevealed area in the reveal order, or none) (design §2). Verify with edit-mode tests: a lift family filter counts only chair lifts; reputation 40 meets a target of 40; the research kind reports 0 and not met; with Lower slopes and East flank revealed the offered area is West flank; with every area revealed there is none.
- [ ] 3.3 Add `DailySkierRecord`, fed by lift boarding and closed at day rollover, and save its best count and today's ids in `ProgressionSnapshot` (design §3). Verify with edit-mode tests: one visitor riding three times counts once; a 40-skier day after a 180 best keeps 180; a save in the middle of a day and a load continue today's count exactly.

## 4. Progress, notification and purchase

- [ ] 4.1 Add `AreaUnlockService`: re-evaluate on lift, slope and building changes, reputation updates, day rollover and reveals; raise `ProgressChanged`; raise the "<area> is ready to buy" info notification once per area; and save `NotifiedAreas` (design §6). Verify with edit-mode tests: building the second lift reports 2 / 2 and raises `ProgressChanged`; meeting every Lower slopes requirement raises exactly one notification; demolish then rebuild raises none; after a save and load, meeting the requirements again raises none.
- [ ] 4.2 Add `GameSession.BuyNextArea(expectedAreaId)` with the results Ok, NotOnOffer, RequirementsNotMet and TooExpensive, charging through `Ledger.Charge` and revealing in the same step (design §4). Verify with edit-mode tests covering the spec scenarios: a successful purchase (Tl 900,000 → Tl 150,000, Lower slopes revealed, West flank offered); requirements not met; too little money; a negative balance; a double purchase with the same expected id; nothing left to buy after the final area.

## 5. Resort level

- [ ] 5.1 Add `ResortLevel` derived from the revealed count, with the title lookup and a level-changed event that is not raised during load (design §5). Verify with edit-mode tests: a new game is level 1 "Bunny hill"; buying Lower slopes gives level 2 "Lower mountain" and one event; loading a level 3 save raises no level-changed event.

## 6. UI

- [ ] 6.1 Add the Land entry to the Resort menu (below Settings, 44 px, ready marker as a dot plus "Ready"), the level badge on the Resort pill, and the "Level N · Title" status text in the Resort menu. Verify with edit-mode UI tests: Land closes the menu and opens the Expansion panel; the marker appears when the offer is ready; the badge reads 1 in a new game and 2 after a purchase; the HUD-fit test at 1440×1080 at the largest UI scale with level 6 passes.
- [ ] 6.2 Build the Expansion panel (name, size in ha, height range, price, balance, requirement rows with progress bar, "current / target" and met/unmet icon, Buy land with its disabled reason, the "whole mountain is open" state, close button and Escape), following the design system panel styles (design §8). Verify with edit-mode UI tests: a new game shows Lower slopes at Tl 750,000; a row goes from "1 / 2" to "2 / 2" while the panel is open; with Tl 700,000 Buy land is disabled with "Tl 50,000 missing"; after every area is bought there is no Buy land button; every button is at least 44×44 reference pixels.
- [ ] 6.3 Add the inline Confirm / Cancel step that passes the shown area id to `BuyNextArea`. Verify with edit-mode UI tests: Cancel, Escape and closing the panel charge nothing; Confirm charges once; a second Confirm sent after the reveal charges nothing.
- [ ] 6.4 Add the lock marker (a screen-space 44 px button at the play-area edge nearest the offered area, hidden with no offer) and the dashed outline of the offered area while the panel is open (design §8). Verify with a play-mode test: tapping the marker opens the panel; the outline is active only while the panel is open; with no area on offer the marker is hidden. Check by eye at 720p and 4K, in the day and night themes, and note the result in the task.
- [ ] 6.5 Add Show on map and the reveal fly-over to `CameraRig` (a scripted look-at that lifts the clamp until it ends, at most 4 s, skipped by tap, click or Escape without acting on the world). Verify with play-mode tests: Show on map moves the focus into Lower slopes and closing the panel brings it back inside the play area; after a purchase the fly-over ends with the focus inside the new area; a tap during the fly-over ends it and selects nothing.

## 7. Docs

- [ ] 7.1 Update `docs/engine.md` "Limits and the play area" (the session owns the play area, it is saved, the unlock settings asset exists, build tools check it). Verify that the text matches `specs/play-area-bounds` and `specs/area-unlocks` and that the links resolve.

## 8. Integration check

- [ ] 8.1 Write a play-mode scenario: start a new game, build 2 tow lifts and 3 slopes, set reputation to 40 and the daily skier record to 150 through test hooks, check that the ready notification appears, open the panel from the lock marker, buy Lower slopes with Confirm, then build a tow lift into Lower slopes, save, Continue, and check the level, the play area and that no second notification appears. Verify that the scenario passes in the editor test runner.

## Workflow follow-up

- Coordinate the save format number with `game-play-open-to-public` and `game-hud-time-controls`: whichever lands later takes the next free version and chains its migration.
- Tell #59 (map overlays) that the play area and the offered area are available through the session for the locked-areas overlay, and #37 (milestones) that `RequirementEvaluator` can be reused.
- Archive the change after review and implementation, and sync the specs to `openspec/specs/`.
