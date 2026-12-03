# Proposal

## Why

Hotels are the most flexible accommodation type in the resort (accommodation doc §2) and the only one that can house hundreds of stay guests in one building. Before a hotel build tool, bookings or star ratings can use them, the game needs hotel models, a modular way to make a hotel wider, the rule for where a hotel may stand, and the data for capacity and optional add-ons.

## What Changes

- Add a catalogue of **6 hotel designs**: 3 sizes × 2 variants (Regular, Luxurious).
  - Small: 4 stories. Medium: 8 stories. Large: 20 stories. The number of stories is fixed by the size and can never be changed.
  - Regular hotels can take four optional add-ons: swimming pool, sauna, bar and restaurant. Luxurious hotels can take those four plus spa, massage salon, nightclub and sushi restaurant. Add-ons do not change how the hotel looks.
  - Regular and Luxurious hotels have the same shape and capacity but a different facade, so they can be told apart from outside.
- Add **two shapes** for every hotel: **Straight** and **Angled**. A hotel is a central entrance block with a wing on each side, closed by an end cap. A Straight hotel runs in one line. An Angled hotel has a sharp 30° bend at the entrance block, so both wings run straight from it at 30° to each other.
- Add **seamless wing sections**: while placing a hotel, the player adds or removes identical vertical sections to the left and right wing independently, up to a maximum per size (Small 4, Medium 6, Large 8 per wing). Each section adds rooms. Once the hotel is built, its layout is fixed.
- Add **capacity from layout**: rooms are counted from the stories and the modules in the layout, at 2 guests per room.
- Add **modular low-to-mid poly models** made in Blender: end caps, a wing section, a straight entrance block and an angled entrance block, each as ground floor, guest floor and roof pieces, per variant, in the project palette and alpine style. Pieces line up with no visible seam at every joint, in both shapes.
- Add **the four snow levels** (None, Light, Moderate, Heavy) on hotel roofs, using the same rules as the apartments.
- Add **valley placement**: a hotel can only stand fully inside the valley, on ground that is fairly flat. Its ground floor sits at the highest terrain point under it, and a stone plinth closes the small gap down to the ground.
- Not included: the hotel build tool UI (menu, preview ghost, section +/− buttons, Confirm/Cancel), prices and running costs of hotels and add-ons, room mix, staff, star rating, bookings, research unlocks, interiors and the effect of add-ons on guests. Later changes use the catalogue, layout and placement check from this one.

## Capabilities

### New Capabilities

- `hotel-catalogue`: the 6 hotel designs as data: size, variant, stories, section limits, and the add-ons each variant allows.
- `hotel-layout`: how a hotel is assembled: shape, entrance block, end caps and wing sections, the 30° bend, the rule that layouts are fixed after building, and the room capacity that follows from the layout.
- `hotel-models`: what hotels look like: the modular pieces, seamless joints, variant facades, LODs, budgets and the four snow levels.
- `hotel-placement`: where a hotel can stand: inside the valley, the flatness check, the ground-floor height and the plinth.

### Modified Capabilities

None. No specs have been accepted yet. Snow on hotel roofs uses the snow-level rules, `Mogul/SnowLit` `FIXED` mode and roof materials from the in-progress `assets-apartment-assets` change without changing its requirements. Its `ApartmentSnowLevel` type is generalised to `BuildingSnowLevel` (design §6).

## Impact

- **Simulation** (`Mogul.Simulation`): new `Accommodation/Hotels/` types (designs, catalogue, add-ons, layout, layout geometry, capacity) and a pure placement solver reading `HeightField` and `MapRegions`. `MapRegions` gains a small `IMapRegions` interface so the solver can be tested on synthetic regions.
- **Presentation** (`Mogul.Presentation`): a hotel assembler that stacks module pieces from a layout and merges them into one mesh per LOD, a hotel view component for snow levels, and the plinth.
- **Content**: Blender sources in `art/blender/buildings/hotels/` (LFS), FBX exports and prefabs in `game/Assets/Mogul/Content/{Models,Prefabs}/Buildings/Hotels/`, and new swatches in `MogulPalette.png`.
- **Depends on** `game-play-scene` (`Mogul/SnowLit`, palette atlas, `SnowAccumulator`) and `assets-apartment-assets` (`BuildingSnow`, `FIXED` snow mode, roof materials). Whichever lands first creates the shared parts in the same form.
- **Docs**: `docs/accomodations.md` gives hotels 15–250 rooms. A Large hotel at full width reaches about 1,300 rooms, and a Small hotel with no sections has 18. The doc gets a hotel-assets entry with the real ranges, and the add-on list (spa and massage salon as separate add-ons, nightclub and sushi restaurant as new ones) is noted there for the later services change.
