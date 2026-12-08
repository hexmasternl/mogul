# Design

## Context

What exists on `development` today:

- `snow-cover` (`Mogul.Simulation.Snow`): `SnowAccumulator` adds up new snow from one `ISnowfallSource` (a placeholder, 0 cm/h at the start). There is no melting and no snow depth per point or per slope.
- The HUD weather pill reads `ResortStatus.VillageTemperatureC`, `SnowDepthTopCm` and `SnowDepthValleyCm` from `PlaceholderResortStatusSource` (−4 °C, 114 cm, 64 cm). There is no temperature simulation; the weather service is issue #43.
- `slope-network` (`Mogul.Simulation.Slopes`): built slopes with zones, a centre line, an outline and a width. Slopes are not selectable; there is no slope details panel.
- `running-costs`: `RunningCosts.Accrue` books one whole-Taler amount per game hour into the `Ledger`, which has no categories (#46 adds them).
- `build-costs`: `DefaultPrices.List` is the single price list; `CostCalculator` and `Quote` price a build; `Ledger.Charge` takes it on confirm.
- `service-build-tool` and `structure-details` set the pattern for a build-row option, a picker, a placement preview with rotate and Confirm / Cancel, and a details panel with common facts.
- `ResortNetwork` (visitors) decides which slopes and lifts visitors use.

## Goals / Non-Goals

**Goals:**
- A player can build a reservoir and a cannon line on a slope by mouse or by touch alone, see the price first, and confirm or cancel.
- Cannons make snow only when it is cold enough, more in colder air, use water, and cost energy and water per hour.
- Each slope has a snow base, so made snow can keep a slope open when natural snow is thin.
- Everything is deterministic in simulated time and saved.

**Non-Goals:** the weather service (#43), melting, the snow depth overlay (#59), the finance panel (#46), staff, maintenance of the snowmaking system, editing lines, single cannons, lances, a research unlock.

## Decisions

### 1. One building: the Reservoir

A reservoir is a pond with a pump house on one 60 × 40 m footprint. It stands anywhere on the map where the ground is no steeper than 10° on average and no more uneven than 3 m, and where no slope, lift, building or other reservoir takes the space. Values: build price Tl 1,000,000, capacity 30,000 m³, refill 150 m³ per game hour, standing running cost Tl 10 per game hour. A new reservoir starts full.

*Alternative:* a separate pump station building linked to the reservoir. Rejected for now: it adds a placement step and a link without a decision for the player. It can come back with larger systems.

### 2. A cannon line belongs to one slope and is laid out automatically

The player chooses a built slope that has no line yet. The layout puts cannons along the slope's left edge (seen downhill), 2 m outside the outline, starting 10 m below the start zone and then every 50 m along the centre line until the end zone; a slope shorter than 60 m gets one cannon. The pipeline runs over the terrain in a straight plan-view line from the outlet of the nearest reservoir (by plan-view distance) to the nearest cannon of the line, then along the cannons. Its length is measured along the terrain. Because it is buried, trees, rocks and structures don't block it. The line is invalid if there is no reservoir, the slope already has a line, or the pipeline would be longer than 3,000 m ("too far from a reservoir").

Price: Tl 30,000 per cannon plus Tl 150 per metre of pipeline, charged on Confirm through the existing `build-costs` flow.

*Alternative:* placing cannons one by one. Rejected: more taps for the same result, and it brings coverage gaps that the player can't see without the snow depth overlay. Tow-lift poles are placed the same automatic way.

### 3. Temperature input and wet-bulb

A new `ITemperatureSource` gives the air temperature at the village reference height and the wet-bulb temperature at any height. The placeholder (`PlaceholderTemperatureSource`) returns the HUD's village temperature (−4 °C at the start), 0.65 °C colder per 100 m above the village, and wet-bulb = air temperature − 1 °C. The weather service (#43) replaces it behind the same interface. Development builds and the editor get Debug controls to set the village temperature (−20 to +10 °C) and the natural Valley and Top depths, so production and thin-snow closure can be tried by hand; release builds don't include them.

### 4. Production

Each game hour (and pro rata for parts of an hour, as running costs do), every cannon on a line whose plan allows it to run:

- reads the wet-bulb temperature `Tw` at its own height;
- runs only when `Tw ≤ −2 °C`; its output share is `0.25 + 0.75 × min(1, (−2 − Tw) / 8)`, so 25% at −2 °C and 100% at −10 °C or colder;
- at full output makes 40 m³ of snow and uses 20 m³ of water per game hour.

Water is taken from the line's reservoir. When the reservoir can't supply all running cannons, the available water is shared evenly and the shortfall reduces output; at 0 m³ all its cannons stop. Refill happens every step. The line's made snow grows by `snow volume (m³) / slope area (m²) × 100` cm. Made snow never decreases in this change, as nothing melts yet.

All of this runs on simulated time only, so the result is the same at any game speed.

### 5. Plans

| Plan | Runs when |
| --- | --- |
| Off | never |
| Base layer (default) | cold enough and the slope's snow base is below 60 cm |
| Maintain | cold enough, between 18:00 and 08:00, and the slope's snow base is below 80 cm |

The plan is set from the line's details panel by a three-way segmented control (Off / Base layer / Maintain), each segment at least 44×44 px.

### 6. Slope snow base and thin-snow closure

Every built slope gets a snow base: natural snow at its lowest point plus its made snow. Natural snow at a height is the HUD's Valley depth at the village reference height and its Top depth at the highest point of the ski area, interpolated linearly by height and clamped to that range, plus `SnowAccumulator.NewSnowCm`. The HUD keeps showing the natural Top and Valley depths.

A slope whose snow base is below 30 cm is **closed for thin snow**. `ResortNetwork` treats it like a missing slope when routing visitors; visitors already on it finish their run. When the base reaches 30 cm again it reopens. Each change raises a player notification ("<slope> closed: too little snow" / "<slope> open again"). With the placeholder depths (64 and 114 cm) no slope closes, so nothing changes for existing games until the depths drop (Debug controls now, the weather service later).

### 7. Costs

Each running cannon costs Tl 30 per game hour at full output, scaled by its output share. Snowmaking costs (cannons plus the reservoirs' standing cost) accrue in their own `RunningCosts` instance and are booked hourly as a separate amount, after the other running costs. `SnowmakingSystem` keeps the totals for today and this season (reset on 1 November). #46 can later tag that booking as the Snowmaking category.

### 8. Details panels

- **Reservoir:** the common facts from `structure-details` (running cost per hour is its standing cost; revenue is always Tl 0), plus water level (m³ and %), refill rate, cannons running now / connected, and snowmaking cost today and this season.
- **Cannon line:** selected by tapping or clicking any of its cannons. Shows the slope's name, number of cannons, pipeline length, reservoir, plan control, made snow, natural snow, snow base, and "Open" or "Closed: too little snow" as text with an icon. Its running cost per hour is the current cannon cost.

While a snowmaking structure is selected, its pipeline (or all pipelines of a reservoir) is drawn on the terrain as a dashed line.

### 9. Look

The reservoir model is a low, rounded pond with a dark water surface (ice in deep cold is optional) and a small pump house that uses the shared snow-collecting look. A cannon is a fan gun on a short tower with a hydrant box at its foot, also with the snow-collecting look. A running cannon shows a particle plume pointing downhill, whose density follows its output share; it fades within 3 seconds when the cannon stops. Plumes are pooled and culled by distance like falling snow.

### 10. Saving

A new `SnowmakingSnapshot` holds each reservoir (position, rotation, floor height, water level), each line (slope id, reservoir id, cannon positions, pipeline points, plan, made snow), the accrued snowmaking cost and today's and this season's totals. `SaveFormat.Current` goes up to the next free version; the migration from the previous version adds an empty snapshot. The `[NotSaved]` reflection test covers the new fields.

## Risks / Trade-offs

- [The reservoir costs as much as the starting capital] → priced at the bottom of the documented range; the open question is in the proposal. Prices live in `DefaultPrices` and are easy to tune.
- [Thin-snow closure can surprise existing games] → with the placeholder depths no slope closes; only the Debug controls or the weather service can make depths drop.
- [Made snow never melts] → acceptable until melting exists; Base layer and Maintain stop at their targets so it can't grow without bound.
- [The straight pipeline can run under other structures] → it is buried and only drawn on selection.
- [Overlap with #43, #46 and #59] → this change defines the interfaces they need (`ITemperatureSource`, a separate Snowmaking booking, per-slope made and natural snow) and leaves their features to them.

## Open Questions

- Should a small reservoir be cheaper so snowmaking is reachable in the first season?
- Should a thin-snow closure also show on the slope in the world?
- Should snowmaking need a research unlock (game plan §11)?
- Should lances become a second cannon type later?
