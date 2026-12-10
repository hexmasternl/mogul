# Design

## Context

What exists on `development` today:

- `slope-network` (`Mogul.Simulation.Slopes.Slope`): built slopes with an id, zones, a centre line, a width, a length and a colour from the steepest stretch. Slopes have no build date, are not selectable and have no details panel.
- `service-building-catalogue` / `service-build-tool`: a Maintenance garage comes with 2 piste groomers parked on fixed forecourt spots. The groomers do nothing.
- `maintenance-mechanics`: mechanics at the same garage, with jobs, travel and a garage details panel (`object-details-panel`).
- `game-clock`: the game day runs 08:00 to 21:00; the night from 21:00 is fast-forwarded in about 10 real seconds and lands exactly on 08:00.
- `visitor-movement`: visitors don't ski slopes whose colour is above their skill.
- `research-tree`: `research.snow.grooming-basics` and `research.snow.winch-groomer` are planned nodes; upgrade effects are multipliers on named values.
- `player-notifications`: notifications with severity, Show me and an action button.

## Goals / Non-Goals

**Goals:**
- Slopes age when they are not groomed and become moguls on a fixed, readable schedule (5 / 8 / 11 days).
- Grooming capacity is limited per groomer, so a growing resort needs more maintenance garages.
- The player can see each slope's conditions and switch grooming off and on, by mouse or touch alone.
- The player is warned only when a slope they want groomed has turned into moguls.
- Everything is deterministic in game time and saved.

**Non-Goals:** buying single groomers, drivers and running costs, the five-option grooming plan, weather effects, traffic-based moguls, a grooming panel, the piste map's Grooming layer.

## Decisions

### 1. Grooming state lives beside the slope

A `SlopeGrooming` record per slope id holds `BuiltOn` (game date), `GroomingOn` (bool, default true) and `LastGroomed` (game date, starts equal to `BuiltOn`). A `GroomingSystem` on the game session owns these records, the groomer fleet and the night run. `Slope` itself only gains `BuiltOn` so the build date also reaches `structure-details`.

*Alternative:* store mogul level and update it each morning. Rejected: deriving it from dates keeps one source of truth and makes saves smaller.

### 2. Mogul level and current colour are derived

`DaysUngroomed` = number of 08:00 mornings passed since `LastGroomed` (a slope built or groomed during day or night *D* has 1 day on the morning of *D*+1). Mogul level = 0 below 5 days, 1 from 5, 2 from 8, 3 from 11. Current colour = groomed colour while level 0; one step harder from level 1 (green → blue → red → black; black stays black and is shown "Black (moguls)"). `ResortNetwork` reads current colour instead of `Slope.Colour`.

### 3. Groomer fleet

Each Maintenance garage owns 2 groomers with a kind: `Standard` (3 ha/h, green, blue and red by groomed colour) or `Winch` (1.5 ha/h, every colour). Speeds are multiplied by the groomer speed effect (`research.snow.grooming-basics`, × 1.25). Converting a standard groomer to a winch groomer needs `research.snow.winch-groomer`, costs Tl 40,000 and is one-way. The fleet is the union of all garages' groomers.

### 4. The night run is planned once at 19:00

At 19:00 `NightGroomingPlanner` builds every groomer's route from the state at that moment:

1. Candidates: slopes with grooming on. Order: oldest `LastGroomed` first, then higher mogul level, then lower slope id.
2. For each candidate in order, consider every groomer that can groom its groomed colour. For each, the finish time = groomer's free time + travel from its current spot to the slope's start zone centre + area (ha) / speed. The groomer must still reach its garage from the end zone centre by 08:00. Pick the groomer with the earliest finish time (ties: lower garage id, then groomer index). If none fits, skip the slope tonight and go on with the next one; smaller slopes may still fit.
3. Travel is the straight map distance at 15 km/h. Each groomer starts at 19:00 at its garage.

The run is stored as a list of legs per groomer with game-time stamps. When game time passes a leg's grooming end, that slope's `LastGroomed` becomes the night's date (the date at 19:00). The simulation steps through the fast-forwarded night like any other time, so results don't depend on frame rate or game speed. The run starts at 19:00, while the game day still runs at normal speed: visitors have mostly left by 17:00, so the player sees the groomers set out for two game hours before the night is fast-forwarded at 21:00. Switching a slope's grooming after 19:00 does not change tonight's run.

*Alternative:* let groomers pick the next slope live, like mechanics. Rejected: most of the shift is skipped in 10 real seconds, and a plan at 19:00 is simpler to test and to draw.

### 5. Mogul warning

Each morning at 08:00, after the night run, the slopes with grooming on whose mogul level just went from 0 to 1 are collected. If there are any, one Warning notification is raised: "Slope 3 has turned into moguls: the groomers couldn't reach it in 5 nights. Build another maintenance garage for more groomers." With several slopes: "Slope 3 and 2 other slopes have turned into moguls…". With no garage at all, the reason reads "there is no maintenance garage to groom it". If a black slope could not be groomed because no winch groomer exists, the text says a winch groomer is needed instead. Show me moves the camera to the first slope.

### 6. Slope selection and details panel

A tap or click on a slope's surface, with no build tool open and no camera drag, selects it and opens the details panel (the `structure-details` layout). The panel reads the derived values live. If `game-play-avalanche-control` lands first, its slope panel is extended with these rows instead of a second panel.

Snow level: natural snow depth at the slope's lowest point, interpolated between the HUD's Valley and Top depths by height and clamped, plus `SnowAccumulator.NewSnowCm`; whole centimetres. When a per-slope snow base exists (`game-play-snowmaking`), the panel shows that instead.

### 7. Visuals

Groomer views replay the stored legs: drive from the forecourt in a straight line draped on the terrain, along the slope's centre line from start to end zone, and back. Positions are interpolated between simulation steps. Headlights (two spot lights or emissive cones) and an amber beacon are on while a groomer is away from its forecourt. A slope gets a corduroy stripe pattern along its centre line as soon as its grooming ends, and keeps it until 19:00 the next day; then it looks packed again until it is groomed. Visitors still on the slopes after 19:00 and groomers pass each other without colliding: visitors don't steer around groomers, groomers don't stop for visitors, and no accident or injury can come from a groomer. Mogul level 1–3 show an increasing bump pattern on the slope strip (shader variant on the existing slope material, no geometry change).

### 8. Saving and old saves

Per slope: `BuiltOn`, `GroomingOn`, `LastGroomed`. Per groomer: kind. A save made during the night also stores the current night run. `SaveFormat.Current` goes up by one. Migration: every slope gets grooming on, `BuiltOn` unknown (shown as "Unknown" and age "Unknown") and `LastGroomed` = the loaded game date, so no slope turns into moguls straight after loading an old save; every groomer is standard.

## Risks / Trade-offs

- **Two changes add a slope panel** (`game-play-avalanche-control`, this one) → the second to be applied merges into the first; noted in both proposals' related changes.
- **Black slopes always get moguls before the winch groomer** → this matches the design doc (winch groomers groom steep pistes) and gives the research a purpose; the warning explains it.
- **Straight-line travel ignores terrain** → acceptable for a night that is skipped in 10 seconds; tunable later.
- **Planned-nodes requirement is also changed by `game-play-research-parallel-projects`** → the second archive must merge both scenario texts.
