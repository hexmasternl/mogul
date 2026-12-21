# Emergency and resort services

> The services that keep the resort safe and in shape: medical care and mountain rescue, maintenance mechanics for lifts and accommodation, and night-time piste grooming.
> Builds on [simulator.md](simulator.md) (location, routing, falls), [lifts.md](lifts.md) (reliability, breakdowns), [accomodations.md](accomodations.md) (condition, stars), [weather.md](weather.md) (snow surfaces) and [financial.md](financial.md) (costs and staff).

## 1. Overview

| Service | Based at | Does | Works |
| --- | --- | --- | --- |
| **Medical care and mountain rescue** | First-aid post, hospital | Treats injured and ill visitors; fetches injured visitors from the mountain | During opening hours; the hospital is open around the clock |
| **Maintenance mechanics** | Service depot | Keeps lifts and accommodation in good condition; repairs breakdowns | Day shifts, plus early-morning and call-out work |
| **Piste grooming** | Groomer garage | Smooths and packs the pistes the player chooses | At night, after the pistes close |

All three are run by staff the player hires, working from buildings the player places, and moving through the world like visitors do. **Where** their buildings are and **how many** people work there decides how fast and how well they work.

### How the staff look

Staff are drawn with the visitor figure and rig, in fixed uniforms so the player finds them in any crowd ([look-and-feel.md](look-and-feel.md) §7.1 and §8.8, [design system](../design-system/mogul-design.md#uniform-colours)); only skin and hair vary:

- **Medical staff** (ski patrol, rescuers, hospital and first-aid staff): a white ski suit with a large red cross on the back of the jacket, a red helmet with goggles, red mittens and red skis. Not shown in the game yet; they appear with injuries and rescues.
- **Mechanics** and other workers: a bright red one-piece work suit with silver reflective bands on the chest, arms and shins, a black belt with a tool pouch and a black beanie. This replaces the orange work jacket of the first mechanic figure, because orange is reserved for ski instructors.
- **Groomer drivers** sit in the cab and are not seen; if they are, they wear the workers' red suit.

## 2. Medical care and mountain rescue

### Injuries

Skiing comes with injuries. The simulator decides when a visitor gets hurt ([simulator.md](simulator.md) §6):

| Cause | More likely when |
| --- | --- |
| Falls | Icy, slushy or mogul pistes; a piste at or above the visitor's level; poor visibility; tired visitors |
| Collisions | Crowded pistes; fast skiers above slow ones; junctions with poor sight |
| Lift accidents | Falling off a drag lift on a steep track; very rare on chairs |
| Snow park and off-piste (later) | Jumps, rocks, avalanches |
| Illness | Cold days, long stays; tired or cold visitors catch colds and stomach bugs |

Most falls cause no injury. About 1 to 3 injuries per 1,000 skier days is a realistic level, and well-run resorts sit at the low end.

| Severity | Share | What happens |
| --- | --- | --- |
| **Minor** (bruise, sprain) | 60% | The visitor gets down by themselves and goes to the first-aid post or hospital. Stops skiing for the day. |
| **Moderate** (knee, wrist, concussion) | 35% | The visitor cannot get down alone. **Mountain rescue** fetches them and brings them to the hospital. Their skiing holiday is usually over. |
| **Serious** | 5% | Rescue is urgent. Needs a hospital with full care, or a transfer to a hospital in the valley (helicopter, later). |

### Medical buildings

| Building | Unlock | Treats | Houses | Notes |
| --- | --- | --- | --- | --- |
| **First-aid post** | Start | Minor injuries | 1–2 ski patrollers with a rescue sled | Small hut at a base station or mountain station. Patches people up and calls rescue. |
| **Hospital (medical centre)** | Early research | Minor and moderate injuries, illness | The mountain rescue team: rescuers, snowmobiles, rescue sleds | In the village. Visitors can walk in. Size sets how many patients it can treat at once. |
| **Hospital upgrade: surgery and helipad** | Later research | Serious injuries | Rescue helicopter | Saves the long transfer to the valley. Raises the resort's safety reputation. |

Without a hospital, moderate and serious injuries are sent to a hospital in the valley. That takes a long time and costs reputation.

### Mountain rescue

The **mountain rescue team** is based at the hospital, with optional **rescue posts** on the mountain (at first-aid posts or lift stations) to shorten response times.

When a visitor is injured on the mountain:

1. **Alarm:** the injury is reported. The nearest free rescuer is sent.
2. **Travel to the visitor:** by snowmobile or on skis along pistes and paths, or up a lift. The simulator knows where the injured visitor is ([simulator.md](simulator.md) §5), so travel time is calculated through the network.
3. **Treatment on the spot** and loading onto a rescue sled (akja).
4. **Transport down** to the nearest lift that runs down, the base station or the village, then by ambulance to the hospital.
5. **Treatment** at the hospital.

Each rescuer handles one rescue at a time. With too few rescuers or rescue posts too far away, injured visitors wait in the snow, getting colder. **Response time** is the key number:

| Average response time | Effect |
| --- | --- |
| Under 10 minutes | Excellent. Visitors and their groups feel looked after. |
| 10–20 minutes | Acceptable |
| 20–40 minutes | Poor. Injured visitors and their groups lose a lot of satisfaction; reputation suffers. |
| Over 40 minutes | Very poor. Notifications, reputation loss, and serious injuries get worse. |

Ski patrol also does the closing sweep and helps stuck visitors ([simulator.md](simulator.md) §8). Patrollers and rescuers come from the same team, so a busy closing sweep means slower rescues.

### Effects on the game

- **Injured visitors** stop skiing, and their groups often stop too for that day. A stay guest with a moderate injury goes home early or stays and spends less.
- **Satisfaction and reputation:** injuries always cost some satisfaction. A fast rescue and good treatment limit the damage; a slow one makes it much worse.
- **Money:** treatments are paid by visitors' insurance, so the hospital earns a fee per patient. That covers part of its running costs, but not all of it. A hospital is a service, not a business.
- **Prevention** is cheaper than rescue: groomed pistes, enough green and blue terrain for the visitors who come, pistes that are not overcrowded, and no difficulty traps ([simulator.md](simulator.md) §8).

### What is built now (game-play-ski-patrol-rescue)

The first version ([openspec change game-play-ski-patrol-rescue](../openspec/changes/game-play-ski-patrol-rescue/design.md)) covers injuries on runs, the ski patrol and the medical centre. It deliberately keeps these numbers:

- **Injury chance per run:** 0.013% base, times the skill factor (2.5 on the hardest colour the skier may ski, 1.0 one colour easier, 0.6 two or more easier, 1.5 for beginners), times 1.3 with snowfall from 2 cm/h, times 1.5 at avalanche danger 3 or more, times the piste surface factor. That gives about 1 to 2 injuries per 1,000 skier days. The roll is made when a run starts, from its own random stream.
- **Two severities:** 60% minor, 40% moderate. A minor injury finishes the run at half speed and walks to the nearest medical centre (30 min treatment, Tl 80 fee); it heals overnight. A moderate injury stops the skier on the slope, stops their group for the day and raises the alarm; after treatment (2 hours, Tl 400 fee) the visitor goes home and the stay ends the next morning. Fees are booked as other income; the fees and the patroller wage are in the balance file (section `rescue`).
- **Ski patrol:** up to 2 patrollers per rescue station at Tl 200 per day each, each with a snowmobile with rescue sled, riding straight over the terrain at 30 km/h like the mechanics. The nearest free patroller takes an alarm; a busy patroller goes on to the next waiting rescue without returning. Treating on the slope takes 10 minutes, the hand-over at the medical centre 5 minutes.
- **Valley rescue:** with no patroller hired at all, the rescue takes 1 hour and a Warning says so. A rescue still waiting after 20 minutes raises the "Injured skier still waiting" Warning.
- **Reputation:** each night the slow rescues of the day cost reputation: 0.5 for a wait of 20 to 40 minutes, 1.5 for more than 40 minutes, 2 for a valley rescue, at most 5 per night.
- **Not yet built:** severe injuries and the hospital, the helicopter, avalanche victims, the closing sweep and help for stuck visitors, and the satisfaction effect of injuries.

## 3. Maintenance mechanics

### Wear and condition

Every lift and every accommodation has a **condition** from 0 to 100% ([financial.md](financial.md) §4). It drops a little every day:

| Wears faster when | Lifts | Accommodation |
| --- | --- | --- |
| Heavy use | People carried, hours run | Guest nights, full occupancy |
| Age | Years since built or since the last major service | Years since built or renovated |
| Weather | Cold, wind, icing, wet snow | Cold (heating), wet (snow and water damage) |
| Complexity | Detachable chairs and gondolas more than drag lifts | Pools and spas more than rooms |

A new T-bar in normal use loses about 1% a week without maintenance; a busy gondola about 3%.

| Condition | Lifts | Accommodation |
| --- | --- | --- |
| 80–100% Good | Normal reliability | Full score |
| 50–79% Worn | More breakdowns ([lifts.md](lifts.md) §8) | Quality score drops; guests notice small things |
| 25–49% Poor | Frequent breakdowns; slower speed advised | Stars likely drop ([accomodations.md](accomodations.md) §5); services start failing (the sauna is out of order) |
| Below 25% Critical | **Must close** for safety until repaired | Rooms taken out of use; serious complaints |

### Service mechanics

**Service mechanics** keep condition up. They are hired as staff (maintenance technicians, [financial.md](financial.md) §5) and are based at a **service depot**: a workshop in the village. Later, **mountain workshops** at large lift stations reduce travel time.

Mechanics do three kinds of work:

| Work | When | Effect |
| --- | --- | --- |
| **Routine service** | On a schedule per asset | Restores condition |
| **Repair** | After a breakdown or failure | Gets the lift or service running again. Urgent. |
| **Major service** | Off-season ([seasons.md](seasons.md) §7) | Restores most of the condition lost to age. Lump sum. |

Each asset needs a number of **service hours per week**, more for large and complex assets (the guide values are in [financial.md](financial.md) §4). Lifts are serviced before opening or after closing where possible. Work during opening hours closes the lift, or part of the hotel, while the mechanic works.

### Travel time

A mechanic works an 8-hour shift. Not all of it is spent working: they also have to **get to each asset and back**. The simulator calculates travel through the network ([simulator.md](simulator.md) §4):

- By van on village roads.
- By snowmobile along pistes and paths, and only outside opening hours or on closed pistes.
- By lift to mountain stations (only while the lift runs).
- On foot between nearby buildings.

```
work hours available per mechanic per day = shift length − travel time − breaks
```

Example: a mechanic has 8 hours. Servicing the Dorfbahn base station and its end station, then two apartment buildings in the village, takes 5 hours of work and 1.5 hours of travel. That leaves 1 hour for anything else. The same work spread over a big resort could take 3 hours of travel.

So the number of mechanics a resort needs grows with:

- The **number and complexity** of lifts and buildings.
- **How spread out** they are: far-away lifts and buildings on the mountain cost travel time.
- **Where the depots are:** a mountain workshop near a cluster of lifts saves hours every day.

### Planning the work

Mechanics plan their own day by default:

1. **Repairs first**, nearest first. Lifts before accommodation, because a stopped lift strands visitors.
2. **Then overdue routine services**, by lowest condition.
3. **Group nearby jobs** to cut travel.

The player can set **priorities** per asset (for example "always keep the Gipfelbahn above 80%") and can send a mechanic to a specific job from the asset's details panel.

### Workload and hiring

The **maintenance panel** compares the service hours needed with the hours the mechanics actually have after travel:

| Workload | Meaning | Notification |
| --- | --- | --- |
| Below 80% | Mechanics have spare time | None |
| 80–100% | Fully used | None |
| Above 100% | Work piles up; condition drops | **Warning**: "Maintenance is falling behind: 3 lifts and 2 buildings are overdue. Hire about 2 more mechanics, or build a workshop near the Gipfelbahn." |
| Assets in Critical | Lifts closed, rooms out of use | **Urgent** |

As the resort grows, the player keeps hiring mechanics and adding workshops. The panel shows how the needed hours will change before the player confirms a new lift or building.

### First playable version (lift maintenance)

The first version ([openspec change game-play-lift-maintenance](../openspec/changes/game-play-lift-maintenance/design.md)) covers lifts only. It deliberately differs from the plan above in these ways:

- **Wear is per running hour, not per week.** A lift loses condition only while its cable moves, by type: Button lift 0.4%, T-bar 0.5%, fixed-grip chair 0.8%, detachable 1.2% per game hour. Age, weather and riders carried come later. Time counts by day only (08:00–21:00): the night fast-forward adds no wear.
- **Breakdown chance per running game hour, by band:** Good 0.5%, Worn 3%, Poor 10%. A Critical lift (below 25%) is closed for safety and cannot break down.
- **A service does not stop the lift.** The mechanic works at the top station while it runs. Only a broken-down or closed lift stays stopped until the work is done.
- **Service and repair times:** a service takes 30 (Button lift), 45 (T-bar), 90 (chair) or 150 (detachable) game minutes; a repair takes the service time plus 30 minutes. Both restore the lift to 100%.
- **Mechanics are based at a maintenance garage**, up to 4 per garage, at Tl 230 per mechanic per day. Each has their own snowmobile and rides it straight over the terrain at 30 km/h to the top station, with 10 s to step off and on. There are no shifts, vans, lift rides or workshops yet; mechanics pause at night.
- **Planning:** repairs first, then lifts below 80%, nearest first, one mechanic per lift. After a job a mechanic goes on to the nearest lift below 90% before returning. Idle mechanics look for work every 15 game minutes and at once on a breakdown. There is no workload panel yet: the "Lifts need maintenance" warning comes when a lift first drops below 80% while no mechanic is hired.

**Inspections (game-play-lift-inspections).** A lift that fails its yearly inspection has to be serviced or repaired by a mechanic before its re-inspection: the failed inspection's required work (Full service, or Repair for a broken-down lift) makes the lift count as due for service even at 80 % or more, and a mechanic who finishes it books the re-inspection for the first 07:00 at least one game hour later. A lift without a Valid certificate, or one that waits for an incident inspection, stays stopped after the work ("running again" is raised only when it starts), so neglected lifts cost the player the whole season. A breakdown that is still open after 4 game hours with riders on the line is a major incident, which takes 3 reputation points and needs an incident inspection after the repair. See [lifts.md](lifts.md) §8 and the [lift inspections spec](../openspec/changes/game-play-lift-inspections/specs/lift-inspections/spec.md).

**Mechanic pool (game-play-mechanic-pool).** Mechanics are hired into **one resort-wide pool** from the **Staff** panel (Resort menu, below Land), not at a garage. The pool holds up to 4 mechanics per built maintenance garage; without a garage Hire mechanic is disabled ("Build a maintenance garage first to hire mechanics"), and at the cap it says "Build another maintenance garage to hire more". A new mechanic's home garage is the garage with the fewest mechanics (lowest garage id on a tie); their snowmobile parks there. The Staff panel lists every mechanic with home garage and activity, the wage per mechanic and in total, and how many groomers had a driver last night; Dismiss asks for Confirm or Cancel. The garage panel only lists its mechanics' activities and has a **Manage mechanics** button that opens the Staff panel.

**Mechanics drive the groomers.** At 19:00, before the night run is planned, every mechanic who is idle at their garage or riding back to it (no claimed lift job) is free to drive a groomer. Free mechanics first take the groomers of their own garage (winch groomer first), then the remaining free mechanics take the remaining groomers, winch first, then by garage id. A driver of another garage rides there on their snowmobile at 30 km/h first, so that groomer starts later and must be back in time for the ride home. Drivers take no lift jobs at night, can't be dismissed ("Driving tonight"), and are idle at their home garage by 08:00. Mechanics who don't drive keep looking for lift work as before. Saves keep each groomer's driver and the shortfall flags below; older saves load with no drivers until the next 19:00.

## 4. Piste grooming

### What grooming does

**Snow groomers** (piste bashers) drive over the pistes at night. Grooming:

- **Smooths** the surface: removes tracks, bumps and moguls.
- **Packs** new snow, which makes the base last longer and resist melting.
- **Repairs wear** from skier traffic ([weather.md](weather.md) §6).
- Leaves fresh **corduroy**, the surface most visitors like best in the morning.

### The grooming service

Groomers are not bought on their own: every **Maintenance garage** comes with **2 piste groomers**. The groomers of all garages form one fleet. A small resort is covered by one garage; a large resort needs more garages, because a groomer can only groom so much in one night.

| Groomer | Unlock | Grooms | Speed |
| --- | --- | --- | --- |
| **Standard groomer** | Start | Green, blue and red pistes | 3 hectares per hour |
| **Winch groomer** | Research (`research.snow.winch-groomer`), then convert a standard groomer at its garage for Tl 40,000 (one-way, after Confirm) | Pistes of every colour; a cable anchored at the top holds it on the slope | 1.5 hectares per hour |

Which pistes a groomer can groom follows the piste's groomed colour (from its steepest stretch), not its current colour. The research `research.snow.grooming-basics` makes every groomer 25 % faster. A piste's area is its length times its width: a 1,200 m piste that is 40 m wide is 4.8 ha.

The night run starts at **19:00**, while the day still runs at normal speed (visitors have mostly left by 17:00), so the player sees the groomers set out before the night is fast-forwarded at 21:00. Every groomer must be back at its garage by **08:00**. Driving to and from each piste is part of the shift: groomers drive in a straight line over the map at 15 km/h. Groomers and visitors still on a piste pass each other: no collisions, falls or accidents, and the piste stays open.

### Choosing which pistes to groom

Every piste has a **Grooming switch**, on when the piste is built. The player switches it off and on in the piste's details panel (also while paused); a change after 19:00 counts from the next night. A piste with grooming off is left to form moguls on purpose.

At 19:00 the run is planned once for the groomers that have a driver (§3, mechanic pool); a groomer without a driver stays parked. The pistes with grooming on are taken **oldest last groomed first**, then higher mogul level, then lower piste number. Each goes to the groomer that can groom it, finishes it earliest and still gets home by 08:00. A piste that fits no groomer is skipped for the night, and smaller pistes after it may still fit. Skipped pistes keep ageing and come first the next night.

Later versions may add a fuller grooming plan (every other night, automatic, groom tonight, priorities), a grooming panel with hours needed against hours available, separate drivers and running costs, and weather effects ([weather.md](weather.md) §6): grooming during heavy snowfall is less useful, grooming wet snow before a hard frost makes ice, and storms stop grooming on exposed upper pistes.

### Moguls: what happens without grooming

A piste that is not groomed turns into **moguls**. Its **mogul level** follows the number of days since it was last groomed (or built), counted at each 08:00 morning:

| Mogul level | Days ungroomed | Surface |
| --- | --- | --- |
| 0 — Smooth | 0–4 | Corduroy after a grooming night (until 19:00 the next day), then packed |
| 1 — Moguls | 5–7 | Small bumps |
| 2 — Moguls | 8–10 | A real mogul field |
| 3 — Heavy moguls | 11 or more | Large moguls |

- **Grooming** resets the piste to level 0 in one night, whatever its level.
- Moguls building faster with traffic or steepness, and new snow softening or hiding them, wait for later versions.
- When a piste with grooming on reaches level 1, one **Warning** notification is raised that morning (one per morning, naming the first piste and how many others). Its reason is the first that fits the first piste: there is no maintenance garage (build one); a black piste and no winch groomer (convert one); on a night the piste was skipped a groomer able to groom it stood parked without a driver ("Hire more mechanics: 2 of 4 groomers had no driver last night", with an **Open Staff** action); otherwise the groomers couldn't reach it in 5 nights (build another maintenance garage for more groomers). Show me moves the camera to the piste. Pistes with grooming off never raise it.

### Moguls change the piste's difficulty

From mogul level 1 the piste skis **one colour harder** for routing ([simulator.md](simulator.md) §4):

| Groomed colour | Mogul level 1–3 |
| --- | --- |
| Green | Blue |
| Blue | Red |
| Red | Black |
| Black | Black (moguls) |

- The piste's details panel shows both: "Blue, currently skis as red", with "Moguls level 1" and the days ungroomed.
- **Less skilled visitors avoid it.** Visitors only use pistes they can ski ([simulator.md](simulator.md) §7), so a visitor who skis up to blue stops using a blue piste once it skis as red. They also stop taking lifts whose only way down is now that piste, and use them again once it has been groomed.
- Whether a mogul piste kept on purpose counts as a feature for experts is still open.


## 5. Costs

| Service | Build | Running |
| --- | --- | --- |
| First-aid post | Tl 60,000 | 1–2 ski patrollers while open |
| Hospital | Tl 2–5 M by size | Doctors and nurses, rescuers, snowmobiles. Earns a fee per patient. |
| Rescue post on the mountain | Tl 40,000 | Rescuers stationed there |
| Service depot | Tl 300,000 | Mechanics (year-round), vans, spare parts |
| Mountain workshop | Tl 250,000 | Saves travel time; no extra staff needed |
| Groomer garage | Tl 400,000 | Space for the fleet |
| Standard groomer | Tl 400,000 per machine | Driver, fuel per hour, maintenance |
| Winch groomer | Tl 650,000 per machine | Driver, fuel per hour, maintenance |

Wages are in [financial.md](financial.md) §5. All values are starting points for balancing.

## 6. Player information and notifications

| Panel | Shows |
| --- | --- |
| **Medical** | Injuries today and this season, by severity and by piste; average response time; hospital occupancy |
| **Maintenance** | Every asset's condition and next service; workload of the mechanics (needed hours vs available after travel); open repairs |
| **Grooming** | The grooming plan per piste, last groomed, mogul level, effective colour; groomer hours needed vs available |

| Notification | Severity |
| --- | --- |
| Injured visitor waiting for rescue more than 20 minutes | Warning |
| Many injuries on one piste ("7 injuries on the Steilkante this week: icy and crowded") | Warning |
| Maintenance falling behind; hire mechanics or build a workshop | Warning |
| Lift or accommodation in critical condition | Urgent |
| Grooming plan does not fit in one night | Warning |
| A piste skis one colour harder because of moguls, and visitors who used it now avoid it | Warning, with "Groom tonight" and "Show me" buttons |

All panels and notifications are opened by tapping; nothing depends on hover.

## 7. Scope

The first playable version (game plan §15) needs:

- **In:**
  - One first-aid post with a ski patroller for injuries.
  - One mechanic with wear, condition and travel time, for the drag lifts.
  - One standard groomer with a per-piste grooming plan.
  - Moguls with the effective colour, and visitors avoiding the piste.
- **Later:**
  - The hospital and mountain rescue team, rescue posts, helicopter.
  - Accommodation maintenance (accommodation comes after the MVP).
  - Mountain workshops.
  - Winch groomers.
  - Illness.
  - Mechanic priorities and the full panels.

## 8. Open questions

- Should rescuers and mechanics be visible agents on snowmobiles in the 3D world, or only shown through their effects? Seeing a rescue on the piste adds a lot of life.
- Should avalanche control (closing slopes, controlled blasting after heavy snow, [weather.md](weather.md) §6) be part of this service or a separate one?
- Should the player be able to build dedicated mogul and snow-park features, or only create mogul pistes by not grooming?
