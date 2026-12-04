# Tasks

## 1. Steep ground under new snow

- [x] 1.1 Reproduce issue #7 (design §4). In the editor, start a new game, start heavy Debug snowfall and let 20 cm fall. Capture a screenshot of the upper mountain and a debug view of the snow mask's B channel. Confirm that the bare spots that remain are ground steeper than 40° and boulders or outcrops.
  - If other bare spots show up, list them in `design.md` and adjust the design before continuing.
- [x] 1.2 Change the snow formula (design §1–2).
  - `SnowMaskBuilder` writes the ground's steepness to B, encoded linearly from 30° to 70°. R and G stay as they are.
  - `SnowCoverage` gets the new constants. `Rock(steepness, newSnowCm)` uses the bare limit that rises from 40° to 55.5° over 10 cm with a 1° edge, and `Ground(...)` passes new snow through.
  - `MogulSnow.hlsl` decodes B to steepness and mirrors the same formula.
  - Regenerate `SnowMask.png` with the base map writer.
  - Verify with edit-mode tests:
    - at 0 cm, `Rock` equals the old `smoothstep(39°, 40°)` for steepness from 30° to 70° in 0.25° steps
    - at 10 cm, ground at 54.8° shows snow and ground at 55° does not
    - at 20 cm, ground at 60° still shows rock
    - at 5 cm, ground at 42° shows snow and ground at 52° does not
    - decoding an encoded steepness gives the original within 0.2°
    - the new mask's R and G channels are byte-identical to the previous mask's
- [x] 1.3 Check the formula on the committed map.
  - Verify with edit-mode tests over the mountain's mask pixels:
    - at 0 cm, no pixel steeper than 40° shows snow (unchanged standing cover)
    - at 10 cm, at least 98% of the pixels flatter than 55° show snow
    - sampled every 0.5 cm from 0 to 10 cm, the share of 40°–55° pixels showing snow never falls and never rises by more than 15 percentage points
  - Update `MapAudit.Cover` and any existing snow tests that count snow-free steep ground.
- [x] 1.4 Update the play-mode test that compares `SnowCoverage` with `MogulSnow.hlsl`, so it covers the new rock factor at 0, 5, 10 and 20 cm.
- [x] 1.5 Check that the Debug reset restores the standing cover on steep ground.
  - Verify with a play-mode test: after 10 cm and a reset, a probe on ground steeper than 40° reads as rock.

## 2. Boulders and outcrops collect snow

- [x] 2.1 Give the boulder and outcrop models a `Mogul/SnowLit` material with their current palette colours and `_BaseSnow = 0` (design §3).
  - Verify with a play-mode test: at 0 cm a boulder's top shows no snow, at 5 cm its upward faces show full cover and its sides do not.
- [x] 2.2 Look at boulders and outcrops at impostor distance after 10 cm of new snow. If the impostors stand out against the white ground, give them a lighter-topped version.
  - Record the result with a screenshot in the PR.
  - Result (auto-coder session): rocks have no impostor (LOD0, then LOD1 until culled; `NaturePrefabTests` asserts two LODs), and LOD1 uses the same SnowLit swatch materials as LOD0 (asserted per LOD), so far rocks collect snow like near ones and no lighter-topped impostor is needed. `RockSnowTests` writes top and side renders at 0 and 5 cm to `Builds/TestResults/`.

## 3. Docs and check

- [x] 3.1 Update `docs/engine.md` ("Snow on the ground"): B now holds steepness, and the bare limit rises with new snow.
- [x] 3.2 Run the edit-mode and play-mode test suites, then check by hand in the editor:
  - a new game looks as before
  - heavy Debug snowfall buries the mountain except near-vertical faces
  - reset brings the bare rock back

## Verification notes (auto-coder session hbmx)

- Edit-mode suite: 690 tests, 688 passed, 0 failed, 2 skipped.
- Play-mode suite: 225 tests, 222 passed, 2 skipped, 1 failed: `SnowLitFixedModeTests.FixedCoverage_BarePatchyFull_WallsClear` ("snow is bright", 0.169 < 0.2). It passes alone and together with the new `RockSnowTests`; it only fails after the scene-loading tests that run before it in the full suite, so it depends on lighting state left by earlier tests, not on this change (fixed mode does not read the rock formula).
- The checks by hand in the editor (new game looks as before, heavy Debug snowfall, reset) need a person; the automated equivalents are `SnowCoverOnMapTests` (unchanged standing cover, ≥ 98% covered below 55° at 10 cm), `SnowDebugControlsTests` (steep probe buried at 10 cm, rock again after reset) and `TerrainSnowShaderTests` (shader matches `SnowCoverage.Rock` at 0/5/10/20 cm).
