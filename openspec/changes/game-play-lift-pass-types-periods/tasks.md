# Tasks

Before starting, check that `game-economy-balance-parameters` is on `development` (it is applied; new defaults go into `balance.json`).

## 1. Pass types and periods

- [x] 1.1 Add `PassType.Kind` and the season pass (`pass-season`, default Tl 450 in `balance.json`); size `PassPrices` from `Types.Count`; add `DayPassTypes` and make `PassPlanner` and `world.PassPrices` use the day passes only (design §1). Verify with edit-mode tests: a new game has five passes with Tl 45/120/190/250/450; a ten-day guest still buys 7 + 3 days for Tl 370; restoring a dictionary without `pass-season` gives Tl 450.
- [x] 1.2 Extract `SeasonPhases.Of(date)` from `SeasonDemand`, add `PricePeriod` and `PricePeriods.Of(date)` (design §2). Verify with edit-mode tests: 28 Dec 2026 peak, 12 Jan 2027 low, 15 Mar 2027 standard, 20 Apr 2028 peak (Easter), 25 Apr 2027 low; the existing `SeasonDemand` tests pass unchanged.
- [x] 1.3 Add the period percentages to `PassPrices` (50–200, steps of 5, default 100 and range in `balance.json`) and `EffectivePrice(id, date)` (design §2). Verify with edit-mode tests: Tl 45 at 120 % gives Tl 54; Tl 125 at 85 % gives Tl 106; Tl 900 at 150 % gives Tl 999; the season pass ignores the period; 250 % is stored as 200 % and 117 % as 115 %.

## 2. Sales

- [x] 2.1 Sell 1/3/5/7-day passes at the effective prices of the moment of service (design §3). Verify with edit-mode tests: 10 day visitors on 28 Dec 2026 with peak 120 % book Tl 540; a 7-day guest served on 26 Dec 2026 pays Tl 300; a guest who paid Tl 250 on 17 Dec is not charged again after 20 Dec.
- [x] 2.2 Add `PassSalesCounts` per pass type (today, season; reset at day change and new season) fed by `SellPasses` (design §5). Verify with edit-mode tests: a ten-day guest adds one 7-day and one 3-day sale; the day change zeroes today's counts and keeps the season's; a new season zeroes both.

## 3. Season passes

- [x] 3.1 Add the `SeasonPasses` state and the once-per-season sale in the daily arrivals step, with the price acceptance curve and base number in `balance.json`; book the income as Lift passes without a structure (design §4). Verify with edit-mode tests: base 40, reputation factor 1, Tl 450 vs Tl 45 sells 30 for Tl 13,500; Tl 750 sells none; a resort without parking on opening day sells when the lot is built on 10 Dec; a resort first ready on 2 Jan sells none; no second sale in the same season; a new season sells again.
- [x] 3.2 Place season-pass holders as day visitors before the paying ones, with `IsSeasonHolder`, `PassUntilDay` to 30 April and weekday/weekend visit rates in `balance.json` (design §4). Verify with edit-mode tests: 30 holders on a Saturday at 0.35 bring 11; with a lot for 20, 11 holders and 9 paying day visitors arrive; holders never join a pass line and book nothing; no holders on a closed day.

## 4. Saving

- [x] 4.1 Save the period percentages, season pass price, `SeasonPasses` state, per-type counts and `IsSeasonHolder`; bump `SaveFormat.Current` to the next free version; migrate older saves (design §7). Verify with tests: round trips keep peak 115 %, 30 holders (no second sale) and the counts; a save from before this change loads with 100 % everywhere, Tl 450, no holders, and sells season passes at the next arrivals when the resort is ready; the `[NotSaved]` reflection test passes; same-command runs at normal and fastest speed give the same sales.

## 5. Lift passes panel

- [x] 5.1 Restructure the panel into header, scrollable body and fixed Apply / Cancel footer; add the season pass row with `= N.N day passes`, `Today Tl X` when it differs from the base price, and sold today / season per pass (design §6). Verify with edit-mode UI tests: five rows with the right prices; the season row shows `= 10.0 day passes`; on 28 Dec 2026 with peak 120 % the 1-day row shows `Today Tl 54`; counts show 120 today and 30 this season in the test setup.
- [x] 5.2 Add the Price periods section (date ranges in words, demand preview, − / + by 5 %, percentage) and the "Today: <period>, until <date>" line; Apply commits prices and percentages together, Cancel discards both (design §6). Verify with edit-mode UI tests: four taps on peak + and Apply give 120 %; Cancel restores every value; 12 Jan 2027 shows "Low period, until 31 January"; every button is at least 44 × 44 px; nothing needs hover or right-click; typing in a percentage field does not move the camera.
- [x] 5.3 Check the panel at 1280×720 and 1440×1080 at the largest UI scale: the body scrolls by touch drag and mouse wheel, Apply and Cancel stay visible, and it does not overlap the HUD.
  - Checked by the play-mode test `LiftPassesPanelTests.AtTheLargestScale_TheBodyScrolls_TheFooterStaysVisible_ClearOfTheHud` (1280×720 and 1440×1080 at UI scale 130 %): panel on screen, Apply / Cancel below the scrolling body, no overlap with the HUD bars, wheel scrolling, the last row scrolls into view. It writes `Logs/lift-passes-*.png`; the 1280×720 pictures (top and scrolled) were looked at once during the run (the title bar was squeezed and is now fixed), and a real touch swipe is not simulated (the test checks the ScrollView's touch scroll behaviour instead).

## 6. Docs and balance

- [x] 6.1 Run `EconomyBalanceTests` and `FirstResortPlayThroughTests`; adjust only expected numbers that season-pass holders change and explain them in the PR.
  - Both pass unchanged (6 + 1 tests): with every percentage at 100 % the day-pass targets stay, and the reference numbers are computed from the balance, not from a session run with holders, so no expected number needed adjusting. The change's own edit-mode classes (186 tests incl. saving, balance and speed determinism) and the play-mode `LiftPassesPanelTests` (17) pass.
- [ ] 6.2 Update `docs/financial.md` §7 and §12 (season pass, periods, sales counts, what is still later), `docs/seasons.md` §6 and §9 (pricing by period exists), and `docs/visitors.md` §6 and §7 (season-pass holders as day visitors, no pass line).
