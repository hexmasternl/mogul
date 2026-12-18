# Design

## Context

See proposal.md for the motivation. Current state on `development`:

- `research-tree.json` holds `version`, `startSet` and `nodes`. Each node has `costMonths`; the Triple chairlift also has `costPoints: 60`. `ResearchTree` loads the cost as `costPoints ?? costMonths × pointsPerMonth`, where points per month is the Medium budget (Tl 50,000) ÷ `talerPerPoint` (1,000) = 50.
- The tree check (`research-tree` "The tree is consistent") runs on the shipped file in an EditMode test. "Shipped tree content" requires the Triple chairlift to be the cheapest node that is not planned.
- Each project keeps its points (`research-projects` "Progress is kept per project"); only switched-on projects are invented, at a day change.
- The spec table marks `research.infrastructure.shuttle-bus` as planned, but the shipped file has it unplanned and unlocking the bus stop and shuttle line (`shuttle-bus` capability). The delta's table follows the shipped file (not planned).
- `game-play-food-drink-catalogue-expansion` is fully implemented (Regional cuisine and Fine dining are in the shipped file) but not archived.

## Goals / Non-Goals

**Goals:**
- Small projects finish in weeks at Medium, lift types keep their pace.
- Costs follow a rule a designer can read in the data file, checked by a test.

**Non-Goals:**
- Changing the budget presets, the Tl-per-point rate or the even split.
- Showing the size in the Research panel.
- Changing which items are in the start set (#142).

## Decisions

### D1: Size on the node, cost table in the tree file
Add a top-level `sizes` object to `research-tree.json`: `{ "small": 0.5, "medium": 1, "large": 2 }` in months at the Medium budget, and a `size` field on every node (`small`, `medium`, `large`, `major`). A Small, Medium or Large node takes its cost from the table and MUST NOT carry `costMonths` or `costPoints`; a Major node carries its own `costMonths` (or `costPoints`, as the Triple chairlift does today).

*Why:* tuning a whole size is one edit, and the check can tell at once which nodes break the rule. Keeping the table in the tree file (not `balance.json`) keeps the tree self-contained, as game plan §11 says. *Alternative:* keep free `costMonths` per node and only check ranges; rejected because it keeps the drift that caused this issue.

### D2: Lift types are Major
A node that unlocks any lift type of a lift catalogue MUST be Major. Upgrade nodes (`upgrade.lift.*`, `upgrade.groomer.*`) and effect nodes are not lift types and take a cost size. The Triple chairlift rule is reworded to "the cheapest Major node that is not planned".

### D3: Shipped sizes

| Size | Nodes | Cost (Medium) |
| --- | --- | --- |
| Small | extra-carriers, stronger-drive, heavy-duty-sheaves, grooming-basics, lift-maintenance, luxury-apartments, village-dining, mountain-huts | 0.5 month, 25 RP |
| Medium | weather-covers, heated-seats, staff-training, winch-groomer, regional-cuisine, mountain-restaurants, hotels, apres-ski, shuttle-bus | 1 month, 50 RP |
| Large | fine-dining, apres-ski-dancing, luxury-hotels | 2 months, 100 RP |
| Major | triple-chair (60 RP), quad-chair (3), detachable-quad (4), detachable-six (6), detachable-eight (8), gondola (8), cable-car (12) | unchanged |
| Planned | snowmaking Large, terrain-park Medium, night-lighting Medium, spa Large, roads Medium, village-connection Major (8), ticket-gates Small | as size |

At Low (20 RP a month) a Small node takes about 5½ weeks, a Medium one 2½ months; at High (120 RP a month) a Small node takes about a week.

### D4: Saves past the new cost are invented at load
After loading research state and applying "Older saves get research data", every project that is not planned, has all prerequisites invented, and holds at least its cost in points is invented, in catalogue order (so a node made available by an earlier one in the same pass is checked too). Its points above the cost are added to the unassigned points, and it stops being switched on. No notifications are raised, matching "New research is announced" (loading raises none). A switched-on project below its cost keeps its points and continues as before.

*Alternative:* invent such projects at the next day change; rejected because a switched-off project would never finish and the panel would show more than 100 %.

## Risks / Trade-offs

- [Research becomes too fast with High budget] → Small nodes are few and only unlock upgrades or building groups; lift types, which gate the progression, are unchanged. The size table is one edit to tune.
- [Conflict with the food-drink change on "Shipped tree content"] → archive `game-play-food-drink-catalogue-expansion` first; this delta is written against its version.
- [Heli-skiing node needs a cost above Luxury hotels] → when it lands it is Major (its own cost), which keeps that rule.
