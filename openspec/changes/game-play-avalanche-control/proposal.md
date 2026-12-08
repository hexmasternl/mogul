# Proposal

> GitHub issue: [#44 [Game] - Avalanche danger, slope and lift closures and avalanche control](https://github.com/hexmasternl/mogul/issues/44)

## Why

Heavy snow is only good news in the game today: nothing models avalanche danger, and the player can't close a slope or a lift at all. Lifts stop only when they break down or are closed for safety (`lift-condition`), and slopes aren't even selectable (`slope-network`). `docs/weather.md` §6, §8 and §10, `docs/lifts.md` §6 and §8 and `docs/slopes.md` §9 plan avalanche danger on the European 1–5 scale, closures from the details panels, avalanche control and an avalanche overlay. With the weather service of #43 in place, this change turns fresh snow into an operations decision: open exposed terrain and take the risk, or pay for control and open later.

## What Changes

- **Daily danger per area:** each morning at 06:00 every revealed map area gets a danger level 1–5 from the new snow of the last 72 h at its top, wind loading and sudden warming, read from the weather service. The level drops at most one step a day.
- **Exposure:** a slope or lift is exposed when terrain steeper than 30° lies within 50 m of it. It belongs to the area of its highest point. Only exposed slopes and lifts take the area's danger.
- **Closures:** every slope and lift can be closed and reopened by the player. Visitors leave closed slopes and lifts out of their routes. A closing lift stops boarding, carries its riders up and then stops. Opening an exposed slope or lift at danger 4+ asks for Confirm / Cancel.
- **Slope details panel:** built slopes become selectable by tap or click and open a details panel: name, colour, length, status with reason, area danger, exposure, Open/Close and Avalanche control.
- **Lift details panel:** gains Open/Close, the danger and exposure lines and Avalanche control, plus the statuses "Closed", "Closed: avalanche danger" and "Closed: avalanche".
- **Auto-close:** a resort setting, on by default, closes exposed slopes and lifts at danger 4+ at the morning rating and reopens the ones it closed when the danger falls below 4.
- **Avalanche control:** for an exposed slope or lift at danger 3+, the player orders control (Tl 4,000, 3 game hours) with Confirm / Cancel. One team does the jobs one after another, only while the slope or lift is closed. Afterwards its danger is 2 lower until the area's level rises again.
- **Incidents:** an open, exposed slope or lift at danger 4+ can be hit by an avalanche during opening hours (1% per game hour at level 4, 4% at level 5). It closes at once, visitors on it end their day with the worst day rating, reputation drops by 5, and it stays closed until control is done. A critical notification with Show me tells the player.
- **Showing the danger:** an avalanche section in the weather panel (level per area as number and word, auto-close switch, overlay toggle), an avalanche danger overlay over the map, and a warning notification when an area reaches level 3+.
- **Saving:** area levels, control state, the job queue, closures and the auto-close setting are saved. The save format goes up one version; older saves load with level 1 everywhere and everything open.

Out of scope: ski patrol staff and buildings and injuries (#54), visible avalanches and blasting in the 3D world, off-piste and terrain-park risk (#56), barriers and snow fences, the general overlay framework (#59), wind holds and storm closures, conditions-policy refunds. Avalanche danger is outside the MVP scope (game plan §15); it is specced because it was asked for.

## Assumptions & open questions

Carried over from the issue:

- **Assumption:** this change is applied after `game-play-weather` (#43): it reads new snow, wind and temperature by height from the weather service and adds a section to its weather panel.
- **Assumption:** "per area" means the named areas of `play-area-bounds`; only revealed areas are rated.
- **Assumption:** the exposure rule (over 30° within 50 m) and the rating rules (+1/+2/+3 at 20/40/70 cm new snow in 72 h; +1 for wind ≥ 40 km/h with ≥ 10 cm new snow in 24 h; +1 for warming above 0 °C on ≥ 20 cm new snow in 72 h) are tunable starting values.
- **Assumption:** until ski patrol exists (#54), control is done by one abstract team, charged when a job starts.
- **Assumption:** an incident ends the day of the visitors on the slope or lift with the lowest day rating and lowers reputation by 5 at once; injuries come with #54.
- **Assumption:** auto-close is on by default.
- **Assumption:** the overlay is toggled from the weather panel; when #59's overlay framework lands it becomes one of its overlays.
- **Open question:** should avalanche control become a ski patrol job (#54), as `docs/emergency-services.md` asks?
- **Open question:** should clearing forest raise the exposure of slopes below it (`docs/slopes.md`)?
- **Open question:** should a conditions policy refund visitors when much terrain is closed for avalanche danger (`docs/financial.md`)?

## Capabilities

### New Capabilities

- `avalanche-danger`: the daily danger level per area, exposure of slopes and lifts, the effective danger per slope or lift, auto-close, incidents, warnings, the weather panel section, the overlay and saving.
- `avalanche-control`: ordering, queueing, running and cancelling avalanche control jobs, their cost and effect, and saving.
- `slope-lift-closures`: player closures of slopes and lifts, closure reasons, how a lift winds down, how visitors avoid closed slopes and lifts, the slope details panel, and saving.

### Modified Capabilities

- `object-details-panel`: added requirements (the existing Lift details requirement is left unchanged, as `game-play-lift-queues` also modifies it): the lift panel shows the closed statuses with their reason, Open/Close, the avalanche terrain line and the avalanche control controls.

## Impact

- **Code:** new `Mogul.Simulation.Avalanche` (area rating, exposure, effective danger, auto-close, incidents, control jobs). A closure state per slope and lift in `Mogul.Simulation.Lifts` / `Mogul.Simulation.Slopes`; `ResortNetwork` in `Mogul.Simulation.Visitors` skips closed slopes and lifts; reputation gets a one-off penalty entry; the ledger books control jobs. `GameSession` commands to open, close, order and cancel control and set auto-close. `WorldSelectionHub` selects slopes. UI: slope details panel, lift panel additions, avalanche section in the weather panel, overlay. Presentation: overlay shading and labels.
- **Saving:** new avalanche and closures snapshot sections; `SaveFormat.Current` up by one (next free version) with a migration.
- **Docs:** `docs/weather.md` §6 and `docs/emergency-services.md` notes on the first version of avalanche control.
- **Related issues:** #43 weather service (input), #54 ski patrol and injuries, #59 overlays, #42 snowmaking (thin-snow closure shares the closure reasons if it lands first).
