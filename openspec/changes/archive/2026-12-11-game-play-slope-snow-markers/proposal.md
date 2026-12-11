# Proposal

> GitHub issue: [#114 [Game] - Slopes use the terrain's snow colour and lighting, marked by difficulty-coloured number poles](https://github.com/hexmasternl/mogul/issues/114)

## Why

Built slopes are drawn as bright white strips with a fixed colour on a material that does not share the terrain's snow shading. They read as an overlay rather than prepared snow on the mountain, and at night they stay bright while everything around them darkens, as if they were floodlit. Players also have no in-world way to tell which slope is which, or how hard it is, other than the colour of the strip, which this change removes. Game plan §7 and `docs/slopes.md` make piste difficulty the main thing a player reads on the mountain, and the MVP (§15) ships simple piste drawing, so the built slope needs to look right.

## What Changes

- **Slope snow looks like terrain snow (slope-network):** a built slope's strip and its zone discs use the terrain's snow colour and shading (token `snow` in sun, `sky` in shade and on north faces) and are lit by the same sun and ambient light. They darken with the time of day exactly like full terrain snow. The fixed `PreparedSnow` colour and the unlit look go away.
- **Always full snow:** the slope surface shows full snow cover even where the terrain next to it shows patchy valley snow.
- **Number marker poles (new, slope-markers):** along each slope's run (between the official start and end points) pairs of thin poles stand just outside both edges, about every 50 m and at least one pair per slope. Each pole is topped with a round marker that shows the slope's number. Pole and marker take the slope's difficulty colour (green, blue, red, black).
- **No poles on zones:** start and end zones, shared or not, get the snow look but no poles.
- **Markers stay current:** markers change colour when the ground changes the slope's difficulty, are drawn again on load, and are removed with the slope (the hook that slope demolition in `game-play-demolish-move-structures` calls).
- **Scenery only:** markers never catch clicks or taps.
- The draw/edit preview keeps its translucent planning look.

Out of scope: night lighting for slopes (a later research item), slope names and renaming, slope selection and details panel, grooming or snow-depth looks on the slope, piste-map badges (`game-ui-piste-map`), map overlays drawn over built slopes.

## Assumptions & open questions

- **Assumption:** a slope's number is its id, the same number `game-ui-piste-map` shows as "Slope <number>".
- **Assumption:** poles stand in pairs about every 50 m along the run, 1 m outside each edge, about 2 m tall, with a round marker about 0.6 m across. They are life-size, not scaled with the camera, and the values are tunable.
- **Assumption:** the slope surface always shows full snow cover, even on valley ground with patchy snow.
- **Assumption:** slopes cannot be removed yet. This change gives the markers a remove path, and `game-play-demolish-move-structures` calls it when it lands.
- **Open:** should the marker also carry a shape per colour (as on the piste map), so colour is never the only signal? The issue asks for round markers, and the number is always shown.
- **Open:** should map overlays (steepness and others) also tint built slopes? Today the opaque slope hides them, and this change keeps that.

## Capabilities

### New Capabilities

- `slope-markers`: the number marker poles along built slopes: where they stand, what they show, their difficulty colour, how they stay current, and that they never catch input.

### Modified Capabilities

- `slope-network`: "Built slopes are drawn" changes from "prepared white snow" to snow that shares the terrain's snow colour and lighting, including at night, with full cover.

## Impact

- Presentation: `Presentation/Slopes/SlopeNetworkView` (material and colour of strips and zones, markers created, updated and removed per slope), a new marker view (instanced poles and number discs), `SlopeMeshes` (marker placement helpers), `Presentation/Shaders` (a slope snow material on `Mogul/SnowLit` with fixed full coverage, or an equivalent graph using `MogulSnowAlbedo`).
- Tools: `TerrainEditorTool` passes the slope snow material to `SlopeNetworkView.Ensure` instead of `MogulGraded`.
- Simulation: no rule changes. Marker positions are derived from `Slope.Profile`, `SlopeSections` (official points) and `Slope.Colour`.
- Saving: no new data. Markers are rebuilt on load.
- Docs: `docs/slopes.md` describes the slope look and the marker poles.
