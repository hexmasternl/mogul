# Proposal

> GitHub issue: [#141 Research is too slow for small projects: scale research cost with project size](https://github.com/hexmasternl/mogul/issues/141)

## Why

Small research projects take about as long as a new lift type. Lift upgrades, efficiency boosts and a new group of restaurants or bars cost 1.5 to 4 months at the Medium budget, and the rule "the Triple chairlift MUST have the lowest cost of all nodes" (`research-tree`) stops any of them from being cheaper than a new lift. A starter resort that can only pay the Low budget (20 RP a month) waits almost four months for Extra carriers. That is most of a season for a minor unlock, so research feels slow and the "first research" step of the loop (game plan §4, §11) loses its pull. New lift types should keep taking real time, as the issue says.

## What Changes

- **Node sizes.** Every research node gets a size: *Small*, *Medium*, *Large* or *Major*, stored in the tree file.
- **Cost per size.** Small, Medium and Large nodes cost a fixed amount from one table in the tree file: 0.5, 1 and 2 months at the Medium budget (25, 50 and 100 RP). Major nodes keep their own cost.
- **Lift types are Major.** Every node that unlocks a lift type is Major, and the lift-type costs stay as they are (Triple chairlift 60 RP, up to Cable car 12 months).
- **Shipped sizes.** Small: Extra carriers, Stronger drive, Heavy-duty sheaves, Grooming basics, Lift maintenance, Luxury apartments, Village dining, Mountain huts. Medium: Weather covers, Heated seats, Staff training, Winch groomer, Regional cuisine, Mountain restaurants, Hotels, Après-ski, Ski shuttle bus. Large: Fine dining, Après-ski dancing, Luxury hotels. Planned nodes get a size too.
- **Triple chairlift rule.** The Triple chairlift becomes the cheapest **Major** node instead of the cheapest node overall, so it stays the first new lift while small projects can cost less.
- **Tree check.** The consistency check also rejects a node without a size, a Small, Medium or Large node whose cost differs from its size's cost, and a lift-type node that is not Major.
- **Saves.** A loaded project whose saved points already reach its new, lower cost is invented at load; its extra points are held as unassigned points. Loading raises no notifications.
- **Docs.** Game plan §11 describes the sizes and their costs.
- **BREAKING** (balance): most non-lift projects get cheaper; projects in progress in a save can finish at load.

## Capabilities

### New Capabilities
<!-- none -->

### Modified Capabilities
- `research-tree`: node sizes and the size cost table in "One data file defines the tree"; size rules in "The tree is consistent"; the Triple chairlift rule in "Shipped tree content"; the upgrade costs in "Lift upgrade nodes"; a new requirement "Research cost follows the node size".
- `research-projects`: a new requirement "Saves with points beyond a lowered cost".

## Impact

- **Data:** `game/Assets/Mogul/Content/Resources/Research/research-tree.json` (a `sizes` table and a `size` per node; `costMonths` only on Major nodes).
- **Code:** `ResearchTree` loading (cost from the size table), the tree check, `ResearchCatalogue` doc comment for the Triple chairlift, research save loading (invent at load). EditMode tests for the tree check, the shipped costs and the save rule.
- **Docs:** `docs/game-plan.md` §11 (costs line and the Triple chairlift line).
- **Related changes:** `game-play-food-drink-catalogue-expansion` is implemented but not archived; it modifies "Shipped tree content" too. This change's delta is written against that version (with the Regional cuisine and Fine dining nodes), so archive that change first. `game-play-heli-skiing` adds a heli-skiing node that must cost more than Luxury hotels; it should be Major (or Large with an own exception) when it lands. `game-play-leisure-buildings` plans a 1-month ice rink node, which fits Medium.
- **Related issue:** #142 (restaurants and bars from the start) may move some Village dining items into the start set. That is independent: this change only sets costs.

## Assumptions & open questions

- **Assumption:** "small" means upgrades, efficiency boosts and groups of village or mountain buildings; new lift types are Major and keep their cost, as the issue says they are fine.
- **Assumption:** the costs per size (0.5, 1 and 2 months at Medium) are first values, kept in one table in the tree file so the team can tune them after a playtest.
- **Assumption:** the Triple chairlift rule becomes "cheapest Major node", so it stays the first new lift (game plan §15 item 8 keeps working).
- **Assumption:** planned nodes get a size now, so the change that fills each one in keeps its size unless it has a reason to change it.
- **Assumption:** projects that already reach their new cost in a save are invented silently at load, like items already built in a save (`research-tree` "Older saves get research data").
- **Open question:** should the Research panel show the size (for example a "Quick" tag) so players can pick fast wins? Not part of this change.
- **Open question:** should the even split over switched-on projects change, for example a focus project that gets more points? Not part of this change.
