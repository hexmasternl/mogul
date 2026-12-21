# Design

## Context

See proposal.md (Why). Today:

- `HotelCatalogue`, `HotelLayout` (design, shape, left/right sections, `WithSections`), `HotelGeometry.Build(layout)` and `HotelPlacement.Evaluate(field, regions, layout|geometry, position, yaw)` implement `hotel-catalogue`, `hotel-layout` and `hotel-placement`. Placement has no overlap check.
- `HotelView.Configure(kit, layout, addOns)` with `HotelAssembler` draws a hotel from a `HotelKitSet`. Only the profilers and the editor gallery use it. No presenter draws built hotels from the session.
- `BuiltHotel` holds `Id`, `DesignId`, `Rooms` and an entrance `Position`. `HotelSnapshot` saves the same fields. `GameSession.AddHotel` has no check and no price. `GameSession.Move` uses a zero-size footprint for hotels and states "hotels have no build tool or placement rules yet".
- The accommodation tool (`ApartmentBuildTool`, `ApartmentDesignPicker`) works on `AccommodationDesign`. That is an apartment or lodging design behind one face, with one rectangular footprint (`BuildingFootprint`), and it builds through `BuildAccommodationCommand`.
- Occupancy: apartments and lodging expose `BuildingFootprint` lists that the placement checks of the other buildings read.

## Goals / Non-Goals

**Goals:**
- Hotels are built through the same Accommodation entry and picker, with the same move, rotate, validity, tree and Place/Cancel behaviour as the other accommodation.
- A hotel's footprint takes part in occupancy as several rectangles: one per module, so Angled hotels are exact.
- Built hotels are drawn, saved, moved and demolished with their real layout.

**Non-Goals:**
- No new hotel art, LODs or kit changes (`game-art-detail-hotels`).
- No add-on choice during placement.
- No change to visitors' use of hotels beyond the entrance position, which already exists.

## Decisions

### D1. Hotels join `AccommodationDesign` as a third family, placement goes through a hotel branch

Add `AccommodationFamily.Hotel` and `AccommodationType.Hotel`, and let `AccommodationDesign` wrap a `HotelDesign`. The picker, the research lock handling, the card grid and the step bar keep working on one type. The parts that differ (layout state, multi-rectangle footprint, floor and plinth, preview view) sit behind `IsHotel` branches in the tool, or in a small `HotelPlacementSession` helper the tool owns while a hotel is chosen.

*Alternative:* a separate `HotelBuildTool` and a separate picker entry in the build row. Rejected: the issue and `build-menu` keep one Accommodation entry, and duplicating move, rotate, trees, keyboard and touch handling would drift from the apartment tool.

### D2. Layout state lives in the tool, the session builds from a `HotelLayout`

The tool holds the current `HotelLayout`, starting as `new HotelLayout(design, Straight, 0, 0)`. The step bar buttons call `WithSections` and switch the shape. The session gets `CheckHotel(layout, position, yaw)` → `HotelPlacementResult` (with reason, floor height, footprint rectangles and trees), `QuoteHotel(layout, position, yaw)` → `Quote`, and `BuildHotelCommand(layout, position, yaw, quote)` that re-checks, charges, removes trees and calls an extended `AddHotel`. `AddHotel(designId, rooms, position)` stays for the profilers but routes to the new overload with a derived layout.

The position is the entrance block's centre, so rotation and wing changes keep the entrance in place, as `hotel-build-tool` asks. `BuiltHotel.Position` already means the entrance, which the visitors use.

### D3. Footprint as module rectangles

`HotelGeometry` already knows each module's position and direction. Expose `HotelFootprint` (a list of `BuildingFootprint`, one per module, in world space for position and yaw). `HotelRegistry` keeps these lists. Occupancy queries that today read apartment and lodging footprint lists also read the hotel rectangles, and the hotel check reads all the others. The priority of reasons follows `hotel-placement`: map and valley, then space taken, then too steep and too uneven.

*Alternative:* one bounding rectangle per hotel. Rejected: an Angled hotel's bounding box blocks a large empty wedge in front of the bend.

### D4. Price and running cost from rooms

`Quote` for a hotel = round(design build cost × rooms ÷ smallest rooms + trees × price per tree). The smallest rooms = guest floors × 6. The running cost factor is the same ratio, stored per built hotel so a later balance change applies at once. That is the open question in the proposal. Keeping the factor in one function (`HotelPricing.Factor(layout)`) makes a change to a per-section price entry a local edit.

### D5. Preview and world view share `HotelView`

The preview is a `HotelView` configured with the current layout and given the build tint (valid and invalid materials, as the apartment preview does). It is re-configured on each layout change; `HotelAssembler` already builds a layout in one call. A new `HotelPresenter` listens to `HotelBuilt`, the restore and the demolition events and spawns or removes a `HotelView` per built hotel, with floor height and plinth from `HotelPlacement`. `BuildingSnowPresenter` and `NightLightRenderers` already handle hotel views.

### D6. Save format

`HotelSnapshot` gets `Shape`, `LeftSections`, `RightSections` and `YawDegrees`, and the save format version goes up by one. On load, a record from an older format derives its layout as the spec describes: total sections = (rooms ÷ guest floors − 6) ÷ 4, rounded down and clamped to the limit, then split with the extra one on the right. The saved room count is kept as the hotel's rooms.

### D7. Thumbnails and cards

`BuildThumbnails` renders the 6 hotel cards from the smallest Straight layout through the existing thumbnail pipeline. The card's facts use `BuildCardFact` with "from" texts. The services row lists the variant's add-ons as "optional" extras, or shows nothing, following the existing fact fitter.

## Risks / Trade-offs

- [Large hotels are expensive to re-assemble on every + or − press] → `HotelAssembler` already builds the widest Large hotel in the profiler. Re-configure only on layout changes, not on moves, and measure the widest Large in a play mode test.
- [Step bar crowding at 1280 × 720 with Shape, 4 wing buttons, rotate, Place and Cancel] → put the layout controls on a second row of the step bar, and guard it with a layout test at 1280, 1440 and 1920, as the other step bar tests do. Run `mogul-design-critic` on the changed UXML and USS.
- [Very wide hotels rarely fit the 1.5 m evenness rule] → that is intended by `hotel-placement`. The reason text tells the player, and removing sections fixes it.
- [The proportional price makes the widest Large hotel about 11.7 times the design cost] → recorded as an open question. The factor lives in one function.

## Migration Plan

Save format bump with an automatic migration (D6). No other migration. A rollback reverts the change. Saves made with the new format would then lose only the extra hotel fields, because the older loader ignores unknown fields.

## Open Questions

- Whether sections should get their own price list entry instead of the proportional rule (D4). Changing this changes only `HotelPricing` and the `build-costs` scenarios.
- Whether Hotels should come before Hostels in the picker. Changing this changes only the group order.
