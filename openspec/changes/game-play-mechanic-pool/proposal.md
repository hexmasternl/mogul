# Proposal

> GitHub issue: [#41 [Game] - Piste grooming: maintenance garage groomers, moguls and slope conditions](https://github.com/hexmasternl/mogul/issues/41) (follow-up refinement; builds on `game-play-piste-grooming`)

## Why

`game-play-piste-grooming` gives every Maintenance garage 2 groomers that groom slopes at night, but nobody drives them: grooming capacity only grows with garages. Groomers need a driver, and the resort's mechanics are the people who do it. Today mechanics are hired per garage (at most 4 each) from the garage's panel. Making mechanics one resort-wide pool, hired in one place, and having each running groomer need one of them, turns staffing into a real choice: more garages give more groomers, but only enough mechanics get them all moving, and the same mechanics also keep the lifts running.

## What Changes

- **One mechanic pool:** mechanics are hired and dismissed in one central place, the new **Staff panel**, opened from a **Staff** entry in the Resort menu. Hiring is only possible once the first Maintenance garage is built; before that the panel explains why.
- **Shared by all garages:** all garages share the pool. A new mechanic is based at the garage with the fewest mechanics, where their snowmobile parks. The pool holds at most 4 mechanics per built garage.
- **Garages still bring groomers:** each Maintenance garage keeps coming with 2 groomers.
- **One mechanic per running groomer:** at 19:00 the night run uses at most as many groomers as there are mechanics free to drive. A mechanic who is still working on a lift at 19:00 isn't free. Free mechanics drive a groomer at their own garage first, then at other garages. Groomers without a driver stay parked. With 4 groomers and 3 free mechanics, at most 3 groomers run.
- **Smart mogul warning:** the morning warning names the fix that would have helped. If groomers stood parked for want of a driver, it says to hire more mechanics (with a button that opens the Staff panel). If every groomer ran and there still wasn't enough time, it says to build another maintenance garage for more groomers. The no-garage and winch-groomer reasons stay.
- **Garage panel:** the Maintenance garage panel no longer hires or dismisses. It lists the mechanics based there with their activity (including "Driving groomer on <slope>"), shows "No driver" for parked groomers at night, and has a **Manage mechanics** button that opens the Staff panel.
- **Saving:** each mechanic's home garage and tonight's driver assignments are saved. Older saves keep each mechanic at their garage.

Out of scope: other staff kinds in the Staff panel (ski patrol, instructors and others keep their own hiring), separate groomer drivers, choosing a mechanic's home garage by hand, moving mechanics between garages, shifts or rest. What happens to mechanics when a garage is demolished is left to `game-play-demolish-move-structures`.

## Capabilities

### New Capabilities

- `staff-panel`: the Staff entry in the Resort menu and the Staff panel with the mechanic pool: count and cap, wage, what they are doing, groomers with and without drivers, and Hire and Dismiss.

### Modified Capabilities

- `maintenance-mechanics`: hiring and dismissing move to the pool; hiring needs a built garage; the cap is 4 per built garage; home garage is assigned automatically; mechanics drive groomers at night.
- `object-details-panel`: the Maintenance garage panel loses Hire and Dismiss and gains Manage mechanics; groomer rows show "No driver".
- `slope-grooming` (added by `game-play-piste-grooming`): the night run is limited by free mechanics; the mogul warning names the right fix.

## Impact

- **Code:** `Mogul.Simulation.Maintenance` gets a `MechanicPool` on the game session (hire, dismiss, cap, home garage choice) replacing per-garage hiring; `NightGroomingPlanner` gets a driver step before planning; the mogul warning gets a reason. `GameSession.HireMechanic()` loses its garage argument. UI: a Staff entry in the Resort menu, a Staff panel, changes to the garage panel, an "Open Staff" notification action.
- **Saving:** mechanics already save their garage; tonight's driver assignments are added to the grooming night run. No save-format bump beyond the one `game-play-piste-grooming` makes if both land in the same release; otherwise one more.
- **Order:** apply and archive after `game-play-piste-grooming`, because it modifies `slope-grooming`.
- **Related changes:** `game-play-staff-housing-village-growth` also modifies *Hiring a mechanic* (recruitment fee when no bed is free); whichever is archived second merges both. `game-play-ski-patrol-rescue` copies the per-building hiring pattern for patrollers; it can later move into the Staff panel.

## Assumptions & open questions

- **Decided with the product owner:** mechanics are hired centrally, only once the first maintenance garage exists, and are shared by all garages; each garage brings 2 groomers; a groomer runs only with a mechanic driving it; the warning tells the player to hire mechanics when drivers were short, and to build a garage when groomers were short.
- **Assumption:** the central place is a Staff panel opened from the Resort menu, so later staff kinds can join it.
- **Assumption:** the pool cap stays 4 mechanics per built garage (so 2 garages allow 8).
- **Assumption:** a mechanic still working on a lift at 19:00 finishes that job and doesn't drive tonight; idle mechanics and mechanics riding back are free. A driver who drives a groomer at another garage rides there on their snowmobile at 30 km/h first, which counts against that groomer's night.
- **Assumption:** which groomers get drivers: each free mechanic takes a groomer at their own garage first (winch groomer before standard), then the remaining mechanics take the remaining groomers in garage order.
- **Open question:** should grooming take priority over lift services at 19:00, so a mechanic drops a service to drive?
- **Open question:** should mechanics who drove all night be unavailable for lift work the next morning (rest)?
