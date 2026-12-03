# Proposal

## Why

Stay guests need somewhere to sleep, and the build menu already shows an Accommodation option marked "Coming soon". Apartments are the first accommodation the player can build (accommodation doc §2: apartments come first), so the game needs their models, their capacity and service data, and the rule for how they sit on uneven mountain ground before an accommodation build tool can be made.

## What Changes

- Add a catalogue of **8 apartment designs**: 4 sizes (Small, Medium, Double, Large) × 2 variants (Regular, Luxurious).
  - Small: 1 level, up to 6 guests. Medium: 1 level, larger footprint, up to 8 guests. Double: Medium's footprint, 2 levels, up to 16 guests (two families of 8). Large: 3 levels, larger footprint, up to 18 guests.
  - Luxurious designs have the same footprint and guest count as their Regular counterpart, plus an extra garage level at the base.
  - Regular designs include a sauna, an extra bathroom and breakfast. Luxurious designs include those plus a whirlpool, a private indoor pool and a butler. These services are not visible from outside.
- Add **8 low-to-mid poly models** made in Blender, with LODs and an impostor, in the project's palette and alpine timber style, so every design can be told apart from outside by size, number of levels and garage base.
- Add **four snow levels** for every apartment: none, light, moderate and heavy (packed). Light snow is a dusting on the roof. Moderate snow covers the roofs and ledges. Heavy snow adds thick, rounded roof caps that overhang the eaves, plus snow on balcony rails and window ledges.
- Add **terrain fitting on poles**: apartments can stand in the valley or on the mountain where the ground is flat enough, but it does not have to be perfectly flat. The bottom of the apartment is placed at the highest terrain point under its footprint, and poles reach down to the ground everywhere else. Placement is rejected when the ground is too steep or the poles would be too long.
- Not included: the accommodation build tool (menu, preview, Confirm/Cancel), prices, running costs, star rating, bookings, and interiors. These come in later changes and use the catalogue and placement check from this one.

## Capabilities

### New Capabilities

- `apartment-catalogue`: the 8 apartment designs as data: size, variant, levels, footprint, maximum guests, and the services included.
- `apartment-models`: what each apartment looks like: its models, LODs, palette, how the variants differ from outside, and the four snow levels.
- `apartment-placement`: how an apartment sits on the terrain: the slope check, the floor height set by the highest terrain point, and the poles that level out the ground beneath it.

### Modified Capabilities

None. No specs have been accepted yet. The snow on apartment roofs reuses the `Mogul/SnowLit` shader and formula from the in-progress `game-play-scene` change (`snow-cover`) without changing its requirements.

## Impact

- **Simulation** (`Mogul.Simulation`): new `Accommodation/Apartments/` types (design ids, catalogue, included services) and a pure placement solver that reads the existing `HeightField`. These do not depend on Unity scene objects.
- **Presentation** (`Mogul.Presentation`): an apartment view component that builds the poles and switches the snow level.
- **Content**: Blender sources in `art/blender/buildings/apartments/` (LFS), FBX exports and prefabs in `game/Assets/Mogul/Content/{Models,Prefabs}/Buildings/Apartments/`, and additions to the shared palette atlas `MogulPalette.png`.
- **Depends on** `game-play-scene` for `Mogul/SnowLit`, `MogulSnow.hlsl` and the palette atlas. It must land first, or those parts are created by this change in the same form.
- **Docs**: `docs/accomodations.md` lists an "Apartment building" with 2–6 guests per apartment and services the player turns on or off. These apartments are standalone holiday homes with fixed services for each variant, so the doc gets a matching entry.
