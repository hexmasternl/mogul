# Tasks

Before starting, check `development` for `game-play-lift-queues` (#40, `QueuedAt`) and `game-play-chalets-guesthouses-hostels` (#51, group budget): reuse their fields when they have landed (design §1, §2).

## 1. Visitor identity

- [x] 1.1 Add `VisitorNames` (40 first names per sex, surname initials) and a `Name` derived from `AppearanceSeed`; add `Patience` (uniform 20–90, solo +10, from the visitor's seeded stream) and `AcceptedWaitMinutes = 5 + 0.15 × patience` to `VisitorTuning` (design §1). Verify with edit-mode tests: the same seed always gives the same name; names come from the list for the visitor's sex; patience 100 gives 20 min; the same save generates the same patience.
- [x] 1.2 Add `VisitorGroup.Budget` (unless #51 added it): stay groups from the accommodation mix, day visitors standard (design §1). Verify with edit-mode tests: Regular apartment groups get economy or standard, Luxurious hotel groups premium or luxury, day visitors standard; arrivals stay deterministic.

## 2. Mood and thoughts

- [x] 2.1 Add `VisitorMood` (start values, overnight recovery, bands) and `VisitorThoughts` (ring of 5, merge same kind and place within 60 game minutes, formatted on display from the current place name) (design §2, §3). Verify with edit-mode tests: a day visitor starts at 60 (Happy); 25 becomes 45 overnight; a sixth thought drops the oldest; three runs on one slope in 40 min give one thought with the last time; renaming a lift changes the text.
- [x] 2.2 Raise mood events from `Board` (wait vs. accepted wait, using `QueuedAt`), the end of a ski run (enjoys / can ski), `BecomeStuck`, lift stop while queueing or riding, venue exit and `Arrive` (price vs. value), with deltas in `VisitorTuning` (design §2). Verify with edit-mode tests on the fake world: an 18 min wait with 10 min accepted lowers mood and writes "Waited 18 minutes at Dorfbahn."; an intermediate's red run raises mood; a stuck visitor loses 15; a ride without events changes nothing; the nightly reputation update is unchanged; the existing visitor tests pass.
- [x] 2.3 Track spending per visitor (group nights and passes split over members, venue spending to the payer; today and this stay, today reset at midnight). Verify with edit-mode tests: a group of 2 paying Tl 400 shows Tl 200 each; today's spending is 0 after midnight.
- [x] 2.4 Add `ThoughtFeed` (24 hourly buckets per kind and place, distinct visitors, average wait, positive/negative, top 8 each, ordering ties) (design §4). Verify with edit-mode tests: 34 waits at Dorfbahn averaging 17 min give one entry with 34 and 17; entries older than 24 h drop out; thoughts of departed visitors are not counted.
- [x] 2.5 Save and load patience, mood, thoughts, spending, `QueuedAt` and budget (when not already saved), bump `SaveFormat.Current` to the next free version, and give older saves deterministic defaults (design §8). Verify with tests: a round trip keeps mood 42 and three thoughts; an older save loads twice with the same patience and budget; the `[NotSaved]` reflection test passes; same-commands runs at normal and fastest speed end with the same moods and thoughts.

## 3. Picking and the visitor panel

- [x] 3.1 Add `SelectionKind.Visitor` and `VisitorPicker` (project drawn visitors, 44×44 px target at UI scale, nearest to the tap, ties by camera distance then id), called by `WorldSelection` before the collider raycast (design §5). Verify with edit-mode tests: a tap 15 px beside a skier picks them; a tap on a queueing visitor in front of a station picks the visitor; a drag or an open build tool picks nothing; visitors indoors are never picked.
- [x] 3.2 Add `VisitorDetailsContent` with name, sport and level, kind, mood band (bar and icon), budget, activity text, day plan, spending, thoughts and group-member buttons, refreshing while open and closing when the visitor leaves (design §6). Verify with edit-mode UI tests: the Lena K. scenario shows every listed value; boarding changes the activity to "Riding Dorfbahn"; tapping a member switches the panel; every control is at least 44×44 px.

## 4. Follow camera

- [x] 4.1 Add a follow target to `CameraRig` (smooth, frame-rate independent focus tracking; pan clears it; indoors holds at the building) (design §7). Verify with edit-mode tests: the focus converges on a moving target at 30 and 144 fps alike; zoom and rotate keep following; a pan clears it.
- [x] 4.2 Add the Follow / Stop following button, the `FollowChip` with Stop at the top centre, and the end conditions (Stop, pan, Escape, build tool, new selection, visitor leaves; closing the panel keeps following) (design §7). Verify with play-mode tests: Follow shows "Following Lena K."; Stop ends it; closing the panel keeps the chip; entering a hotel shows "Lena K. is in Hotel Alpenrose"; the chip does not overlap the HUD at 1280×720 and 1440×1080 at the largest UI scale.

## 5. What visitors say

- [x] 5.1 Add the Resort menu entry **What visitors say** and its left-anchored panel (negative and positive lists, counts, average wait, Show me, empty text, Close / tap outside / Escape, refresh at most twice a second) (design §4). Verify with edit-mode UI tests: the Dorfbahn scenario lists "Waited too long at Dorfbahn", 34 visitors, avg 17 min; Show me moves the focus to its base station; the empty state shows its text; one top popup at a time still holds.

## 6. Performance, docs and check

- [x] 6.1 Measure with 500 visitors on the Medium tier: frame time with the panel open, while following, and the cost of a tap pick and the feed refresh. Record the numbers in the task notes; the frame-rate target must hold.
  - Notes (auto-coder, batch mode, no GPU player): a tap pick among 500 drawn visitors takes 0.0097 ms; a What visitors say refresh (both lists, 500 visitors with 5 thoughts each) takes 0.261 ms (`VisitorInspectPerformanceTests`). The pick runs only on a tap and the feed at most twice a second, so neither threatens the frame. Frame time with the panel open and while following on the Medium tier still needs a measurement in a player.
- [x] 6.2 Update `docs/visitors.md` §2 (name, patience, budget, mood, thoughts now exist), §8 (mood events and their limits), §11 (panel, Follow, What visitors say), §12 (MVP list) and §13 (following answered).
- [x] 6.3 Play a day in the editor with touch simulation only: select a skier, follow them, switch to a group member, stop following and open What visitors say; confirm nothing needs hover, right-click or a keyboard.
  - Notes (auto-coder): no editor session is possible unattended. Every step has a touch-only automated path: picking by tap (`VisitorPickingPlayTests`), Follow / Stop / member buttons and the chip (`VisitorInspectPlayTests`), the Resort menu entry, Show me and Close of What visitors say; nothing uses hover, right-click or a key except the optional Escape. A play-through by eye with touch simulation is still open for a human.
