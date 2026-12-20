# Proposal

> GitHub issue: [#179 Visitors get stuck mid-slope and inside a connecting lift's circle instead of skiing down or taking the lift](https://github.com/hexmasternl/mogul/issues/179)

## Why

Visitors stop mid-slope or inside the zone around a lift's base station and stay there, although a slope continues downhill or a lift goes up from that spot. They become stuck, lose rating and are sent home, and the player gets an Urgent *"Stuck near …"* notification for a network that looks fine. `docs/simulator.md` §7 and §8 say route planning keeps visitors out of traps and that getting stuck should be rare; today it is not, for four reasons found in the routing code:

1. The easiest-way-down table counts every lift base as the bottom, even a lift the visitor may not ride. A visitor can ski down into a zone whose only way on is a lift above their skill, and then has nowhere to go.
2. A slope whose end zone lies partway down another slope gets no way on: only slopes merged while drawing (same end zone) become junctions.
3. Zones that overlap are not linked, so a zone that overlaps the zone holding a lift's entrance doesn't reach that lift.
4. A skier's node points at the end of their slope from the moment they start it, so a skier whose slope is removed or changed mid-run decides from the wrong place.

## What Changes

- **Way on per skill:** the way-down look-ahead counts a lift as a way on for a skill level only when its top has a way on at that level. Visitors no longer ski into a zone they could not leave. Loops on the mountain stay usable.
- **Zone on another slope's run:** an ordinary zone that lies on another slope's run, above that slope's official end point, gives visitors a way on along that slope from the nearest point of its run, judged by its colour below that point, like a junction zone. The slope data and the slope tool don't change.
- **Overlapping zones:** two zones whose circles overlap are one place for visitors. From either zone they may take the slopes that start in, and the lifts whose entrance lies in, the other. This is one step only, not a chain through several zones.
- **Where the visitor is:** when a skier's slope disappears or changes mid-run, the visitor goes on from where they stand: on a slope under them when there is one, otherwise from the nearest place they can reach without going uphill.
- **No lifts up to slopes that are too difficult:** a visitor doesn't ride a lift whose top only leads, directly or further down through other slopes and zones, to slopes above their skill.
- **Skiing on and complaining:** a visitor who still ends up on a slope above their skill goes on instead of stopping. Ways this happens: moguls under them, a slope changed mid-run, or a closure that leaves only a harder slope from where they stand. They ski it at half pace and complain: a new negative "too difficult" thought ("Wiese is too difficult for me.") with a mood drop, counted under Pistes in their rating. Route planning still never picks such a slope while another way exists.
- **Stuck only when truly stuck:** a visitor becomes stuck only when no open slope of any colour, no usable lift and no way home exists from where they are. The notification keeps naming that place.
- **Tests:** edit-mode tests for each case, plus a regression test that the existing dead-end case still gets stuck.

Out of scope: falls, side-slipping and slowing other skiers on a too-difficult slope, and ski patrol help for trapped visitors (`docs/simulator.md` §8, `game-play-ski-patrol-rescue`), the network validator's dead-end and difficulty-trap warnings in the build preview, changes to slope merging in the slope tool, and connecting lift entrances that lie just outside a zone. This is within the MVP scope (game plan §15, basic skier simulation).

## Assumptions & open questions

- Assumption: "the circle of a connecting lift" in the issue is the slope zone around a lift's base station, the zone that holds its entrance.
- Assumption: a zone on another slope's run acts as a junction for visitors only; it isn't turned into a junction zone in the slope data, so saving and the slope tool stay as they are.
- Assumption: overlapping zones link one step only, so visitors can't move uphill by chaining zones.
- Assumption: the per-skill look-ahead keeps loops usable (a lift whose top leads back to its own base still counts) and only drops lifts whose top has no way on at that skill.
- Open question: should a lift entrance a few metres outside a zone still connect? Left out; can follow if play shows it is needed.
- Assumption (added after triage, on request): a visitor with no other way on takes the easiest too-difficult slope straight away, without waiting first, at half pace and with a mood drop of 8 (a dull run is 1, getting stuck 15).
- Open question: should a visitor on a too-difficult slope also fall or slow others down (`docs/simulator.md` §8 step 3)? Left for a later change.
- Open question: should a visitor who had to ski a too-difficult slope avoid it, or leave early, for the rest of the day? Left out.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `visitor-movement`: **Stuck visitors** says a visitor may not become stuck while any open slope or a lift they may ride goes on from where they stand. **Visitors stay within their skill** judges a lift by the whole way on from its top and allows the too-difficult exception. New requirements: **Lifts count as a way on only for visitors who may ride them**, **Going on after a slope changes mid-run**, **Skiing on from a zone on another slope's run**, **Overlapping zones are one place** **Skiing on when a slope is too difficult** and **A too-difficult slope only as a last resort**.
- `visitor-mood`: **Simulation events change mood** gets the "too difficult" event and thought.

## Impact

- **Code:** `Mogul.Simulation.Visitors`: `ResortNetwork` / `ResortNetworkBuilder` (per-skill way-on table instead of the single easiest-way-down array, way-on edges from zones on another slope's run, links between overlapping zones), `ISlopeSource` / `SlopeNetworkSource` (the colour below a point of a slope's run for any zone, not only junctions), and `VisitorSystem.Agents.cs` (`SlopeAllowed`, `StartAllowed`, `ChooseOnMountain`, the network-rebuild remapping of skiers and `NearestNode`, the too-difficult fallback and half pace), `VisitorMood` (`ThoughtKind.TooDifficult`, appended, with its text and feed summary), `VisitorSystem.Mood.cs`, `VisitorRatings` (Pistes topic) and `VisitorTuning` (`TooDifficultPace`, `TooDifficultMood`). Callers of `CanGetDown` / `LiftAllowed` (lift choice, gondola, lessons, notifications) keep their signatures.
- **Saving:** none. The network is rebuilt from the saved slopes and lifts. The new thought kind is appended and saved by name like the others; old saves load unchanged.
- **Tests:** new edit-mode tests under `game/Assets/Tests/Simulation.Tests/Visitors/`; existing visitor, merged-slope, gondola and lift-choice tests must keep passing.
