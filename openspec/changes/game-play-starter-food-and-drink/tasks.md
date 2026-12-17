# Tasks

Apply after `game-play-food-drink-catalogue-expansion` is archived, so the `research-tree` delta lands on its node table.

## 1. Research data

- [x] 1.1 In `game/Assets/Mogul/Content/Resources/Research/research-tree.json`, add `venue.restaurant.burger-shack`, `venue.bar.village-pub` and `venue.bar.schnapps-huette` to `startSet`; remove the first two from `research.hospitality.village-dining` and the third from `research.hospitality.apres-ski`; set their `unlocksText` to "Schnitzel Paradise, Lounge Bar, Pizzeria and Crêperie" and "Après-ski Bar, Disco, Karaoke Bar and Igloo Bar" (design §2–3). Verify with edit-mode tests: update the spec table and `StartSet_MatchesTheSpec` in `ShippedResearchTreeTests`; the tree validator passes; every buildable venue is in the start set or unlocked by exactly one node (`VenueResearchTests`); the Triple chairlift is still the cheapest non-planned node.

## 2. Availability in a game

- [x] 2.1 Add edit-mode tests for the `research-tree` scenarios: in a new game Gasthof zur Post, Burger Shack, Village Pub and Schnapps Hütte are unlocked and every other venue design is locked; the Bar feature is available in a new game; inventing Village dining unlocks Schnitzel Paradise, Lounge Bar, Pizzeria and Crêperie; inventing Après-ski unlocks Après-ski Bar, Disco, Karaoke Bar and Igloo Bar; an older save fixture with neither node invented loads with the three designs buildable and the Pizzeria locked. Fix any existing test that expects one of the three designs to be locked in a new game.
- [x] 2.2 Check the Food & drink picker in a new game (edit-mode or play-mode UI test, following `VenuePickerTests`): the Burger Shack, Village Pub and Schnapps Hütte cards show no lock and start placement; the Pizzeria card shows "Requires research: Village dining".

## 3. Docs

- [ ] 3.1 Update `docs/game-plan.md` §11 (start set) and the research paragraph of `docs/food-and-drink.md` to the new start set and node unlocks.
