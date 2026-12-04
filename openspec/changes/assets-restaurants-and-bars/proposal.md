# Proposal

> GitHub issue: [#12 [3D] - Models for restaurants, bars and dancings](https://github.com/hexmasternl/mogul/issues/12)

## Why

Food and drink is one of the resort's income sources (game plan §4, §8, §10; financial.md §6), and mountain restaurants with sunny terraces are part of what makes a ski area feel real (financial.md §7, seasons.md §4). Before a build tool, guest lunch behaviour or food prices can use them, the game needs the buildings themselves: models, catalogue data and the rule for where each one may stand. Mountain venues add a new placement case, a level building and terrace on support poles on steep ground, which no existing building covers.

## What Changes

- Add a catalogue of **11 food and drink designs**, each with a stable id, a kind, a footprint (building plus terrace), a placement class and provisional seat counts:
  - **Restaurants (5):** Schnitzel paradise and Regular restaurant (valley), and three mountain restaurants with a large outside terrace: Alpine hut, Panorama restaurant and Mountain lodge.
  - **Bars (3):** Village pub, Lounge bar and Après-ski bar (valley).
  - **Dancings (3):** Disco and Nightclub (valley), and the Après-ski dancing, a mountain venue with a large outside terrace with long tables, benches and an outdoor DJ booth.
- Add **valley placement** for the 7 valley designs: fully inside the valley region, on ground no steeper than 5° with no more than 1.5 m drop under the footprint, floor at the highest point and a stone plinth down to the ground (the hotel rule).
- Add **mountain placement** for the 4 mountain designs: anywhere on the playable map, on ground up to 35° with up to 15 m drop under the footprint, building and terrace level at the highest ground point, on support poles that reach into the ground and are cross-braced when long.
- Add **low-to-mid poly models** made in Blender in the alpine style and the shared palette, one per design, with LOD0, LOD1 and a distant LOD, each told apart from the others at the default camera distance. Terrace furniture (tables, benches, parasols, the DJ booth) is part of the model.
- Add **the four snow levels** (None, Light, Moderate, Heavy) on every roof, using the existing building snow rules. Terrace decks stay clear of snow.
- Not included: the build tool UI (menu, preview, rotate, Confirm/Cancel), prices, running costs, staff, menus, guests eating and drinking, noise effects, research unlocks, interiors, people on terraces (issue #13), and rules that tie mountain venues to lift stations or pistes. This is outside the MVP scope (game plan §15).

## Capabilities

### New Capabilities

- `food-and-drink-catalogue`: the 11 designs as data: kind, stable id, footprint, terrace, placement class and seat counts.
- `food-and-drink-models`: what the venues look like: one model per design, told apart from outside, terraces and their furniture, alpine style, LODs and budgets, the four snow levels and clear terrace decks.
- `food-and-drink-placement`: where a venue can stand and how it sits there: valley placement with a plinth, mountain placement on support poles, the reasons for refusal and determinism.

### Modified Capabilities

None. Snow uses `BuildingSnow`, `BuildingSnowLevel` and the building roof materials without changing the apartment or hotel requirements.

## Impact

- **Simulation** (`Mogul.Simulation`): new `Services/FoodAndDrink/` types (kind, placement class, design, catalogue) and a pure placement solver reading `HeightField` and `IMapRegions`. The pole layout follows the apartment pole approach, extended with bracing.
- **Presentation** (`Mogul.Presentation`): a venue view implementing `IBuildingSnowView`, the plinth and pole builders, prefabs and a prefab set mapping ids to prefabs.
- **Content**: Blender sources in `art/blender/buildings/food-and-drink/` (LFS), FBX exports and prefabs in `game/Assets/Mogul/Content/{Models,Prefabs}/Buildings/FoodAndDrink/`, new palette swatches if needed.
- **Docs**: a food and drink assets section in `docs/game-plan.md` §8 or a linked doc, with the designs and placement rules.
- **Related issues**: people sitting on terraces come from issue #13; the ski school (#11) and rescue/service buildings (#10) are separate asset changes.

## Assumptions & open questions

- "Dancing" is read as a dance venue / disco. The mountain dancing is an après-ski venue.
- The Schnitzel paradise and the Regular restaurant are valley only; the issue names only the three hill restaurants as able to stand on a slope.
- Mountain designs may also be placed in the valley and on the apron.
- Mountain limits (35°, 15 m drop) and valley limits (5°, 1.5 m, as hotels) are proposals to tune in review.
- The names and looks of the mountain restaurants, bars and valley dancings are proposals the team can change.
- The terrace is at the front of the building; the player rotates the venue to face the view. No automatic orientation.
- Seat counts are provisional data for a later economy change, not balanced.
- Terrace decks never show snow (cleared by staff), so the furniture stays readable.
- Open: should mountain venues be limited to near lift stations or pistes (game plan §8)? Left to the build tool change.
- Open: is the valley Après-ski bar "loud" for nearby accommodation (accomodations.md §4)? Left to a later services change.
