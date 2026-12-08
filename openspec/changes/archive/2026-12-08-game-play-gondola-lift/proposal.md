# Proposal

> GitHub issue: [#38 [Game] - Gondola lift (8–10 seat cabins)](https://github.com/hexmasternl/mogul/issues/38)

## Why

The gondola is tier 5 of the lift ladder (game plan §6, `docs/lifts.md` §2): enclosed detachable cabins on one rope, fast, high capacity, usable in bad weather and by visitors without skis, and able to carry people down as well as up. It is the lift that links the valley and the villages to the mountain, and a milestone in the game plan (§13, "Build a gondola to the summit"). The game has tow lifts, fixed-grip chairs and detachable chairs, but no gondola: no type values, no models, no behaviour, no price and no way to build one. `docs/lifts.md` and `docs/emergency-services.md` already describe it.

## What Changes

- **Two gondola types** as data: **Gondola 8** (8 seats) and **Gondola 10** (10 seats), at a maximum line speed of 6.0 m/s, a cabin every 12 s at full speed (2,400 and 3,000 people per hour), line limits (1,000–5,000 m in total, 300–3,500 m per section, 45° steepest gradient, 400 m longest span), comfort 90, weather exposure 0.1, a wind limit of 80 km/h for the later weather change to read, and both-way riding.
- **Gondola behaviour on a given line**: one cable loop at line speed; cabins clamped on the line, detaching in each station, slowing to walking pace (0.3 m/s at full speed) on the station conveyor with their doors open, turning and re-attaching. An **optional mid-station** on the straight line where cabins pass through slowly, so visitors can get on and off there in both directions. Smooth starting and stopping, cabin swing, even spacing, repeatable motion.
- **3D models** in the alpine style: base (drive) station, top (return) station and a mid-station, all with an enclosed cabin rail and a cabin parking rail; towers of 8–40 m with support and compression heads; a cabin per type with doors open and closed and benches with sitting points; the cable. One cabin colour per lift, chosen from six palette colours.
- **Gondola build tool**: Lifts in the build menu offers Gondola 8 and Gondola 10 next to the tow lifts. Building follows **base station → towers → end station**: the player confirms the base station, places towers one by one up a straight line (the game sets each tower's height), can mark one point as the mid-station, then places the end station. Every step has a preview with **Confirm**, **Back** and **Cancel**, live figures, price and reasons for every problem, by mouse, touch or keyboard.
- **Riders**: skiers queue and ride up as on other lifts. Because a gondola carries people both ways, a visitor at a gondola's top or mid-station with no slope they can ski down may ride down instead, and a gondola counts as a way down for the lift choice.
- **Economy and upkeep**: gondola entries in the price list (above the detachable Eight; a mid-station costs one more station), a wear rate of 1.4% per running hour, the line speed control in the lift panel (1.0–6.0 m/s, as for detachables), and the cabin colour in the lift panel.
- **Research lock hook**: each gondola type carries a research id. The type choice shows a locked type disabled with "Needs research". Until the research system (#34, #35) exists, nothing is locked.
- **Docs**: `docs/lifts.md` §2–§4 get the gondola values, the station speed and the mid-station build step.

Not included: the cable car (#39), lift queues and queue-time feedback (#40), wind and weather closures (#43), pedestrians and non-skiers as visitors, mountain restaurant trips, angle stations (a bend in the line), more than one mid-station, adding or removing cabins, the cabin garage, and the research tree itself. This change goes beyond the MVP scope (game plan §15 lists only drag lifts); it is asked for in the issue.

## Capabilities

### New Capabilities

- `gondola-catalogue`: the two gondola types as data: seats, line and station speed, cabin spacing, capacity, ride time, cable gauge, line and section limits, comfort, weather exposure, wind limit, both-way riding and the research id.
- `gondola-models`: what gondolas look like: base, top and mid-stations with cabin rail and parking rail, towers with support and compression heads, cabins per type with doors and sitting points, cabin colours, the cable, scale, levels of detail and materials.
- `gondola-operation`: how a gondola runs on a given line: cable and wheels, detaching and slowing in every station including the mid-station, door poses, spacing, starting and stopping, swing, cabin colour, riders up and down, and repeatable motion.
- `gondola-build-tool`: how the player builds a gondola: choosing the type, base station, towers, optional mid-station, end station, live preview and checks, price, confirm and cancel, by mouse, touch and keyboard, and saving the result.

### Modified Capabilities

- `tow-lift-build-tool`: the lift type choice that Lifts opens also lists Gondola 8 and Gondola 10, and shows locked types disabled.
- `build-costs`: the price list covers the gondola types, gondolas cost more than every detachable chairlift, and a mid-station adds one station price.
- `lift-condition`: gondolas have a condition and wear at 1.4% per running hour.
- `lift-speed-control`: gondolas get the − and + speed buttons, with the same capacity, running cost, wear and saving rules as detachable chairlifts.
- `object-details-panel`: the lift panel of a gondola shows its mid-station, both-way riding and the cabin colour choice.
- `visitor-movement`: a gondola is a way down; visitors may ride a gondola down and may get on and off at its mid-station.

## Impact

- **Simulation** (`Mogul.Simulation`): new `Lifts/Gondola/` (catalogue, line record with optional mid-station, station track with speed profile, running state, line figures, riders both ways) on top of the shared `Lifts/Cable/` core, reusing the detachable track and speed profile where they fit. `LiftRegistry`, the network graph for visitor routing, `LiftWearTable`, `DefaultPrices` and the save snapshot learn about gondolas. Save format goes up one version.
- **Tools** (`Mogul.Tools`): a gondola build tool next to `TowLiftBuildTool`, sharing the type choice, step bar and preview rules; a line checker for gondolas.
- **Presentation** (`Mogul.Presentation`): a gondola view (stations, towers, cable, instanced cabins with doors and colour) and the lift panel additions.
- **Content**: Blender sources in `art/blender/lifts/gondola/` (LFS), FBX, prefabs and materials under `game/Assets/Mogul/Content/.../Lifts/Gondola/`, and a `GondolaSandbox.unity` dev scene.
- **Depends on** the detachable chairlift work (shared cable core, tower kit, detachable track); on the research system (#34, #35) only for the lock, which stays open until then; on lift queues (#40) and weather (#43) only for features they add later.
- **Docs**: `docs/lifts.md` §2–§4.

## Assumptions & open questions

Carried over from the issue triage:

- **Two types, 8 and 10 seats.** The issue asks for "8-seat and 10-seat cabin"; they are modelled as two types like the detachable Quad, Six and Eight, so they can be priced and unlocked separately.
- **Capacity.** A cabin every 12 s at 6 m/s (72 m spacing) gives 2,400 p/h (Gondola 8) and 3,000 p/h (Gondola 10), inside the issue's 2,400–3,000 p/h and the 10–15 s interval of `docs/lifts.md`.
- **Length.** The issue says "max length ~3.5 km", `docs/lifts.md` says 1,000–5,000 m. Assumed: each section between two stations is at most 3,500 m, and a line with a mid-station may be up to 5,000 m in total.
- **Station speed.** `docs/lifts.md` says gondolas slow to "walking speed" for boarding on foot. Assumed one twentieth of the line speed, 0.3 m/s at full speed; open question for balancing.
- **Mid-station.** At most one, on the straight line (no angle station), placed during the tower step. The cable runs through it as one loop. Visitors can get on and off there in both directions.
- **Wind limit "higher than chairs".** No wind rule exists yet (weather issue #43). The catalogue holds 80 km/h for the gondola; the weather change sets the chairlift limits below it and adds the closures.
- **Pedestrians and non-skiers.** Non-skiers are not simulated yet. This change gives the gondola both-way riding and lets skiers ride it down; walking visitors, sledgers and restaurant guests use it once those visitors exist. Open question: should walking visitors come with this change?
- **Research lock.** No research system exists. Each type carries a research id and the type choice can show a type as locked; until #34/#35 land, gondolas are buildable from the start of a game. Open question: which research item unlocks them, and is the Gondola 10 a separate item?
- **Recolour.** One colour per lift for all its cabins, chosen from six palette colours in the lift panel; a new gondola gets the first colour.
- **Prices and wear.** Prices sit above the detachable Eight in every column; exact Taler values are set during apply and tuned later. Wear is 1.4% per running hour (detachable 1.2%), matching `docs/emergency-services.md` ("a busy gondola about 3% a week" is the slower weekly rate of a lift that runs a few hours a day with maintenance).
- **Towers placed by the player.** The game sets each tower's height for clearance, and a "Fill in towers" button adds towers where a span is too long or the cabins come too close to the ground, so the player does not have to place every tower by hand.
