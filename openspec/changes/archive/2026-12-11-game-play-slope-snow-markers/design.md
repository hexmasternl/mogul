# Design

## Context

`SlopeNetworkView` draws each slope's strip and each zone disc (once per zone id) as a ground-following mesh raised 0.12 m. It colours them with a fixed `PreparedSnow` colour through a `MaterialPropertyBlock` on the `MogulGraded` material that `TerrainEditorTool` hands to `SlopeNetworkView.Ensure`. That material is the flatten and graded-ground material (base colour alpha 0.45), not the terrain's snow shading, so the strips do not pick up the `snow`→`sky` shade and stay bright at night.

Terrain snow is shaded in `MogulSnow.hlsl`. `MogulSnowAlbedo(normalWS)` blends token `snow` to token `sky` by facing and is used by both `Mogul/Terrain` and `Mogul/SnowLit` (a URP Lit graph). `Mogul/SnowLit` has a **Fixed Coverage** mode, used for roofs, that forces full snow on a face. Lighting at night comes from the `daylight-cycle` sun and ambient, which any URP Lit material already gets.

This change builds on `game-play-piste-lift-connections`, which draws the zones and defines the official start and end points (`SlopeSections`). Its `slope-network` delta also rewrites "Built slopes are drawn". This change's MODIFIED copy starts from that version and only removes "white", so it should be archived after that change.

Slopes have no number yet beyond `Slope.Id`. `game-ui-piste-map` and `game-play-avalanche-control` already show it as "Slope <id>".

## Goals / Non-Goals

**Goals:**
- Strips and zones render through the same snow albedo and lighting path as the terrain, with full coverage.
- Poles and numbered discs for many slopes stay cheap: instanced, with no per-pole GameObject.

**Non-Goals:**
- Changing the terrain shader or the snow-cover rules.
- Slope selection, so input on the slope stays as it is today.
- Snow building up on the markers.

## Decisions

1. **Slope snow on `Mogul/SnowLit` with fixed full coverage.** A new material `MogulSlopeSnow` (opaque, Fixed Coverage = 1, base snow 1, no emission) replaces `MogulGraded` for built slopes. It goes through the same `MogulSnowAlbedo` and URP lighting as the terrain, so sun, shade and night match without a new shader. The `PreparedSnow` property block is removed. *Alternative:* a dedicated graph calling `MogulTerrainSnow` with coverage forced to 1. It also gets the overlay tint, but it duplicates the terrain graph. Keep it in mind if the overlay open question is answered "yes".
2. **Matching normals.** The ribbon and disc meshes get normals from the height field (the same normal the terrain uses), not flat up-normals, so the `sky` blend by facing and the light falloff match the ground beside them. Shadows are received, not cast.
3. **Depth instead of a big raise.** The 0.12 m raise stays, but the material uses a small depth offset so it can never show a lighter band at grazing angles. It still renders after the terrain.
4. **Marker placement is a pure function.** `SlopeMarkers.Place(slope, sections, field)` returns pole positions: from the official start to the official end point at `MarkerSpacing = 50 m` (at least one pair, centred on short runs), offset `HalfWidth + 1 m` to each side of the centre line along its normal, and set on the ground height. It lives in `Simulation/Slopes` with no Unity scene types, so edit-mode tests cover it. Tunables (spacing, offset, pole height 2 m, disc 0.6 m) are in one constants class.
5. **Rendering markers instanced.** A `SlopeMarkerView` keeps, per slope id, a list of instance matrices plus the colour and number. It draws poles (thin cylinder) and discs (flat cylinder) with `Graphics.RenderMeshInstanced` on a lit, instancing-enabled material, with the colour per instance from `SlopePreviewView.PisteTint`. Numbers come from a digit atlas texture: the disc shader picks up to three digits from a per-instance number, so all slopes need one draw call per mesh. There are no colliders and nothing is on a raycastable layer, so markers never catch input.
6. **Kept current from `SlopeNetworkView`.** Where `Draw(slope)` runs (built, load or attach, terrain edited), the view also calls `SlopeMarkerView.Set(slope)`. A `Remove(slopeId)` method removes a slope's strip and markers, and `game-play-demolish-move-structures` calls it. Colour is re-read from `Slope.Colour` on every `Set`, so a difficulty change after `Refresh` shows at once.

## Risks / Trade-offs

- [Life-size 2 m poles are invisible at the default zoom] → acceptable, since they are scenery and the strip shape still shows the slope. The size constants are tunable, and the number is readable when zoomed in. Revisit after a play-test.
- [The opaque slope hides map overlays] → no change from today, and recorded as an open question.
- [Archive order with `game-play-piste-lift-connections`] → archive that change first. If it is archived later, it would bring "white" back, so re-check the requirement text when archiving.
- [Fixed Coverage on SnowLit treats faces by normal (walls get no snow)] → a slope's normals are always fairly upward (38° at most), so roof-style coverage stays full. A test checks a 38° face.

## Migration Plan

No new save data. Older saves load, and their slopes are drawn with the new material and get markers.

## Open Questions

- Shape per colour on the markers (circle, square, diamond, double diamond), as on the piste map.
- Whether map overlays should tint built slopes.
