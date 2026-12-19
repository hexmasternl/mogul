# Lifts

> What a lift is, how each type performs, how lifts are built and run, and how visitors queue and ride.
> Builds on §5–6 of the [game plan](game-plan.md), [seasons.md](seasons.md) (lift hours), [weather.md](weather.md) (wind, lightning, icing) and [visitors.md](visitors.md) (how visitors choose and react).

## 1. What a lift is

A **lift** brings visitors up the mountain. It runs between a **base station** and an **end station** along a **line** held up by **support poles** (or, for a funicular, on a track). Visitors join the lift's **queue** at the base station, **board** a carrier, **ride** up and **unload** at the top, where a piste or a path continues.

Every lift is the same kind of object with different values per type:

| Property | Meaning |
| --- | --- |
| **Length** | Distance along the line from base to end station (m). Set by where the player places the stations. |
| **Vertical rise** | Height difference between the stations (m). |
| **Gradient** | Average and steepest slope along the line. Limited per type. |
| **Line speed** | How fast the carriers move along the line (m/s). The player can lower it below the type's maximum. |
| **Carrier** | What visitors ride: a drag hanger, a chair, a cabin. Each type has a fixed number of people per carrier. |
| **Carrier interval** | Seconds between two carriers passing the loading point. |
| **Capacity** | How many people per hour it can carry up (p/h). Follows from the two values above (§3). |
| **Ride time** | Length divided by line speed, plus slow sections in the stations. |
| **Stations** | Base, end and optional mid-stations. Each has an entry, a queue area and an exit. |
| **Reliability** | Chance of breakdowns. Falls with age and wear, rises with maintenance. |
| **Build cost, upkeep, staff, energy** | What the lift costs to build and run (§9). |
| **Noise and visual impact** | Matters later for village reputation and permits (game plan §6). |
| **Name** | Generated from the place (e.g. "Dorfbahn"), editable by the player. |

## 2. Lift types

Lift types unlock through research, in the tiers from game plan §6. A new game has the Button lift, the T-bar and the Double chairlift; the Lifts branch of the research tree ([game plan §11](game-plan.md#11-research--progression), [research-tree.json](../game/Assets/Mogul/Content/Resources/Research/research-tree.json)) then unlocks the Triple, Quad, Detachable Quad, Six and Eight in that order, with the Gondola (Gondola 8 and 10) after the Detachable Six and the Cable car (80, 100 and 150) after the Gondola. The Triple chairlift is the first lift research. The values below are starting points for balancing, based on typical real lifts.

| Tier | Type | Carrier | Max line speed | Typical interval | Capacity | Length | Max gradient | Pole spacing |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | **Button lift** (rope tow) | 1 person | 2.5 m/s | 5.6 s (14 m spacing) | about 640 p/h | 50–500 m | 30° | about 30 m (automatic) |
| 2 | **T-bar** | 2 people | 3 m/s | 6.7 s (20 m spacing) | 1,080 p/h | 300–1,500 m | 30° | about 30 m (automatic) |
| 3 | **Fixed-grip chairlift**: Double, Triple, Quad | 2–4 seats | 3.2 m/s | 7–8 s (22.4 / 24.0 / 25.6 m spacing) | 1,000–1,800 p/h (1,029 / 1,440 / 1,800) | 300–2,000 m | 45° | spans up to 250 m |
| 4 | **Detachable chairlift**: Detachable Quad, Six, Eight | 4–8 seats | 5 m/s | 6–8 s (30 / 36 / 40 m spacing) | 2,400–3,600 p/h (2,400 / 3,000 / 3,600) | 800–3,000 m | 45° | spans up to 300 m |
| 5 | **Gondola**: Gondola 8, Gondola 10 | 8 or 10 per cabin | 6 m/s | 12 s (72 m spacing) | 2,400 / 3,000 p/h | 1,000–5,000 m in total, 300–3,500 m per section, at most one mid-station | 45° | spans up to 400 m, towers 8–40 m |
| 6 | **Cable car**: Cable car 80, 100, 150 | 2 cabins of 80, 100 or 150 | 12 m/s | 2 cabins shuttling, 120 s in each station | depends on the length: about 660–2,400 p/h (1,022 for a Cable car 100 on 2,500 m) | 1,000–3,500 m | 60° | 0–3 towers of 15–60 m, spans up to 2,500 m, top station on rock |
| 7 | **Funicular** | 1–2 trains of 100–400 | 12 m/s | 2 trains shuttling | 1,000–2,000 p/h | 500–3,000 m | 60° (tunnels allowed) | Track, no poles |

### What each type is like

- **Button lift (rope tow):** cheap, short and easy to build. Beginners use them on the nursery slope. Visitors are pulled on their skis, so the track needs snow, must be groomed and cannot be steep. Beginners and snowboarders fall off sometimes (§6). This is the first lift in the game and in the tutorial.
- **T-bar:** a longer drag lift for two people. Good capacity for its cost, but still tiring and awkward for snowboarders. Like all drag lifts, it closes when the track has too little snow.
- **Fixed-grip chairlift** (Double, Triple, Quad: 2, 3 or 4 seats, cable gauge 4.0 / 4.6 / 5.2 m): the chair stays clamped to the moving cable, so it moves at the line speed of 3.2 m/s through the stations and around both bullwheels. The base station is the drive station (bullwheel under a canopy, machine house with motor and gearbox, operator hut, loading area with a load line); the top station is the return station (the same bullwheel and canopy, a counterweight tower that keeps the cable tight, operator hut, unloading ramp). Towers of 6–20 m carry support or compression sheaves. Visitors sit, so the track does not need snow and the line can cross any terrain. Loading at full speed is hard for beginners, which causes stops (§6).
- **Detachable chairlift** (Detachable Quad, Six, Eight: 4, 6 or 8 seats, cable gauge 5.6 / 6.2 / 6.8 m): on the line the chairs are clamped to a cable running at up to 5 m/s. In each terminal a chair lets go of the cable, slows on a tyre conveyor to one fifth of the line speed (1 m/s, walking pace, at full speed) for loading or unloading and the turnaround, then speeds up and clamps back on as it leaves. Chairs bunch up in the terminals (about 6 m apart in a Quad's loading zone) and leave evenly spaced, so the stations do not change the capacity; they add about 6 s to the ride. The terminals are long and roofed over the whole chair rail; the base terminal holds the drive, the top terminal a tensioning carriage. Towers of 6–25 m. High capacity, short ride times, comfortable (comfort 60). Optional weather covers ("bubbles"), fitted or removed at any time: riders pull the tinted hood down once on their way, it opens before unloading and stays closed on the way down so the seats stay dry. Covers raise comfort to 80 and cut the weather a rider feels to 0.3. Later upgrade: heated seats.
- **Gondola** (Gondola 8 and Gondola 10: 8 or 10 seats, cable gauge 6.4 / 7.0 m, see the [gondola catalogue spec](../openspec/changes/game-play-gondola-lift/specs/gondola-catalogue/spec.md)): closed cabins, detachable like the chairlift. The cable runs at up to 6.0 m/s, faster than any chairlift; cabins are 72 m apart on the cable, so one passes the boarding point every 12 s (2,400 / 3,000 p/h in each direction). Pedestrians and non-skiers can ride, it works in poor weather (comfort 90, weather exposure 0.1, wind limit 80 km/h), it carries riders **up and down**, and it can have one mid-station that cabins pass through without turning. The player picks one of six cabin colours in the lift panel; a colour change repaints every cabin at once. The main lift for linking villages and carrying people from the valley.
- **Cable car** (Cable car 80, 100 and 150: cabins for 80, 100 or 150 standing people, see the [cable car catalogue spec](../openspec/changes/game-play-cable-car/specs/cable-car-catalogue/spec.md)): two large cabins, each on its own fixed track rope 12 m from the other, pulled back and forth by one haul rope from the bullwheel in the base station, so one cabin is at the base while the other is at the top and they pass halfway. Each trip speeds up at 0.5 m/s² to the line speed (up to 12.0 m/s), cruises and slows down to stop exactly at the platforms, where the cabins stand 120 s with their doors open. Very long spans (up to 2,500 m) over 0–3 lattice towers of 15–60 m; the top station stands on a rock plinth, so it can sit on 45° summit rock. Comfort 85, weather exposure 0.1, wind limit 80 km/h. Capacity depends on the length; it reaches places no other lift can: peaks, glaciers, the next mountain. A cable car whose top station exit is at 2,600 m or higher is a **summit lift**. For now it carries riders up only.
- **Funicular:** trains on a track, often in tunnels. Prestige transport, unaffected by wind, high capacity per trip. Later in the game.

### Up, down, or both

- Drag lifts and chairlifts carry visitors **up** only. Chairlifts can be set to also carry people down for pedestrians, at a lower capacity.
- Gondolas, cable cars and funiculars carry visitors **both ways** (cable cars carry riders up only until riding down comes with pedestrians). This matters at the end of the day and in spring, when the lower pistes may have no snow and visitors ride down instead (see [weather.md](weather.md) §6).

## 3. Capacity, speed and ride time

### Capacity

For lifts with many carriers on a moving cable (all types except cable cars and funiculars):

```
capacity (p/h) = people per carrier × 3600 / carrier interval (s)
```

Examples:

- T-bar, 2 people, a hanger every 6.5 s: 2 × 3600 / 6.5 ≈ **1,100 p/h**.
- Detachable 6-seat chair, a chair every 7.2 s: 6 × 3600 / 7.2 = **3,000 p/h**.

The interval comes from the line speed and the spacing of the carriers on the cable. The player can **add carriers** (up to the type's limit) to raise capacity, or **remove** them to save upkeep.

For **cable cars and funiculars**, two cabins or trains shuttle back and forth:

```
travel time = 2 × speed / acceleration + (length − speed² / acceleration) / speed
trip time   = travel time + dwell
capacity    = cabin size × 3600 / trip time
```

The length is that of the cabin path, the acceleration 0.5 m/s² and the dwell 120 s in each station. A path too short to reach the line speed speeds up to halfway and slows down from there. A Cable car 100 with a 2,500 m cabin path at 12.0 m/s speeds up for 24 s over 144 m, cruises 184.3 s and slows down for 24 s over 144 m: a travel time of about **232.3 s**, a trip time of 352.3 s and 100 × 3600 / 352.3 ≈ **1,022 p/h** uphill. At 6.0 m/s the travel time is 428.7 s and the capacity about 656 p/h. A Cable car 150 on a 1,000 m path carries about 2,375 p/h, a Cable car 80 on a 3,500 m path about 661 p/h. The ride time is the travel time.

### Effective capacity

The theoretical capacity is rarely reached. The real throughput is lower because:

- **Not every seat is filled.** Groups ride together and leave seats empty. Typical fill is 70–90%. A **single-rider lane** (upgrade) fills empty seats and raises the fill rate.
- **Stops.** Falls on drag lifts, misloads on chairs and breakdowns stop or slow the line (§6).
- **Reduced speed** for wind ([weather.md](weather.md) §8) or set by the player.

The lift panel shows both numbers: the theoretical capacity and the actual throughput today.

### Ride time

```
ride time = length / line speed + time in the stations
```

Ride times are **real seconds at Play**: lifts and their riders move in motion time, while the calendar runs 15 times faster ([seasons.md](seasons.md) §2, spec `motion-time`). The Dorfbahn T-bar (640 m at 3 m/s) takes about 213 real seconds, which is about 53 game minutes on the clock. A 2,500 m detachable chair at 5 m/s takes about 9 real minutes. At Fast, Faster and Fastest rides speed up with everything else. Visitors dislike long rides on slow, exposed lifts in the cold, and like short rides on fast, covered ones.

### Speed setting

The player can lower the line speed of any lift. A slower lift uses less energy, wears less and is easier for beginners, but carries fewer people and takes longer. In the stations, detachable chairlifts slow their chairs to one fifth of the line speed: walking pace (1 m/s) at the full 5 m/s, slower on a slowed lift (0.6 m/s at 3 m/s), never below 0.2 m/s since the line speed can only be lowered to 1 m/s. Gondolas slow their cabins to one twentieth of the line speed in every station, the mid-station included: 0.3 m/s at the full 6.0 m/s, slow enough to walk in, and 0.2 m/s at 4.0 m/s. Slowing in the stations does not change the interval at which cabins pass the boarding point. A gondola's ride time is reported for every pair of stations in both directions; the ride through the mid-station is shorter than the two sections added up, because the cabin does not stop or turn there.

## 4. Building a lift

The **Lifts** option of the build menu first opens the lift type choice: a build card per lift type with its picture, riders per carrier, capacity, length range and its "from" price (two stations plus the minimum length), with locked types showing **Open Research** (see [engine.md §8, Build cards and their thumbnails](engine.md#build-cards-and-their-thumbnails)). Every lift is built the same way (game plan §5–6): **base station → support poles → end station**. Each step shows a preview with explicit **Confirm** and **Cancel** buttons, so it works by touch. For the two tow lifts (Button lift and T-bar) step 2 is automatic: the player places only the two stations, and the game places the poles about every 30 m (see the [tow lift line spec](../openspec/specs/tow-lift-line/spec.md) and the [build tool spec](../openspec/specs/tow-lift-build-tool/spec.md)).

1. **Base station.** The player places it at the bottom. It needs a flat enough area for the station and its queue area, and a way in from a piste, path or the village.
2. **Support poles.** The game suggests pole positions along the line; the player can move, add or remove them. Each pole is checked (below). Tow lifts: the poles are placed automatically, evenly about every 30 m, with an extra pole where a span needs one (down to 15 m), and heights of 4.5–10 m chosen so the up cable stays 3.5–8 m above the track. The line keeps a corridor clear from station to station, 4 m to the right of the line (track side) and 3 m to the left; trees in it are cleared.
3. **End station.** The player places it at the top. The line from the last pole to the station is checked too. The station's exit connects to a slope **start zone** when it lies inside one ([slopes.md](slopes.md) §4), and the tool snaps to nearby zones. If the exit leads nowhere, the game warns that visitors will have nowhere to go. In the same way, a base station connects to every slope end zone its queue entrance lies in.
4. **Optional mid-station** (gondolas, some chairlifts, later research).

**Gondolas** follow the same order in three steps (see the [gondola build tool spec](../openspec/changes/game-play-gondola-lift/specs/gondola-build-tool/spec.md)): base station, towers, end station. In the tower step the player places towers one by one; the first sets the line's direction and every later tower is projected onto that straight line. The game chooses each tower's height (8–40 m) and head (support or compression) so the cabins clear the ground, and shows the span from the previous support, the gradient and the height. **Confirm tower**, **Undo tower**, **Mid-station here**, **Next: end station**, **Back** and **Cancel** are on-screen buttons. **Mid-station here** puts a mid-station on the line instead of a tower, with the station spot checks plus the section rule (each section 300–3,500 m, for example "Too close to the base station: 200 m, min 300 m."); a line has at most one, and towers continue beyond it on the same line. In the end-station step, **Fill in towers** adds the fewest towers that fix spans over 400 m or cabins too close to the ground. The step bar shows the total and section lengths, rise, steepest gradient, towers, mid-station, capacity and the price by part; a mid-station adds exactly one station price.

**Cable cars** are built in two steps with an optional third (see the [cable car build tool spec](../openspec/changes/game-play-cable-car/specs/cable-car-build-tool/spec.md) and the [line spec](../openspec/changes/game-play-cable-car/specs/cable-car-line/spec.md)). In step 1 the player places the base station (30 × 18 m, ground no steeper than 10° and within 2 m), checked on its own before anything else. In step 2 the camera is free to move up the mountain and the player places the top station (24 × 16 m on a rock plinth, ground up to 45° and 25 m of height difference). The line between them is straight; the game suggests the fewest towers (0–3) that keep the cabin floor 15 m above the ground and 5 m above the tree crowns outside the 60 m station approaches, with spans up to 2,500 m, no stretch steeper than 60° and no bend over a tower of more than 25°, and chooses each tower's height (15–60 m in 5 m steps). The track ropes sag between supports by 4 % of the span at mid-span. The step bar shows the length, rise, steepest gradient, towers, longest span, trip time, capacity, "Summit station" when the top station's exit is at 2,600 m or higher, and the price (two stations, the line, the trees; clearing summit rocks is part of the station price). **Edit towers** opens the optional **Towers** step ("Adjust the towers", the tower count out of 3): tap a tower to select it and drag it along the line, **Add tower** puts one in the middle of the longest span, **Remove tower** joins the spans, **Reset** brings back the game's suggestion and **Done** returns to step 2; after every change the heights are chosen again and the line is checked again. Only the station and tower footprints and the approaches are occupied and cleared; under the rest of the line trees, slopes, paths and roads stay, and other lifts may pass below with 15 m clearance.

After confirming, the lift is built over some days of game time, depending on its size. The tutorial's first drag lift is built quickly.

### Validity checks

Every part of the line gets immediate feedback, with a colour, an icon and a reason, never colour alone ([design system](../design-system/mogul-design.md)):

| Check | Example message |
| --- | --- |
| Line gradient too steep for the type | "Too steep: 34°, max 30° for a tow lift." |
| Poles too far apart | "Gap 180 m, max 120 m." |
| Cable too close to the ground between poles | "Chairs would touch the snow here. Add a pole or a taller one." Tow lifts: "The ground is too uneven for the cable" |
| Too sharp a bend over a pole | "The line bends too much at pole 4. Move it or add a pole." |
| Obstacle on the line | "A building is in the way." "Trees must be cleared (+€ 4,000)." |
| Crossing a piste or another lift | "Line crosses the Kälberhang piste: needs a 5 m clearance." |
| Station on uneven ground | "Ground too steep for the base station." |
| Track without snow cover (drag lifts) | "Drag lifts need snow on the whole track." |
| Line too long for the type | "Too long: 620 m, max 500 m for a Button lift." |
| Locked area | "This area is not unlocked yet." |

Lifts can be **upgraded** (more carriers, bubbles, heated seats, single-rider lane, automatic gates, snowmaking along a drag-lift track), **repaired**, and **replaced** by a better type along the same line. Replacing keeps the queue area and station positions where possible.

## 5. Queues

Every lift has a queue at each boarding station. The queue is a real place in the world: a fenced queue area (a "maze" of lanes) in front of the loading point.

### How the queue works

- **Visitors have positions.** Each visitor in a queue occupies a spot along the queue lanes and shuffles forward as the line moves. The game always knows exactly where each visitor stands, so the queue looks and behaves like a real one. Groups stand together.
- **Boarding.** At the front, visitors board in order. Groups try to fill one carrier together (a family of four takes a 4-seat chair). Single riders fill the gaps if a single-rider lane exists.
- **Queue area size.** The queue area holds a limited number of people. When it is full, the queue spills out behind it onto the piste or path, where it blocks other skiers and annoys everyone more. The player can enlarge the queue area.
- **Wait time.** The estimated wait is the number of people in the queue divided by the effective capacity. It is shown on a board at the entrance and in the lift's details panel. Visitors read it when choosing a lift ([visitors.md](visitors.md) §7), and long waits lower their mood ([visitors.md](visitors.md) §8).
- **Leaving the queue.** Impatient visitors may give up and choose another lift. Visitors can also leave a queue when the lift stops for a long time.

### Opening and closing

Lift hours follow daylight by default ([seasons.md](seasons.md) §5). Each lift has three times:

| Time | What happens |
| --- | --- |
| **Opening** | The queue entrance opens and the lift starts carrying visitors. |
| **Queue closes** | **30 minutes before the lift closes.** The entrance gate closes, and no one new can join. Visitors already in the queue still ride. |
| **Lift closes** | The last visitor in the queue has boarded and reached the top. The lift stops. Ski patrol sweeps the pistes it serves. |

Example: in December, with lifts closing at 16:15, queues close at 15:45.

- The 30 minutes can be changed per lift, but shorter is risky: visitors may still be in a long queue when the lift should stop.
- If the queue is longer than 30 minutes at queue closing, the lift runs late until it is empty, which costs staff overtime.
- **Return lifts.** Some lifts are needed to get back to the village, for example over a ridge or from a neighbouring valley. The game marks them as return lifts. Visitors plan around their closing times, and the details panel shows "Last ride back at 15:45". Visitors who miss the last return lift are stranded; they need a taxi or bus and lose a lot of satisfaction.
- **Last descent.** Gondolas and cable cars keep running downhill after the uphill queue closes, until the last pedestrians and stranded skiers are down.

### Queue simulation and performance

A detailed queue is the most visible part of the lift for the player, so it gets real positions near the camera. Away from the camera, a queue is just an ordered list with a count and a wait time. Visitors switch between the two without the player noticing ([visitors.md](visitors.md) §9).

### What is built now (game-play-lift-queues)

- **Lanes.** Queued visitors stand one behind the other in lanes in front of the base station's loading point, in queue order, the front nearest the loading point. A lane has 10 places 1.2 m apart; lanes are 1.5 m apart and snake back away from the line. When a rider boards, everyone walks up one place. The queue area has a fixed size per type: **tow lifts 40, fixed-grip chairlifts 60, detachable chairlifts 80** places. Beyond that the line continues one behind the other straight back from the area's entrance, without blocking skiers.
- **Wait now.** People in the queue ÷ the lift's capacity at its set line speed, in whole minutes rounded up (120 people at 600 p/h = 12 min). Waits are real-time minutes at Play speed, the same clock the carriers run on. A lift that is not carrying visitors (broken down, closed for safety, being serviced, or before the lifts open) shows **Stopped**.
- **Statistics.** The game keeps each lift's peak wait today (reset when the lifts open) and, for every boarding, how long the rider stood in the queue; the day's average closes at the 21:00 night sweep and feeds the next night's resort value ([resort-value.md](resort-value.md) §3).
- **Details panel.** The lift panel shows Queue, Wait now and Peak wait today, updated while it is open.
- **Wait badge.** Above the base station of each lift with a wait of 5 min or more: the minutes and a band icon (5–9, 10–19, 20 min or more), so the band is never shown by colour alone. Tapping or clicking it selects the lift and opens its panel. Stopped lifts show no badge.
- **Lift choice.** A visitor who can reach several allowed lifts picks the lowest walking time plus wait; a lift at 20 min or more, or stopped, is only picked when every other one is too. This also applies after a pass, a rental, a locker, a toilet, a lesson or a mountain stop: lift bases within 300 m of each other are compared, so twin lifts share the queue ([visitors.md](visitors.md) §7).
- **Long-queue warning.** When a lift's wait stays at 20 min or more for one game hour, one Warning "Queue at <lift>: <N> min" with Show me is raised; it is raised again only after the wait has fallen below 10 min.
- **Not built yet.** Visitor mood, patience and leaving a queue, fences and mazes, enlarging the queue area, single-rider lanes, group boarding, the wait board at the entrance, the queue-closing time, spilled queues blocking skiers. (The queue-time map overlay is built: §10.)

## 6. Riding

### Loading

- **Drag lifts:** visitors grab the hanger and are pulled along on their skis or board. There is a chance they fall off, which is higher for beginners, snowboarders, icy tracks and bumpy, steep tracks. A visitor who falls off has to ski down to a piste or walk back to the queue. A fall near the bottom can stop the lift for a moment.
- **Fixed-grip chairs:** visitors board a chair moving at full line speed. Beginners and children sometimes misload, and the operator stops the lift for some seconds. On busy days this lowers throughput noticeably. Slowing the lift reduces misloads.
- **Detachable lifts and gondolas:** carriers slow to walking speed in the station. Loading is easy for everyone and the line hardly ever stops.
- **Cable cars and funiculars:** everyone boards together while the cabin waits.

### Boarding passing carriers

- Riders board the **carrier that passes the loading point**: the front of the queue takes its free places (one on a Button lift, two on a T-bar, the seat count on a chair). A carrier that passes while nobody waits goes up empty. Nobody boards while the lift is stopped or before the lifts open (`openspec/changes/game-play-real-time-motion`, spec `lift-riding`).
- So the **throughput follows the carriers**: places × 3600 / (spacing / line speed) per real hour at Play, the capacity of §3 at the current speed, and no carrier ever holds more than its places. A T-bar at 3 m/s with carriers 20 m apart boards 18 riders a real minute.
- A rider stays on their carrier: their position is the carrier's position in every step and every drawn frame. A stopped lift holds its riders where they are. At the unloading point they get off at the top station and go on from there; a removed lift sets its riders down at its top station.
- A save records each rider's lift and carrier; carriers' rider counts are rebuilt from the riders on load.

### On the lift

- Visitors cannot do anything while riding. They feel the weather: wind, cold and snow lower their warmth on open chairs, much less in bubbles and cabins.
- In the 3D world, carriers move along the cable at the line speed, with riders visible in their clothing colours ([visitors.md](visitors.md) §2).
- If a lift stops for a long time (breakdown, lightning), riders get cold and unhappy. If it cannot restart, the lift must be **evacuated**, which is a costly event, slow on long chairlifts, and bad for reputation.

### Unloading

At the top, visitors leave the station onto a piste, a path, a mid-station connection or a restaurant. If the exit area is crowded, unloading slows down. Mid-stations let visitors get on or off halfway.

## 7. Weather and conditions

Lifts react to the weather service ([weather.md](weather.md) §8):

| Condition | Effect |
| --- | --- |
| Wind above the type's limit | The lift runs slower, then closes. Exposed lifts on ridges reach the limits first. |
| Lightning within about 10 km | All lifts stop and unload. They reopen 30 minutes after the last strike in range. |
| Freezing rain or rime ice | De-icing before opening. Opening is delayed. |
| Whiteout on the upper mountain | Upper lifts close. |
| Avalanche danger 4–5 | Exposed lifts stay closed until avalanche control is done. |
| Not enough snow on the track | Drag lifts close. Chairs, gondolas and cable cars are not affected. |
| Heavy overnight snow | Stations and tracks need clearing; opening may be late. |

When a lift closes during the day, visitors on it are unloaded at the top, and visitors in its queue look for another lift ([visitors.md](visitors.md) §7).

## 8. Breakdowns and maintenance

- Each lift has a **reliability** value. Every operating hour carries a small chance of a breakdown. That chance rises with age, wear (hours run, people carried) and cold, and falls with maintenance.
- A breakdown stops the lift for minutes to hours, depending on the fault. A long stop with riders on the line becomes an evacuation (§6).
- **Maintenance** costs money and is done overnight or in the off-season ([seasons.md](seasons.md) §7). A major service in the off-season restores most reliability.
- The details panel shows reliability, the next service and recent stops.

**First playable version.** The first version uses a condition (0–100%) in place of reliability. It wears only while the lift runs: 0.4% (Button lift), 0.5% (T-bar), 0.8% (fixed-grip chair) or 1.2% (detachable) per game hour of daytime. The breakdown chance per running game hour is 0.5% (Good, 80% and up), 3% (Worn) or 10% (Poor). Below 25% the lift closes for safety. A broken-down or closed lift stays stopped until a mechanic repairs or services it. A routine **service does not stop the lift**. Maintenance happens during opening hours, not overnight. The details panel shows the condition, its band and the status. See [emergency-services.md](emergency-services.md) §3 for mechanics, times and costs.

### Upgrades, replacement and works

An existing lift can be improved without demolishing it (game-play-lift-upgrades):

- **Upgrades** are bought per lift in its details panel once their research is invented. Each costs a share of the lift's line price (its stations plus its price per metre times its length, without trees) and closes the lift for a few game days of works:

  | Upgrade | Fits | Effect | Price | Works | Needs |
  | --- | --- | --- | --- | --- | --- |
  | Extra carriers | tow, fixed-grip, detachable, gondola | carrier spacing × 0.8 (a quarter more carriers and capacity), running cost × 1.1 | 15 % | 2 days | – |
  | Stronger drive | every lift | maximum line speed × 1.15, running cost × 1.1 | 20 % | 3 days | – |
  | Heavy-duty sheaves | every lift | wear × 0.75 (on top of the research multiplier) | 10 % | 1 day | – |
  | Weather covers | detachable | covers fitted, comfort 80 | 12 % | 2 days | – |
  | Heated seats | detachable | comfort + 10 | 8 % | 2 days | Weather covers |

- **Replacement** swaps a lift for a larger type on the same stations: a larger variant of its family (Button lift → T-bar, Gondola 8 → Gondola 10, Cable car 80 → 100 → 150) or any type of a higher tier (tow < fixed-grip < detachable < gondola < cable car), as far as the build tools offer it. The preview runs the new type's line checks with the old lift left out and places the supports itself; a larger station may not fit (a building in the way, a line too short). The price is the new line price minus 20 % of the old line price as salvage. The works take 3 (tow), 7 (fixed-grip), 10 (detachable), 14 (gondola) or 21 (cable car) game days. The new lift keeps the id, name, slope connections and queue statistics, loses its upgrades and starts at 100 % with a fresh service. If something was built on the line meanwhile, the replacement is paid back and the old lift stays.
- **Works**: the queue closes at once, the lift runs until its last riders are off and stops, then the work time counts down day and night. While under works a lift neither wears nor costs running money and a mechanic does not start it. When the work is done the lift reopens inside the opening hours (08:30–16:30), otherwise at the next opening, with a notification.

### Inspections and certificates

Every lift needs a safety **certificate** to run (game-play-lift-inspections; see the [lift inspections spec](../openspec/changes/game-play-lift-inspections/specs/lift-inspections/spec.md)):

- **Valid, Withdrawn or Expired.** Only a Valid certificate lets the lift run. A new lift is certified at once by a free **acceptance inspection**. Every passed inspection makes the certificate Valid until 31 October 24:00 of the season year (1 November to 31 October); an inspection held in October makes it Valid until 31 October of the next year.
- **Yearly inspection** at 07:00 on a day between 1 and 20 October, fixed per lift (1 + the lift's id modulo 20). At 1 November 00:00 a certificate that was not renewed Expires, the lift stops with its normal smooth stop and a Warning is raised. On 24 September at 08:00 an Info reminder tells the player to service worn lifts.
- **Pass chance:** Good 98 %, Worn 85 % or Poor 55 %, minus 2 points per full year since the lift was built (at most 20), minus 10 when no service or repair was finished in the last 60 game days, minus 3 per breakdown in the last 90 game days (at most 15). A Critical, broken-down or closed lift fails without a roll. Results come from their own saved random stream, so the same save gives the same results at every game speed. Every inspection except the acceptance costs a fee by type (Button lift Tl 1,500, T-bar Tl 2,500, fixed-grip chair Tl 5,000, detachable Tl 8,000, gondola Tl 10,000, cable car Tl 12,000), pass or fail; the balance may go below zero.
- **A failed inspection** withdraws the certificate and stops the lift. It lists the findings (condition, age, no service, breakdowns) and the required work (Repair when broken down, otherwise Full service). A mechanic does that work like any service, even at 80 % or more; the first 07:00 at least one game hour after it is done, a **re-inspection** runs. A pass starts the lift again with its normal smooth start; a fail withdraws it again.
- **Major incident:** a breakdown that is still open after 4 game hours with at least one rider on the line raises an Urgent notification and takes 3 points off the reputation at once ([resort-value.md](resort-value.md) §6). After the repair the lift stays stopped ("Awaiting inspection") until an incident inspection, booked for the first 07:00 an hour later, passes.
- The lift panel has a **Certificate** section (state, next inspection, findings, required work and a History button with the last 5 inspections), and the status reads "No certificate" or "Awaiting inspection" when it applies. Upgrades and moving a lift will use the same withdraw-and-book entry point later.

## 9. Costs and staff

Each lift has:

- **Build cost:** a base cost per station plus a cost per metre of line. Expensive terrain (rock, forest clearing, high altitude) costs more. Altitude is more expensive to build on (game plan §3).
- **Upkeep per day:** maintenance, insurance and a share of the major service.
- **Staff:** operators at the base and end stations, more for big stations. Staff costs run during operating hours.
- **Energy:** grows with the number of people carried, the vertical rise and the hours run.

Rough real-world reference points for balancing (game prices will be tuned):

| Type | Typical real build cost |
| --- | --- |
| Rope tow / button lift | € 0.1–0.5 million |
| T-bar lift | € 0.5–1.5 million |
| Fixed-grip chairlift | € 2–5 million |
| Detachable chairlift | € 8–15 million |
| Gondola | € 15–40 million |
| Cable car | € 20–60 million |
| Funicular | € 30–100 million |

## 10. Player information

- **Tap a lift** (station, pole or cable) to open its details panel. It shows: name, type, status (open, slowed, closed and why), length, vertical rise, capacity and today's throughput, queue length and wait, ride time, opening and queue-closing times, reliability, upkeep, and the pistes it serves. The panel in the [design system showcase](../design-system/showcase.html) is this panel.
- **Controls** in the panel, all on-screen buttons: open or close, speed, opening hours, queue-closing time, upgrade, repair, replace, demolish.
- **Built now:** the panel shows the maximum speed (and comfort for detachables) with upgrades, the works status with the days left ("Upgrade works – 2 days left", "Being replaced – 14 days left"), an **Upgrades** section with one row per fitting upgrade (Fitted, Requires research with Open Research, Needs, Not enough money or Buy with a Confirm / Cancel step), and **Replace** with a type choice (locked types shown with a lock and Open Research) and a preview with price, work time, reasons, Confirm, Back and Cancel (§8). **Close lift / Open lift** sits first in the panel's action row, with no confirmation, and also works while paused ([lift-closures spec](../openspec/specs/lift-closures/spec.md)). Closing empties the queue at once, and those visitors choose again. Nobody boards, the riders already on the lift get off at the top, and then the lift stops with its normal smooth stop. A gondola stops only when no leg has anyone on it. The lift stays stopped through the morning opening, repairs, services and inspections until the player taps Open lift. Visitors leave it out of their routes. While stopped it has no running cost and no wear. The status reads "Closing" while the lift empties and "Closed" once it has stopped, after any fault or works status. The wait reads Closed in the panel, on the wait badge and in the queue overlay, and it does not count towards the peak wait. Close lift is disabled during works, with the reason "Not available during works". Opening a lift inside the lift hours starts it, or lets a lift that is still emptying board again. Outside the hours it opens at the next opening time. Closed lifts are kept in the save.
- **Queue times overlay** (game plan §14, [map-overlays spec](../openspec/specs/map-overlays/spec.md)): a label over every lift's base station with its wait ("12 min") or "Stopped", with an icon and colour per band (under 5, 5–9, 10–19, 20 or more minutes); tapping a label opens the lift's panel. While it is on, the wait badges are hidden so each lift has one wait label.
- **Notifications:** lift closed by wind, lightning or breakdown; queue longer than 15 minutes; queue area full; return lift closing soon.

## 11. MVP scope

The first playable version (game plan §15) needs:

- **In:**
  - The rope tow / button lift and the T-bar, both start lifts (the Triple chairlift is the first lift research).
  - The base station → poles → end station build flow with preview, Confirm and Cancel, and validity checks.
  - Length, vertical rise, speed, capacity, ride time.
  - Queues with real visitor positions and a wait time.
  - Opening hours, with queues closing 30 minutes before the lift.
  - Falling off drag lifts.
  - Closing in strong wind.
  - Upkeep.
  - The lift details panel.
- **Later:**
  - Chairlifts, gondolas, cable cars, funiculars.
  - Mid-stations, carrying people down, return lifts, single-rider lanes and other upgrades.
  - Breakdowns, evacuations and maintenance.
  - Lightning and icing.
- **Built after the MVP:** lift upgrades (Extra carriers, Stronger drive, Heavy-duty sheaves, Weather covers, Heated seats) and replacing a lift along the same line, both with works that close the lift for a few days (§8).

## 12. Open questions

- How hands-on should operations be: should the player adjust speed and staff per lift, or set a policy once?
- Should breakdowns need a repair crew that moves through the world, or just a repair timer?
- Should lifts age visibly and become a reason to replace them, as in real resorts?
- Should the player set lift-pass access per lift, for example a cheaper beginners' pass that covers only the nursery lifts?
