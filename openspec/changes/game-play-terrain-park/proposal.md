# Proposal

> GitHub issue: [#56 [Game] - Terrain park: a park lane with kickers, boxes, rails and a halfpipe](https://github.com/hexmasternl/mogul/issues/56)

## Why

A quarter of the visitors are snowboarders and `docs/visitors.md` gives visitors a "snow park" preference, but the resort has nothing for them: every slope is a plain run. Game plan §7 lists snow parks as a terrain feature, and a park gives the player a reason to shape the resort for a specific group of visitors, with a visible payoff (riders hitting jumps and rails) and a running cost (park shaping).

## What Changes

- **Park lane tool:** a *Terrain park* option in the Slopes build category. The player taps a built slope, chooses the side (left or right) and the lane width (20–40 m), and drags the start and end handles along the slope (at least 100 m). The lane leaves at least 15 m of the slope free, may not lie on a 30 m stretch steeper than 25°, and a slope holds at most one park. Price shown before Confirm; Confirm / Cancel.
- **Features:** Kicker S, M and L, Box, Rail and Halfpipe, placed in the lane from the park's details panel with a preview that sits on the lane's centre line and points downhill, validity feedback and Confirm / Cancel. Features can be removed.
- **Feature levels:** each feature has a minimum skill level (Box and Kicker S novice, Rail and Kicker M intermediate, Kicker L and Halfpipe advanced). The slope's colour still comes only from its steepness.
- **Riding the park:** visitors on a slope with a park choose the park lane by sport and level (snowboarders more often than skiers). In the lane they ride every feature at or below their level and pass the rest; others ski the free part of the slope.
- **Freestyle animations:** air off a kicker or halfpipe wall (with a grab for snowboarders), sliding a box or rail, and the halfpipe's wall-to-wall hits, for every character.
- **Park rating (0–100):** from size, variety, number of features and shape. Shape drops every day and with use; a **park shaping** plan per park (every night, every other night, never) restores it at night and is booked as a running cost.
- **Resort value:** a new *Terrain park* factor (the best open park's rating) and a new *Freestyle* visitor profile (6 % of visitors) that weighs it. Other segments do not weigh it.
- **Arrivals:** the snowboard share of newly generated visitors rises from 25 % to up to 35 % with the Terrain park factor.
- **Details panel:** slope, lane size, features, rating and its parts, shape, shaping plan, park runs today, Add feature, Remove feature, Demolish.
- **Look:** low-poly feature models, lane edge markers, and the park drawn as part of the slope.
- **Saving:** parks, features, shape and plan are saved; the save format goes up by one version and older saves load with no parks.

Out of scope: the research unlock (`research.snow.terrain-park` stays planned in `game-research-tree`), a groomer vehicle or garage for shaping, falls and injuries in the park (#54), competitions and events, a stand-alone park slope with its own zones, night lighting, kids' fun parks, sound. The terrain park is outside the MVP scope (game plan §15); it is specced because it was asked for.

### Assumptions and open questions (from triage)

- **Assumption:** a park is a lane on a stretch of an existing slope (the issue's "park zone drawn on a slope"), so the slope network and routing between zones stay as they are.
- **Assumption:** there is no per-visitor satisfaction yet, so "snowboarder satisfaction" is modelled as the Freestyle segment in the resort value, plus a higher snowboard share in arrivals.
- **Assumption:** park shaping is a per-park nightly plan with a fixed cost and no vehicles until the grooming system exists.
- **Assumption:** the terrain park is available from the start; its research node sits behind the planned snowmaking and grooming nodes and is filled in by a later change.
- **Assumption:** prices, feature levels, decay rates, the Freestyle share (6 %) and the snowboard share range (25–35 %) are first, tunable values.
- Open: a stand-alone park slope with its own zones for large parks later?
- Open: more falls and injuries in the park once injuries (#54) exist?
- Open: move shaping to the groomer garage and vehicles when grooming lands?

## Capabilities

### New Capabilities

- `terrain-park`: the simulation of terrain parks: the park lane on a slope, features and their levels, which visitors ride the park and which features they use, park shape and the shaping plan with its running cost, the park rating, the details panel and saving.
- `terrain-park-build-tool`: building a park lane and placing features: the Terrain park option, choosing a slope, side, width and stretch, the feature picker and preview, validity feedback, price, Confirm / Cancel, input by mouse, touch and keyboard, and how parks and features look.

### Modified Capabilities

- `resort-value`: a ninth factor, Terrain park, and a Freestyle visitor profile that weighs it; the segment shares change to make room for it.
- `visitor-arrivals`: the snowboard share of new visitors follows the Terrain park factor.
- `visitor-character-animation`: freestyle poses for kickers, boxes, rails and the halfpipe.

## Impact

- **Code:** new `Mogul.Simulation.Parks` (park lanes, features, shape, shaping plan, rating, park choice). `Mogul.Simulation.Visitors` (park lane choice and feature use when a visitor skis a slope with a park; snowboard share in the generator). `Mogul.Simulation.Economy` (`DefaultPrices` gets lane and feature prices and the shaping cost; running costs book shaping; `ResortValue` gets the Terrain park factor and the Freestyle profile). `GameSession` commands to build and demolish a park, add and remove features and set the shaping plan. UI: a park tool under `UI/Build`, a park details panel. Presentation: park lane and feature views, freestyle animation clips.
- **Assets:** kicker (three sizes), box, rail and halfpipe models and lane markers in the low-poly style of the design system; freestyle animation clips for the 20 characters.
- **Docs:** `docs/slopes.md` (terrain parks), `docs/resort-value.md` (factor and profile), `docs/visitors.md` (snowboard share).
- **Saving:** new snapshot section, `SaveFormat.Current` up by one (next free version), migration that adds an empty park state.
- **Related changes:** `game-visitor-park-evaluation` (if it lands first, the terrain park becomes a feature in its feature-availability list and the factor follows it), `game-research-tree` (planned node), `game-play-snowmaking` and `game-play-avalanche-control` (both leave the terrain park out).
