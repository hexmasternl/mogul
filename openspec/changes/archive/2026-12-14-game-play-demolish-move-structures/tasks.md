# Tasks

## 1. Structure identity and build values

- [x] 1.1 Add `Slope` and `ParkingLot` to `StructureKind` and `SelectionKind`, and record build dates for parking lots (design §1). Verify with edit-mode tests that both kinds round-trip through `StructureRef` ordering and the build date book.
  - Note: `ParkingLot` and both `SelectionKind`s already existed (parking-lot upgrade, slope details); `Slope` is appended to `StructureKind`. A slope records only its build date (no finance or collateral assignment; it refunds nothing). Tests written, run in final session pass.
- [x] 1.2 Add `BuildValueBook`, fill it from every build command with the quote total minus clearing, and add the price-list fallback per kind (design §2). Verify with edit-mode tests for the `structure-demolition` scenarios "Recorded value" and "Older save".

## 2. Resale rules

- [x] 2.1 Add `ResaleValue.Refund` and `ResaleValue.LiftFee` with the share table, condition factor and minimum fee (design §3). Verify with edit-mode tests for "New hotel", "Two years old", "Floor", "Worn lift", "Minimum fee", "No fee for a building" and "Slope".
  - Note: a game year is 365 game days. "No fee for a building" and "Slope" are tested on the quote in `DemolitionTests` (3.1). Tests written, run in final session pass.

## 3. Demolition core

- [x] 3.1 Add the `IDemolishable` adapters for every kind and the `Demolition` service with `GameSession.QuoteDemolition` and `GameSession.Demolish` (design §1). Verify with edit-mode tests for "Lift amounts", "Income" and "Cannot pay the fee".
- [x] 3.2 Add remove paths to every registry and raise `StructureRemoved`; subscribe running costs, build date and value books, maintenance jobs, visitor plans and footprint caches (design §6). Verify with edit-mode tests for "Running cost stops" and a test that demolishes one structure of each kind and runs a game day with no exception or dangling id.
  - Note (from game-play-slope-snow-markers 3.4): when a slope is removed, call `SlopeNetworkView.Remove(slopeId)` (on `StructureRemoved`, after the slope is out of the network). It removes the slope's strip, its number marker poles and any zone disc no other slope uses.
- [x] 3.3 Keep terrain, trees and rocks unchanged on removal and free the footprint (design §6). Verify with an edit-mode test for "Build on the old spot".
  - Note: 3.1–3.3 are one commit (the quote, removal paths and ground rule cannot compile apart). The adapters are one `DemolitionAdapter` (implementing `GameSession.IDemolishable`) built per kind. A positive refund books as Other income, the lift fee as Construction. Running costs need no subscription: they are read from the registries each hour. The details panel closes through `IDetailsContent.IsValid`. Views go through the new `StructureRemovalPresenter` (made by `SlopeNetworkView.Ensure`), which calls `SlopeNetworkView.Remove` for slopes; lifts go through `LiftRemoved`. "Build on the old spot" is tested with a second apartment (hotels have no build tool). Tests written, run in final session pass.

## 4. Network warnings

- [x] 4.1 Add `DemolitionImpact` comparing reachability before and after on a copy of the adjacency (design §4). Verify with edit-mode tests for "Stranded slope", "Lift without a way down", "Last loop" and "Nothing disconnected", and that a pre-existing dead end is not listed.
  - Note: the loop test is the direct one from the spec (a lift top, one slope, a lift queue). Slopes already closing for demolition count as gone. Tests written, run in final session pass.

## 5. Removing safely

- [x] 5.1 Add the lift `Demolishing` state: close queue, refuse opening, no wear, breakdowns, running cost or mechanic jobs, remove when empty; immediate removal for stopped or broken lifts (design §5). Verify with edit-mode tests for "Riders finish" and "Broken-down lift" on a tow lift, a chairlift and a gondola.
  - Note: the lift reuses the works emptying phase (new `LiftWorksKind.Demolition`), which already skips wear, breakdowns, running cost, mechanic jobs, inspections and reopening; the state code landed with 3.1–3.3. Riders finish is tested on a T-bar and a detachable chairlift, the broken-down case on a T-bar, a chairlift and a gondola (the gondola without riders: no test world fills one). Tests written, run in final session pass.
- [x] 5.2 Add the slope removal state: route planning ignores it, skiers on it finish, removed when empty (design §5). Verify with an edit-mode test for "Skiers finish".
- [x] 5.3 Put visitors inside or queuing for a demolished building at its entrance, and move or release cars of a demolished parking lot (design §6). Verify with an edit-mode test for "Restaurant guests" and a parking lot test.
- [x] 5.4 Re-house stay guests or refund their remaining nights (design §7). Verify with edit-mode tests for "Re-housed" and "Refunded", and that no night is overbooked.
- [x] 5.5 Move or dismiss mechanics and instructors of a demolished garage or ski school (design §7). Verify with an edit-mode test for "Last garage" and one where mechanics move to a second garage.
  - Note (5.2–5.5): the code landed with 3.1–3.3; the tests are one class, `RemovalStateTests`, so 5.2–5.5 are one commit. Decisions: a closing slope is refused in `SlopeAllowed`; cars without a free bay elsewhere drive off and their group keeps its day (home: the nearest other lot, if any); a group that is re-housed keeps what it paid, an unarrived group without room leaves without a refund (it has paid nothing yet); a moved mechanic keeps their id and gets a snowmobile at the new garage without a new first-day wage; instructors without room go with the school. Tests written, run in final session pass.

## 6. Move

- [x] 6.1 Add `GameSession.QuoteMove` and `GameSession.Move` that keep the id and state, clear the new spot, move vehicles and entrance targets and raise `StructureMoved` (design §8). Verify with edit-mode tests for "Move a hotel", "Guests stay" and "Garage vehicles".
  - Note: the own footprint is ignored by standing the entry off the map while the build tool's check runs, so every rule and reason is the build tool's own. The price has a new `QuotePartKind.Move` part ("move" in the step bar). Hotels and venues (no build tool yet) move without placement rules. Mechanics keep their home spot at the old forecourt until re-hired (their vehicles move with the garage). Tests written, run in final session pass.
- [x] 6.2 Add the relocate mode to every building placement tool and the parking lot tool: own footprint ignored, same rules and reasons, move price in the step bar, Confirm / Cancel (design §8). Verify with play-mode tests for "Move a hotel" (panel), "Overlapping its old spot", "Cancelled", "On a slope" and "Not enough money".
  - Decision: instead of a relocate mode inside each of the six build tools, one `MoveTool` (Tools) serves every building and the parking lot. It gets each tool's rules and reasons through `GameSession.QuoteMove` (which runs that tool's own check) and the tools' issue texts, shows a ghost cloned from the building's own view, the move price in the build step bar, 44 px rotate buttons and Confirm / Cancel (never click-to-place). The details panel reaches it through `StructureActions.MoveStarter`; it runs through the new `BuildToolRegistry.StartTool`. "Move a hotel" from the panel is tested with 7.2 (hotels have no view or tool yet); "On a slope" is an edit-mode test (`MoveTests.OnASlope_...`, a ski garden onto a built slope) since the game map has no slope at a known spot. Tests written, run in final session pass.

## 7. Details panel

- [x] 7.1 Make slopes and parking lots selectable and add their details contents (reuse the avalanche-control slope panel if it has landed). Verify with play-mode tests for "Tap a slope", "Tap a parking lot", "Slope panel" and "Parking lot panel".
  - Note: slopes and parking lots were already selectable (`WorldSelection`) with `SlopeDetailsContent` and `ParkingLotDetailsContent` registered in `GameSceneController`; this task only adds the tests. The tap checks are edit-mode tests on `SlopeNetwork.SlopeAt` and `GameSession.ParkingLotAt` (the same lookups `WorldSelection` uses), since the game map has no slope at a known spot. Tests written, run in final session pass.
- [x] 7.2 Add the Demolish button to every details content and Move to every building and parking lot content, at least 44 × 44 px, no hover or right-click. Verify with play-mode tests for "Demolish a bar", "No move for lifts" and "Touch only".
  - Decision: one `StructureActionsBlock` (UI/Details) holds Demolish, Move and the confirmation and is added to every details content (lift and slope without Move). The ski garden has no selection or details content yet, so it has no button; it can be demolished through `GameSession.Demolish`. Tested in edit mode (`StructureActionsPanelTests`) by building the contents directly. Tests written, run in final session pass.
- [x] 7.3 Add the demolition confirmation dialog (name, refund, fee, net, warnings, affected guests and staff, Confirm / Cancel, money check) and close the panel on Confirm. Verify with play-mode tests for "Cancelled", "Lift amounts", "Cannot pay the fee" and "Panel closes".
  - Decision: the confirmation is inline in the panel (not the shared `ConfirmDialog`, which shows one message line); Confirm re-reads the quote, is disabled with "Not enough money: Tl X needed." when the balance cannot cover a negative net, and raises `StructureActions.Demolished`, on which `GameSceneController` closes the panel. Tests written, run in final session pass.

## 8. Saving

- [x] 8.1 Add the new save version with build values and removal states, and the loader for the previous version (design §9). Verify with edit-mode tests for "Save while emptying", "Round trip" (moved bar) and the save-game round trip and unsaved-state tests.
  - Decision: format 39 adds a `DemolitionSnapshot` (build values, slopes emptying, and the next id of the apartment, hotel, lodging, venue, retail, amenity, service building, vehicle, ski garden, ski school, parking lot, slope and slope zone lists; the lift id was already saved), with an identity migration from 38. Lifts emptying for demolition are already saved as lift works and moved buildings by their footprint. Fixture `v39.mgl` written and the Refused fixtures rewritten by `SaveMigrationTests.WriteFixtures` (only that explicit test was run). Tests in `DemolitionSaveTests`; written, run in final session pass.

## 9. Docs and integration

- [x] 9.1 Update `docs/financial.md` §4 (resale share, lift fee, move price) and `docs/slopes.md` §5 (slope refund) to match the specs. Verify by reading both sections against `structure-demolition` and `building-relocation`.
  - Note: `docs/financial.md` §4 now describes the build value, the resale share by age, the lift condition and fee, the money check, slopes refunding nothing and the move price; `docs/slopes.md` §5 gets "Demolishing a slope" (no refund or fee, warnings, skiers finish, ground stays). Read against `structure-demolition` and `building-relocation`.
- [x] 9.2 Play through: build a T-bar, a slope and a hotel with guests, demolish the slope, move the hotel, demolish the T-bar with riders on it, save and load. Verify the balance changes match the confirmations and nothing is left behind.
  - Substitution: the manual play-through is replaced by the edit-mode test `DemolitionPlayThroughTests` (unattended session). It uses the rich save world with a tow lift with riders, its slopes and a hotel with guests; demolishes a slope, moves the hotel, demolishes the tow lift with riders on it, saves and loads, and checks that each step moves the balance by exactly the shown figures, the save round trip is identical, and the lift and slope leave no riders, queues, works, build value or network ends behind. Tests written, run in final session pass.

## Workflow follow-up

- After archiving, close issue #65 and move it to Done on the project board.
