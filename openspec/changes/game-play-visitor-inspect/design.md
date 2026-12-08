# Design

## Context

See proposal.md for the motivation. What exists today (observed in `game/Assets/Mogul`):

- `Mogul.Simulation.Visitors.Visitor` holds kind, group, sex, sport, skill, appearance seed, rental flag, home, stay, passes, agent state (`VisitorState`: Expected, InAccommodation, Walking, Queueing, Riding, Skiing, InVenue, Stuck, Leaving), position, node/edge, route, `VenuesLeft` and `VenueId`. `VisitorGroup` holds kind, home, stay and arrival time. There is no name, budget, patience, mood or thoughts.
- `VisitorSystem.Agents` has clear event points: `Arrive`, `Join` (queue), `Board` (rider leaves the queue), `Travel` (edge starts: skiing, riding, walking), `BecomeStuck`/`ClearStuck`, the venue entry in `StepVisitor`, `SendHome`, `Homeward` and `Night`.
- Visitors are drawn GPU-instanced (`VisitorRenderer`, `VisitorRenderSource`) without colliders. `WorldSelection` raycasts the Selectable layer and hands a `SelectionTarget(SelectionKind, id)` to `WorldSelectionHub`; `DetailsPanel` hosts an `IDetailsContent` per kind.
- `CameraRig` orbits a focus point and has `FocusOn(float2)`.
- The Resort menu gets entries through `ResortMenu.AddEntry(new ResortMenuEntry(...))`; the Resort value panel is a left-anchored panel opened from there.
- `SaveFormat.Current` is 12 on `development` (other open changes also bump it).

## Goals / Non-Goals

**Goals:**
- A small, deterministic mood and thought model fed only by events the simulation already has.
- Pick a visitor reliably by touch, even far away, without colliders on thousands of visitors.
- A visitor panel that reads like a person, and a feed that turns many thoughts into a few actionable lines.

**Non-Goals:**
- Mood changing behaviour (leaving queues, going home early) or reputation.
- Hunger, warmth, energy, preferences or price judgement per purchase.

## Decisions

### 1. Identity fields

- **Name:** `VisitorNames` holds 40 first names per sex (Alpine-European mix) and the letters A–Z without Q, X, Y. The name is computed from the visitor's `AppearanceSeed` with its own hash (no stored string), so it is stable and costs nothing to save. Display: `"Lena K."`.
- **Patience:** a byte 0–100 drawn at creation from the visitor's own seeded stream: uniform 20–90, solo visitors +10 (capped at 100). Accepted wait = 5 + 0.15 × patience minutes.
- **Budget:** `VisitorGroup.Budget` (enum Economy, Standard, Premium, Luxury). Stay groups: the accommodation's budget mix as defined by `game-play-chalets-guesthouses-hostels` (#51): Regular apartment or hotel 50 % economy / 50 % standard, Luxurious 50 % premium / 50 % luxury, lodging per its catalogue. Day-visitor groups: standard. If #51 is archived first, this change reuses its field and only adds the day-visitor default; if this change lands first, #51 reuses this field. Both define the same mix, so either order gives the same result.

### 2. Mood model

`VisitorMood` keeps `Mood` (0–100, float, clamped). Start: stay guests 65 on arrival day, day visitors 60. Overnight (`Night`) a stay guest's mood moves halfway back towards 65, so one bad day does not stick for a week. Events apply deltas (all in `VisitorTuning`, starting values):

| Event | Where | Delta | Thought (key) |
|---|---|---|---|
| Boarded after a wait > accepted wait | `Board` | −(2 + minutes over accepted ÷ 2), max −12 | "Waited {m} minutes at {lift}." (`LongWait`, lift) |
| Boarded after a wait ≤ 2 min | `Board` | +1 | "Walked straight onto {lift}." (`ShortWait`, lift), at most once per lift per day |
| Finished a run on a slope they enjoy (`VisitorSkills.Enjoys`) | end of a ski edge into an end zone | +3 | "Great run on {slope}." (`GoodRun`, slope) |
| Finished a run on a slope they can ski but don't enjoy | same | −1 | "{slope} is too easy for me." / "{slope} was a bit hard." (`DullRun`/`HardRun`, slope) |
| Became stuck | `BecomeStuck` | −15 | "I can't find a way on from {place}." (`Stuck`, place) |
| Lift they queue for or ride stops (breakdown or closure) | lift status change | −6 | "{lift} broke down while I was on it." / "{lift} stopped while I was queueing." (`LiftStopped`, lift) |
| Left a bar, restaurant or dancing | venue exit | +5 | "Lovely evening at {venue}." (`Venue`, venue) |
| Arrived at accommodation | `Arrive` | +3 when the nightly price ≤ value, −3 when it was above value but accepted | "Nice place, {building}." / "{building} is pricey." (`Arrival`, building) |

Wait time is measured from joining the queue to boarding. `game-play-lift-queues` (#40) adds `QueuedAt` on `Join`; this change uses it when present and otherwise adds the same field (same name, same meaning).

Mood bands: Delighted ≥ 80, Happy 60–79, OK 40–59, Unhappy 20–39, Miserable < 20.

Alternative: a needs-based model (energy, hunger, warmth). Rejected for now: it needs behaviour that does not exist yet and would double the scope.

### 3. Thoughts

`VisitorThoughts` is a fixed ring of 5 entries per visitor: `(time, kind, subjectKind, subjectId, value, positive)`; text is formatted on display from the kind and the subject's current name, so renaming a lift shows the new name and nothing is stored as a string. A thought with the same kind and subject as one written in the last 60 game minutes replaces that entry (time and value updated) instead of adding a new one, so a visitor lapping one lift does not fill the list.

Deterministic: events happen in the simulation step in visitor-id order, at every game speed, so the same save and commands give the same thoughts.

### 4. Feed

`ThoughtFeed` (simulation) counts thoughts written by visitors currently in the resort in the last 24 game hours, keyed by `(kind, subjectKind, subjectId)`. It keeps a per-hour bucket array (24 buckets) per key, so old thoughts drop out by rolling buckets, not by scanning visitors. Each entry shows a summary text ("Waited too long at Dorfbahn"), the count of distinct visitors, the average value where it makes sense ("avg 17 min"), and positive or negative. The panel shows up to 8 negative and 8 positive entries, highest count first, ties by kind order then subject id. Show me calls the existing focus-on-location path for the subject's position (lift base station, slope start, building, stuck place).

The panel is a left-anchored panel opened from Resort ▸ **What visitors say**, laid out like the Resort value panel (Close button, tap outside, Escape), refreshed at most twice a second while open.

### 5. Picking

`WorldSelection.PointerUp` (tap, not drag, not blocked) first asks a new `VisitorPicker`: project every drawn visitor's position (plus 0.9 m for the body centre) to screen, keep those within a 22-reference-pixel half-size square around the tap (44×44 px target scaled like the UI), choose the nearest to the tap, ties by nearer to the camera then lower id. 500 visitors × a projection is well under the frame budget and only runs on a tap. When a visitor is picked it is selected as `SelectionKind.Visitor`; otherwise the existing collider raycast runs. Visitors inside buildings are not drawn and cannot be picked (their group members' panel or a future visitors list reaches them).

### 6. Visitor details content

`VisitorDetailsContent : IDetailsContent` builds rows with `DetailsRows.Row`:

- Header: name; sub-line "Skier · Intermediate" / "Snowboarder · Beginner"; kind "Stay guest" / "Day visitor".
- Mood: band word and a bar (with the number); band also has an icon so it is never colour only.
- Activity: from `VisitorState` plus the subject ("Queueing at Dorfbahn", "Riding Dorfbahn", "Skiing Wiese", "Walking to Dorfbahn", "In Hotel Alpenrose", "At Bar Edelweiss", "Stuck near Wiese", "Leaving").
- Budget.
- Day plan: home ("Hotel Alpenrose" / "Parking lot P1"), stay ("Day 3 of 7, leaves 14 Jan") or "Leaves today", and today's remaining steps derived from existing state: going out time (if not yet out), "Skiing until 16:00", evening venues left ("Evening out: 2 venues") and "Home by 21:00" — or "Staying in today" after 16:00 arrival.
- Spending: this stay and today, in Taler. Payments made per group (nights, passes) are split equally over its members; venue spending goes to the visitor who paid. Two counters per visitor; today's resets at midnight.
- Thoughts: latest five, newest first, "10:42 — Waited 18 minutes at Dorfbahn."
- Group: other members as 44 px buttons by name; tapping one selects them.
- Buttons: Follow / Stop following, Close.

When the selected visitor leaves the resort (removed from the registry), the panel closes.

### 7. Follow camera

`CameraRig` gets a follow target: a function returning the target's ground position or null. Each frame while set, the focus moves toward it with the same smoothing as other focus moves (frame-rate independent). Zoom, rotate and tilt work as before; any pan input (drag, keys, on-screen pan buttons) clears the target. A `FollowChip` (top centre, below the HUD row, inside the safe area) shows "Following {name}" and a 44 px Stop button while a target is set. While the visitor is inside a building the target returns the building's entrance position and the chip reads "{name} is in {building}". Selecting another object, opening a build tool, Escape (when no panel is open to close first) or the visitor leaving the resort clears it. Closing the details panel does **not** stop following.

### 8. Saving

`VisitorSnapshots` adds per visitor: patience (byte), mood (float), thoughts (5 entries), spent today, spent this stay, `QueuedAt` (if not already added by #40); per group: budget (if not already added by #51). `SaveFormat.Current` goes to the next free version at implementation time. Older saves: patience and budget are drawn deterministically from the visitor's or group's id, mood starts at the start value, thoughts are empty, spending 0. The feed is rebuilt from loaded thoughts (only the five per visitor survive, which is acceptable).

## Risks / Trade-offs

- [Mood without consequences may feel decorative] → It is the base for later behaviour (leaving queues, day ratings); the panel and feed already make it useful as diagnosis.
- [Overlapping fields with #40 and #51] → Same names and meanings; the task notes tell the implementer to check what is on `development` first.
- [Picking among dense crowds picks the wrong visitor] → Nearest-to-tap with a small target; group buttons and the feed's Show me help reach the right one.
- [Feed text duplicates the resort value reasons] → The feed is per-place and per-visitor; resort value stays the source of truth for reputation.

## Open Questions

- Should end-of-day mood become a day rating that feeds reputation (`docs/visitors.md` §8)?
- Should tapping the Visitors pill open What visitors say instead of a Resort menu entry?
- Should following continue overnight, or stop when the visitor goes home in the evening?
- Should the player be able to name or bookmark a favourite visitor?
