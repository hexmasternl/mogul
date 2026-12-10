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

## 4. Piste grooming

### What grooming does

**Snow groomers** (piste bashers) drive over the pistes at night. Grooming:

- **Smooths** the surface: removes tracks, bumps and moguls.
- **Packs** new snow, which makes the base last longer and resist melting.
- **Repairs wear** from skier traffic ([weather.md](weather.md) §6).
- Leaves fresh **corduroy**, the surface most visitors like best in the morning.

### The grooming service

Groomers are machines based at a **groomer garage**, each driven by a groomer driver ([financial.md](financial.md) §5).

| Groomer | Unlock | Grooms | Speed |
| --- | --- | --- | --- |
| **Standard groomer** | Start | Green, blue and red pistes | About 3 hectares per hour |
| **Winch groomer** | Research | Steep red and black pistes; a cable anchored at the top holds it on the slope | About 1.5 hectares per hour |

A piste's area is its length times its width: a 1,200 m piste that is 40 m wide is 4.8 ha.

The night shift starts after the closing sweep by ski patrol and ends before the lifts open: about 12 hours in December, less in April. Driving to and from each piste is part of the shift, the same way travel counts for mechanics. Grooming is only done when pistes are closed, for safety. A piste can be groomed during the day only if the player closes it.

### Choosing which pistes to groom

The player sets a **grooming plan** per piste in the grooming panel or the piste's details panel:

| Setting | Meaning |
| --- | --- |
| **Every night** | The default for new pistes |
| **Every other night** | Saves machine hours on quiet pistes |
| **Automatic** | The service grooms the piste when its surface gets worse than "good" |
| **Never (mogul piste)** | The piste is left to form moguls on purpose: for experts |
| **Groom tonight** | A one-off, for example after heavy snow |

When there is not enough groomer time for the whole plan, the service grooms by **priority**: pistes the player marked high priority first, then the busiest pistes, then the rest. The grooming panel shows how many hours the plan needs and how many the fleet has, like the maintenance panel.

Weather affects grooming ([weather.md](weather.md) §6):

- **During heavy snowfall** grooming is less useful: new snow covers it again by morning. The service can wait for the early morning.
- **Grooming wet snow before a hard frost** makes ice. On automatic, the service waits until the snow has frozen and grooms in the early morning instead.
- **Storms** stop grooming on exposed upper pistes.

### Moguls: what happens without grooming

A piste that is not groomed changes with every skier who uses it. Skiers carve turns in the same places, and the snow piles up into bumps and then **moguls**. Each ungroomed piste has a **mogul level**:

| Mogul level | Typically after (busy piste, no new snow) | Surface |
| --- | --- | --- |
| 0 — Smooth | Freshly groomed | Corduroy, then packed |
| 1 — Bumpy | 1 day of traffic | Small bumps, still easy |
| 2 — Moguls | 2–3 days | A real mogul field; tiring, harder to ski |
| 3 — Heavy moguls | 4 or more days | Large, steep moguls; hard for everyone except experts |

- Busy and steep pistes build moguls fastest. Quiet pistes stay bumpy for longer before turning into moguls.
- Green pistes are gentle and build bumps slowly; they stop at level 1 or 2.
- **New snow** softens moguls and hides them for a while. After a big snowfall, an ungroomed piste is powder first and moguls again a few days later.
- **Grooming** resets the piste to level 0. Heavy moguls may need two nights, or a winch groomer on steep pistes.

### Moguls change the piste's difficulty

Moguls make a piste much harder to ski. From mogul level 2, the piste counts as **one colour harder** for routing ([simulator.md](simulator.md) §4):

| Groomed colour | Mogul level 2 | Mogul level 3 |
| --- | --- | --- |
| Green | Blue | Blue |
| Blue | Red | Red |
| Red | Black | Black |
| Black | Black (mogul) | Black (mogul) |

- The piste map and the piste's details panel show both: "Kälberhang: blue, currently skis as **red** (moguls, 3 days ungroomed)".
- **Less skilled visitors avoid it.** Visitors only use pistes they can ski ([simulator.md](simulator.md) §7), so novices stop using a blue piste once it skis as red. They also stop taking lifts whose only way down is now that piste.
- **Experts and advanced visitors who like moguls** go looking for it: a dedicated mogul piste is a good feature for them.
- A piste that turns into moguls can create a **difficulty trap** for the visitors it was meant for. The simulator reports it and suggests grooming it ([simulator.md](simulator.md) §8, §10).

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
