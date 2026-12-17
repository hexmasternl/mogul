# Tasks

## 0. Dependency

- [x] 0.1 Check that `game-economy-early-game-balance` (#132) is archived, so `openspec/specs/starter-resort-economy/spec.md` exists and `balance-parameters` has its updated "First balance targets". If it is not, archive it first. Verify by finding both on `development`.

## 1. Halve lift build prices

- [ ] 1.1 Set every lift type's `stationTaler` and `perMetreTaler` in `Content/Resources/Economy/balance.json` to the values in design D1, leaving `runningPerHourTaler` unchanged. Verify with EditMode tests for *T-bar reference line*, *Double reference line*, *Detachable Quad reference line* and *Running costs unchanged* (`balance-parameters` "Lift build prices"), and the existing *Shipped file is clean* balance check.
- [ ] 1.2 Move the growth cap in `Editor/Balance/StarterResortTargets.cs` from a 1,000 m Double to a 1,500 m Detachable Quad (design D3), including the target name shown in the report. Verify with the EditMode test for *Not a cash machine* (`starter-resort-economy`, `Balance` category) and the report's *Target summary* test.

## 2. Tests that depend on lift prices

- [ ] 2.1 Find tests that hard-code today's lift prices (for example `EconomyBalanceTests`, `BuildCostTests`, `FirstResortPlayThroughTests`, lift upgrade, replacement, demolition and build-card tests) and update them to the new values, or make them read the price from the balance file. Verify with the full EditMode suite and the `Balance` category, including *Targets still hold*.

## 3. Docs

- [ ] 3.1 Update `docs/financial.md` §5 (lift price table and the 640 m T-bar, 1,000 m Double and 1,500 m Detachable Quad examples) and §11 (first season on paper, the simulated build cost and the growth cap) to the new prices. Verify by reading both sections against `balance.json` and a fresh starter resort season report.
