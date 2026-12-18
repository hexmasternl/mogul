# Design

## Context

The research start set and every node's unlocks live in one data file, `Content/Resources/Research/research-tree.json`, loaded by `ResearchCatalogue.Tree`. `ResearchSystem` takes the start set from that file at runtime; it is not written to saves. The Food & drink build tool (`VenueBuildTool`, `VenuePicker`) asks `session.Research.LockingProject(id)` per card, so a design in the start set shows as unlocked with no further code. `FeatureResearch.StartingSet` derives the feature availability (restaurant, bar, dancing) from the same start set, so the Bar feature becomes available in a new game.

Today the start set holds one venue, `venue.restaurant.regular` (Gasthof zur Post). The tree as shipped by `game-play-food-drink-catalogue-expansion`:

- *Village dining*: Schnitzel Paradise, Village Pub, Lounge Bar, Pizzeria, Burger Shack, Crêperie
- *Après-ski* (needs Village dining): Après-ski Bar, Disco, Schnapps Hütte, Karaoke Bar, Igloo Bar

## Goals / Non-Goals

**Goals:** two restaurants and two bars buildable in a new game, the tree check still passing, saves unaffected.

**Non-Goals:** new designs, price or hours changes, visitor behaviour, a mountain venue at the start, research cost changes.

## Decisions

1. **Which designs.** Burger Shack, Village Pub and Schnapps Hütte join Gasthof zur Post. They are the cheapest valley restaurant after the Crêperie and the two cheapest bars that are not seasonal (the Igloo Bar is), all small footprints. The Crêperie was not chosen as the second restaurant because it reads more as a café than a restaurant; either works, and the choice is a data edit.
2. **Move, don't duplicate.** The tree check requires every catalogue item to be in the start set or unlocked by exactly one node. The three ids are removed from their nodes' `unlocks` and added to `startSet`. Both nodes keep at least four unlocks, so neither becomes empty or needs `planned`.
3. **Unlocks text.** `unlocksText` becomes "Schnitzel Paradise, Lounge Bar, Pizzeria and Crêperie" and "Après-ski Bar, Disco, Karaoke Bar and Igloo Bar".
4. **Costs unchanged.** *Village dining* stays 1.5 months and *Après-ski* 2 months; the Triple chairlift stays the cheapest node. Tuning is left to the open question and to `game-economy-early-game-balance`.
5. **Spec base.** The delta modifies "Start set" and "Shipped tree content" as written by the not yet archived `game-play-food-drink-catalogue-expansion` delta. That change must be archived before this one.

## Risks / Trade-offs

- **Save edge case.** On load, a node counts as invented when a save built an item it unlocks. A save that had *Village dining* only through a built Village Pub or Burger Shack (and did not record the node as invented) now loads with *Village dining* not invented. The venues stay built and working; the player can research the node. Saves since research data record invented nodes explicitly, so this affects only very old saves.
- **Economy.** Bars at the start add Food & drink income and running costs early. Running costs are low (Tl 1–2 per hour), so the risk to the starter balance is small.
- **Less to discover.** *Village dining* and *Après-ski* lose one or two designs each; they still unlock four.

## Migration Plan

None: the start set is read from data at load, so existing saves pick up the new start set.

## Open Questions

- Should the Alpine hut join the start set for a daytime mountain lunch? It would empty *Mountain huts*, a prerequisite of *Mountain restaurants*, so that node would need restructuring.
- Should *Village dining* and *Après-ski* get cheaper now that they unlock less?
