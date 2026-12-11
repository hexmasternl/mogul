# Design

## Context

- The base map is made once by `BaseMapGenerator` from `BaseMapSettings` and committed. Pass order: shape (massif, side ridges, apron ramp, noise), rock bands, thermal erosion (talus 38°), summit normalisation, valley and apron levelling, easy corridor, service road, shacks and paths, steepness grid, splat (rock from 35°, full at 40°), trees, rocks.
- `ValleyAndApron` pulls ground towards `ValleyFloor + ApronRamp(above)` where `above` is the distance above the noisy valley edge (`MapRegions.ValleyEdgeZ`, about z 560 m ± 50 m). It keeps the original ground fully from `ApronDepth + ApronBlend` (640 m) above the edge. The start area runs up to z 1350 m, so its upper part is untouched massif foot plus erosion, which is where the two steep rock areas are.
- `MapAudit` checks every `base-terrain` rule on the generated map; EditMode tests run it at a coarse spacing and against the committed map.
- Saves store the base map's name and the CRC of its heights; a mismatch refuses the load with "it was made for a different map".
- Lift and slope limits: tow lift 30°, chairlift 45°, slopes up to 38°. Station levelling helps up to 8 m of cut or fill.

## Goals / Non-Goals

**Goals:** clearly more buildable ground in the start area; the two big steep rock areas gone or much smaller; every existing `base-terrain` rule still met; ground above the reshaped band unchanged; deterministic output.

**Non-goals:** a new map, map selection, changing the upper mountain or summit, moving play-area outlines, migrating older saves.

## Decisions

### D1. A separate foot-reshaping step after the summit pass

Add `LandformPasses.MountainFoot`, run straight after `NormaliseSummit` and before `ValleyAndApron`. It works only inside a band: across x of the start area (1448–2648 m) widened by a side blend (about 200 m), and in z from the valley edge up to a top line (`FootTopZ`, chosen at apply time just above the two rock areas, at most the start area's north edge plus its blend). Inside the band, each column's height profile along z is replaced by a smooth curve that:

- starts at the valley floor at the shifted valley edge (`FootValleyShift`, at most 80 m south of the old edge),
- climbs at no more than `FootTargetGradeDegrees` (first guess 22°) and
- meets the unchanged ground at the top line with matching height and a smooth join (`FootTopBlend`).

Where the original ground is already lower than the curve (gullies), it is kept with a soft min/max so the foot keeps some relief; a little low-amplitude detail noise from a new seeded stream breaks up the curve.

*As built (task 2.3):* the step runs straight **after** `ValleyAndApron` (still after erosion and the summit pass, before the corridor). Run before it, the levelling pass would blend its 5° apron into the new climb over 320–640 m above the edge, and that blend is what made the old steep band; run after it, the step owns the band's whole profile: `SmoothMax(apron ramp from the shifted edge, straight climb at the target grade down from the ground at the top line)`, keeping the valley's micro relief, joined to the unchanged ground over `FootTopBlend` and eased in and out over the side blend. Gullies are not kept (the old ground below the top line *is* the steep band); `FootDetailAmplitude` adds a few metres of relief instead. The shape pass uses the unshifted valley edge (`MapRegions.BaseValleyEdgeZ`), so nothing north of the top line changes. "Upper mountain unchanged" is tested on the ground after the landform passes (`BaseMapGenerator.GenerateLandform`); the corridor, roads and cover are planned on the new ground afterwards and may take a different line.

*Why after erosion and the summit pass:* everything above the top line is then bit-for-bit the same as now, and the summit stays at 2,800 m. *Alternative:* tweak the massif elements or `ApronRampLength`/`ApronBlend` only. Rejected: massif changes move the whole mountain, and a longer apron blend raises or lowers the ground across the full map width, not just the two rock areas.

### D2. Valley edge shift limited to the start area

The shift south is modelled as an extra term in `MapRegions.ValleyEdgeZ` that is non-zero only across the start area's x range, eased in and out over the side blend. `ValleyAndApron`, the valley flatness audit and the "valley is empty" audit then all use the shifted edge. The valley floor (about 3.5 km × 0.56 km today) loses at most about 0.1 km², far above the 1.2 km² minimum. The valley road stub (z ≤ 260 m) stays on valley floor.

*As built (task 3.3):* the main road of `game-play-main-road-cars` runs along the foot on the valley floor at z = 465 m, and with the full 80 m shift its edge fell on the apron at x ≈ 1,400 m. Rather than pick the road again, the shift is capped: `FootValleyEdgeMinZ` (480 m in the shipped settings, 0 = no cap) keeps the edge from moving south of that line, so `ValleyEdgeZ = max(base − shift, min(base, FootValleyEdgeMinZ))`. The road keeps a valley-floor strip with about 11 m to spare and its route is unchanged.

### D3. Settings at zero give the old map

All new settings default so that the step is a no-op (`FootValleyShift = 0`, band height 0). The committed settings asset sets the real values. A test runs the generator at coarse spacing with the step off and on and checks: identical heights (within 1 cm) above the band's top line and outside its x range plus blend; different heights inside it. `GeneratorVersion` goes to 2 because the shipped settings now change the output.

### D4. Buildable start area audit

`MapAudit.CheckBuildableStartArea` measures, over the start area outline from the play-area settings (x 1448–2648, z 150–1350):

- the share of ground at 30° or flatter (steepness along the fall line over 30 m, as the other checks do), target at least 85%;
- the largest 8-connected patch steeper than 35°, target at most 2,500 m².

The audit report prints both numbers. Task 1 records them for the current map first, so the "before" values are known and the targets can be adjusted in the spec delta if needed.

**Before (committed map, generator version 1, 4 m audit samples):** 84.3% of the start area at 30° or flatter; largest patch steeper than 35° is 157,072 m², at x 1448–2648, z 1024–1264. The "two rock areas" are one band across the whole start area width, where `ValleyAndApron` blends the 5° apron (keep weight from 320 m above the valley edge) into the massif foot over 320 m (z ≈ 880–1200); the ground climbs about 150 m over 200 m there, joined only by a gentler gap at x ≈ 2150–2350. The targets (85%, 2,500 m²) are kept: the band lies wholly below z ≈ 1300, so a gentler foot can remove it without touching the upper mountain.

**After (committed map, generator version 2, 4 m audit samples, regenerated in 3.3 with the valley edge floor):** 99.0% of the start area at 30° or flatter; largest patch steeper than 35° is 1,472 m², at x 1716–1768, z 740–816 (the first 3.2 map gave 99.1% and 992 m²) (a bank of the easy corridor where it leaves the apron). The rest of the audit still passes: valley floor 1.88 km² (was 1.99), all at ≤ 5°; gentle apron run 948 m (was 2,048 m, because the start area foot now climbs from about 120 m above the shifted edge); steepness mix < 15° 15.2% (≥ 15%, was 16.8%), 15–30° 39.6%, 30–45° 34.3%, > 45° 11.0%; rock walls 525 m; easy corridor and service road pass, with a branch road to a shack.

### D5. Regenerate and commit, older saves are refused

The map is regenerated through `BaseMapGeneratorWindow` / `BaseMapWriter` and committed with its definition, heights, splat and object data. Forest, rocks, shacks, paths and the service road come from the existing passes, so they follow the new ground. Older saves fail the CRC check and are refused with the existing message. That is accepted because the game is pre-release (see open question).

*As built (task 4.1):* **older saves no longer load.** Saves made on the old map carry heights CRC `0x9FAA12B7`; the regenerated map's heights give `0xD4E37402`, so `SaveService.TryRead` refuses them with "It was made for a different map. The files were not changed." New games save and continue on the new map. Checked by `ContinueGameTests.ASaveMadeOnTheMapBeforeTheGentlerFoot_IsRefused_WhileANewGameSavesAndContinues`. The archive commit must say that older saves no longer load.

## Risks / Trade-offs

- [Steepness mix drops below its minimums] → Only a small band near the valley changes, and the 30–45° and > 45° shares are measured over the whole mountain. The audit catches it; if it fails, shrink the band or raise the target grade.
- [Rock walls rule fails] → The rule's 80 m drop lies above the treeline, far above the band. The audit checks it.
- [Easy corridor or service road break] → Both run after the new step and are planned on the new ground. The corridor starts at x 1700 m in the start area, so its lower end will cross the band; the audit's route search checks it.
- [Main road of `game-play-main-road-cars` no longer fits] → That change picks its route from the committed map at apply time and has a test against the map. Whichever lands second runs that test on the combined result; the band must leave a valley-floor strip across the start area at least as wide as the road plus clearance.
- [Tests with hard-coded heights or positions in the start area fail] → Find and update them in the same task as the regeneration.
- [Losing older saves] → Accepted for pre-release; recorded as an open question.

## Open Questions

- Are 85% at 30° or flatter and 2,500 m² for the largest steep patch the right targets? They are set from the before measurement at apply time.
- Should the old map ship alongside the new one for a while so older saves still load?
- Should the target grade be lower (for example 18°, so green and blue nursery slopes fit) at the cost of a longer, wider band?
