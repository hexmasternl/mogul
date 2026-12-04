# Tasks

## 1. Documentation of the model

- [x] 1.1 Write `docs/resort-value.md`. It covers the factors and their curves, the segments and their shares, the weights and expectations, the asymmetric adjustment and the essential cap, the value bands and stars, the reasons, the reputation update, labels and trend, and the contracts (reputation factor, arrival weights, early leave), with the numbers from design.md §2–§6. Add at least two worked examples: a one-tow-lift starter resort, and a mid-size resort without green pistes. Verify the examples by hand against the formulas.
- [x] 1.2 Link the new doc from `docs/game-plan.md` §9, `docs/visitors.md` §6 and §8, `docs/simulator.md` §11 and `docs/financial.md` §7, and add a row for it in `docs/engine.md`'s system table. Verify every link resolves.

## 2. Tuning and segments

- [x] 2.1 Add `ResortFactor`, `ResortValueTuning` (code defaults from design.md) and `SegmentTable` (21 segments, trait multipliers, expectations) in `Mogul.Simulation.Economy.ResortValue`. Verify with edit-mode tests that the shares sum to 1, the freerider share is 5 %, and the advanced and expert shares shrink by 3 % and 2 %.
- [x] 2.2 Add `ResortValueSettingsAsset` under `Content/Settings/` that maps onto `ResortValueTuning` at start-up. Verify with an edit-mode test that the default asset equals the code defaults.

## 3. Factor scores

- [ ] 3.1 Add the `IResortFactorProvider` contract with availability, and the piecewise-linear curve helper. Verify with edit-mode tests of the curve end points, the interpolation and the clamping to 0–100.
- [ ] 3.2 Implement Lift service: capacity ratio against peak demand D and comfort by lift type, reading `LiftRegistry`. Verify with tests: no lifts gives 0, adding capacity raises the score, and detachable lifts beat drag lifts at equal capacity.
- [ ] 3.3 Implement Accommodation: bed ratio and budget match from apartments and hotels. Verify with tests for no beds, enough beds, and a budget mismatch.
- [ ] 3.4 Implement Terrain, Piste quality (standard and freerider tables), Snow conditions, Food & drink, Services and Value for money against provider interfaces with test doubles. Verify each formula with tests, including the freerider table and the mogul effective-colour rule.
- [ ] 3.5 Implement the peak demand estimate D. Verify with tests: the estimate is used when there is no history, and the observed 7-day peak is used when it is higher.

## 4. Segment appeal, resort value and reasons

- [ ] 4.1 Implement `SegmentAppealCalculator`: renormalised weights over the available factors, the asymmetric adjustment, the rescaling to A_max and the essential cap. Verify with tests: a shortfall costs more than an equal surplus, an all-100 resort gives 100, no lifts with excellent extras stays below 20, and unavailable factors are excluded rather than counted as 0.
- [ ] 4.2 Implement the resort value, bands, stars and reasons with deterministic tie-breaking. Verify with tests: 72 maps to the documented band, a resort with only red and black pistes reports a beginner terrain reason, and black-only terrain rates experts at least as high as beginners.
- [ ] 4.3 Add `ResortValueService` on `GameSession`, with the debounced resort-changed recalculation and `IResortValueView` with its `Changed` event. Verify with a test that confirming a lift updates the value within one simulation step, and that repeated computation of the same state is identical.

## 5. Reputation

- [ ] 5.1 Implement `Reputation`: start at 20, labels, the nightly update with asymmetric rates and the visitor-rating blend, the 7-night ring and trend. Verify with tests: 20 → 70 rises every night without overshooting and stays below 70 after 7 nights, a fall is larger than a rise for the same gap, and the trend thresholds.
- [ ] 5.2 Expose `ReputationFactor`, `SegmentArrivalWeights` and `EarlyLeaveRule` with its per-segment counters. Verify with tests: the factor end points 0.3 and 1.5, a black-only resort gives experts a higher weight than beginners, mood below 20 leaves, and three low nights end a stay.
- [ ] 5.3 Add the `INightTick` hook and the development-build **Advance night** debug command that runs the nightly recalculation and reputation update. Verify in a play-mode test that the command changes reputation.
- [ ] 5.4 Save reputation, its ring and the counters in `SaveSnapshot`, bump the format version, and upgrade older saves to the defaults. Verify with a save/load round-trip test (47.3 stays 47.3 and the trend is unchanged), an old-version load test, and the `[NotSaved]` reflection test passing.

## 6. Resort value panel

- [ ] 6.1 Add the **Resort value** entry (with an icon drawn to the 2 px / 24 px icon rule) below Settings in the Resort menu. Verify with a play-mode test that choosing it closes the menu and opens the panel, and that the entry is at least 44 px tall.
- [ ] 6.2 Build the panel (UXML/USS from design tokens): score, label and stars; reputation, label and trend; factor rows with a bar and number, or "Not available yet"; and the top reasons. Make it edge-anchored and scrollable, and close it by the Close button, a tap outside or Escape. Verify with play-mode tests of the content for a new one-lift resort, of reaching all content at 1280×720 at the largest UI scale without overlap, of the 44×44 targets, and of the three close paths.
- [ ] 6.3 Make factor rows expand and collapse on tap or click with their explanation text, and update the panel live from `IResortValueView.Changed`. Verify with play-mode tests: a row expands and collapses, and **Advance night** updates the open panel.

## 7. Integration check

- [ ] 7.1 Play a new game: build a tow lift and an apartment, advance several nights, save, load, and reopen the panel. Verify that the value, reputation and trend behave as `docs/resort-value.md` predicts, with mouse only and with touch simulation only.
