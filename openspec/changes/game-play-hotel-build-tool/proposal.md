# Proposal

> GitHub issue: [#178 Hotels are missing from the build menu: add a hotel build tool](https://github.com/hexmasternl/mogul/issues/178)

## Why

The player can't build a hotel. The 6 hotel designs, their modular layout, their placement rules and their models are accepted specs (`hotel-catalogue`, `hotel-layout`, `hotel-placement`, `hotel-models`), and the research tree already locks them behind **Hotels** and **Luxury hotels** (game plan §8 and §11). But the Accommodation picker offers only apartments, chalets, guesthouses and hostels. `AccommodationFamily` has no hotel, and `GameSession.AddHotel` adds a hotel with no placement check, no price, no layout and no rotation. Nothing draws a built hotel in the world either. Hotels are the resort's large valley accommodation, so without them the overnight capacity stays small.

## What Changes

- **Hotel cards in the accommodation picker**: a **Hotels** group after Hostels with 6 build cards (Small, Medium, Large × Regular, Luxurious). Each card shows a thumbnail, stories, guests, footprint and the price of the smallest layout, as "from Tl …".
- **Research locks on the cards**: the Regular hotels need **Hotels** and the Luxurious hotels need **Luxury hotels** (`research-tree`). A locked card is shown with the lock, the reason and **Open Research** (`research-locks`).
- **Hotel placement with layout controls**: the preview starts as the smallest Straight layout, facing downhill. It moves and rotates like the other accommodation previews. Step bar buttons switch **Straight / Angled** and add or remove sections on the **left** and the **right** wing up to the size's limit, and the bar shows rooms, guests and price live.
- **Validity and overlap**: `hotel-placement` decides valley, map, steepness and evenness. A new rule makes a hotel collide with other buildings, in both directions. Reasons are shown in text and icon. Trees under the footprint are marked and counted.
- **Building a hotel**: Place checks the spot again, charges the price, removes the trees and adds a hotel with design, shape, sections per wing, position and rotation. Cancel leaves no trace.
- **Price from rooms**: a hotel's build cost and running cost grow in proportion to its rooms, starting from the price list entry, which is the smallest layout's cost.
- **Built hotels in the world and in saves**: a presenter draws every built hotel as placed. The hotel save record keeps layout and rotation, and older records load with a derived layout. Move and demolish use the real hotel footprint.

## Capabilities

### New Capabilities

- `hotel-build-tool`: how the player builds a hotel. It covers the hotel cards and their locks, the placement preview with shape and wing controls, validity feedback, the price from rooms, Place and Cancel, touch and keyboard, the built hotel in the world and in saves.

### Modified Capabilities

- `apartment-build-tool`: the accommodation choice gets a fifth group, Hotels, with the 6 hotel designs, 23 cards in all.
- `build-costs`: a hotel's build price scales with its rooms before the clearing is added.
- `hotel-placement`: a hotel's footprint may not overlap another building, and other buildings may not overlap a built hotel.

## Impact

- **Simulation**: `AccommodationDesign` / `AccommodationFamily` / `AccommodationType` (hotel family, or a separate hotel path), `BuiltHotel` and `HotelRegistry` (shape, sections, yaw, footprint), `GameSession.Structures` (`CheckHotel`, `QuoteHotel`, a `BuildHotelCommand`), building occupancy and the move and demolish footprints, running costs per hotel, and the save format (`HotelSnapshot` gets shape, sections and yaw, with a format bump and migration).
- **Presentation**: a `HotelPresenter` that spawns `HotelView` for built hotels. The hotel preview uses `HotelView` with a tint.
- **UI / tools**: `ApartmentDesignPicker` (Hotels group, "from" price, locks), `ApartmentBuildTool` or a `HotelBuildTool` next to it, step bar controls for shape and wings, `BuildThumbnails` for the 6 hotel cards.
- **Tests**: edit mode tests for layout edits, price, validity and overlap, and saves. Play mode tests for the picker, placement with touch and mouse, and the step bar layout at 1280, 1440 and 1920.
- **Out of scope**: hotel art (`game-art-detail-hotels`), choosing add-ons while placing (`accommodation-options` does that in the details panel), changing a built hotel's layout (forbidden by `hotel-layout`), and new balance values beyond the price rule.

## Assumptions & open questions

- **Research** follows the accepted `research-tree` and `research-locks` specs: locked cards are shown, not hidden.
- **Price with wings**: the price list has one build cost and one running cost per design. Assumption: that's the smallest layout's cost, and both grow by rooms ÷ the smallest layout's rooms. Open question: is a proportional rule right, or do sections need their own price entry?
- **Picker order**: Hotels comes after Hostels, so the existing groups keep their order and position. Open question: should Hotels come before Hostels, as the game plan lists them?
- **Layout controls** sit in the placement step bar, not in a separate step, so the player sees each change on the terrain right away.
- **Old saves**: hotels saved without a layout (only profiler or debug hotels could exist) load as Straight. Their sections are derived from their room count and split as evenly as possible (the extra one goes on the right), and they get rotation 0°. A room count no layout can produce is kept as the room count, with the nearest smaller layout drawn.
