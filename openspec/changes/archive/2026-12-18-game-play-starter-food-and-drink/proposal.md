# Proposal

> GitHub issue: [#142 Start set: two small restaurants and two small bars buildable from the start](https://github.com/hexmasternl/mogul/issues/142)

## Why

A new game lets the player build one food and drink venue, Gasthof zur Post, and no bar, while visitors already rate the resort on food and drink ("Not enough places to eat."). Every other venue sits behind *Village dining* or *Après-ski*, and research starts at budget None, so the player can't answer those complaints for months. Food is part of the core loop from the start (game plan §4), so a few small venues belong in the start set.

## What Changes

- **Start set.** The research start set gains the **Burger Shack** (restaurant), the **Village Pub** (bar) and the **Schnapps Hütte** (bar). With Gasthof zur Post, a new game offers two restaurants and two bars without research.
- **Village dining** no longer unlocks the Burger Shack and the Village Pub. It still unlocks Schnitzel Paradise, Lounge Bar, Pizzeria and Crêperie & Café.
- **Après-ski** no longer unlocks the Schnapps Hütte. It still unlocks the Après-ski Bar, Disco, Karaoke Bar and Igloo Bar.
- The nodes' "unlocks" texts in the Research panel, `docs/game-plan.md` §11 and `docs/food-and-drink.md` follow.
- Saves: the start set is not saved, so the three designs become buildable in existing saves too. Built venues keep working.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `research-tree`: "Start set" lists the four food and drink designs; "Shipped tree content" drops the three designs from *Village dining* and *Après-ski*.

## Impact

- **Data:** `game/Assets/Mogul/Content/Resources/Research/research-tree.json` (start set, two nodes' unlocks and unlocks text).
- **Tests:** `ShippedResearchTreeTests` (spec table and start set), `VenueResearchTests`; any test that expects the Village Pub, Burger Shack or Schnapps Hütte to be locked in a new game.
- **Docs:** `docs/game-plan.md` §11 (start set), `docs/food-and-drink.md` (research paragraph).
- **Dependencies:** builds on the `research-tree` delta of `game-play-food-drink-catalogue-expansion` (#135), which is implemented and merged but not yet archived. Archive that change first, so this delta applies on top of its node table.
- **Related:** `game-economy-early-game-balance` (#132) measures the starter resort's money; extra early venues add Food & drink income and small running costs to what it may measure.

## Assumptions & open questions

- **Assumption:** "smaller restaurants and bars" means the cheapest, smallest valley designs: Burger Shack (12 × 10 m, 60 seats, Tl 150,000) next to Gasthof zur Post, and the Village Pub (12 × 10 m, 40 seats, Tl 120,000) and the Schnapps Hütte (6 × 5 m, 20 seats, Tl 60,000) as bars.
- **Assumption:** the issue is about availability, not a broken build tool. The Food & drink build tool is on `development`; the player could build only Gasthof zur Post.
- **Assumption:** the designs move out of their nodes instead of being in the start set as well, because the tree check requires every item to be in the start set or in exactly one node.
- **Open question:** valley venues open only from 16:30, so the start set still has no daytime lunch on the mountain. Should the Alpine hut join the start set? That would empty *Mountain huts*, which *Mountain restaurants* needs, so it is left out here.
- **Open question:** *Village dining* and *Après-ski* now unlock fewer designs. Keep their costs (1.5 and 2 months) or lower them?
