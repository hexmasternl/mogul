# Design

## Context

See proposal.md for the motivation. Today:

- `SlopeOutline` covers the strip only (points within half the width of the centre line). `SlopePlanner.Plan` checks it against obstacles through `ISlopeObstacles` (`BuildingInTheWay`, `LiftInTheWay`, `TowTrackInTheWay`, implemented in `SlopeEstimate`), each returning the distance along the line of the first overlap. Chair lift cables are already not obstacles.
- `SlopeZone` holds a centre and diameter; zones are saved, shared, and connected to lifts in `SlopeNetwork` and `ResortNetworkBuilder`, but are not drawn, cleared or smoothed once built. `SlopeMeshes.Disc` exists and is used only for preview marks.
- The centre line runs from the start zone centre to the end zone centre.
- In `ResortNetworkBuilder`, `Connect` edges join a lift exit to a zone node and a zone node to a lift base, with the straight distance to the zone centre as length. Slope edges run zone to zone.
- No lift line solver checks built slopes.

## Goals / Non-Goals

**Goals:**
- One shared definition of official points and end/middle sections, used by the slope tool, all lift tools and the visitor simulation.
- Zones built, drawn and priced as piste area, without double work on shared zones.
- Zone move/resize in the Shape step that reuses the existing undo stack and step bar controls.

**Non-Goals:**
- Re-validating or changing slopes that are already built.
- Grooming of zone area, piste-map rendering of zones, slope-to-slope crossing rules.
- Non-round zones (ovals from `docs/slopes.md` §4 stay later work).

## Decisions

1. **`SlopeSections` as a pure value computed from centre line + zones.** It finds the official start distance (last point where the line leaves the start zone circle) and official end distance (first entry into the end zone circle), and the end-section length `min(50, run/4)`. It exposes `SectionAt(along)` → Zone / End / Middle. Built from `SlopeProfile` points so it works for previews and built slopes alike. *Alternative:* storing section boundaries in the save. Rejected: they derive from saved data, so computing them keeps old saves correct.

2. **Obstacle queries return every overlap, filtered by section.** `ISlopeObstacles` gains clearance-aware queries (`TowClearanceBreach(outline, sections, 10f)`, `AerialClearanceBreach(outline, sections, 5f)`, `BuildingInTheWay` stays strip-only) that test the strip inflated by the clearance and ignore hits whose along-distance falls in a zone or end section. The old `LiftInTheWay`/`TowTrackInTheWay` issue kinds are replaced by `TowTooClose` and `LiftTooClose`. *Alternative:* keep `FirstOverlap` and post-filter; rejected because the first overlap may be in an end section and hide a later middle-section breach.

3. **Zone obstacle checks use discs.** The play-area check also tests each zone disc (sampling the circle edge at 5 m, like `EdgeCheckStep`). Buildings, lift footprints, other slopes and zones are ignored for zones: zones gather skiers at lifts, where pass offices, lockers and toilets belong, so a building beside the strip but inside a zone must not block the slope. The ground under such a building keeps its height when the slope is smoothed.

4. **Outline gains zones; clearing and smoothing exclude lift footprints.** A `SlopeArea` (strip outline + zone discs) replaces the outline where trees, rocks and smoothing are evaluated. Zones already built by another slope (looked up by zone id in `SlopeNetwork`) are left out of the new slope's clearing and smoothing and its quote. Smoothing masks out lift station footprints, tower footprints and tow corridors so lifts never float or sink. The colour check after smoothing stays on the centre line.

5. **One snow mesh per zone, drawn once.** `SlopeNetworkView` draws each zone as a ground-following disc keyed by zone id (not slope id) beside the strips. To avoid doubled brightness where strips and discs overlap, the prepared-snow material is drawn opaque-ish with a stencil (or a shared render queue with ZTest LEqual and no blending of overlaps); the implementation picks the simplest of these that shows no seams in a play-mode screenshot of two slopes sharing a zone.

6. **Lift tools ask the slope network.** A `SlopeClearance` query on `SlopeNetwork` (`Breach(footprint|corridor, clearance)`) returns the first middle-section breach; tow (`TowLineSolver`), chair/detachable (`ChairLiftLine`/`CableLiftLine`), gondola (`GondolaLineChecker`) and cable car (`CableCarLineSolver`) call it with 10 m (tow) or 5 m (aerial stations/towers) and report "A slope is in the way.". Lift ids are not needed because the rule is purely geometric.

7. **Zone editing in step 3.** Tapping inside a placed zone (but not on the centre line, a bend handle or the strip) selects it; the selection shows a centre handle (Disc, 44 px minimum on screen) and switches the Smaller/Larger buttons and the wheel/`[` `]` to that zone. Dragging the handle moves the centre and the first/last centre-line point with it; the end zone is clamped to stay lower than the start. Moves and resizes push onto the existing undo stack. Joined zones show "Shared zone" and no handle.

8. **Gliding legs in the visitor network.** `Connect` edges get real endpoints: lift exit → slope's official start point (one edge per slope leaving the zone, so the length is right per choice) and slope's official end point → lift entrance. The agent moves along the straight ground path at a glide speed (`VisitorTuning.GlideSpeed`, 4 m/s) in the skiing pose. Junction semantics and routing costs stay as they are, only lengths change. *Alternative:* keep zone-centre edges and fake the animation; rejected because the lengths feed wait/route choices.

## Risks / Trade-offs

- [Large shared zones cover many lifts and slopes, so overlapping snow can look messy] → zones are drawn once per zone and overlaps render as one surface; checked with a play-mode screenshot of two slopes sharing a zone over a T-bar station.
- [Removing the blanket lift check lets a strip run over a station in an end section, so skiers visually pass through a building] → acceptable for now; the station is also the zone's purpose. Revisit if playtests show clipping.
- [Clearance values are guesses] → kept as tuning constants in one place (`SlopeLimits`), so the open question can be answered without spec changes.
- [Glide segments over steep or uphill ground look odd] → paths are short (inside a zone of ≤ 160 m); visitors keep a minimum glide speed.
- [Smoothing a zone next to a lift station could leave a step at the footprint edge] → the blend band already used at outline edges is applied around masked footprints.

## Migration Plan

No save format change. On load, zones are drawn; nothing is cleared or smoothed retroactively. Slopes already built are not re-validated, so a save with a slope crossing a tow track mid-slope keeps it.

## Open Questions

- Final clearance distances per lift type (tuning only).
- Whether zone area counts for grooming cost (decided by the grooming change).
- How overlapping zones are drawn on the piste map (decided in `game-ui-piste-map`).
