# Food and drink buildings

> Where visitors eat and drink: the restaurants, bars and dancings the player can build, where each may stand and how many guests it holds.
> Builds on [game-plan.md](game-plan.md) §8 (buildings and services), [accomodations.md](accomodations.md) (services in accommodation) and [slopes.md](slopes.md) (terrain and steepness).
> Specs: [food-and-drink-catalogue](../openspec/changes/assets-restaurants-and-bars/specs/food-and-drink-catalogue/spec.md), [food-and-drink-placement](../openspec/changes/assets-restaurants-and-bars/specs/food-and-drink-placement/spec.md), [food-and-drink-models](../openspec/changes/assets-restaurants-and-bars/specs/food-and-drink-models/spec.md).

## 1. Overview

There are 11 food and drink designs in three kinds: 5 restaurants, 3 bars and 3 dancings. Every design has a fixed size, a fixed look and fixed seat counts; there are no modules and no terrace toggle. Each design has a **placement class**:

- **Valley** designs stand only in the valley, on nearly flat ground, on a stone plinth.
- **Mountain** designs stand anywhere on the map, including steep mountain slopes. They always have an outside terrace in front of the building, and the building and terrace rest level on support poles.

Prices, staff, menus, opening hours and visitor behaviour (lunch, après-ski) come in a later change. The seat counts below are **provisional**: they are stored now, and the economy change sets the final values.

## 2. Designs

Sizes are width × depth in metres, without roof overhangs. The terrace sits in front of the building, centred on it.

| Design | Kind | Placement | Building | Terrace | Indoor places | Terrace places | Look |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Schnitzel paradise | Restaurant | Valley | 20 × 14 m | – | 120 | 0 | Broad two-storey timber chalet on a stone base, a schnitzel sign on the ridge |
| Regular restaurant | Restaurant | Valley | 16 × 12 m | – | 80 | 0 | Plastered one-storey building, timber gable, large windows, porch |
| Alpine hut | Restaurant | Mountain | 12 × 10 m | 12 × 8 m | 40 | 60 | Small log hut with a shingle roof; terrace with benches and parasols |
| Panorama restaurant | Restaurant | Mountain | 20 × 14 m | 20 × 10 m | 120 | 120 | Modern timber and glass, wide glazed front; large terrace with tables and parasols |
| Mountain lodge | Restaurant | Mountain | 28 × 16 m | 28 × 12 m | 200 | 200 | Large stone and timber lodge, two roof levels; big terrace with deck chairs |
| Village pub | Bar | Valley | 10 × 8 m | – | 40 | 0 | Narrow two-storey house with a hanging sign |
| Lounge bar | Bar | Valley | 12 × 10 m | – | 50 | 0 | Low building with a glass front and warm lighting |
| Après-ski bar | Bar | Valley | 14 × 10 m | – | 80 | 0 | Barn-like timber building with string lights |
| Disco | Dancing | Valley | 18 × 14 m | – | 200 | 0 | Dark-clad building with a lit entrance canopy and light strips |
| Nightclub | Dancing | Valley | 24 × 18 m | – | 400 | 0 | Larger dark building with a lit marquee and a queue rail |
| Après-ski dancing | Dancing | Mountain | 16 × 12 m | 24 × 14 m | 150 | 250 | Timber hut with an open bar front, a wide terrace and an outdoor DJ booth |

The Après-ski dancing's terrace is wider than its building. All three bars are valley designs.

## 3. Placement limits

Placement checks the **full footprint**: the building and its terrace together. The ground under it is sampled every metre, and the steepness of each sample is measured over 2 m.

| | Valley designs | Mountain designs |
| --- | --- | --- |
| Where | Whole footprint in the valley region | Anywhere on the map (valley, apron, mountain) |
| Maximum steepness | 5° | 35° |
| Maximum drop (highest to lowest ground under the footprint) | 1.5 m | 15 m |
| Floor | At the highest ground point | At the highest ground point; the terrace deck at the same level |
| Support | Stone plinth along the outline, down into the ground | Vertical poles, braced when long |

A refused placement gives one reason, in this order: **outside the map**, **outside the valley** (valley designs only), **too steep**, **too uneven**.

**Mountain poles.** Poles stand in a grid under the building and under the terrace, with a pole at every corner of each and no more than 4 m between neighbouring poles. Every pole reaches from the floor down into the ground. Where the ground nearly touches the floor, the pole is not shown. A pole with more than 4 m showing is cross-braced to its downhill neighbour. On a long steep slope the downhill poles can be up to about 15 m long; a large design like the Mountain lodge (28 m deep with its terrace) therefore fits on slopes up to about 28°, while the small Alpine hut fits on 35°.

## 4. Open questions

- Whether mountain venues must stand near a lift station or a piste (game plan §8 suggests "huts and restaurants at lift stations"). This is decided in the food and drink build tool change.
- Whether the valley Après-ski bar counts as loud for nearby accommodation ([accomodations.md](accomodations.md) §4). This belongs to a later services change.
