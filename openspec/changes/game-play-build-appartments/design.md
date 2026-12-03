# Design

## Context

What exists today (observed in `game/Assets/Mogul`):

- `UI/Build/BuildMenu` is the HUD's build menu: a flat list of entries, one per registered `IBuildTool` (`Id`, `Label`, `Begin(layer)`, `End()`, `Ended`). It hides the Build button while a tool runs and clears the tool layer when it ends. Tools register through `BuildMenu.Current` / `BuildMenu.Ready`. The only tool is `Tools/Lifts/TowLiftBuildTool` (id `lifts`).
- `TowLiftBuildTool` is the pattern to follow: a `MonoBehaviour` in `Mogul.Tools` with a type picker (`UI/Build/TowLift/TowLiftTypePicker` + UXML), the shared `UI/Build/BuildStepBar` (title, figures, valid/invalid state with icon and reason, Back/Confirm/Cancel, `Submit()`), pointer handling that tells taps from drags (`TapSlopPixels`) and claims a drag on its preview through `BuildPointer.Claimed`, terrain hits by `Physics.RaycastAll`, and public methods (`PlaceBase`, `Confirm`, `CancelAction`, `TapScreen`) that the play-mode tests drive directly.
- `Simulation/Accommodation/Apartments`: `ApartmentCatalogue.All` (8 designs), `ApartmentPlacement.Evaluate(HeightField, design, centre, yaw)` returning issue, floor altitude and `PoleSpec[]`, deterministic and pure.
- `Presentation/Buildings`: `ApartmentView` (`Place(field, centre, yaw)`, `BuildPoles`, registers itself in `ApartmentView.All` for snow), `ApartmentPrefabSet.Get(designId)` at `Content/Prefabs/Buildings/Apartments/ApartmentPrefabSet.asset`.
- `Simulation/Session/GameSession`: created by `SimulationRunner.EnsureSession()` with `FromMap(heights, cover)`; holds removed trees, lifts, clock, and raises `TreesCleared`, which `TowLiftPresenter` already turns into tree removal in the world. It does not keep the height field or the tree list itself, and knows nothing about buildings.
- `Editor/Scenes/GameSceneSetup` wires the Game scene's presenters and tools.

The request's "click places" meets the CLAUDE.md rule that placement uses a preview with explicit Confirm on touch; see decision 4.

## Goals / Non-Goals

**Goals:**
- Build any of the 8 apartments through the same seams the tow-lift tool uses, without changing `BuildMenu` or `IBuildTool`.
- Built apartments live in the `GameSession` (simulation), not only as GameObjects, so later systems (guests, saves, economy) can find them.
- The preview and the built apartment come from the same placement result, so what the player sees is what gets built.

**Non-Goals:**
- A category level in the build menu (Slopes / Lifts / Accommodation from the unimplemented `game-player-hud` change). The flat entry list stays; Apartments is one more entry.
- Saving built apartments; there is no save system yet.
- Overlap with lifts, hotels or roads.

## Decisions

### 1. Apartments in the session

`GameSession` keeps the `HeightField` and tree positions it was made from (`FromMap` already receives both) and gains:
- `ApartmentRegistry Apartments` with `BuiltApartment` records (`int Id`, `string DesignId`, `float2 Centre`, `float YawDegrees`, `float FloorAltitude`, `PoleSpec[] Poles`);
- `ApartmentPlacementResult CheckApartment(design, centre, yaw)`: `ApartmentPlacement.Evaluate` plus the overlap and tree checks below, without changing anything;
- `BuildApartmentCommand(designId, centre, yaw)`, executed like `BuildTowLiftCommand`: re-checks, and if valid adds the apartment, adds its trees to the removed set, raises `TreesCleared` and then `ApartmentBuilt`. An invalid placement changes nothing.
*Why:* mirrors the lift path the code already has (plan → command → event → presenter), keeps the build authoritative in the simulation, and lets edit-mode tests cover it without a scene.
*Alternative:* the tool instantiates the prefab itself. Rejected: nothing outside the scene would know the apartment exists, and the overlap rule needs a list of built footprints anyway.

### 2. Overlap and trees in `ApartmentPlacement`

`ApartmentPlacement` gets an overload that also takes the built footprints and the tree positions. Overlap is a separating-axis test on the two rotated rectangles (4 axes) with a 1 cm tolerance so touching edges do not count; it runs only when the slope check passed, which gives the reason order the spec asks for. `PlacementIssue` gains `SpaceTaken`. The result gains `int[] Trees`: indices of trees whose trunk point lies inside the rotated footprint, found by transforming each candidate into the apartment frame. Candidates come from a coarse grid bucket of the tree list built once per session, so a check stays well under a millisecond while the preview follows the mouse.
The existing `Evaluate(field, design, centre, yaw)` stays and behaves as before (no overlap, no trees), so existing tests and the gallery keep working.

### 3. Presenter and preview from the prefab set

`Presentation/Buildings/ApartmentPresenter` listens to `ApartmentBuilt`, instantiates `ApartmentPrefabSet.Get(designId)` under a "Buildings" object, and calls `ApartmentView.Place`'s pole/height path with the stored placement so the view matches the session. `ApartmentView` already registers for snow.
The preview (`ApartmentPreview`, in Presentation) is one instance of the same prefab with its colliders disabled, excluded from `ApartmentView.All` so snow and other systems ignore it, and a material property block for the invalid tint (the `invalid` token colour) and a slight transparency. It is re-placed from each check result; one preview instance is reused per design and destroyed when the tool ends. Tree marks reuse whatever marker the tow-lift preview uses for corridor trees.

### 4. Pointer: mouse follows and clicks, touch taps and confirms

`ApartmentBuildTool` reads `Pointer.current` each frame like the tow tool, and checks the device:
- **Mouse/pen:** while not pressed and not over UI, the cursor's terrain hit moves the preview. A press that is released within `TapSlopPixels` is a click: it places if the spot is valid, otherwise it only moves the preview. A press that moves further is left to the camera.
- **Touch:** a tap moves the preview; a drag that starts within the grab radius (6 m or 44 px, as the tow tool) claims `BuildPointer.Claimed` and moves the preview; any other drag is the camera's. Taps never place.
- **Place button** in the step bar works for every device.
*Why:* gives the requested click-to-place on desktop, and keeps touch to the project rule that placement is a preview with explicit Confirm. Hover only adds convenience on desktop; nothing needs it.
*Alternative:* click only moves, and Place always confirms. Rejected: contradicts the request.

### 5. Re-check only when the preview moved

The tool re-runs `CheckApartment` when the centre moved more than 0.25 m or the yaw changed, not every frame. The first preview stands at the screen-centre terrain hit, facing downhill (yaw from the terrain gradient, rounded to 15° so the Rotate steps land on round angles).

### 6. Picker and step bar

`UI/Build/Apartment/ApartmentDesignPicker` (+ UXML, USS in `Build.uss`) follows `TowLiftTypePicker`: a scrollable grid of 8 cards (Button elements, ≥44 px, focusable) in catalogue order, name "Regular Small" style, guests, levels including the garage, footprint, services; Cancel. Text formatting is static methods with edit-mode tests. Placement reuses `BuildStepBar`: title "Place the apartment", figures line with the design name and "N trees removed", Back, Confirm labelled "Place", Cancel; Rotate left / Rotate right are two extra buttons the tool adds to the step bar's action row. Reason texts map from `PlacementIssue` in one static class (`ApartmentIssueText`), like `TowLineIssueText`.

### 7. Keyboard

Submit → `Place()` when enabled; Q / E → rotate; Escape → Back to the picker during placement, End from the picker. Read in `Update` with `Keyboard.current`, as the tow tool does.

## Risks / Trade-offs

- [Following the mouse re-checks often on large footprints] → Checks only on movement (decision 5); `ApartmentPlacement` already avoids allocations in its loop; a play-mode test asserts a check of the Large design stays under 1 ms.
- [The preview prefab carries snow and LOD components] → Preview disables registration and colliders; covered by a test that `ApartmentView.All` does not grow while the tool runs.
- [Hover-follow plus click could build by accident while panning] → A click must be released within the tap slop; any drag is the camera's.
- [`GameSession` grows a height field and tree index] → Both are references to data the runner already loaded; no copies.

## Migration Plan

Additive. Existing sessions have no apartments; `ApartmentPlacement.Evaluate`'s old overload is unchanged. Rollback is reverting the change's commits; the Apartments menu entry disappears with the tool.
