# Slopes

> What a slope (piste) is, how the terrain shapes it, how its difficulty is calculated, and how the player builds one with the slope creator.
> Builds on §3 and §7 of the [game plan](game-plan.md), [simulator.md](simulator.md) (network, routing, validation), [lifts.md](lifts.md) (stations), [emergency-services.md](emergency-services.md) (grooming, moguls), [weather.md](weather.md) (snow) and [financial.md](financial.md) (costs).

In these documents, **slope** and **piste** mean the same thing: a prepared run that visitors ski down.

## 1. What a slope is

A slope has three parts. The simulator keeps all three:

| Part | What it is |
| --- | --- |
| **Start zone** | An area at the top where the slope begins. It is wider than the slope itself, so a lift's end station can be placed inside it. Visitors arriving at the zone can choose any slope that starts there. |
| **Path** | The slope itself: a strip of prepared terrain running downhill from the start zone to the end zone, with a centre line and a width. It is divided into **segments** of about 10 m, each with its own steepness, width and snow. |
| **End zone** | An area at the bottom where the slope ends: at a lift's queue, in the village, or where it joins another slope. |

```
        ┌───────────── start zone ─────────────┐
        │   [lift end station]                 │
        │        ●───────┬───────────●         │
        └────────────────┼──────────────────────┘
                 slope A │ │ slope B
                         │  ╲
                         │   ╲
        ┌────────────────┼────╲─────────────────┐
        │                ●     ●   [lift queue] │
        └───────────── end zone ────────────────┘
```

**Zones are shared.** Several slopes can start in the same start zone and end in the same end zone. One lift can serve a green, a blue and a red slope from its top, and several slopes can all lead to the queue of one lift. In the simulator's network ([simulator.md](simulator.md) §4), zones are the nodes where visitors choose, and slope segments are the edges between them.

### Properties

| Property | Meaning |
| --- | --- |
| **Name** | Generated from the place ("Kälberhang"), editable |
| **Groomed colour** | Difficulty from its steepest section (§3) |
| **Effective colour** | Today's difficulty, which can be harder because of moguls ([emergency-services.md](emergency-services.md) §4) |
| **Length** | Along the centre line (m) |
| **Vertical drop** | Height difference between the start and end zones (m) |
| **Average and steepest gradient** | In degrees, with the location of the steepest section |
| **Width** | Per segment; minimum and average |
| **Area** | Length × width (hectares). Sets grooming time and snowmaking needs. |
| **Altitude range and aspect** | Which way it faces. North faces keep snow longer; south faces get sun and soften ([weather.md](weather.md) §6). |
| **Shelter** | Share of the slope lined by forest. Sheltered slopes ski better in wind and flat light ([weather.md](weather.md) §5). |
| **Surface quality** | How smooth the shaped ground is under the snow (§5). Smooth slopes need less snow to open. |
| **Snow state** | Base depth, surface type, mogul level, conditions score ([weather.md](weather.md) §6–7) |
| **Status** | Open, closed (and why), under construction |
| **Grooming plan** | Every night, every other night, automatic, never ([emergency-services.md](emergency-services.md) §4) |
| **Capacity** | How many skiers it can take comfortably, from its width and length. Above it, the slope counts as crowded. |

## 2. The terrain

The mountain is built in **altitude bands** with a clear rule: **the base is gentle, and the variety grows with height**. This guarantees that every resort can start with easy slopes for everyone, and that the player has to go higher to build harder ones.

| Band | Typical altitude | Typical steepness | Ground | Slopes it allows |
| --- | --- | --- | --- | --- |
| **Valley floor and base** | Village level (around 1,200 m) | 0–10°, wide and open | Meadows, fences, barns, a stream, single trees | Green; flat run-outs to lifts and village |
| **Lower mountain** | Up to about 1,600 m | 5–18° | Mixed forest and clearings | Green and blue |
| **Mid-mountain** | 1,600 m to the treeline (about 2,200 m) | 10–28° | Dense forest, rocky outcrops, gullies | Blue and red, some black pitches |
| **Upper mountain** | Above the treeline to about 2,600 m | 15–38°, very varied | Open alpine meadows, boulders, scree, rock bands | Red and black, some long blue routes along ridges and bowls |
| **Summit and ridges** | Highest parts (2,800 m on the base map) | Over 38°, cliffs | Rock, cornices | Not skiable as a slope; lift tops and viewpoints. Off-piste later. |

Rules the terrain always follows:

- **A gentle base.** Around every village and at the foot of every mountain, there is a wide area under 10° that reaches several hundred metres from the village. Beginners can always ski here, and the first drag lift and nursery slope always have room (game plan §5).
- **Easy ways down exist, but they have to be found.** The lower and mid mountain always contain at least one corridor gentle enough for a blue slope back to the base, often winding through forest. The player has to find it and pay to clear it.
- **Variety high up.** Higher bands have a wider range of steepness close together. On the upper mountain, a gentle bowl can sit next to a steep face, so the player can build several difficulty levels from the same lift top.
- **Harder places cost more.** Steeper, rockier and higher terrain costs more to clear and shape (§5), and building at altitude costs more in general (game plan §3).

The same rules apply to hand-made and generated maps.

**The base map.** Every game starts on the same mountain: a 4 × 4 km map generated once from a fixed seed by an editor tool, with the output committed to the project. Its valley floor is at **1,200 m**, the treeline at **2,200 m** and the summit at **2,800 m** (`MapAltitude` holds these numbers; the generator and its audit check them). The **valley floor of the base map is empty**: flat, open ground under patchy snow, with no trees, barns or fences, so the player has room for the village, the first lift and the first apartment. Barns and huts stand on the mountain instead. Above the valley, a gentle apron under 10° leads to the mountain foot, and one winding corridor under 25° leads from the treeline back down to it.

### What covers the terrain

The mountain is decorated with what naturally grows and lies there. Everything that blocks a slope has to be removed by the player, and removing costs money:

| Object | Where | Removable | How |
| --- | --- | --- | --- |
| **Conifers** (spruce, pine, larch) | Lower and mid mountain, thinning towards the treeline | Yes | Felling and stump removal, per tree |
| **Deciduous trees and shrubs** | Valley and lower mountain | Yes | Clearing, per area |
| **Stumps and dead wood** | Forests | Yes | Part of clearing |
| **Small rocks and scree** | Everywhere, more above the treeline | Yes | Removed when the surface is smoothed |
| **Boulders** | Mid and upper mountain | Yes | Blasting and removal, per boulder |
| **Rock outcrops** | Mid and upper mountain | Partly: small ones only | Blasting, expensive |
| **Cliffs and rock bands** | Upper mountain, ridges | No | The slope must go around them |
| **Streams and gullies** | Valleys, lower mountain | No, but can be crossed | Culvert or bridge |
| **Fences, barns, hay huts** | Valley meadows | Yes | Removed or moved |
| **Roads and buildings** | Village | No (not by the slope tool) | Cross with a bridge or tunnel (later), or go around |

Trees left beside a slope are useful. They give **shelter** and **contrast** in flat light. A slope cut too wide through a forest loses both.

## 3. Difficulty

### Steepness decides the colour

Each segment's steepness is measured along the fall line, over a stretch of about 30 m, so a single small bump does not count. Every segment gets a colour:

| Colour | Difficulty | Steepness of the segment |
| --- | --- | --- |
| **Green** | Very easy | Up to 12° (about 21%) |
| **Blue** | Easy | 12–20° (about 21–36%) |
| **Red** | Regular | 20–28° (about 36–53%) |
| **Black** | Advanced | 28–38° (about 53–78%) |
| — | Not skiable as a slope | Over 38°. The slope tool does not allow it. |

### The steepest section decides the slope

**A slope's colour is the colour of its hardest segment.** A long, gentle slope with one 22° pitch is a red slope, because a blue-level visitor cannot get past that pitch. Visitors use this colour to choose where to ski ([simulator.md](simulator.md) §4, §7).

The slope creator always shows **where the steepest section is** and what it would take to make it easier: a different line around it, or regrading (§5).

### Other things that matter

| Feature | Effect |
| --- | --- |
| **Flat sections** (under 3°) | Not harder, but slow. Skiers have to push; snowboarders get stuck and have to unstrap ([weather.md](weather.md) §7). The tool warns about long flat stretches. |
| **Uphill sections** | Not allowed. A slope must always go down or stay level. |
| **Narrow sections** | A segment under 15 m wide on a blue or steeper pitch is harder to ski and gets crowded. The tool warns about it. Cat tracks (narrow ski paths) are allowed if they are gentle; they count as green. |
| **Moguls** | Make the slope one colour harder on the day, until it is groomed ([emergency-services.md](emergency-services.md) §4) |

## 4. Zones

### Start zone

- A start zone is a round or oval area at the top of a slope, about **1.5 to 2 times the slope's width**, and at least 40 m across.
- It is placed by the player when starting a new slope. If the player starts inside an existing zone, the new slope **joins that zone** instead of making a new one.
- A **lift's end station connects to a start zone** when its exit lies inside the zone ([lifts.md](lifts.md) §4). Visitors leaving the lift arrive in the zone and choose one of the slopes that start there.
- A start zone can also sit at the **village** or at another lift's mid-station.

### End zone

- An end zone is the area at the bottom of a slope. It connects to:
  - The **queue of a lift** whose base-station entrance lies in the zone.
  - The **village**, a building entrance or a path.
  - **Another slope**: the end zone then becomes a **junction** on that slope (see below).
- Several slopes can end in the same end zone. A popular lift's base often collects three or four slopes.

### Zones are piste

- A built slope's start and end zones are **part of the piste**: they are drawn as prepared snow in the terrain's own snow look (see "How a built slope looks" in §6), their trees and rocks are cleared and their bumps smoothed, just like the strip, and that work is in the slope's price. Lift stations, towers and tow tracks inside a zone stay where they are, and the ground under them keeps its height.
- A **shared zone** is built and paid for once, by the first slope that uses it. A later slope joining it does not clear or smooth it again.
- The ground in a zone never changes a slope's colour: the colour comes from the centre line between the zones.
- Zones may overlap lift stations, towers, tow tracks, other zones and other slopes. They may not cover a building that is not part of a lift, or leave the play area.

### Official start and end points

- The **official start point** is where the centre line leaves the start zone; the **official end point** is where it enters the end zone. When the line leaves a zone more than once, the last exit and the first entry count. The slope's **run** is the centre line between the two.
- The first 50 m of the run after the official start and the last 50 m before the official end are the **end sections** ("Lift crossing allowed"). On a run shorter than 200 m each end section is a quarter of the run. The rest is the **middle section** ("Keep clear of lifts").
- In its middle section a slope keeps **10 m** from a tow lift's track and stations and **5 m** from the stations and towers of chairlifts, detachables, gondolas and cable cars. Passing under an aerial cable between towers is fine. Zones and end sections have no lift clearance: that is where slopes meet their lifts.
- The same rule works the other way round: a lift built later may not break a built slope's middle-section clearance ("A slope is in the way."), but its stations may stand in zones and end sections.
- Visitors leaving a lift glide on skis from the exit to the official start point of the slope they choose; at the bottom they glide from the official end point to the queue of the next lift ([simulator.md](simulator.md) §4).

### Junctions

Slopes can join along the way (**merging**, built in game-play-slope-merging). Branching off partway down is later.

- **Merge candidate.** While drawing, a built slope is a merge candidate when the new slope ends in the same zone as that slope and the new centre line enters that slope's strip above its last end section. When several qualify, the strip the line enters first, from the top, wins. A slope that only overlaps near the bottom, or ends in a different zone, is no candidate.
- **Merge into Slope N.** In step 3 the step bar then shows a **Merge into Slope 3** button (at least 44×44 px) and the preview marks the **merge point**, where the line first enters the host's strip, with a violet ring. A tap merges: the new slope ends at the merge point and its part below is dropped from the preview and the price. Undo takes the merge back.
- **Junction zone.** The new slope's end zone becomes a **junction zone** on the host's centre line nearest the merge point, as wide as the host rounded up to 10 m (40–160 m). A second slope whose junction would fall inside an existing junction zone on the same host joins that zone. The junction zone belongs to its **host** at a fixed distance along the host's run; it is drawn and cleared like any zone but never changes the host's path, width, sections, lift clearance or colour. Ground already under built slopes and zones is not charged again.
- **Way-on colour.** The way on from a junction is the host's run from the junction to its official end point, and on through the host's own junction when the host itself is merged. Its colour is the colour of its steepest segment. A merged slope skis as the **harder** of its own steepness colour and its way-on colour: a blue slope merged into a slope that is red below the junction becomes red ("Red (joins Slope 3; blue on its own)"), and the step bar asks first: "This slope will become red, because the slope it joins is red below the junction." with **Merge** and **Cancel**. A red slope merged into a blue way on stays red, with no question. Marker poles take the raised colour; groomer kinds follow the slope's own steepness colour.
- **Separate slopes.** A merged slope and its host stay separate slopes, each with its own number, grooming, moguls and area; the host keeps its full length. The details panel says "Joins Slope 3" on the merged slope and "Joined by Slope 5, Slope 6" on the host.
- **Skiing on.** A visitor at the end of a merged slope skis on along the host from the junction to the host's end zone, without gliding to a lift. Visitors only choose a merged slope when both it and the host's way on below the junction, in its current colour, are within their skill. Visitors on the host pass the junction without stopping ([simulator.md](simulator.md) §4).
- **Demolition.** Demolishing a host leaves each slope merged into it ending in its zone, now an ordinary end zone: a dead end with its own steepness colour again. The host's demolition confirmation lists them: "Slope 5 will become a dead end". Demolishing a merged slope removes its junction zone when no other slope uses it; the cleared ground stays as it is.
- **Saving.** Save format 43 stores each junction zone's host and distance along the host's run.

The network checks ([simulator.md](simulator.md) §8) look at every zone. A zone with nothing leaving it is a dead end. A zone where all ways on are harder than the slope arriving there is a difficulty trap, for example a green slope ending in a junction with only a red way down.

## 5. The slope creator

The **slope creator** is the tool for making and changing slopes. It works fully by touch: dragging, tapping handles and on-screen buttons, with no right-click or hover needed.

### What the first version builds

The first version is **Draw slope**, the first option of the terrain editor (the build menu's Slopes entry), selected when it opens; Flatten surface is the second option. It is simpler than the full design below:

- **Three steps.** 1. *Start zone*: a round zone follows the pointer (the screen centre on touch); tap to place it. 2. *End zone*: the same; the end must lie lower than the start. 3. *Shape*: the slope runs as a smooth line from zone to zone. Dragging the line adds a bend point, dragging a bend point moves it, tapping one selects it for **Remove point**. **Back** returns to the previous step and keeps what was placed before it.
- **Zone sizes.** Zones are 40–160 m across in 10 m steps (60 m to start), set with Smaller/Larger, the mouse wheel or `[`/`]`. A zone placed inside an existing zone joins it and keeps its size. A zone that holds a lift's top exit (start) or base entrance (end) connects to that lift, and the step bar says so: "Connected to T-bar 1".
- **One width.** The whole slope has one width, 15–80 m in 5 m steps (30 m to start), set with Narrower/Wider or `-`/`=`. There are no width handles yet.
- **Checks.** The line may not climb more than 0.5 m and no 30 m stretch may be steeper than 38°. The strip and the zones may not cover a building that is not part of a lift or leave the play area. In the middle section the strip must keep its lift clearance (§4): "The slope comes too close to a tow lift." or "The slope comes too close to a lift station or tower.". Lifts in the zones and end sections, and other slopes and zones anywhere, never block a slope; slopes already built are not checked again. Warnings, which do not block: a dead end (no lift at the end zone) and a long flat stretch (under 3° for 100 m).
- **Clearing and smoothing are automatic.** Every tree and rock inside the outline (the strip and the zones this slope builds) is cleared. The ground inside it gets one light smoothing pass: bumps of more than 0.5 m are evened out (fully from 1 m), no point moves more than 2 m, a 6 m band blends into the ground around it, and the pass is scaled back (or skipped) if it would change the slope's colour.
- **Price.** Tl 30 per metre of slope, plus clearing per tree and rock, plus earthworks for the smoothed area and the earth moved, shown as parts and a total in the step bar.
- **Immediate build.** Confirm pays and builds at once: there is no construction time yet. A red "−Tl 35,000" floats up from the slope and fades in 2 seconds. **Undo** (and Ctrl+Z) steps back through the changes of the slope being drawn; there is no redo. Cancel discards it.
- While drawing, the steepness overlay is on, the preview shows each segment's colour on the edges and marks the steepest stretch, and the step bar names the colour with its icon ("◆ red").
- **Sections on the preview.** From step 3 on, dark bars across the strip mark the official start and end points and the end sections are striped amber over the blue mask; the step bar's legend reads "▨ Lift crossing allowed · ■ Keep clear of lifts". The marks move whenever the line or a zone changes.
- **Editing placed zones.** In step 3, tapping inside a placed zone (not on the line or a bend point) selects it: it gets an outer ring and a centre handle of at least 44×44 px. Dragging the handle moves the zone and the end of the line with it; the end zone stops at its last place below the start ("The end must be lower than the start."). While a zone is selected, Smaller/Larger, the wheel and `[`/`]` resize it, and Undo takes back moves and resizes. A zone joined from an existing slope cannot be moved or resized; the step bar says it is shared.

### Step by step

1. **Place the start zone.** Tap where the slope begins. The zone snaps to nearby existing zones and lift end stations.
2. **Draw the path.** Drag down the mountain to draw the centre line, or tap to place waypoints. Waypoints have handles that can be moved later. The line can only go downhill or stay level.
3. **Set the width.** A width slider for the whole slope (15–80 m) and handles to widen or narrow it at any point.
4. **Place the end zone.** Tap where the slope ends: at a lift's queue, in the village, or on another slope. It snaps to zones and lift entrances.
5. **Shape the terrain** inside the slope's outline with the shaping tools (below).
6. **Review** the preview: colour, steepest section, warnings and the total cost.
7. **Confirm** to pay and build, or **Cancel** to throw it all away.

### Shaping tools

| Tool | What it does | Cost based on |
| --- | --- | --- |
| **Clear** | Removes trees, shrubs, stumps, boulders and other removable objects inside the outline. Clearing is on by default for the whole outline; the player can leave groups of trees standing as islands. | Per tree, per boulder, per m² of shrubs |
| **Smooth** | Evens out the ground: removes small rocks, fills holes, flattens bumps. Raises surface quality. | Per m² |
| **Regrade** | Moves earth to soften a steep pitch or level a side slope. Can lower a pitch by a few degrees, at high cost. Cannot change the mountain's overall shape. | Per m³ of earth moved; much more in rock |
| **Cross** | Adds a culvert or bridge where the slope crosses a stream or gully | Per crossing |
| **Auto-shape** | Suggests the cheapest clearing and smoothing for the drawn path, and, if the player picks a **target colour**, the regrading needed to reach it, or tells the player it is not possible here | Shows the cost before applying |

Every slope also gets **piste markers and signs** automatically: a small cost per 100 m.

**Flatten surface** already exists as a standalone tool: the build menu's Slopes entry opens the terrain editor ([engine.md](engine.md) §7, "The terrain editor"). It levels a square of 4–80 m with a blend band around it. It is **free for now**; once money arrives it will be charged at the Regrade price per m³ of earth moved (see the build cost guide below).

### Nothing happens until Confirm

While the player uses the slope creator, **nothing is changed and nothing is paid**. The tool shows a **preview**:

- The slope outline on the terrain, coloured **segment by segment** by steepness, with the steepest section marked: "Steepest: 22° at 420 m → **red**".
- Trees and boulders that will be removed, marked with a cross. Trees that will stay are shown normally.
- Smoothed and regraded ground, shaded so the player can see the difference.
- Warnings from the network checks ([simulator.md](simulator.md) §8): dead ends, difficulty traps, long flat sections, narrow pitches.
- A **cost panel** that updates live as the player draws, widens and shapes:

```
  Kälberhang (preview)                        blue
  ─────────────────────────────────────────────────
  Clearing      1,050 trees, 14 boulders  Tl 126,000
  Smoothing     38,400 m²                 Tl  38,400
  Regrading     2,600 m³                  Tl  31,200
  Crossings     1 culvert                 Tl  15,000
  Markers       1.2 km                    Tl   3,600
  ─────────────────────────────────────────────────
  Total                                   Tl 214,200
  Balance after                           Tl 735,800
  Build time    6 days

            [ Cancel ]            [ Confirm ]
```

- **Undo and redo** for every change in the session.
- If the balance is too low, **Confirm** is disabled and shows the reason: "You need Tl 38,000 more."

When the player taps **Confirm**:

1. The money is paid ([financial.md](financial.md) §4).
2. The terrain changes are applied: trees and rocks are removed, the ground is smoothed and regraded.
3. The slope is **under construction** for its build time, then becomes a slope in the network with its zones.
4. The slope opens once its snow base is deep enough (§6).

**Cancel** discards everything. No money is spent and the terrain is unchanged.

### Editing an existing slope

The same tool edits existing slopes: widen a narrow section, regrade a pitch to change the colour, add a branch, or re-route around a problem. **Only the new changes cost money**, and they are shown and paid the same way: preview first, pay on Confirm.

**Demolishing** a slope removes it from the network and closes it. The cleared land stays cleared; trees regrow only over many seasons.

### Build cost guide

| Work | Starting value |
| --- | --- |
| Tree removal | Tl 100 per tree (dense forest has about 300 trees per hectare) |
| Shrubs and dead wood | Tl 0.5 per m² |
| Boulder | Tl 1,500 each |
| Smoothing | Tl 1 per m², Tl 2 on rocky ground |
| Regrading | Tl 12 per m³ of earth, Tl 40 per m³ of rock |
| Culvert / small bridge | Tl 15,000 / Tl 60,000 |
| Markers and signs | Tl 3,000 per km |
| Winter surcharge | +30% for regrading and smoothing between November and April, when the ground is frozen and covered in snow |

Example costs:

- A 600 m green nursery slope on a valley meadow, 50 m wide: about **Tl 35,000**.
- A 1.2 km blue slope through forest, 40 m wide: about **Tl 200,000–250,000**.
- A black slope on the upper mountain with boulders and regrading: Tl 300,000 or more.

The winter surcharge rewards planning: heavy shaping is cheaper in the off-season ([seasons.md](seasons.md) §7).

### Demolishing a slope

Tapping a slope opens its details panel, which has a **Demolish** button (game-play-demolish-move-structures). The confirmation shows the slope's name and **no refund and no fee**: a slope's price went into clearing and earthworks, which stay done. It also warns about what the removal breaks: lifts left without a way down ("T-bar 1 has no way down"), slopes that can no longer be reached and the last loop of a lift and slope. After Confirm, no new skier enters the slope; the skiers already on it finish their run to the end zone, and then the slope and its zones (where no other slope uses them) are gone. The ground stays as it is: the cleared strip stays clear, smoothed ground stays smooth, and the freed ground can be built on straight away. Slopes cannot be moved; draw a new one instead.

## 6. Snow and slopes

### How a built slope looks

- A built slope's strip and its zones look like the **terrain's snow**: the same snow colour and shading (token `snow` in sunlight, turning towards token `sky` in shade and on north faces) and the same sun and ambient light. There is no fixed colour and nothing on the slope lights itself.
- Slopes **darken with the time of day** exactly like the snow beside them. At night (sun more than 6° below the horizon) a slope is as dark as the terrain snow around it; lighting slopes for night skiing is a later research item.
- A slope always shows **full snow cover**, also on valley ground where the terrain beside it shows snow in patches or bare ground.
- Grooming still shows on the strip as corduroy, and moguls as bumps, on top of that snow look.
- The draw and edit preview keeps its translucent planning look; only built slopes take the snow look.

### Marker poles

- Every built slope has **marker poles** in pairs, one just outside each edge of the strip (**1 m** out), about every **50 m** along the run from the official start point to the official end point. Every slope has at least one pair; a short run gets one pair in its middle.
- Each pole is thin, about **2 m** tall and stands upright on the ground. It is topped with a **round marker** (about 0.6 m across) that shows the slope's **number** on both faces, the same number the game uses elsewhere ("Slope 3").
- Pole and marker are in the slope's **difficulty colour** (green, blue, red or black) and are lit like the rest of the scene, so they darken at night.
- **No poles stand in zones**: start and end zones, shared or not, have the snow look but no poles.
- The poles stay current: they change colour when reshaped ground changes the slope's difficulty, stand on the new ground after a terrain edit, are drawn again when a game is loaded and go when the slope is removed (slope demolition calls the same remove path).
- Poles are scenery: they never catch a click or tap (a tap on a pole acts on whatever is behind it) and they do not block building or visitors. The sizes are life-size and may be tuned after play-testing.

### Snow base

- A slope needs a minimum **snow base** to open. Smooth ground needs less snow than rough ground:

| Surface quality | Snow base needed to open |
| --- | --- |
| Smoothed (meadow or graded) | About 30 cm |
| Cleared but rough (stumps, stones) | About 50 cm |
| Rocky, little smoothing | About 70 cm |

  Smoothing a slope therefore lets it open earlier in the season and stay open longer in spring ([weather.md](weather.md) §6).
- **Snowmaking** (cannons and pipes along the slope) can be added later with its own tool ([financial.md](financial.md) §4).
- **Grooming** keeps the surface smooth and stops moguls from forming ([emergency-services.md](emergency-services.md) §4). Grooming time depends on the slope's area: wide slopes take longer.
- **Aspect and altitude** decide how long the snow lasts: low, south-facing slopes lose their snow first in spring.

## 7. Player information

- **Tap a slope** to open its details panel: name, groomed and effective colour, length, vertical drop, steepest section, width, snow base, surface, conditions score, grooming plan, skiers today, injuries this week, and the zones it connects. Buttons: edit, open or close, groom tonight, demolish.
- **Tap a zone** to see every slope and lift that starts or ends there.
- **Overlays** (game plan §14, [map-overlays spec](../openspec/specs/map-overlays/spec.md)): the **Overlays** button at the bottom left unfolds one button each for Steepness, Snow depth, Guest density, Queue times and Locked areas; one overlay is on at a time and a legend on the left lists its bands. **Steepness** tints the play area by the colour a slope there would get (green up to 12°, blue 12–20°, red 20–28°, black 28–38°, hatched over 38°), measured as the slope creator measures it. **Snow depth** shades the ground by the natural depth at its height and labels every slope with its snow base (thin-snow icon under 30 cm). **Guest density** shows where visitors are on the ground. Effective colours and per-slope crowding are later overlays.
- The **steepness overlay** turns on automatically while the slope creator is open, so the player can see where each colour is possible; when drawing ends, the overlay that was on before comes back.

## 8. Scope

The first playable version (game plan §15) needs:

- **In:**
  - Terrain with a gentle base and steeper upper areas.
  - Trees and rocks.
  - The slope creator with start zone, path, width, end zone, clear and smooth. Built in the first version as Draw slope (§5, "What the first version builds"): zones of 40–160 m, a single width of 15–80 m, automatic clearing and one light smoothing pass that never changes the colour, and an immediate build on Confirm.
  - The live cost preview, paid on Confirm.
  - Segment colours with the steepest section deciding the slope's colour.
  - Shared zones connecting to lift stations and queues.
  - Merging a slope into a built slope that ends in the same zone, at a junction zone on that slope (§4, "Junctions").
- **Later:**
  - Regrading and auto-shape with a target colour.
  - Crossings, branching off partway down a slope, merging into a slope that ends elsewhere, tree islands.
  - The winter surcharge.
  - Editing existing slopes.
  - Width handles along the slope, redo, and construction time.
  - Snowmaking.
  - Off-piste and snow parks.

## 9. Open questions

- Should the player be able to override the colour (for example mark a slope as red although it is blue), as real resorts sometimes do?
- Should cutting forest have consequences beyond cost, such as more wind exposure or a higher avalanche risk on steep slopes below?
- ~~Should the terrain be generated, hand-crafted or based on real elevation data?~~ Decided: generated by a seeded generator in the editor, with the output committed (game plan §16, [engine.md](engine.md) §7). The altitude-band rules apply to any later map too.
