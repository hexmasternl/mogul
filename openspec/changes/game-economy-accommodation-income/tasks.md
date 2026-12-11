## 1. Balance file

- [x] 1.1 Add `visitors.priceReputationWeight` (0.1) and the `accommodation.nightlyValuePerGuest` tables (design D3) to `Content/Resources/Economy/balance.json`
- [x] 1.2 Parse both into the balance catalogue (`Simulation/Economy/Balance/`), including partial overrides like the other sections
  - Note: `NightlyValueTables` holds the tables; partial overrides merge per star through `BalanceFile.Merge`.
- [x] 1.3 Extend the balance checker: every type present, stars within 1–5, positive values that rise with the stars, weight from 0 to 1; EditMode tests for each rejection
  - Note: tests written in `BalanceValidatorTests` (incl. a partial override test), run in final session pass.

## 2. Nightly values from the balance file

- [x] 2.1 Replace the `NightlyValue` constants and the ÷ 2 / ÷ 4 / ÷ 8 rule with a lookup by accommodation type, chalet size and stars over the balance catalogue (out-of-range stars clamp to the nearest star in the table)
- [x] 2.2 Pass the lodging size from `GameSession.NightlyValueOf` so chalets use their size's table; hotels and apartments use their own table for both variants
  - Note: `GameSession.NightlyValueOf` reads the session's own `Balance`, so a balance handed to a new game reaches its values.
- [x] 2.3 EditMode tests: bare Small chalet Tl 40, built-out Small chalet Tl 80, 5-star Large chalet Tl 200, 3-star hostel Tl 60, 1 → 2-star hostel Tl 35 → Tl 45, a value edited in the file reaches a new game
  - Note: tests written in `LodgingNightlyValueTests` (rewritten for the new tables), run in final session pass. The 5-star Large chalet is checked on the table lookup; the built-out Small chalet in a session.
- [x] 2.4 Update existing tests that hard-code the old values (Tl 50 chalet, Tl 47.50 guesthouse, Tl 68.75, ÷ 8 chalet and similar)
  - Note: updated `StarRatingTests` (apartment/hotel table values) and `LodgingDetailsContentTests` (Medium chalet Tl 55); tests run in final session pass.

## 3. Accept rule

- [x] 3.1 Add the price reputation multiplier to `PriceRules.WillingToPay` / `Accepts` (design D2) with the weight from the balance catalogue, and use it at the stay-guest price check in the generator (first-week guarantee included)
  - Note: the generator passes `Money.PriceReputationWeight` (the session's visitor money); the 5-argument `PriceRules` overloads use the shipped weight.
- [x] 3.2 EditMode tests: "Price far above value", "Fair price", "New resort still finds guests" (100 seeded groups at reputation 20, at least 40 accept), "A famous resort can ask more", and weight 1 reproduces the old rule
  - Note: tests written in `PriceReputationMultiplierTests`, run in final session pass. "Famous resort" uses Tl 79 on a Tl 75 value (5% above).

## 4. Details panel

- [x] 4.1 Label the price row "Nightly price per guest" and add a "Full house per night" row (price × beds) that updates with the price and the options; no hover-only content, 44 × 44 px targets kept
- [x] 4.2 Test: a Small chalet (6 beds) at Tl 40 shows Tl 240 for a full night
  - Note: test `SmallChaletAt40_ShowsTl240ForAFullNight_PerGuestLabelled` in `LodgingDetailsContentTests`, run in final session pass.

## 5. Balance targets

- [x] 5.1 EditMode test "Accommodation price targets": chalet anchors within their ranges, type order by top value, values rising with the stars
- [x] 5.2 EditMode test "New resorts can let their beds": the accepting share of the tolerance range at the start reputation (≥ 45%) and at reputation 50 (≥ 55%)
- [x] 5.3 Log per lodging design the full-house night income at its lowest and highest star next to its daily running cost (no assertion), as input for the running-cost open question
  - Note: all three live in `AccommodationBalanceTargetTests` (one file, one commit); tests written, run in final session pass. The log covers the lodging designs (chalets, guesthouses, hostels); hotels and apartments have a variable room count.

## 6. Docs

- [x] 6.1 Update `docs/accomodations.md` §6 (value table per guest, chalets by size) and `docs/financial.md` §7 (price reputation multiplier)

## 7. Verification

- [x] 7.1 Play a new game: build a lift, a slope and a Small chalet and a Small guesthouse, open, and check that stay guests accept the default prices in the first week and accommodation income shows in the finance panel
  - Note: replaced by the automated EditMode test `AccommodationIncomeWeekTests` (unattended run, no manual play-through): the rich test world (T-bar, two slopes) builds a Small chalet and a Small guesthouse and a parking lot, opens, and runs the stay-guest arrivals of a first week at the start reputation; it asserts default prices (Tl 40 / Tl 35), at least one booked group at those prices, and accommodation income in the finance records. Tests written, run in final session pass.
