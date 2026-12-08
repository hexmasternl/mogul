# Proposal

> GitHub issue: [#34 [Game] - Research panel: spend a monthly budget to invent new resources](https://github.com/hexmasternl/mogul/issues/34)

## Why

The core loop in the game plan (§4) is "Earn money ─► Research & build facilities", and MVP item 8 (§15) asks for one research item, such as the T-bar. Today nothing is locked: the build menu offers every catalogue item from the start, and the player can't spend money on research. The calendar (`game-clock`) and the economy (`running-costs`, `build-costs`) that a monthly research budget needs are now in place.

## What Changes

- **Resort menu ▸ Research** opens a new **Research panel**: edge-anchored, collapsible, with touch-sized controls and full keyboard reach.
- **Monthly research budget:** presets None / Low / Medium / High (Tl 0 / 20,000 / 50,000 / 120,000 per month, in one tunable data table). A new game starts at None.
- **Daily instalments:** at each game day change the resort pays the budget ÷ the days in the current month, in whole Taler. The rounding remainder is paid on the last day of the month. The booking is tagged **Research**.
- **Never into debt:** when the balance can't cover the instalment, nothing is paid, no points are earned, research shows as paused, and the player gets a Warning notification once. It resumes by itself on the first day the instalment can be paid.
- **Research points:** Tl 1,000 paid gives 1 RP (linear, rate in the data table). Points flow into the one **active project**. Up to three more projects can be queued.
- **Project cards** show name, branch, what the project unlocks, RP needed and progress, an estimated finish date at the current budget, and prerequisites. Projects with missing prerequisites stay visible, marked locked.
- **Invention:** a finished project unlocks its item. An Info notification with a **Show in build menu** action is raised, and the next queued project becomes active, with the extra points carried over.
- **Locks in the build menu:** an item that isn't invented yet shows a lock and "Requires research: <project>" on its picker card. It can't be chosen, and the card offers an **Open Research** button. The first locked item is the **T-bar** in the tow lift picker. The Button lift stays available.
- **First content:** one project, **T-bar lift** (branch *Lifts*, 60 RP).
- **Notifications** can carry one action button (Show in build menu, Open Research) next to Close, alongside the existing Show me.
- **Saving:** research state is saved. The save format goes up by one version. Older saves load with research at None and nothing invented, and lifts that are already built stay.

Out of scope: the research tree's branches and further content (#35), area unlocks (#36), a finance panel (#46), diminishing returns, research buildings or staff, and the "First research" tutorial step.

## Capabilities

### New Capabilities

- `research-budget`: the monthly research budget, its presets, the daily instalment and its booking, pausing when money runs short, and converting Taler into research points.
- `research-projects`: the research project catalogue, prerequisites, the active project and queue, accrual into the active project, inventing, the set of invented items, and saving research state.
- `research-locks`: how buildable items depend on an invention: locked cards in build pickers, the "Requires research" text, and the T-bar starting locked.
- `research-panel`: the Resort menu Research entry and the Research panel UI (budget control, project cards, queue controls, status, touch and keyboard rules).

### Modified Capabilities

- `player-notifications`: a notification may carry one action button besides Show me, used by the invention notification.
- `tow-lift-build-tool`: the type choice shows a type that is not invented yet as locked and won't start the tool with it.

## Impact

- **Code:** new `Mogul.Simulation.Research` (budget, catalogue, state, daily step) driven from `GameSession` on the game day change. `Ledger.Book` gets an expense category. `Mogul.UI.Hud` gets `ResearchPanel` (uxml/uss/cs) registered in `GameSceneController` through `ResortMenu.AddEntry`. `TowLiftTypePicker` gets locked cards. `NotificationQueue` / `NotificationDrawerController` get an optional action.
- **Saving:** a new research snapshot in `SaveSnapshot`. `SaveFormat.Current` goes to the next free version, with a migration for older saves.
- **Tests:** edit-mode tests for accrual, month boundaries, pausing, queue advance, unlocks and the save round trip. UI tests for the panel, the locked picker card and the notification action.
- **Docs:** `docs/game-plan.md` §11 and `docs/financial.md` §4 get a short description of the research budget.
- **Related:** #35 (research tree) builds its branches and content on the catalogue added here. #46 (finance panel) can list the Research-tagged bookings. Other open changes may also bump the save format, and whichever lands second takes the next free version.

## Assumptions & open questions

- **Assumption:** points are linear in money (Tl 1,000 = 1 RP), with no diminishing returns. The rate and presets are data.
- **Assumption:** research runs on every game day the clock passes, the off-season included, at the same rate.
- **Assumption:** the instalment is booked once per game day at the day change, not hourly.
- **Assumption:** the budget is set with presets only (no free slider) in this change.
- **Assumption:** the T-bar costs 60 RP (Tl 60,000), about five weeks at Medium, which is within reach in the first season (`docs/financial.md` §11).
- **Assumption:** a T-bar already built in an older save stays built and working. Only new T-bars need the invention.
- **Assumption:** until a finance panel exists, the Research panel shows "Spent this month" and "Spent this season".
- **Open question:** should higher budgets give diminishing returns (for example √budget) to stop rush-buying research?
- **Open question:** should off-season research be cheaper or faster (`docs/seasons.md` §7)?
- **Open question:** should the first-lift tutorial's "First research" step (§5 step 7) point at this panel?
