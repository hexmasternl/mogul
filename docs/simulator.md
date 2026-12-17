# Simulator

> The main simulation engine: how it ties the season, weather, visitors and lifts together, knows where every visitor is, routes visitors only over pistes they can ski, and warns the player when the piste network traps them.
> Builds on [seasons.md](seasons.md), [weather.md](weather.md), [visitors.md](visitors.md), [lifts.md](lifts.md) and the [game plan](game-plan.md).

## 1. What the simulator does

The **simulator** is the heart of the game. It owns the game clock and the state of the whole resort, and it moves everything forward in time:

- It **runs the clock** and the day loop ([seasons.md](seasons.md) §2).
- It **asks the weather service** for the weather and snow conditions ([weather.md](weather.md)).
- It **asks the visitor generator** for new visitors ([visitors.md](visitors.md)).
- It **knows where every visitor is**, at every moment.
- It **moves visitors** through the resort: walking, queueing, riding lifts, skiing pistes, eating, going home.
- It **runs the lifts and their queues** ([lifts.md](lifts.md)).
- It **routes visitors only over pistes that match their skill**.
- It **checks the piste network** for dead ends and difficulty traps, and **notifies the player** so they can fix them.
- It **lets visitors decide whether to pay** for passes, rooms and services, and **watches refusals**. When visitors keep refusing a price, it tells the player to lower it (§12).
- It **books the money** and updates reputation.

Everything the player sees moving in the 3D world is the result of the simulator's state. The renderer only draws that state; it never changes it.

## 2. Parts of the simulator

```mermaid
flowchart TD
    Clock[Clock and calendar<br/>seasons.md] --> Sun[Sun position]
    Clock --> Weather[Weather service<br/>weather.md]
    Sun --> Weather
    Weather --> Snow[Snow model]
    Snow --> Network[Resort network<br/>lifts, pistes, paths, buildings]
    Weather --> Network
    Clock --> Generator[Visitor generator<br/>visitors.md]
    Weather --> Generator
    Generator --> Agents[Visitor agents<br/>location, decisions, movement]
    Network --> Router[Route planner]
    Router --> Agents
    Agents --> Lifts[Lift operations and queues<br/>lifts.md]
    Lifts --> Agents
    Agents --> Economy[Economy and reputation]
    Lifts --> Economy
    Generator --> Prices[Price monitor]
    Agents --> Prices
    Prices --> Notify
    Network --> Validator[Network validator]
    Agents --> Validator
    Validator --> Notify[Notifications]
    Weather --> Notify
    Lifts --> Notify
```

| Part | Responsibility |
| --- | --- |
| **Clock and calendar** | Game date and time, speed and pause, day loop, season phases ([seasons.md](seasons.md)). |
| **Sun position** | Sun elevation and direction for lighting, shadows and snow melt ([seasons.md](seasons.md) §3). |
| **Weather service and snow model** | Weather per hour, snow per piste segment, conditions scores ([weather.md](weather.md)). |
| **Resort network** | Everything the player builds, as a graph that visitors move through (§4). |
| **Visitor generator** | Bookings, day visitors each morning ([visitors.md](visitors.md)). |
| **Visitor agents** | Each visitor's location, state, needs and decisions (§5–6). |
| **Route planner** | Which lift and which piste a visitor takes, within their skill (§7). |
| **Lift operations** | Lift status, speed, queues, boarding, riding, unloading ([lifts.md](lifts.md)). |
| **Network validator** | Finds dead ends, difficulty traps and unreachable parts of the network (§8). |
| **Economy and reputation** | Income, expenses, daily and season totals, reputation. |
| **Price monitor** | Records every purchase and refusal, and notices when a price keeps driving visitors away (§12). |
| **Resort services** | Mountain rescue and medical care, maintenance mechanics, night grooming ([emergency-services.md](emergency-services.md)). Their staff move through the network like visitors. |
| **Notifications** | Tells the player what needs attention (§10). |

## 3. Time and ticks

The simulator runs on a **fixed time step** of 0.1 simulation seconds, independent of the frame rate. The renderer smoothly interpolates between steps, so movement looks fluid at any frame rate.

There are two time bases ([seasons.md](seasons.md) §2, `openspec/changes/game-play-real-time-motion`, spec `motion-time`). **Motion time** is the step's simulation seconds: 1 simulation second is 1 real second at Play, and all movement (visitors walking, skiing and riding, lift cables and carriers, boarding) advances by it. **Calendar time** is game seconds: each step advances the calendar by 1.5 game seconds by day (15×; the half second is carried between steps in tenths, so the calendar never drifts) and more at night, and every schedule and wait (fixed hours, arrivals, venue stays, the stuck wait, retries) is measured on it. The game speed scales both alike.

Different parts update at different rates, because they change at different speeds:

| Part | Updates every |
| --- | --- |
| Visitor movement (full agents), lift carriers, boarding, unloading | 1 simulation step (0.1 s of motion time) |
| Fixed hours, arrivals, venue stays, stuck wait and retries | 1 simulation step, measured in game time on the calendar |
| Visitor decisions | When something happens: reaching a lift top, a piste end, a junction, a need crossing a threshold, a closure. At least once per game hour. |
| Off-screen visitors (simple simulation, §9) | 1 game minute |
| Weather and snow | 1 game hour, smoothly interpolated in between |
| Day visitor generation | Once each morning |
| Bookings, daily report, reputation, price monitor | Once a day, at night |
| Network validation | Whenever the network changes, a piste or lift opens or closes, or a piste's effective colour changes (each morning after grooming) |
| Grooming | Each night, between the closing sweep and lift opening |
| Mechanics, rescue | Same as visitor movement: they are agents in the network |

At higher game speeds ([seasons.md](seasons.md) §2), the simulator runs more steps per real second. If the computer cannot keep up, more visitors move to the simple simulation. The game never skips steps, so the result stays the same at every speed.

### Order within a step

Each step runs its parts in a fixed order, so the result is always the same:

1. Advance the clock.
2. Update the weather and snow (when an hour has passed).
3. Update the network: open or close pistes and lifts for weather, snow, hours and breakdowns.
4. Revalidate the network if anything changed (§8).
5. Generate or remove visitors (arrivals and departures).
6. Visitor decisions.
7. Lift operations: boarding, carriers, unloading, queue changes.
8. Visitor movement, falls and injuries.
9. Resort services: rescue missions, mechanics' jobs, wear and condition; grooming at night.
10. Economy: book every purchase that happened in this step, and record every refusal for the price monitor.
11. Notifications.

## 4. The resort network

The simulator sees the resort as a **network**: a graph of places (nodes) joined by ways to get between them (edges).

### Nodes

| Node | Examples |
| --- | --- |
| Lift boarding point | Base station of each lift, with its queue area. Also mid-stations. |
| Lift exit | End station or mid-station exit. |
| Piste start zone | The area where one or more pistes begin. A lift's end station whose exit lies inside it connects to it ([slopes.md](slopes.md) §4). |
| Piste end zone | The area where one or more pistes end: at a lift's queue, the village, or another piste. |
| Piste junction zone | Where a merged piste joins its host piste partway down ([slopes.md](slopes.md) §4, "Junctions"). The zone belongs to the host at a fixed distance along the host's run. Its way on is a piste segment along the host from that distance to the host's end zone, coloured by the host's current (effective) colour below the junction; skiers arriving on the merged piste ski straight on along it, and skiers on the host pass the junction without stopping. Branching off partway down is later. |
| Village and building entrances | Accommodation, restaurants, ski school, rental, parking, bus stop. |

### Edges

| Edge | Direction | Properties |
| --- | --- | --- |
| **Lift ride** | Up (and down for gondolas, cable cars, funiculars) | Lift, ride time, capacity, status |
| **Piste segment** | Downhill only | Colour, length, gradient, width, snow surface, conditions score, status |
| **Path or walkway** | Both ways, flat or gentle | Length, walking time. Used in the village, between stations and to buildings. |
| **Ski path (cat track)** | Downhill or flat | A narrow, gentle link that counts as green |

### Piste colours

Each piste has a colour from its steepness (game plan §7; the steepness limits per colour are in [slopes.md](slopes.md) §3):

| Colour | Difficulty | Who can ski it |
| --- | --- | --- |
| **Green** | Very easy | Every skier and snowboarder |
| **Blue** | Easy | Novice and above |
| **Red** | Regular | Intermediate and above |
| **Black** | Advanced | Advanced and expert |

A piste is made of segments, and each segment gets a colour from its own steepness. **The piste's colour is the colour of its hardest segment.** A blue piste with one red pitch is a red piste, because a blue-level skier cannot ski that pitch. The piste tool shows this while drawing (§8).

### Effective colour: moguls

The colour from steepness is the piste's **groomed colour**. What visitors actually ski is its **effective colour**, which can be harder:

- A piste that is not groomed for several days builds **moguls** ([emergency-services.md](emergency-services.md) §4). From mogul level 2, the piste skis **one colour harder**: green becomes blue, blue becomes red, red becomes black. Black stays black.
- Grooming resets the piste to its groomed colour.
- The effective colour is updated each morning, after the night's grooming, and stays the same for the whole day.

**Everything in route planning and validation uses the effective colour**: which pistes and lifts a visitor may use (§7), the "easiest way down" table, and the network checks (§8). A blue piste full of moguls is a red piste for that day, so novices avoid it. The piste map shows both colours: "Kälberhang: blue, currently skis as red (moguls)".

### Visitor skill and colours

Every visitor has a skill level ([visitors.md](visitors.md) §2). Each level matches the hardest colour that visitor can ski:

| Skill level | Hardest colour they can ski | Colours they enjoy most |
| --- | --- | --- |
| Beginner | Green (nursery slope) | Green |
| Novice | Blue | Green, blue |
| Intermediate | Red | Blue, red |
| Advanced | Black | Red, black |
| Expert | Black (off-piste later) | Black, ungroomed |

A visitor never plans a route that includes a piste whose **effective** colour is above their level. Visitors who like moguls (a preference of some advanced and expert visitors, [visitors.md](visitors.md) §2) actively look for mogul pistes.

## 5. Location awareness

The simulator always knows **exactly where every visitor is**. Each visitor has:

- A **place in the network**: the node or edge they are on, and how far along it. Examples: "on the Kälberhang piste, 340 m from its start", "in the Dorfbahn queue, position 27", "on chair 14 of the Gipfelbahn", "inside the Alpenrose restaurant".
- A **world position** in 3D, for full agents. It is derived from their place in the network plus a sideways offset, so skiers spread across the width of a piste instead of skiing in single file.
- A **state** (below).

### Visitor states

| State | Where | Leaves the state when |
| --- | --- | --- |
| Arriving | Parking, bus stop, station | They reach their accommodation or the first lift |
| In accommodation | Building | They decide to go out ([visitors.md](visitors.md) §7) |
| Walking | Path | They reach their destination |
| Queueing | Lift queue | They board, or give up |
| Riding | Lift carrier | The carrier reaches the exit |
| Skiing | Piste | They reach the end of the piste or a junction |
| Resting, eating | Restaurant, hut, terrace | Their energy, hunger or warmth recovers |
| In ski school | Ski school area and its lifts | The lesson ends |
| Après-ski | Bar | The evening goes on |
| Leaving | Path to parking, station | They leave the world |
| Stuck | Anywhere with no valid route (§8) | They find a way out or ski patrol helps them |
| Injured | Where they fell, then rescue sled, ambulance, hospital | They are treated ([emergency-services.md](emergency-services.md) §2) |

### Using location

Knowing where everyone is lets the simulator:

- Put visitors in lift queues at real positions and move them forward as the lift boards ([lifts.md](lifts.md) §5).
- Measure **crowding** on each piste segment. Crowded pistes are slower, less fun and cause more collisions and falls.
- Show **guest density** as an overlay (game plan §14).
- Know who is on the mountain when a lift closes, a storm comes in or the day ends, and route them home.
- Choose which visitors get full simulation: those near the camera and those the player is following (§9).

A spatial grid over the map keeps lookups fast, such as "who is near this point" for crowding and collision avoidance.

## 6. Moving visitors

### Skiing

- **Speed** depends on skill, the segment's steepness, the snow surface ([weather.md](weather.md) §6), visibility and crowding. Beginners ski slowly and stop often; experts ski fast.
- **Line:** skiers follow the piste in curving lines, spread over its width. Snowboarders carve wider turns. Beginners zig-zag across the slope.
- **Falls:** the chance rises on icy or slushy snow, on mogul pistes, on pistes near the top of the visitor's level, in poor visibility and in crowds. A fall costs time and mood. A small share of falls and collisions cause an **injury**, which calls the first-aid and rescue service ([emergency-services.md](emergency-services.md) §2).
- **Stops:** visitors stop at junctions to regroup with their group, and sometimes to rest on long pistes.
- **Avoidance:** skiers steer around nearby skiers using the spatial grid. It does not need to be perfect, just believable.

### Gliding through zones

A slope zone is piste ([slopes.md](slopes.md) §4), so visitors cross it on their skis or board, never on foot. There are two glide legs, both in the skiing pose at the glide speed (`GlideSpeed`, 4 m/s):

- **Onto the piste:** from the lift exit to the official start point of the slope the visitor takes, where its centre line leaves the start zone.
- **To the queue:** from the official end point of the slope just skied, where its centre line enters the end zone, to the entrance of the lift's queue. The visitor joins the queue there.

The run itself is skied between the two official points. In the network these legs are the connection edges: a lift exit connects to the zone around it with the length of the glide to the nearest official start point, and a zone connects to a lift whose entrance it holds with the length of the glide from the nearest official end point. A slope edge's length is its run. Connections that touch no zone, such as between two legs of a gondola at a station, are walked.

### Walking

In the village and around stations, visitors walk on paths at walking speed, carrying their skis or board.

### Riding

On a lift, visitors are attached to their carrier and move with it ([lifts.md](lifts.md) §6): they board the carrier that passes the loading point, their position is the carrier's position in every step, and they get off when it reaches the unloading point. Riding runs in motion time (§3), so a ride takes as many real seconds at Play as the lift needs at its line speed. On drag lifts, they can fall off.

## 7. Route planning

### Planning a short route

Visitors do not plan their whole day. At every decision point (a lift exit, a piste end, a junction, leaving a building), they plan **the next lift and the piste or pistes after it**, then decide again when they get there. This keeps decisions cheap and lets visitors react to queues, weather and closures.

### Which lifts a visitor may take

A visitor only queues for a lift if **there is a way down from its top that they can ski**. The check:

> From the lift's exit, is there a route back to a lift they can use, or to the village, that only uses pistes no harder than the visitor's level (or a lift that rides down)?

To make this fast, the simulator works out, for every node in the network, the **easiest way down**: the lowest colour a visitor needs to get from that node to the village or to another lift's boarding point. It compares routes by the hardest piste on each route, and takes the route whose hardest piste is the easiest.

| Node | Easiest way down needs | Who can use the lift that ends here |
| --- | --- | --- |
| Top of the nursery lift | Green | Everyone |
| Top of the Dorfbahn | Blue (the green piste ends in a blue one) | Novice and above |
| Top of the Gipfelbahn | Black | Advanced and expert only |

This table is recalculated whenever the network changes, a piste or lift opens or closes, or snow closes a piste. It takes a fraction of a second, even for a large resort.

A visitor's lift options are all lifts they can reach whose top needs no more than their level. Lifts above their level are simply not options. A beginner will never queue for a lift that only has red pistes coming down from its top.

### Choosing between options

Among the lifts and pistes they are allowed to use, visitors choose by a score:

| Factor | Effect |
| --- | --- |
| Piste colours | Higher for effective colours they enjoy (§4). Lower for moguls, except for visitors who like them. |
| Conditions score | Higher for better snow and visibility ([weather.md](weather.md) §7) |
| Queue wait | Lower for long waits, compared to their patience |
| Preferences | Powder, moguls, long runs, scenery ([visitors.md](visitors.md) §2) |
| Variety | Lower for pistes they have already skied many times today |
| Crowding | Lower for crowded pistes |
| Weather | Sheltered, lower pistes in bad weather; open, sunny ones in good weather |
| Needs | A route past a restaurant when hungry or cold |
| Group | Groups choose for their weakest member when skiing together |
| Time | Close to lift closing, a route that ends near their accommodation or parking |

A little randomness is added, so not everyone takes the single best option.

### Getting home

From mid-afternoon, visitors plan with the closing times in mind ([lifts.md](lifts.md) §5). They make sure their route reaches the village before the return lifts close. Visitors who are tired, cold or unhappy head home earlier.

## 8. Network validation

Visitors never choose a route above their level. Badly designed networks still cause problems: some pistes become useless for the skiers they were meant for, and visitors can still get stuck when something closes during the day. The **network validator** finds these problems so the player can fix them.

### Problems it finds

| Problem | Example | Effect | Severity |
| --- | --- | --- | --- |
| **Dead end** | A piste ends at a point with no lift, no other piste and no path | Anyone who skis it is stuck | Urgent |
| **Difficulty trap** | A green piste runs into a junction where the only way on is a red piste | Beginners and novices can never use the green piste; anyone below red who gets there is stuck | Warning |
| **Lift too hard for its area** | A lift starting at the nursery slope whose top only has blue and red pistes | Beginners waiting nearby cannot use it; it serves fewer visitors than the player expects | Warning |
| **Lift exit with no piste** | An end station with nothing leading away | The lift is useless until a piste or path is added | Urgent |
| **Unreachable** | A lift or piste that no route from the village leads to | Nobody will ever use it | Warning |
| **No way home** | Part of the network can only get back to the village over a lift that closes before visitors can reach it | Visitors have to leave that area early or get stranded | Warning |
| **Missing level** | No green pistes at all, or no route for novices from the village | A whole group of visitors has nothing to ski and leaves unhappy | Warning |
| **Trap caused by a closure** | Snow, wind or a breakdown closes the only green way down from a lift top while beginners are up there | Visitors are stuck right now | Urgent |
| **Trap caused by moguls** | The only blue way down from a lift has not been groomed for days and now skis as red | Novices stop using the lift and the piste. Fix it by grooming tonight, or set a grooming plan ([emergency-services.md](emergency-services.md) §4). | Warning |

Difficulty traps are checked per colour. The validator asks, for each piste, whether a visitor who can ski that piste's colour can always continue from its end without needing a harder colour. If not, the piste is a trap for everyone between its colour and the colour needed to continue.

### While building

Problems should be caught before they happen. While the player draws a piste or places a lift ([lifts.md](lifts.md) §4), the preview already shows:

- The piste's colour, segment by segment, as they draw it.
- A warning on the preview when the new piste or lift would create a dead end or a difficulty trap, for example: "This green piste ends in a red piste. Beginners and novices will not be able to use it."

The player can still **Confirm** (they may plan to add the missing link next) or **Cancel**. After confirming, the problem appears in the network health list until it is fixed.

### When a visitor does get stuck

Route planning keeps visitors out of traps, so getting stuck should be rare. It happens when a piste or lift closes after the visitor has committed to a route, or when the network changes while they are on it. A stuck visitor tries, in order:

1. **Another way:** a different piste of their level, a lift going up to somewhere with an easier way down, or a lift that rides down.
2. **Wait** a short while, if the closure looks temporary (a lift on wind hold).
3. **Ski it anyway:** take the too-hard piste very slowly, side-slipping, with a high chance of falls and a large loss of mood. Beginners on a red piste also slow everyone else down.
4. **Ski patrol:** after a long wait, ski patrol brings them down. It costs money, and the visitor leaves unhappy.

Each of these is counted, so the player can see how often it happens and where.

## 9. Full and simple simulation

The simulator has two levels of detail, so large resorts stay fast ([visitors.md](visitors.md) §9):

| Level | Who | How |
| --- | --- | --- |
| **Full agents** | Visitors near the camera, visitors the player is following, and everyone in visible queues | Exact positions, movement every second, avoidance, falls, animations |
| **Simple simulation** | Everyone else | Visitors move from node to node with travel times from the edge (piste length and the visitor's speed). Queues are counts. Crowding is calculated per edge. Updated every game minute. |

Both levels use the same route planning, the same decisions and the same rules. Only the movement detail differs, so the result is consistent. When the camera moves, visitors switch level without visibly jumping: a visitor entering the view is placed at the right point along their current edge.

## 10. Notifications

The simulator collects problems and events into notifications for the player. Notifications are buttons, not hover tooltips, and every notification can be opened.

| Severity | Examples | Shown as |
| --- | --- | --- |
| **Urgent** | Dead end, visitors stuck, lift exit with no piste, lift evacuation, storm warning | Notification that stays until opened, plus a marker on the map |
| **Warning** | Difficulty trap, unreachable lift or piste, no way home, queue over 15 minutes, queue area full, missed bookings, a price that visitors keep refusing (§12) | Notification and an entry in the network health list (or, for prices, the pricing panel) |
| **Info** | Lift reopened, milestone reached, daily report ready | Short notification that fades |

Each notification about the network:

- **Says what is wrong in plain words**, with names: "The Wiese (green) ends in the Steilkante (red). Beginners and novices cannot use the Wiese."
- **Says what it costs:** "12 visitors got stuck today." "The Wiese had 0 beginners today."
- **Has a "Show me" button** that moves the camera to the problem and highlights it.
- **Suggests fixes**, for example: "Draw a green piste from the end of the Wiese to the Dorfbahn base station", "Add a lift from this point", "Regrade the steep part (later research)".

Rules:

- **One notification per problem, not per visitor.** If 40 beginners get stuck at the same place, the player gets one notification with the count.
- **No repeats:** a problem the player has seen is not notified again unless it gets worse, but it stays in the network health list until it is fixed.
- The player can **dismiss** a warning about a problem they accept, such as a black-only area that is meant to be black-only.

### Network health panel

A panel lists every open problem with its severity, location and "Show me" button, plus overall numbers: green, blue, red and black piste length, which skill levels have enough terrain, and how many visitors got stuck this week.

## 11. Economy and reputation

The simulator books money when things happen, not by estimating:

| Event | Booking |
| --- | --- |
| Visitor buys a lift pass (at the ticket office or first lift) | Income |
| Visitor eats, rents, takes a lesson, shops, books a room | Income |
| Lift runs an hour | Energy and staff costs |
| Grooming, snowmaking at night | Costs |
| Ski patrol rescue, evacuation | Costs |
| Day ends | Daily upkeep for all lifts and buildings; daily report |

Visitor day ratings ([visitors.md](visitors.md) §8) are collected each night and update reputation. Stuck visitors, long queues and closures show up there as the reasons. The resort value, the nightly reputation update and the contracts the visitor simulation reads (reputation factor, segment arrival weights, early leave) are in [resort-value.md](resort-value.md).

The statistics history (game-play-statistics-panel) closes one day entry per game day at the nightly update, right after the reputation update: arrivals per kind and skill, the most visitors present, reputation and resort value after that night, the day rating sum and count, rides, boardings, waits, operating and carrying minutes per lift, runs per slope and complaints by kind (**long wait**, **lift stopped**; kinds are only appended and saved by name) and place. On the night closing 31 October the season year is summed into Monday–Sunday weeks and per-lift and per-slope season totals; at most 10 earlier season years are kept. Recording uses counters only and never changes the simulation. The Statistics panel ([visitors.md](visitors.md) §11) shows it.

## 12. Spending decisions and the price monitor

Visitors do not pay any price the player sets. Each time a visitor could spend money, the simulator lets them decide, using the value-for-money rules in [financial.md](financial.md) §7. When visitors keep refusing a price, the simulator eventually tells the player to lower it. It stays quiet about single refusals, because some refusals are normal.

### Where visitors decide

| Moment | Who | Decision | If they refuse |
| --- | --- | --- | --- |
| Deciding whether to come (each morning) | Day visitors at home | Is the day pass worth it today? | They stay home. The generator counts them as "stayed home because of the price" ([visitors.md](visitors.md) §6). |
| Booking a stay | Future stay guests | Is a room in this hotel or apartment worth its price for these dates? | They pick other accommodation in the resort, or book elsewhere (a missed booking). |
| At the ticket office | Day visitors and stay guests | Day pass, multi-day pass, or a cheaper pass type? | They buy a cheaper pass, skip skiing today, or turn around and leave. |
| Each morning of a stay | Stay guests without a multi-day pass | Is today's pass worth it? | They skip skiing today. |
| During the day | Everyone | Food, drink, rental, ski school, shops, parking | They go without, go elsewhere, or bring their own. |

### What a refusal records

Every refusal is recorded as a small event:

| Field | Example |
| --- | --- |
| Product | "Day pass, adult", "Hotel Alpenrose, double room", "Gipfelhütte, lunch" |
| Price and the visitor's value | Tl 50 against a value of Tl 12 |
| Main reason | **Price** (above value), **budget** (above what they can spend), **terrain** (nothing open at their level), **conditions** (bad weather or snow today), **full** (no room, no table) |
| Visitor | Kind (day visitor or stay guest), budget, skill level |
| When and where | Date, time, ticket office or building |

Purchases are recorded the same way, so the monitor always knows the **refusal rate**: refusals divided by everyone who considered buying.

### Staying silent first

A few refusals are normal. Some visitors have small budgets, and bad weather makes anything look expensive for a day. The monitor therefore:

- **Never notifies about a single refusal**, or about one bad day.
- **Looks at a rolling window** of several days per product, so weather swings even out.
- **Ignores refusals that price would not fix.** If visitors refuse because no pistes at their level are open, because of a storm, or because a hotel is full, a lower price is not the answer. These reasons are reported elsewhere: network problems ([§8](#8-network-validation)), weather ([weather.md](weather.md)) or missed bookings.
- **Compares against a normal day.** Refusals that only happen because today's conditions lower the value are labelled "conditions", not "price". A price that is fine on a normal day is not flagged.

### When it speaks up

The monitor escalates in steps, per product:

| Step | When | What the player sees |
| --- | --- | --- |
| **Watching** | Refusal rate for price reasons above the normal level | Nothing |
| **Hint** | Above the threshold for 1 day | A line in the daily report: "41 visitors refused the day pass yesterday." |
| **Notification** | Above the threshold for the whole window, with enough refusals to be sure | A warning notification (below) |
| **Reminder** | The problem gets clearly worse, or lasts another 2 weeks | One more notification |

Starting thresholds, to be tuned:

| Product | Threshold (share refusing for price) | Minimum refusals | Window |
| --- | --- | --- | --- |
| Day and afternoon passes | 30% | 20 | 3 days |
| Multi-day passes | 25% | 10 | 7 days |
| A specific hotel, apartment building or chalet (bookings) | 40% of people who looked at it | 10 | 7 days of bookings |
| Restaurant, rental, ski school | 35% | 25 | 5 days |

Bookings have a longer window because they arrive more slowly and are made weeks ahead. Accommodation is checked **per building and room type**, so the player learns that the problem is "the double rooms at Hotel Alpenrose", not "accommodation in general".

The same check also catches day visitors who stay home because of the price. These refusals are invisible in the 3D world, but they count.

### The notification

A price notification is a **Warning** (§10). It names the product, shows the evidence and suggests a price:

> **Day pass too expensive**
> Over the last 3 days, 38% of visitors refused the day pass (212 visitors), and about 140 day visitors stayed home because of the price. Most of them are beginners and novices: the 2.4 km of green and blue piste is worth about Tl 25 to them, and the pass costs Tl 45.
> Lowering the price to about **Tl 28** would win most of them back. Estimated income lost: Tl 9,800 over the last 3 days.
> [Open pricing] [Keep price]

> **Hotel Alpenrose: double rooms too expensive for January**
> 46% of guests who looked at a double room at the Alpenrose booked elsewhere this week. At Tl 190 in the January period, the room is priced above its value (about Tl 140: no restaurant, 600 m to the nearest lift).
> Lower the January price to about **Tl 145**, or add facilities that raise its value.
> [Open pricing] [Show me] [Keep price]

Rules:

- **One notification per product**, never one per visitor.
- The **suggested price** is one at which most of these visitors would buy: inside the market band of the pricing panel ([financial.md](financial.md) §8).
- When it applies, the notification also suggests **other fixes** that raise the value instead of lowering the price: more terrain at the refusing visitors' level, a beginner pass, or facilities for a hotel.
- **Open pricing** opens the pricing panel at that product. **Show me** moves the camera to the building.
- **Keep price** tells the monitor the player made a deliberate choice, for example an exclusive 5-star hotel. The monitor then stays silent about that product for 14 game days, unless the refusal rate rises a lot more.

### After a price change

When the player changes a price, the monitor starts a new window for that product. It reports the effect in the next daily report, for example: "After lowering the day pass to Tl 28, 91% of visitors bought it."

The monitor can also give the opposite hint as **Info**: when a product almost never gets refused and keeps selling out (a full hotel in February, a pass far below its value), the daily report suggests the price could go up.

## 13. Determinism and saving

- **Same inputs, same result.** With the same save and the same player actions, the simulation always runs the same way. Each part (weather, generator, visitor decisions, breakdowns) draws its random numbers from its own seeded stream, so a change in one part does not change the randomness of another.
- **Saving** writes the full state: clock, weather state, snow per segment, network, every visitor's record and position, queues, lifts, money and reputation. Loading continues exactly where the save left off.
- **Replays for testing:** the same seed and a recorded list of player actions replay a game exactly. This is useful for finding bugs and balancing.

## 14. Tools for development

- Debug overlays: the network graph, the "easiest way down" colour per node, piste segment colours, crowding, visitor states.
- Follow a single visitor and see their plans and decision scores.
- Time controls beyond the player's: run a full day or season as fast as possible without rendering, to test balancing.
- Statistics per day: visitors by state, stuck visitors, queue times, income, purchases and refusals per product with their reasons.

## 15. MVP scope

The first playable version (game plan §15) needs:

- **In:**
  - The fixed time step, clock and day loop.
  - A simple weather input.
  - The network of one or two drag lifts, a few pistes and the village.
  - Full agents for every visitor (MVP numbers are small).
  - Location awareness.
  - Queues with real positions.
  - Piste colours from steepness.
  - Visitor skill and the rule that visitors only take lifts with a way down they can ski.
  - The dead-end and difficulty-trap checks, with preview warnings and notifications with "Show me".
  - Grooming plans, moguls and the effective colour, so novices avoid ungroomed pistes.
  - Lift pass income and upkeep.
  - Visitors deciding whether to buy the day pass, with refusals recorded.
  - The price monitor for the day pass: daily-report hint, then a notification with a suggested price, and Keep price.
  - Saving and loading.
- **Later:**
  - Simple simulation for large crowds.
  - Groups skiing together and splitting up.
  - The full choice score, crowding and collision avoidance.
  - Getting-home planning around return lifts.
  - Ski patrol rescues.
  - The network health panel.
  - Replays and the full set of debug tools.
  - Price monitoring for accommodation, multi-day passes and services, and the "price could go up" hint.

## 16. Open questions

- Should the player be able to force a piste's colour (for example mark a short red pitch as "blue with one steep part"), or is the colour always strictly from the hardest segment?
- Should experts get off-piste routes that the validator ignores?
- How strict should the "lift too hard for its area" warning be? Some resorts deliberately put a red-only lift next to the village.
- Should the player get an advisor character for notifications, or keep them neutral and factual?
- Should the price monitor be able to change prices itself if the player allows it (an "auto-adjust" setting), or should that stay with the dynamic pricing research ([financial.md](financial.md) §8)?
