# Tasks

## 1. Feature availability

- [x] 1.1 Add `Mogul.Simulation.Progression` with `FeatureDefinition`, `FeatureGroup`, the `Features` id constants and `FeatureCatalogue` (design §1); verify with edit-mode tests that every feature in the `feature-availability` "Feature catalogue" requirement is present with a unique id and a name
- [x] 1.2 Add `IFeatureAvailability` and `FeatureAvailability` with `IsAvailable`, `AnyAvailable`, `MakeAvailable` and `Changed`, built from a `FeatureStartingSet` whose default is every catalogue feature (design §2); verify with edit-mode tests for the new-game default, a restricted starting set, unlock, repeat unlock (no signal), an unknown id and determinism
- [x] 1.3 Put `FeatureAvailability` on `GameSession` as `[NotSaved]` with a reason naming the research change, and subscribe `Changed` to `ResortValue.MarkResortChanged()`; verify the save-coverage test passes and an edit-mode test that unlocking a feature recomputes the resort value on the next step

## 2. Availability in the factor providers

- [ ] 2.1 Pass `IFeatureAvailability` to every provider and make `IsAvailable` follow the feeding features of design §3; give `FactorTestDoubles` an all-available default; verify the existing resort-value edit-mode tests still pass and new tests cover "Every feeding feature is locked" and "One feeding feature is available"
- [ ] 2.2 Add `LiftComfort.Best` and use relative comfort in `LiftServiceProvider` and `ValueForMoneyProvider` (design §4); verify with tests "Only drag lifts available" and "Detachable chairs available", for both factors
- [ ] 2.3 Drop the class split of the Accommodation budget match when no luxurious accommodation feature is available (design §5); verify with tests "No luxurious accommodation available" and "Luxurious accommodation available but not built"
- [ ] 2.4 Fill `ServiceChecklist` item flags from availability, make Services unavailable with zero items, and grant the Food & drink mountain bonus when no mountain-class venue kind is available (design §7); verify with tests "First aid locked", "First aid available but not built" and "Only valley venues available"
- [ ] 2.5 Make reason texts and every provider's `Describe()` list only available items (design §8); verify with the "Locked first aid" test and a test that the Lift service explanation does not suggest faster lifts when only drag lifts are available

## 3. Value every buildable system

- [ ] 3.1 Replace `ApartmentBedSource` with `SessionBedSource` (apartments and hotels, luxurious by variant) for Accommodation and the peak demand (design §6); verify with an edit-mode test that a built hotel adds `rooms × 2` beds of its class
- [ ] 3.2 Add `SessionSeatSource` over `VenueRegistry` and `SessionPisteSource` over `SlopeNetwork` (design §6); verify with edit-mode tests for seats and mountain seats of built venues and for one open piste per slope with its length and colour
- [ ] 3.3 Register Terrain, Value for money and Food & drink in `ResortValueService.Calculator`, and extend `Signature()` with slopes, hotel rooms and venue seats; verify with `ResortValueServiceTests` for "Building a slope", "Building a hotel", "Building a restaurant" and "Lifts without slopes" (value at most 15)
- [ ] 3.4 Count parking lot spaces in the Services checklist when `ServiceBuildingKind.ParkingLot` exists (merged with `game-play-visitor-spawning`); if it is not merged yet, leave parking out and note it in the PR; verify with a checklist test

## 4. Documentation

- [ ] 4.1 Update `docs/resort-value.md`: §3 feeding features per factor, relative comfort, budget match without a luxurious class, the services checklist, the mountain bonus rule and "Available today"; §8 the availability signal; §9 recompute worked examples A (now without slopes → capped at 15) and B (with hotels counted); verify the numbers in §9 match an edit-mode test that computes both examples

## 5. Integration

- [ ] 5.1 Play-mode test: in a new game, build a lift, then a slope, a hotel and a restaurant, and check the resort value and the factor rows in the Resort value panel change after each; verify the play-mode suite passes
- [ ] 5.2 Run all edit-mode and play-mode suites and the Mono player script compile; verify they pass with no new warnings

## Workflow follow-up

- Open a PR into `development` that calls out the balance change (Terrain essential in play, hotels raising D).
- Archive the change after the PR is merged, then close the linked issue if one exists.
