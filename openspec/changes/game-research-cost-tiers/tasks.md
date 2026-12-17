# Tasks

## 0. Dependency

- [x] 0.1 Check that `game-play-food-drink-catalogue-expansion` is archived, so `openspec/specs/research-tree/spec.md` holds the Regional cuisine and Fine dining nodes that this delta's "Shipped tree content" is written against. If it is not, archive it first. Verify by finding `research.hospitality.fine-dining` in `openspec/specs/research-tree/spec.md` on `development`.

## 1. Sizes in the tree file

- [x] 1.1 Load node sizes (D1): read the top-level `sizes` table and each node's `size` in `ResearchTree`; a Small, Medium or Large node takes its cost from the table (months × points per month at Medium), a Major node from its own `costMonths` or `costPoints`. Expose the size on `ResearchNode`. Verify with EditMode tests for *Small node cost* and *Tuning a size* (`research-tree` "Research cost follows the node size").
- [x] 1.2 Extend the tree check (D2) with: unknown or missing size, a sized node with its own cost, a Major node without one, a lift-type node that is not Major. Verify with EditMode tests for *Missing size detected*, *Sized node with its own cost detected* and *Lift type that is not Major detected* (`research-tree` "The tree is consistent").
- [x] 1.3 Update `research-tree.json` to the sizes in D3: add the `sizes` table, a `size` on every node (planned ones too), and drop `costMonths` from every Small, Medium and Large node. Verify with the shipped-tree check (*Shipped tree passes the check*) and EditMode tests for *Lift types keep their cost* and *Small projects cost less than the first lift*.
- [x] 1.4 Replace the "Triple chairlift is the cheapest node" test with "cheapest Major node", and update the `TripleChairLiftId` doc comment in `ResearchCatalogue`. Verify with an EditMode test for *Triple chairlift is the first research*.
- [ ] 1.5 Check the existing research tests that assume old costs (estimates, invention, upgrade unlocks, first-resort play-through) and update their expected values where they read a node's cost. Verify by running the full EditMode research test suite, plus an EditMode test for *Small project finishes in weeks* (Extra carriers invented at the end of 16 November at Medium).

## 2. Saves

- [ ] 2.1 After loading research state and the "Older saves get research data" pass, invent every available project whose points reach its need, in catalogue order, moving extra points to the unassigned points, without notifications (D4). Verify with EditMode tests for *Hotels past the new cost*, *Switched-off project past its cost* and *Project below its cost* (`research-projects` "Saves with points beyond a lowered cost").

## 3. Docs

- [ ] 3.1 Update `docs/game-plan.md` §11: the costs line (sizes Small 0.5, Medium 1, Large 2 months at Medium; lift types Major with their own cost) and "the Triple chairlift is the cheapest lift node". Verify by reading §11 against `research-tree.json`.
