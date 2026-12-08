# Design

## Context

See proposal.md (Why). What is on `development` today:

- **Money:** `Mogul.Simulation.Economy.Ledger` is the only code that changes the balance. `Charge` refuses builds that can't be paid for, and `Book` books an expense that may overdraw (running costs, hourly). Bookings carry no category.
- **Time:** `GameCalendar` and the fixed-step clock drive the simulation. The day change (21:00 to 08:00 next day, fast-forwarded at night) is where daily work such as visitor generation hangs. The `game-clock` spec gives the Gregorian month lengths.
- **Resort menu:** `ResortMenuController.AddEntry(new ResortMenuEntry(id, label, iconClass, action))`, wired in `GameSceneController` for Settings, Lift passes, Resort value and Save. `ResortValuePanel` and `LiftPassesPanel` (uxml/uss/cs) are the pattern for an edge-anchored, scrolling Resort panel.
- **Build:** `BuildMenuController` with `BuildCategory` and `BuildToolRegistry`. The tow lift tool's `TowLiftTypePicker` lists every `TowLiftCatalogue` type as a card, with no notion of a lock.
- **Notifications:** `NotificationQueue` and `NotificationDrawerController`, with severities and an optional world location (Show me).
- **Saving:** `SaveSnapshot` plus `SaveFormat.Current = 12`, and a reflection test that fails on running state that is neither saved nor marked `[NotSaved]`.

## Goals / Non-Goals

**Goals:**
- One deterministic research system in `Mogul.Simulation`, stepped by simulated time only, independent of frame rate and game speed.
- A generic lock mechanism every catalogue can use, so #35 only adds data and wires its pickers.
- All money moves through `Ledger`. Research never overdraws.

**Non-Goals:** the tree's branch layout and content beyond the T-bar (#35), a finance panel (#46), research upgrades that change existing assets' numbers (the data shape allows them, nothing uses them yet).

## Decisions

### 1. A `ResearchSystem` in `Mogul.Simulation.Research`

It holds the budget preset, the per-project points (`double`), unassigned points, the active id, the queue (max 3), the invented set, the `PausedForMoney` flag and the month and season totals. Player commands go through `GameSession` (`SetResearchBudget`, `StartResearch`, `QueueResearch`, `RemoveQueued`, `MoveQueued`, `StopResearch`), like `Rename` and `SetOpenToPublic`, so they work while time is paused. Events (`ResearchChanged`, `Invented`) feed the UI.

*Alternative:* keep research state in the UI panel. Rejected: it must be saved, stepped deterministically and queried by build commands.

### 2. Paid at the day change, with whole-Taler instalments

`OnDayEnded(date)` runs once per game day change, in the same place as the other daily work, before the next day's 06:00 visitor generation. Instalment = `floor(budget / daysInMonth)`, plus `budget − daysInMonth × floor(...)` on the last day. If `Ledger.BalanceTaler < instalment`, nothing is booked, `PausedForMoney` is set, and the Warning is raised only on the transition from not paused to paused. Otherwise `Ledger.Book(instalment, ExpenseCategory.Research)` runs, and `instalment / TalerPerPoint` points are added.

Points are stored as `double`. Points come from integer Taler divided by a constant, so the sums are exact enough. Tests compare with a 1e-9 tolerance, and invention compares `points >= need − 1e-9`.

*Alternative:* book hourly like running costs. Rejected: the issue asks for daily instalments, and a daily step keeps the month-boundary rule simple.

*Alternative:* allow overdraw like running costs. Rejected: the issue says research never puts the resort into debt.

### 3. Expense category on `Ledger.Book`

`Book(long taler, ExpenseCategory category = ExpenseCategory.Other)`, with existing callers unchanged. The ledger raises a `Booked(category, amount)` event. In this change only the research totals use it. #46 can build its finance report on the same event. If #46 lands first with its own categories, this change uses those instead.

### 4. Catalogue as data, locks as a lookup

`ResearchCatalogue` is a static data table (like `TowLiftCatalogue` and `DefaultPrices`). Each `ResearchProject` has an `Id`, `Name`, `Branch`, `Points`, `Prerequisites` and `Unlocks` (a list of item ids such as the T-bar's stable catalogue id). `ResearchSystem.IsUnlocked(itemId)` is true when no project lists the item, or when a project that lists it is invented. `GameSession` build commands check it next to the affordability check, so a locked item can't be built through any path. The preset table (`ResearchBudgetPresets`) and `TalerPerPoint = 1000` sit in the same file for balancing.

### 5. Locked cards in the pickers

`TowLiftTypePicker` gets a `SetLocked(type, projectName)` state: a lock glyph, the text "Requires research: …", an Open Research button, and a body click that does nothing. The picker subscribes to `Invented` while open, so a card unlocks in place. The Open Research button closes the tool (Cancel path) and calls the same open action as the Resort menu entry.

### 6. Estimated finish date

The finish date is computed by stepping forward day by day from today with the current budget: the instalment for that month, added to the remaining need of the active project and then of each queued project. It stops at the day the cumulative points reach the target, or after 3 years ("No estimate" beyond that). It assumes the money is there and is recomputed whenever the panel refreshes.

### 7. Notification action

`Notification` gets an optional `(string Label, Action Run)`. The drawer shows the button when it is set, beside Show me and Close. The invention notification uses "Show in build menu", which opens the build row (`BuildMenuController.Open`). The lack-of-money Warning uses "Open Research".

### 8. Research panel

`ResearchPanel` (uxml/uss/cs) in `Mogul.UI.Hud`, modelled on `ResortValuePanel`: right-edge anchored, scrolls, Close button, tap-outside and Escape close it. The menu entry goes after Resort value and before Save. The budget is a row of four toggle buttons with a selected class and a check glyph, so the selection doesn't depend on colour alone. Cards are built from the catalogue each refresh, which is cheap (few projects). The refresh runs on `ResearchChanged`.

### 9. Saving and migration

A `ResearchSnapshot` is added to `SaveSnapshot`. `SaveFormat.Current` goes to the next free version. Loading an older version gives `ResearchSnapshot.Empty` (budget None, nothing invented). Built T-bars are not checked against the lock on load: the lock applies to new builds only (proposal assumption).

## Risks / Trade-offs

- [Other changes bump the save format at the same time] → Take the next free version when applying, and keep the migration keyed on "version < research version".
- [`Ledger.Book` signature change collides with #46] → A default category argument keeps every call site compiling. Whichever change lands second adapts.
- [Locking the T-bar changes existing tests and scenarios that build a T-bar in a fresh game] → Add a test helper that marks a project invented (`GameSession.DebugInvent` in test assemblies) and use it in those tests.
- [A linear rate makes High four times faster than Medium, minus the money] → The presets and rate are data. Diminishing returns stay an open question.

## Migration Plan

The save format goes up by one version. Older saves load with empty research state. No rollback is needed beyond the usual: older builds can't read newer saves, which `save-game` already reports.

## Open Questions

- Diminishing returns for high budgets (balancing only: changes the rate formula in the data table, not the structure).
- Off-season research rate (balancing only).
- Whether the first-lift tutorial's "First research" step points at this panel (tutorial work, later).
