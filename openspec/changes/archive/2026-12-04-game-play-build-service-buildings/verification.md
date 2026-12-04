# Verification notes

## Archive-time follow-ups (task 6.2)

### The `build-menu` spec must list Services as the fourth option

`game-player-hud`'s `build-menu` delta says the build row shows three options (Slopes, Lifts, Accommodation), and that spec is not in `openspec/specs/` yet, so this change carries no MODIFIED delta for it (design §8). The Services option is specified in this change's `service-build-tool` spec ("Services in the build row") instead.

- When `game-player-hud` is archived, the archived `build-menu` spec **must** list Services as the fourth option in its "Build categories" requirement, in this order: **Slopes, Lifts, Accommodation, Services**.
- If this change is archived after `game-player-hud`, it brings that requirement to four options (a MODIFIED delta of `build-menu` "Build categories" written at archive time).
- The code already shows four options: `BuildCategory.Services` after `Accommodation`, `BuildMenuController.Order` = Slopes, Lifts, Accommodation, Services, the `build-tile-services` tile in `GameHud.uxml` with the `services` icon. `BuildMenuTests.Options_AreInOrder_AtLeast72Square_With8PxGaps`, `BuildMenuRenderTests` and `HudLayoutTests.OpenBuildRow_FitsTheSafeArea_AtEverySupportedShape_AtTheSmallestAndLargestUiScale` check it.

### The Services category, tool and picker are shared with `assets-ski-school`

`assets-ski-school` (issue #11, its design §6) also adds a Services category, a fourth tile and a Services tool with a picker. `BuildToolRegistry` allows one tool per category, so there is exactly **one** `BuildCategory.Services`, **one** `Tools/Services/ServiceBuildTool` and **one** `UI/Build/Services/ServicePicker` (design §7).

This change landed first, so it created all three. `assets-ski-school` must **not** add a second category, tile, icon, tool or picker, nor register anything new with `BuildToolRegistry`. It adds its Ski garden and Ski school through these seams:

- `Mogul.Tools.Services.IServicePlacementMode`: `Cards` (its `ServiceCard`s, in picker order), `BeginPlacement(ServiceBuildTool tool, string cardKey, VisualElement layer)` and `EndPlacement()`.
- `ServiceBuildTool.AddMode(mode)` (and `RemoveMode`): the mode's cards are shown after the three service building cards the next time the picker opens. Choosing one of them puts the tool in `ServiceToolState.PlaceOther` and calls `BeginPlacement`. While it places, the mode owns its UI in the layer and all pointer and keyboard input, including its own `BuildPointer.Claimed` / `RotateKeysClaimed` and Escape. It hands control back with `tool.ReturnToPicker()` (Back, Escape) or `tool.End()` (Cancel, or after building). The tool then calls `EndPlacement`, which must remove every trace of the placement.
- `Mogul.UI.Build.Services.ServiceCard(key, name, params ServiceCardLine[] lines)` and `ServicePicker.AddCard`. The card button is named `service-card-<key>`, and its lines are labels named `service-card-<line name>`. Keys must be unique in the picker (the three buildings use `maintenance-garage`, `rescue-station` and `medical-centre`).
- The `build-menu` follow-up above then covers both changes. `assets-ski-school`'s build tool spec should describe its cards as part of the one Services picker (`service-build-tool` "Choose one of the service buildings" already allows other service cards).

## Test run and manual play-through (task 6.1)

- Batch mode, 2026-12-04: edit mode 939 passed / 0 failed / 3 skipped; play mode 357 passed / 0 failed / 2 skipped; both exit 0.
- The interactive play-through with mouse, touch and the Device Simulator was **not performed**: the change was applied unattended. It is left for review. The play-mode tests listed under task 6.1 in `tasks.md` cover the same paths with simulated mouse, touchscreen and keyboard devices.
