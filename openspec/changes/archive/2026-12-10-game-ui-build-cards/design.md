# Design

## Context

See proposal.md for the motivation. Today:

- `UI/Build/TowLift/TowLiftTypePicker.cs`, `UI/Build/Apartment/ApartmentDesignPicker.cs` and `UI/Build/Services/ServicePicker.cs` each build their own `Button` cards in C#, with their own USS classes in `UI/Build/Build.uss` (`tow-picker__card`, `apartment-picker__card`, `service-picker__card`) and their own lock code (`SetLocked`, lock row, Open Research button). The lift picker uses a text glyph as icon.
- The Services picker takes `ServiceCard` / `ServiceCardLine` objects from several sources: service buildings, `RetailIssueText.Card` (which already adds a price line), the ski garden and ski school mode and `ServiceBuildTool.ParkingLotCard`.
- Prices live in `Simulation/Economy/PriceList` (lifts: station price, price per metre; buildings: build cost) and `CostCalculator` (quotes). Placement shows its quote in the `BuildStepBar` through `HudFormat.Taler`.
- Every lift and building already has a prefab built by an editor builder (`Editor/Lifts/*PrefabBuilder`, `Editor/Buildings/*`), and `BuildingImpostorBaker` already renders prefabs into textures from fixed views.
- Pickers and their tests find card parts by element name (`tow-card-<key>`, `apartment-card-…`, `service-card-…`).

## Goals / Non-Goals

**Goals:**
- One card component with one style, used by all three pickers through a small data model, so later pickers (leisure, terrain park, snowmaking, roads) only supply data.
- Thumbnails produced by an editor command, never at runtime.
- Keep the pickers' public API (events, `SetLocked`, `IsLocked`, choosing) so the build tools change little.

**Non-Goals:**
- Changing the open changes that add pickers; they adopt the card when they are applied.
- Night-theme thumbnails or animated previews.
- Changing build tool flows after a card is chosen.

## Decisions

### 1. A `BuildCard` view built from a `BuildCardData` record

`BuildCardData` holds key, name, thumbnail key, up to N fact strings, a `CardPrice` (amount, `IsMinimum`), and optional disabled caption / lock (project name, or the "Needs research" caption for gondolas). `BuildCard` instantiates `BuildCard.uxml` (a `Button` root with header `Label`, picture `VisualElement` with background image, overlay `VisualElement` with fact labels, price row with price `Label` and affordability caption) and exposes `SetAffordable(bool)`, `SetDisabled(string)` and `SetLocked(...)`.

Pickers keep their names and events but build `BuildCardData` instead of labels. `ServiceCard` gets a thumbnail key and a price; `ServiceCardLine`s become facts.

*Alternative:* a custom `VisualElement` subclass registered for UXML. Rejected for now: the project builds pickers in C#, and a plain controller class is easier to test in edit mode.

### 2. Fixed size in USS, scaled by the panel

`.build-card` has `width: 200px; height: 280px` with `overflow: hidden`, header `-unity-text-overflow-position: end; text-overflow: ellipsis; white-space: nowrap`, a 200 × 200 picture, and the price row taking the rest. The panel's scale mode already scales reference pixels. A picker's card row uses `flex-direction: row; flex-wrap: wrap` inside its `ScrollView`.

### 3. Overlay facts and "+N more"

The overlay holds up to three single-line labels. The last line is filled by a `FactLineFitter` that joins items with ", " and measures with `MeasureTextSize`; items that don't fit become "+N more". Lines per category:

| Category | Line 1 | Line 2 | Line 3 |
| --- | --- | --- | --- |
| Lift | riders per carrier | capacity p/h (cable cars "at 2 km") | length range |
| Accommodation | guests | levels · footprint (· region for lodging) | services, "+N more" |
| Services etc. | capacity or offer | footprint | where it may stand / vehicles |

Overlay colour: `dusk` at 85 % alpha with `snow` text in Barlow Medium; `snow` on `dusk` is about 12:1, and at 85 % over pure white the band stays above 4.5:1 (checked in a test by compositing the token colours).

### 4. Card price helper

`BuildCardPrices` (in `Simulation/Economy`) takes the `PriceList`: `Building(designId)` returns the build cost; `Lift(typeId, minLengthM, stations = 2)` returns `CostCalculator.QuoteLine(typeId, minLength, trees: 0, stations)` with `IsMinimum = true`. The minimum length comes from each lift type's catalogue (tow, gondola, cable car). Price text uses `HudFormat.Taler`, with "from " in front for minimums.

Affordability: pickers subscribe to the session's balance change while shown and call `SetAffordable(balance >= price)` on every card. A negative balance makes everything unaffordable, matching `build-costs` "Cannot build without the money".

*Alternative:* show the build cost plus estimated clearing for buildings. Rejected: it depends on the spot, and the retail cards already show the bare build cost.

### 5. Thumbnails rendered by an editor baker

`BuildThumbnailBaker` (Editor, menu `Mogul/Render build thumbnails`) iterates every catalogue a picker offers (tow, gondola, cable car, apartment, lodging, service building, food & drink, retail, ski school/garden, parking lot), instantiates the prefab at LOD0 with snow off in a preview scene, frames its bounds from a fixed 35° elevation, 30° yaw view with a perspective camera, renders 512 × 512 with a sky-gradient background, and writes `Content/UI/Thumbnails/<catalogue-id>.png` (sprite import settings, no mipmaps). For lifts it frames a station with one carrier. It reuses the preview-scene code of `BuildingImpostorBaker` where possible.

At runtime a `BuildThumbnails` registry loads the textures by catalogue id (an addressable-free `Resources` folder or a ScriptableObject list built by the baker; the ScriptableObject list is preferred so the check in §6 can read it). A missing id returns a per-category placeholder texture (`surface-300` background, category icon in `ink-muted`).

*Alternative:* render thumbnails live at runtime with a `RenderTexture` per card. Rejected: costs a camera render per card when the picker opens and complicates touch devices.

### 6. Coverage check

An edit-mode test enumerates every element each picker offers (the same lists the pickers are built from) and asserts the thumbnail registry has an entry, failing with the element id, just as the price list check does.

### 7. States

Locked and disabled cards reuse one style: `build-card--disabled` (opacity on picture and texts) plus a caption row; locked cards add the lock icon and an Open Research button (min 44 × 44) inside the card under the price row, which stops propagation so it doesn't choose the card. Existing per-picker `SetLocked` methods call into the card.

## Risks / Trade-offs

- [Cards are taller than today's, so fewer fit on screen] → wrapping grid with scrolling; 200 × 280 fits four columns at 1280 × 720 inside the picker panel. Revisit size after a playtest.
- [Thumbnails go stale when a model changes] → one menu command re-renders all; the coverage test catches missing ones but not stale ones; note it in the model-change checklist in `docs/engine.md`.
- [Overlap with `game-play-research-panel`, which modifies the same `tow-lift-build-tool` requirement] → whichever change is archived second merges both texts (lock state plus card).
- [Texture memory: about 40 thumbnails at 512 × 512] → compressed sprites, about 10 MB worst case; can be lowered to 256 × 256.
- [Tests look up labels by old names] → keep element names (`tow-card-<key>` etc.) on the card root and give the card parts stable names (`build-card-name`, `build-card-price`, `build-card-fact-<n>`).

## Migration Plan

UI only; no save data changes. Roll back by reverting the commits.

## Open Questions

- Should the build row tiles get pictures later? Does not change this change.
- Exact camera angle and background for thumbnails, to be tuned on the first render.
