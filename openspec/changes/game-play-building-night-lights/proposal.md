# Proposal

> GitHub issue: [#131 [Game] - Interior lights at night: accommodation and evening venues light up after dark, daytime buildings stay dark](https://github.com/hexmasternl/mogul/issues/131)

## Why

The day/night cycle (`daylight-cycle`) darkens the scene after sunset, but buildings do not react: apartments and hotels look the same as at noon, only dimmer, and some hotel and valley venue windows use the `gold` window swatch so they look lit all day. With lifts closing at 17:30 the evening is when the village matters most, and it should read as a lived-in place: warm light behind the windows of accommodation and evening venues, darkness in buildings that are closed. `docs/engine.md` already plans village lights as emissive rather than real-time lights.

## What Changes

- **Night lights (new):** accommodation (apartments, hotels, chalets, guesthouses, hostels) and food and drink buildings (restaurants, bars, dancings) show warm `gold` light behind their windows once it gets dark, driven by the sun's elevation from `daylight-cycle`.
- **Staggered, lived-in pattern:** each lit building switches on at its own seeded point between sunset (0°) and 5° below the horizon and off again at the same point in the morning. Each window fades over about half a degree of sun elevation. An accommodation building lights at most 70% of its windows in the evening, dropping to 20% between 23:00 and 00:00. The pattern is deterministic per building and window, and never flickers.
- **Venue closing times:** valley restaurants and bars go dark at 23:00, valley dancings at 03:00, and mountain designs (Alpine hut, Panorama restaurant, Mountain lodge, Après-ski dancing) at 19:00, each staggered over 30 game minutes.
- **Daytime buildings stay dark:** lift stations of every type, ski schools, lift-pass offices, lockers and toilets, rentals, sports shops and service buildings keep their unlit glazing at night.
- **Unlit glazing looks like glass:** the gold `window` swatch no longer looks lit in the day; unlit glazing on every building uses the daytime glass look. Previews, build thumbnails and the gallery show buildings unlit.
- **Impostors** glow in proportion to the building's lit share.
- **Cheap:** no real-time lights, no extra draw calls, no per-building work per frame, nothing saved. A debug override (Auto / On / Off) sits next to the building snow override.

## Capabilities

### New Capabilities
- `building-night-lights`: which buildings have night lights, when each building and window switches on and off from the sun elevation and the clock, the accommodation lit share, the venue closing times, the look of lit and unlit glazing and impostors, previews staying dark, determinism, the cost limits, and the debug override.

### Modified Capabilities
None. The model specs (`apartment-models`, `hotel-models`, `lodging-models`, `food-and-drink-models`, `service-building-models`, `ski-school-models`, `retail-models`, `amenity-models`, lift model specs) keep their requirements; the glazing behaviour is owned by `building-night-lights`.

## Assumptions & open questions

- **Assumption:** the closing times (mountain 19:00, valley restaurants and bars 23:00, valley dancings 03:00), the 70% / 20% accommodation shares, the 0° to −5° switch-on band and the half-degree fade are tuning values, chosen to fit the game day (08:00 to 21:00 plus night fast-forward) and lift closing at 17:30.
- **Assumption:** occupancy does not affect the lit share; a fixed seeded pattern is enough for now.
- **Assumption:** buildings have no construction phase, so a placed building lights up at once; placement previews stay dark.
- **Assumption:** unlit glazing uses the glass look everywhere, which changes the daytime look of hotel, valley venue and lift station windows that now use the gold `window` swatch.
- **Open question:** should occupancy (guests in a hotel, visitors in a bar) later drive how many windows are lit?
- **Open question:** should the ice rink and spa from `game-play-leisure-buildings` move onto this system once both changes are in?
- **Open question:** should accommodation light up briefly before dawn, as guests get up?

## Impact

- **Art:** `art/blender/mogul_blender.py` and the building and lift kits: glazing tagged so the shader can find it, and a per-window seed baked into a spare vertex channel; re-export of the accommodation and food and drink models (all levels) and the impostor atlases with a window mask.
- **Shaders:** the shared building material (`MogulPalette.mat`) and the impostor material(s) get a night-light term driven by global values and a per-renderer value; no new real-time lights.
- **Code:** a new presenter under `game/Assets/Mogul/Presentation/Lighting/` that reads `DaylightPresenter.SunAngles` and the interpolated clock each frame and sets the global values; the building views (`ApartmentView`, `HotelView`, `LodgingModelView`, `VenueView`) set their light class and seed once when spawned; previews and the thumbnail baker force lights off; the debug panel gets the override.
- **Saves:** none.
- **Related:** `daylight-cycle`, `game-clock`, `food-and-drink-catalogue` (placement classes), `game-play-lift-opening-hours` (#130, lift closing time), `game-play-leisure-buildings` (own floodlight rule).
