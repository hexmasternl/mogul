# Proposal

> GitHub issue: [#159 3D detail: restaurants, bars and après-ski venues](https://github.com/hexmasternl/mogul/issues/159)

## Why

The food and drink venues are where the village comes alive in the evening and the buildings players zoom in on most, yet their models are still at the old low-detail level. The approved look-and-feel standard (`docs/look-and-feel.md` §7.6, §6.1, §8) sets the target: each venue must say at a glance what kind of place it is through its shape, name board, furnished terrace, identifying props and, after dark, its lights. This change is the venue part of the #151 detail pass and builds on the shared kit (#152) and the night look (#156).

## What Changes

- Rebuild all 26 venue models (10 valley restaurants, 10 bars and clubs, 5 mountain and slopeside venues, the legacy Après-ski dancing) with the shared detail kit and detail material: bevels, real openings with recessed glazing, trim, gutters, chimneys, baked AO and weathering in vertex colour, a name board from the shared sign atlas.
- Give every venue its group's look (valley restaurant, bar or pub, night venue, mountain venue, slopeside party venue), a fully furnished terrace where it has one, and at least three identifying props at LOD0.
- Neon colours only on the night venues (Disco, Nightclub, Karaoke Bar), as neon strips and a lit sign or marquee, with a rope barrier at the door.
- Heavy snow per the recipe (roof lip, sill rolls, icicles, banks) while terrace decks, furniture and the DJ booth stay clear.
- Raise the LOD0 budgets to 20,000 (bar) / 32,000 (valley restaurant or dancing) / 45,000 (mountain) / 55,000 (slopeside); LOD1 keeps the building, terrace deck and parasols, furniture goes.
- Venue night parts: busy interior cells behind lit windows, lit name boards, menu stands, terrace string lights and heaters, neon strips, entrance light pools, all following the venue's lit hours, using the machinery from `game-art-detail-night-look`.
- Re-seat the party show (DJ, disco lamps, far glow) on the new Party Alm stage and truss and the Snow Lounge booth, and dress the party terraces.
- A frame-time check with 200 venues, day and night; the review set of look-and-feel §8.10; `docs/food-and-drink.md` updated.
- No gameplay change: footprints, seats, prices, hours, placement and party rules stay as they are.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `food-and-drink-models`: detail-level building parts, group looks and identifying props, neon only on night venues, the new triangle budgets, the detail material and AO, Heavy snow details, the venue night look and a frame-cost requirement.
- `apres-ski-parties`: the party terrace is dressed at the detail level and the party show sits on the new stage, truss and booth.

## Impact

- **Art scripts:** `art/blender/buildings/food-and-drink/` (`venue_kit.py`, `build_valley.py`, `build_mountain.py`, `build_expansion.py`, `build_food_and_drink.py`) move to the shared `art/blender/detail_kit.py` from #152.
- **Models:** all `Venue_<Name>.fbx` in `game/Assets/Mogul/Content/Models/Buildings/FoodAndDrink/` re-exported with the second UV set and the `AO` colour; `VenueImpostors` re-baked.
- **Unity:** `VenuePrefabBuilder` (detail material, LOD switch distance, night parts), `VenuePartyRig` (lamp and DJ positions follow the new models).
- **Docs:** `docs/food-and-drink.md` (look per design, budgets).
- **Depends on:** `game-art-detail-foundation` (#152) and `game-art-detail-night-look` (#156); must be applied after both.

## Assumptions and open questions

- **Footprints don't change.** Valley venues have no separate terrace footprint, so their front terrace, menu stand and props fit inside the existing catalogue footprint (the building body may become shallower; seats and prices stay). Open: should valley venues get a terrace strip added to their footprint instead?
- **Group mapping follows `docs/food-and-drink.md`.** The Schnapps Hütte and the Igloo Bar are valley bars (the issue lists them under mountain and slopeside venues); both keep their designed look.
- **The legacy Après-ski dancing** is converted too and follows the mountain venue rules and budget.
- **Budget categories.** Disco and Nightclub use the valley restaurant budget (32,000), as they share it today; the Karaoke Bar uses the bar budget (20,000). LOD1 stays within 25 % of LOD0 as the venue spec already says.
- **Lit hours** follow `building-night-lights` (mountain 19:00, valley restaurants and bars 23:00, dancings 03:00). The mismatch with the opening hours in `docs/food-and-drink.md` §4 is an existing open question and is not resolved here.
- **Terrace heaters** glow as emissive parts only: no real-time light, no particles.
- Whether venues get their own interior atlas sheet (look-and-feel §10) is decided by #156; this change only picks the cells.
