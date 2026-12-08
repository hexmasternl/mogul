# Proposal

> GitHub issue: [#42 [Game] - Snowmaking: reservoir, buried pipelines and snow cannons along slopes](https://github.com/hexmasternl/mogul/issues/42)

## Why

The resort depends entirely on natural snow: `snow-cover` adds snowfall but nothing lets the player make snow. The game plan (§7, §8, §10) and `docs/weather.md` §6, `docs/seasons.md` §4 and `docs/financial.md` §4 all plan snowmaking as the way to open in November and survive dry spells, at a real running cost. Slopes also have no snow base of their own yet, so thin snow can't close a slope and made snow can't reopen it.

## What Changes

- **Snowmaking in the build row:** a Snowmaking option with a picker of two cards, Reservoir and Snow cannons.
- **Reservoir:** one building (pond with pump house) placed like a service building, with a preview, rotation, validity feedback and Confirm / Cancel. It holds a fixed amount of water and refills at a fixed rate.
- **Cannon line:** the player taps a built slope. The tool previews cannons about every 50 m along one edge and a buried pipeline routed automatically from the nearest reservoir, with the cannon count, pipe length and price, and builds on Confirm. One line per slope. Without a reservoir the tool says one is needed first.
- **Snow production:** cannons run only while the wet-bulb temperature at their height is −2 °C or colder, with more output in colder air (full output at −10 °C). They use reservoir water and stop when it is empty. Made snow adds to that slope's snow base only.
- **Plans per slope:** Off, Base layer (run whenever cold enough until the base target) and Maintain (run at night outside lift hours while below the maintain level).
- **Slope snow base:** every built slope gets a snow base made of natural snow (from the existing snow inputs, by height) plus made snow. A slope below its opening threshold is closed for thin snow: visitors don't ski it until the base is deep enough. A notification tells the player when a slope closes or reopens for snow.
- **Running cost:** energy and water per cannon-hour, scaled by output, booked hourly through running costs as a separate Snowmaking booking, with totals for today and this season.
- **Temperature input:** a placeholder temperature source (village air temperature, lapse rate by height, a fixed humidity offset for wet-bulb) with development-only Debug controls, replaced later by the weather service (#43).
- **Details panels:** the reservoir and the cannon line open details panels by tap or click (water level, cannons running, snowmaking costs; slope, plan switch, made and natural snow, open or thin-snow state).
- **Look:** reservoir and cannon models, a snow plume on running cannons, and the pipeline drawn only while the tool is open or a snowmaking structure is selected.
- **Saving:** reservoir, lines, plans, water level and made snow are saved. The save format goes up by one version; older saves load with no snowmaking.

Out of scope: the weather service (#43), the snow depth overlay (#59), the finance panel and expense categories (#46), separate pump stations and reservoir sizes, snow lances, placing single cannons, editing or extending a line, melting, snowmaker staff, maintenance of the snowmaking system, a research unlock. Snowmaking is outside the MVP scope (game plan §15); it is specced because it was asked for.

## Capabilities

### New Capabilities

- `snowmaking`: the simulation of snowmaking: reservoir water, cannon output by wet-bulb temperature, plans per slope, made snow, the Snowmaking running cost, the placeholder temperature input, the per-slope snow base with thin-snow closure, the details panels and saving.
- `snowmaking-build-tool`: building the reservoir and cannon lines: the Snowmaking build-row option, the picker, reservoir placement, slope choice, automatic cannon and pipeline layout, price, Confirm / Cancel, input by mouse, touch and keyboard, and how the models, plume and pipeline look.

### Modified Capabilities

None. The new specs add their own build-row option, details panels and running-cost booking, the way `service-build-tool` added Services without changing `build-menu`.

## Impact

- **Code:** new `Mogul.Simulation.Snowmaking` (reservoir, cannon lines, production step, plans, slope snow base, temperature source). `Mogul.Simulation.Economy` (`DefaultPrices` gets reservoir, cannon and pipe-per-metre prices; running costs get a separate Snowmaking booking). `Mogul.Simulation.Visitors` (`ResortNetwork` skips slopes closed for thin snow). `GameSession` commands to build a reservoir, build a line and set a plan. UI: a snowmaking build tool under `UI/Build`, details panel sections, a Debug temperature control. Presentation: reservoir and cannon views, plume particles, pipeline line.
- **Assets:** a reservoir model (pond, pump house) and a fan-gun cannon model in the low-poly style of the design system.
- **Saving:** new snapshot section, `SaveFormat.Current` up by one (next free version), migration that adds an empty snowmaking state.
- **Related issues:** #43 replaces the placeholder temperature; #59 can draw made versus natural snow from the per-slope snow base; #46 can show the Snowmaking booking as an expense category.

## Assumptions & open questions

- **Assumption:** reservoir and pump station are one building, priced at the bottom of the financial.md range (Tl 1,000,000), capacity 30,000 m³, refill 150 m³ per game hour.
- **Assumption:** cannons are placed automatically about every 50 m along one edge of the slope; one line per slope covering the whole slope; Tl 30,000 per cannon and Tl 150 per metre of pipe.
- **Assumption:** the pipeline is buried, so it ignores trees and buildings; it is priced per metre and drawn only in the tool and on selection.
- **Assumption:** until #43, the temperature is a placeholder: village air temperature −4 °C (the HUD's value), 0.65 °C colder per 100 m of height, wet-bulb 1 °C below air temperature; development builds get Debug controls to change it.
- **Assumption:** natural snow base at a height is interpolated between the HUD's Valley and Top depths, plus the new snow from `snow-cover`; made snow doesn't melt, since nothing melts yet.
- **Assumption:** every slope's opening threshold is 30 cm (the first slope creator always smooths, slopes.md §6). Base layer targets 60 cm, Maintain keeps 80 cm.
- **Assumption:** until #46 adds categories, snowmaking costs are a separate hourly booking with totals for today and this season.
- **Open question:** Tl 1,000,000 equals the starting capital. Should a small reservoir be cheaper so snowmaking is reachable in the first season?
- **Open question:** should a slope closed for thin snow also be marked on the slope in the world, or are the details panel and notification enough until slopes get their own details panel?
- **Open question:** should snowmaking need a research unlock (game plan §11)?
- **Open question:** should lances (quieter, cheaper, colder air only) become a second cannon type later?
