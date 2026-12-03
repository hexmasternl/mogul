# Proposal

> GitHub issue: [#2 Build apartments from the build menu](https://github.com/hexmasternl/mogul/issues/2)

## Why

All 8 apartment designs exist as catalogue entries, prefabs and a placement check (`apartment-catalogue`, `apartment-models`, `apartment-placement`), but the player cannot build one: the build menu offers only Lifts. Apartments are the first accommodation the player can add, and the MVP needs a village that grows, so they are the next thing to put in the build menu.

## What Changes

- The build menu gets an **Apartments** entry, next to Lifts.
- Choosing it shows a picker with all 8 apartment designs (Small, Medium, Double, Large × Regular, Luxurious), each with its name, guests, levels, footprint and included services, and a Cancel button.
- Choosing a design starts placement: a preview of the apartment, standing on its poles, follows the pointer over the terrain. With a mouse the preview follows the cursor and a click places the apartment. With touch, a tap or a drag on the preview moves it, and the step bar's **Place** button places it. The step bar also has Rotate and Cancel buttons.
- The preview shows at all times whether the spot is valid and, if not, why ("too steep", "too uneven", "outside the map", "space taken"), by colour, icon and text. An invalid spot cannot be placed.
- Placing builds the apartment at once: it is added to the game session, appears in the world on its poles, the trees under its footprint are removed, and the tool ends.
- Apartments may not overlap each other: a new placement whose footprint intersects a built apartment is invalid.

Assumptions recorded here (the request left them open):
- "When clicked, the apartment is placed" applies to the mouse. Touch has no hover, so a tap only moves the preview and the Place button places, which keeps to the touch-ready rule that placement is never committed by pointer position alone on touch.
- One apartment per tool run, like the lift tool: after placing, the tool ends and the Build button returns.
- Building costs nothing yet: there is no economy in the game. Prices come with the economy change.

## Capabilities

### New Capabilities

- `apartment-build-tool`: the Apartments entry in the build menu, the design picker, moving and rotating the preview with mouse, touch and keyboard, validity feedback, placing and cancelling.

### Modified Capabilities

- `apartment-placement`: adds the rule that an apartment may not overlap a built apartment ("space taken") and that trees under a placed apartment are removed.

## Impact

- `Mogul.Simulation`: `GameSession` gains a list of built apartments, a build command and an `ApartmentBuilt` event; `ApartmentPlacement` gains an overlap check and the trees under the footprint.
- `Mogul.Presentation`: a presenter that spawns an `ApartmentView` from `ApartmentPrefabSet` for each built apartment; a translucent preview built from the same prefab.
- `Mogul.Tools`: new `ApartmentBuildTool` (`IBuildTool`, id `apartments`), registered with the HUD's `BuildMenu` like `TowLiftBuildTool`.
- `Mogul.UI`: new apartment picker (UXML/USS) beside the tow-lift picker; `BuildStepBar` is reused.
- Editor: `GameSceneSetup` adds the presenter and the tool to the Game scene.
- Out of scope: costs and upkeep, guests moving in, overlap with lifts, hotels and roads, moving or demolishing a placed apartment, placing several in one run.
