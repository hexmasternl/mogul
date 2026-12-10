# Proposal

> GitHub issue: [#41 [Game] - Piste grooming: maintenance garage groomers, moguls and slope conditions](https://github.com/hexmasternl/mogul/issues/41)

## Why

Slopes never change once built: nothing grooms them and their surface is not simulated. `docs/emergency-services.md` §4 plans grooming and moguls as a steady operating task that grows with the resort. The Maintenance garage already comes with 2 piste groomers (`service-building-catalogue`), but they only stand on its forecourt. This change gives them work: every night they groom the slopes, and slopes that are not groomed for long turn into moguls and ski one colour harder. A small resort is covered by one garage; a large resort needs more garages, because each garage brings 2 groomers and a groomer can only groom so much in one night.

## What Changes

- **Grooming on by default, switch per slope:** every slope is set to be groomed when it is built. The player can switch grooming off and on in the slope's details panel.
- **Moguls by time:** a slope's mogul level follows the number of days since it was last groomed (or built): 5 days gives level 1, 3 more days (8) give level 2, 3 more days (11) give level 3. Grooming resets the slope to level 0 in one night, whatever its level.
- **Moguls make a slope harder:** from mogul level 1 the slope skis one colour harder (green → blue → red → black; black stays black, shown as "Black (moguls)"). Visitors choose slopes and lifts by this current colour.
- **Grooming run from 19:00:** visitors have mostly left by 17:00, so at 19:00, still in the normal-speed game day, the groomers of all maintenance garages share out the slopes that have grooming on, slopes groomed longest ago first. A groomer grooms about 3 ha per hour (a slope's area is its length × width) and loses time driving from its garage, between slopes and back; it must be home by 08:00. The player sees them set out until the night is fast-forwarded at 21:00. Groomers and visitors still on a slope pass each other without colliding and never cause accidents. Slopes that don't fit keep ageing and come first the next night.
- **More garages, more groomers:** groomers are not bought separately. Each Maintenance garage keeps coming with 2 groomers; the player builds more garages to groom more.
- **Winch groomer (research):** `research.snow.grooming-basics` (groomers 25% faster) and `research.snow.winch-groomer` stop being planned research nodes. A standard groomer grooms green, blue and red slopes; black slopes need a winch groomer. Once the winch groomer is invented, a standard groomer can be converted to a winch groomer at its garage (Confirm / Cancel, with the price shown).
- **Slope selection and details panel:** a tap or click on a built slope selects it and opens its details panel with: name, groomed colour and current colour, mogul level, snow level, date built, age, last groomed date, and a Grooming switch.
- **Garage panel:** the Maintenance garage panel also lists its groomers with their kind and activity.
- **Mogul warning:** a notification is sent only when a slope that has grooming on turns into moguls (mogul level 1, i.e. not groomed for 5 days), suggesting another maintenance garage. Slopes with grooming off never raise it.
- **Visible grooming:** during the night, groomers drive with headlights and a beacon from their garage along the slopes and back. Slopes groomed in the night show a corduroy surface the next day; slopes with moguls show bumps by level.
- **Saving:** build date, grooming switch and last groomed date per slope, and each groomer's kind, are saved. The save format goes up by one version; older saves load with grooming on and every slope counted as groomed on the day of loading.

Out of scope: buying single groomers, groomer drivers and running costs, the five-option grooming plan from the design doc (every other night, automatic, groom tonight, priority marks), grooming by day on closed slopes, weather effects (snowfall hiding moguls, wet snow and ice, storms), moguls building faster with traffic or steepness, tiredness from moguls, a separate grooming panel with hours needed vs available, the piste map's Grooming layer (#93, `game-ui-piste-map`), sound. Grooming is outside the MVP list (game plan §15); it is specced because it was asked for.

## Capabilities

### New Capabilities

- `slope-grooming`: the grooming simulation: build date and grooming switch per slope, mogul level by days ungroomed, current colour, groomer kinds and speeds, the night grooming run with its order and capacity, the winch groomer conversion, the mogul warning, and saving.
- `slope-details`: selecting a built slope by tap or click and its details panel with conditions and the Grooming switch.
- `groomer-visuals`: how groomers drive at night, their lights, and the corduroy and mogul looks of slopes.

### Modified Capabilities

- `visitor-movement`: visitors judge a slope by its current colour, so moguls keep less skilled visitors away.
- `research-tree`: `research.snow.grooming-basics` and `research.snow.winch-groomer` are no longer planned; grooming-basics gets a groomer speed effect; the planned-node example moves to `research.snow.snowmaking`.
- `object-details-panel`: the Maintenance garage panel lists its groomers and offers the winch groomer conversion.
- `service-building-catalogue`: a fourth vehicle kind, the winch groomer.
- `service-vehicle-models`: a model for the winch groomer.

## Impact

- **Code:** new `Mogul.Simulation.Grooming` (grooming state per slope, mogul levels, `NightGroomingPlanner`, groomer fleet). `Slope` gets a build date and a current colour. `ResortNetwork` (visitors) uses the current colour. `GameSession` commands to switch grooming and to convert a groomer. Research upgrade effects get a groomer speed multiplier. UI: slope selection, a slope details panel, groomer rows in the garage panel. Presentation: groomer route playback with lights, corduroy and mogul surface on slopes.
- **Assets:** a winch groomer variant of the groomer model; corduroy and mogul surface textures or shader variants for the slope strip.
- **Saving:** new per-slope grooming data and groomer kinds; `SaveFormat.Current` up by one with a migration.
- **Related changes:** `game-play-avalanche-control` also adds slope selection and a slope details panel (`slope-lift-closures`); whichever lands second merges into the other's panel instead of adding a second one. `game-play-snowmaking` adds a per-slope snow base; once it exists the snow level row shows it. `game-play-research-parallel-projects` also modifies the *Planned nodes* requirement. `game-ui-piste-map` (#93) can fill its Grooming layer from this state.

## Assumptions & open questions

- **Decided with the product owner:** grooming is a simple on/off switch per slope, on by default; moguls come from days ungroomed (5 / 8 / 11); one night resets any mogul level; difficulty rises one colour from level 1; capacity is by area; more groomers come only from more garages; the warning is raised only when a slope with grooming on reaches level 1.
- **Assumption:** the night shift is 19:00 to 08:00 (13 game hours: the last 2 hours of the game day at normal speed, then the fast-forwarded night). Standard groomer 3 ha/h, winch groomer 1.5 ha/h, travel 15 km/h in a straight line over the map; all tunable.
- **Assumption:** groomers of all garages are pooled; each slope goes to the groomer that can finish it earliest and still be back at its garage by 08:00.
- **Assumption:** a standard groomer can't groom black slopes (by groomed colour); until the winch groomer is invented, black slopes with grooming on will turn into moguls. Converting a groomer costs Tl 40,000 (tunable) and is one-way.
- **Assumption:** `research.snow.grooming-basics` makes groomers 25% faster, because it is the winch groomer's prerequisite and a planned node can never count as invented.
- **Assumption:** snow level is the natural snow depth at the slope's lowest point, interpolated between the HUD's Valley and Top depths plus new snow, the same rule `game-play-snowmaking` uses; once a slope snow base exists, it is shown instead.
- **Assumption:** new snow does not soften or hide moguls yet; weather effects wait for the weather service (#43).
- **Open question:** should a slope with grooming switched off on purpose (a mogul piste) count as a feature for experts in park evaluation?
- **Open question:** should moguls also tire visitors or slow them down, in addition to the colour change?
- **Open question:** should more than two nights of shortfall in a row raise a stronger warning, or is one warning per slope enough?
