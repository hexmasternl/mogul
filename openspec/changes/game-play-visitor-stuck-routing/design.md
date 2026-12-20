# Design

## Context

What exists on `development` today (`game/Assets/Mogul/Simulation/Visitors/`):

- `ResortNetworkBuilder.Build` makes the visitor graph: lift bases and exits joined by rides, zones joined by slope edges (start zone to end zone), junction edges from a junction zone along its host (`slope-junctions`), connections from a lift exit to the zone that contains it and from a zone to every lift whose entrance it contains, and walks (on the mountain only lift base to lift base and places within the walk radius; walks from or to a zone need both ends in the valley).
- `ComputeEasiestWayDown` fills one array per node: the hardest colour on the easiest way down. Lift bases, buildings, parking lots and bus stops are seeded as the bottom (−1) and ride edges are ignored. `CanGetDown(node, skill)` and `LiftAllowed(lift, skill)` read it; `VisitorSystem.Lessons` reads the array directly.
- `VisitorSystem.Agents`: `Decide` at a lift exit or zone calls `ChooseOnMountain`. It takes a random allowed slope (`SlopeAllowed`: open, colour within skill, and `CanGetDown(e.To)` or the end is a bottom), otherwise `BestStart` for a connected lift (`LiftUsable`: open and `LiftAllowed`), otherwise `PlanHome`. If all fail, `NoWay` keeps the visitor where they stand, retries every 30 s and calls `BecomeStuck` after `StuckWaitSeconds`.
- `Travel` sets `v.Node = e.To` when an edge is started. On a network rebuild a skier keeps their edge when `FindEdge(kind, refId)` finds one, otherwise they get `NearestNode(v.Position)`, the nearest node of any kind, and walk to it.

The issue reports visitors stuck mid-slope and inside a lift's zone. Reading the code gives four causes (see the proposal). This design fixes each one where it starts.

## Goals / Non-Goals

**Goals:**
- Visitors never ski into a zone they could not leave at their skill level.
- A zone on another slope's run and overlapping zones give visitors the way on the player sees.
- A skier whose slope changes mid-run goes on from where they are.
- Stuck stays the rule for real dead ends, with the same notification.

- A visitor never rides a lift whose top only leads, directly or further on, to slopes too difficult for them.
- A visitor who still ends up on a too-difficult slope skis on slowly and complains, instead of stopping.

**Non-Goals:** falls, side-slipping and slowing other skiers on a too-difficult slope, ski patrol help, the network validator's preview warnings, changing slope merging in the slope tool, connecting lift entrances just outside a zone, recalculating the table on closures (closures stay checked at decision time, as today).

## Decisions

### 1. A way-on table per skill level, with lifts judged by their top

Replace the single seeded minimax with one boolean "has a way on" per node for each level L in {none, green, blue, red, black} (none: only rides, connections and walks, no slope). For level L:

1. Seed: buildings, parking lots and bus stops have a way on. Every lift base starts as having one (optimistic).
2. Spread backwards to a fixpoint: a zone or lift exit has a way on when a connection, walk, or slope edge with colour ≤ L leads to a node that has one. A lift base has a way on when its ride leads to an exit that has one, or it walks to a node that has one.
3. Remove every lift base whose ride exit has no way on and that has no walk to a node with one, then go back to step 2. Repeat until nothing changes.

Starting the lift bases optimistic and only removing those that fail keeps loops on the mountain usable (a lift whose top slope leads back to its own base keeps a way on), which is today's behaviour. What changes is that a lift whose top has no way on at level L no longer counts as a way on for L, so neither does a zone whose only way on is that lift.

`EasiestWayDown[node]` stays and becomes the lowest level with a way on: −1 for none, a colour value, or `NoWayDown`. `CanGetDown`, `LiftAllowed` and the lessons code keep working unchanged. `SlopeAllowed` keeps `CanGetDown(e.To, skill)` and drops the `== −1` shortcut, which only let visitors into zones with an unusable lift.

The network is small (tens to a few hundred nodes); five fixpoints with a handful of removal rounds run in well under a millisecond and only on a network rebuild.

*Alternative:* let the visitor ride the unusable lift anyway when it is the only way on. Rejected: it breaks **Visitors stay within their skill** and only moves the trap to the top of the lift.

### 2. A way on from a zone that lies on another slope's run

For every ordinary zone Z (not a junction) and every slope S that doesn't start or end in Z and whose start zone doesn't overlap Z: when S's centre line passes through Z at a point of its run between its official start and 10 m above its official end, add a slope edge from Z to S's end zone, entered at the point where S's centre line leaves Z downhill (`StartAlong`), with the colour of S's run below that point (current colour, moguls included). This is the same edge a junction zone gets, so skiing, mountain stops and `TryMountainStop` work as they do for junctions.

The colour below a point is today only available for junction zones (`SlopeNetworkSource` asks `SlopeNetwork.RunColourBelow`). `ISlopeSource` gets a way to ask the current colour of a slope's run below any distance, and `SlopeNetworkSource` implements it with `RunColourBelow` and the mogul colour function it already takes. Test sources implement it from the slope colour.

The slope data, the slope tool, saving and the junction rules are untouched: this is how visitors read the network, not a new junction.

*Alternative:* make the slope tool merge a slope whenever its end zone lands on another slope. Rejected for this change: it changes the slope tool and save data, and it doesn't fix saves that already have such zones.

### 3. Overlapping zones are one place

Two zones whose circles overlap (centre distance below the sum of their radii) are one place for visitors. Zone A gets, for each zone B that overlaps it:

- a connection to every lift whose entrance lies in B (unless A already has one), glided to the queue entrance like today's zone-to-lift connection;
- a slope edge for every slope that starts in B, entered with a glide from where the visitor is to the slope's official start point before the run.

The links are added from the zones' own slopes and lifts only, never from links of the other zone, so visitors can't chain zones uphill. The way-on table (decision 1) includes these edges, so a slope into A counts as having the ways on of B too.

*Alternative:* a zone-to-zone glide edge. Rejected: it would allow chains through several zones unless the visitor remembers where they came from.

### 4. The visitor goes on from where they are

On a network rebuild, a skier whose slope edge is gone:

1. Looks for a slope edge whose strip (centre line ± half width) contains their position at a point of its run, with a colour below that point within their skill, and skis on along it from the nearest point (junction-style `StartAlong`).
2. Otherwise goes to the nearest zone or lift base that has a way on at their skill, and only then to the nearest node of any kind as today.

The skier's `Node` stays the end of the edge they ski (as `Travel` sets it now); every place that sets a skier down mid-slope (rebuild, mountain-stop return) uses the rule above, so `Decide` never runs for a node far from the visitor.

When every slope under them is above their skill, they ski on along the easiest one (lowest current colour below their point) as in decision 6, instead of walking to a zone.

### 5. Stuck only when no slope leads on at all

`NoWay`, the 30 s retry, `StuckWaitSeconds`, the per-place notification and `StuckPlaceName` don't change. With decisions 1 to 4 and 6 a visitor reaches `NoWay` only when no open slope of any colour, usable lift or way home exists from their node. The retry after a network change (already in place) picks up new ways on at once.

### 6. Skiing on when a slope is too difficult, and complaining

Route planning still never picks a slope above the visitor's skill while another way exists, and a lift is judged by the whole way on from its top (decision 1, so a lift whose green top slope only leads into a red-only zone is not ridden by beginners). A visitor can still end up on a too-difficult slope: moguls make the slope harder under them, the player reshapes or removes slopes mid-run (decision 4), or a closure leaves only a harder slope from where they stand.

- **At a place:** `ChooseOnMountain` keeps its order (allowed slope, usable lift, way home). Before `NoWay`, it takes the open slope from the node with the lowest current colour above the visitor's skill, preferring one whose end has a way on at that colour's level (any slope otherwise). No waiting first: the issue asks visitors to go on.
- **On a slope:** a skier whose slope's current colour rises above their skill while they ski it keeps their edge.
- **Pace:** while on a slope whose current colour is above their skill, `Tuning.SkiSpeed(PaceOf(v))` is multiplied by `Tuning.TooDifficultPace` (0.5).
- **Complaint:** a new `ThoughtKind.TooDifficult`, appended at the end of the enum because thoughts are saved by name. It is negative, about the slope, mapped to the Pistes review topic in `VisitorRatings`. Its thought text is "<slope> is too difficult for me." and its feed summary is "<slope> is too difficult". It is written once when the visitor starts (or, for moguls, finds themselves) on the too-difficult slope, with mood −`Tuning.TooDifficultMood` (8, against `DullRunMood` 1 and `StuckMood` 15). The 60-minute same-kind-same-place rule of `visitor-mood` stops repeat complaints. A visitor flagged as on a too-difficult run gets no `GoodRun`/`HardRun`/`EasyRun` thought when that run ends.
- **Falls, side-slipping and slowing other skiers** (`docs/simulator.md` §8 step 3) stay out of scope; the half pace is the only visible change besides the thought.

*Alternative:* keep the visitor stuck and let ski patrol fetch them. Rejected: the issue asks visitors to keep going, and getting stuck is the worse outcome for player and visitor. Ski patrol stays the last resort for places with no slope at all.

## Risks / Trade-offs

- **More visitors turned away from lifts.** A lift whose top only leads into a zone with an unusable lift no longer counts for that skill. That is correct by `docs/simulator.md` §7, but some existing saves will see fewer beginners on such lifts. → It shows up as the intended "difficulty trap"; the validator warning is a separate change.
- **Overlap rule may link zones the player didn't mean to link.** Two overlapping zones on different sides of a ridge would connect. → Zones are at most 160 m across and overlapping zones are adjacent by construction; accept, revisit if play shows problems.
- **A zone on a slope's run near its start** could give a way on that duplicates the start zone's own slopes. → Excluded when S's start zone overlaps Z; covered by decision 3 instead.
- **Closures are not in the table.** A closed lift still counts as a way on until a rebuild, as today. → Decision-time checks (`IsSlopeClosed`, `IsLiftClosed`) stay; recalculating on closures is left for later.

## Migration Plan

No save changes: the network is rebuilt from saved slopes and lifts on load. Visitors already stuck retry on the first rebuild after loading.

## Open Questions

- Should a lift entrance a few metres outside a zone still connect? Not done here.
- Should a visitor on a too-difficult slope also fall or slow others down (`docs/simulator.md` §8 step 3)? Later change.
- Should a visitor who had to ski a too-difficult slope avoid it, or leave the resort early, for the rest of the day? Not done here.
