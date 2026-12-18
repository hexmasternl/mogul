# Design

## Context

- `maintenance-mechanics`: mechanics are hired at a garage (max 4 per garage), each with a snowmobile on that garage's forecourt, Tl 230 per day. They look for lift jobs every 15 game minutes, ride at 30 km/h, work at top stations and go on or return home.
- `object-details-panel`: the garage panel lists mechanics, has Hire mechanic and a Dismiss per mechanic (with Confirm / Cancel).
- `game-play-piste-grooming` (not yet applied): every garage has 2 groomers; at 19:00 `NightGroomingPlanner` plans a run for all groomers; a morning Warning is raised when a slope with grooming on reaches mogul level 1.
- `resort-menu`: the Resort pill opens a menu with Settings and Land.

## Goals / Non-Goals

**Goals:** one resort-wide mechanic pool, hired in one place; each running groomer needs a free mechanic; the warning tells the player which of the two resources (mechanics or groomers) was short.

**Non-Goals:** other staff in the pool, separate drivers, manual home garages, shifts and rest, demolition rules.

## Decisions

### 1. `MechanicPool` owns hiring

`MechanicPool` on the game session holds all mechanics. `Hire()` is refused when no garage is built or the pool holds 4 × built garages. The new mechanic's home garage is the garage with the fewest mechanics based there (ties: lowest garage id); their snowmobile parks there. `Dismiss(mechanicId)` keeps today's rules. Existing mechanics simply keep their garage as home.

*Alternative:* let the player choose the home garage when hiring. Rejected for now: one more step on every hire, and the automatic spread is good enough.

### 2. Drivers are assigned at 19:00, before planning

At 19:00, before the night run is planned:

1. Free mechanics = mechanics who are idle at their garage or riding back to it. A mechanic with a claimed lift job is not free.
2. Pass 1: for each garage in id order, its own free mechanics are matched to its groomers, winch groomer first.
3. Pass 2: remaining free mechanics (in mechanic id order) are matched to remaining groomers in garage id order, winch first. Such a driver's groomer becomes available only after the snowmobile ride from the mechanic's position to that garage at 30 km/h, and must leave time for the ride back to the mechanic's home garage by 08:00.
4. Only groomers with a driver take part in the run (`slope-grooming` §4 planning otherwise unchanged). The driving mechanic's activity is "Driving groomer on <slope>" while grooming and "Driving groomer" while travelling. Drivers are busy all night and become idle at their home garage by 08:00.

Mechanics who are not drivers keep looking for lift work during the night as before.

### 3. Shortfall reason

The planner records, for the night: groomers without a driver, and slopes with grooming on that it skipped. When the morning warning is raised (`slope-grooming` *Mogul warning*), its reason is chosen per slope set in this order:

1. No garage built → "Build a maintenance garage."
2. The slope is black and the fleet has no winch groomer → "Convert a groomer to a winch groomer."
3. At least one groomer that could groom the slope stood parked without a driver on one of the nights the slope was skipped → "Hire more mechanics: <n> of <m> groomers had no driver last night." The notification carries an **Open Staff** action.
4. Otherwise → "Build another maintenance garage for more groomers."

When several slopes reach level 1 the same morning, the message uses the reason of the first slope (the order of the run's candidates) and mentions the count of others. To keep it cheap, "one of the nights" is tracked as a per-slope flag `MissedForLackOfDriver`, set when the slope is skipped while a groomer able to groom it was parked without a driver, and cleared when it is groomed.

### 4. UI

- **Resort menu:** a Staff entry below Land, with an icon and label, ≥ 44 px tall.
- **Staff panel:** an edge-anchored panel with a Mechanics section: "<n> / <cap> mechanics", wage per mechanic per day and total per day, a line "Groomers: <g> · drivers last night: <d>", a list of mechanics (name "Mechanic <n>", home garage, activity), a Hire mechanic button and a Dismiss button per mechanic (with the existing Confirm / Cancel). Without a garage, Hire is disabled and the panel says "Build a maintenance garage first to hire mechanics". At the cap, Hire is disabled with "Build another maintenance garage to hire more".
- **Garage panel:** mechanic rows stay (activity only), Hire and Dismiss go, a Manage mechanics button opens the Staff panel. At night a groomer without a driver shows "No driver".

### 5. Saving

Mechanics already save their garage. The night-run save of `game-play-piste-grooming` adds the driver of each groomer and each slope's `MissedForLackOfDriver` flag. Older saves: no drivers assigned for a run in progress (the run is replanned at the next 19:00), flags false.

## Risks / Trade-offs

- **Mechanics busy at 19:00 don't drive** → a resort with exactly one mechanic per groomer can lose a groomer on a night with late repairs; the warning then says to hire, which is the right advice.
- **Conflicts with `game-play-staff-housing-village-growth`** on *Hiring a mechanic* → the second to archive merges the recruitment-fee rule into the pool version.
- **Depends on an unapplied change** → this change must be applied after `game-play-piste-grooming`.
