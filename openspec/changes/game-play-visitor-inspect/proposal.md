# Proposal

> GitHub issue: [#60 [Game] - Inspect a visitor: details panel with mood, thoughts, budget and day plan, Follow camera and visitor feed](https://github.com/hexmasternl/mogul/issues/60)

## Why

Visitors arrive, ski and go home, but the player cannot look at one of them. There is no way to see who a skier is, how they feel, what they plan or why they are unhappy, so the player only learns about problems through resort-wide numbers. `docs/visitors.md` §8 and §11 and game plan §9 and §14 call for tapping a visitor to open a details panel with their mood and thoughts, and §12 puts the tap-a-visitor panel and mood in the MVP. Several open changes (`game-play-lift-queues`, `game-play-ski-rental-and-shop`, `game-play-ski-patrol-rescue`, `game-play-parking-roads-shuttle`) work around "visitors have no mood yet"; this change gives visitors a mood and thoughts the player can read.

## What Changes

- **Visitor identity (new fields):** every visitor gets a name (first name and surname initial, from built-in lists per sex, drawn from the visitor's seed) and a patience value (0–100). Every group gets a budget (economy, standard, premium, luxury): stay groups from their accommodation's budget mix (as `game-play-chalets-guesthouses-hostels` defines it), day-visitor groups standard.
- **Mood and thoughts (new):** each visitor has a mood (0–100, shown as Delighted, Happy, OK, Unhappy or Miserable). Simulation events change it and write a short **thought** with its game time: lift-queue waits longer than their patience (or pleasantly short), runs on a slope they enjoy, being stuck, a lift breaking down or closing while they queue or ride, an evening at a venue, and arriving at their accommodation. Each visitor keeps their five latest thoughts. Mood is deterministic and saved. Mood does **not** feed reputation in this change.
- **Selecting a visitor (new):** with no build tool open, a tap or click within a 44×44 px screen target around a drawn visitor selects them; visitors win over structures under the same tap; a drag selects nothing. Picking works on simulation positions, because visitors are GPU-instanced and have no colliders.
- **Visitor details panel (new):** in the right-edge details panel: name, sport and skill level, kind, group members (tap to switch), budget, mood band and bar, current activity, day plan (home, stay day and departure, today's remaining steps), spending this stay and today, and the latest thoughts. Updates while open.
- **Follow camera:** a Follow button in the panel makes the camera's focus point track the visitor; a "Following <name>" chip with a Stop button shows while following. Pan, Stop, Escape, opening a build tool or another selection ends it; inside a building the camera holds at the building; leaving the resort ends it.
- **What visitors say (new):** a Resort menu entry opens a panel that groups the thoughts of visitors in the resort over the last 24 game hours by kind and place, with counts, split into positive and negative, each with Show me.
- **Saving:** names, patience, budget, mood, thoughts and spending are saved; the save format goes up one version and older saves load with deterministic defaults.

Out of scope: mood feeding reputation, day ratings or early leaving; hunger, warmth, energy breaks and preferences; thoughts about individual purchases other than accommodation; a visitors statistics panel and charts; the guest-density overlay (#59); following a visitor across days with a journal.

## Capabilities

### New Capabilities

- `visitor-mood`: per-visitor mood, patience and the thoughts that simulation events write, with their limits, determinism and saving.
- `visitor-inspection`: picking a visitor in the world, the visitor details panel and its contents, and the Follow and Stop controls.
- `visitor-feed`: the What visitors say panel that groups the thoughts of everyone in the resort.

### Modified Capabilities

- `visitor-arrivals`: visitors get a name, and every group a budget (day visitors included).
- `camera-navigation`: the camera can follow a selected visitor, and panning ends following.

## Impact

- **Code:** `Mogul.Simulation.Visitors` (`Visitor` gets name seed, patience, mood, thoughts ring, spent today/this stay; `VisitorGroup` gets budget; new `VisitorMood`, `VisitorThoughts`, `VisitorNames`, `ThoughtFeed`; mood events raised from queue boarding, slope completion, stuck, lift stop, venue visit and arrival in `VisitorSystem.Agents`/`Generator`), `Mogul.Simulation.Viewing` (`SelectionKind.Visitor`), `Mogul.Presentation.Selection` (screen-space visitor picking before the collider raycast), `Mogul.Presentation.Camera` (`CameraRig` follow target), `Mogul.UI.Details` (`VisitorDetailsContent`), `Mogul.UI.Hud`/`UI.Game` (follow chip, What visitors say panel, Resort menu entry), saving (`VisitorSnapshots`, `SaveFormat.Current`).
- **Other changes:** overlaps the stay-group budget of `game-play-chalets-guesthouses-hostels` (#51) and the `QueuedAt` time of `game-play-lift-queues` (#40); whichever lands second reuses the other's field (see design).
- **Docs:** `docs/visitors.md` §2, §8, §11 and §12 (name, patience, mood, thoughts and the follow camera now exist; §13 open question on following answered).
- **Performance:** picking and the feed must keep the frame-rate target with 500 visitors.

## Assumptions & open questions

- **Assumption:** mood is shown and writes thoughts but does not change reputation, so queues and services are not counted twice next to the resort value. **Open:** should end-of-day mood become a day rating that feeds reputation later (`docs/visitors.md` §8)?
- **Assumption:** the stay-group budget is the one #51 adds; if this change lands first it adds the same field and mix. Day visitors are standard until a day-visitor budget model exists.
- **Assumption:** patience gives an accepted wait of 5 + 0.15 × patience minutes (5–20 min); all mood deltas are tunable starting values.
- **Assumption:** names are first name plus surname initial, from fixed lists per sex, drawn deterministically from the visitor's seed.
- **Assumption:** the feed is a Resort menu entry ("What visitors say"). **Open:** should tapping the Visitors pill open it instead?
- **Assumption:** a tap that hits both a visitor's target and a structure selects the visitor.
- **Open:** should following continue overnight and into the next day, or stop when the visitor goes home in the evening?
