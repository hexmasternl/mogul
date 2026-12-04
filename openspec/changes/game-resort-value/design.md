# Design

## Context

See proposal.md for the motivation. The specs (`resort-value`, `resort-reputation`, `resort-value-panel`) define the observable behaviour. This document fixes the formulas and starting numbers that `docs/resort-value.md` will publish, and the code shape.

State of the code today:

- `Mogul.Simulation` has lifts (`LiftRegistry`, tow, chair and detachable lift types), apartments and hotels, the resort identity, the fixed-step clock and saving (`GameSession.Capture` / `Restore`, `SaveSnapshot`, and the `[NotSaved]` reflection test).
- `Economy/`, `Visitors/`, `Weather/`, `Calendar/` and `Network/` are empty folders.
- There are no pistes, restaurants, service buildings, prices, weather service, day loop or visitors.

So most inputs of a "sophisticated" valuation don't exist yet. The design has to be complete on paper and in the documentation, yet run today on the little that is there, and switch factors on as their systems land.

## Goals / Non-Goals

**Goals:**
- One documented, deterministic model from resort state to factor scores, segment appeals, resort value and reasons.
- Reputation as slow, saved state with clear contracts for the future visitor simulation.
- Numbers that a designer can tune without code changes.

**Non-Goals:**
- Simulating visitors, moods or bookings. This change only defines what they read and write.
- Balancing for the final game. The numbers below are starting values.
- Per-building ratings. The accommodation star rating stays in `accomodations.md` §5; this model only consumes it.

## Decisions

### 1. Three layers: factors → segment appeal → resort value

A single weighted sum over facilities can't express "great for experts, useless for beginners", and that is the core of the game plan's "good mix of difficulty levels" (§7). So:

- **Factors** measure the resort. Some are segment-specific: Terrain, Piste quality and Snow conditions depend on which pistes a skill level can ski.
- **Segment appeal** applies a segment's weights and expectations.
- **Resort value** averages the segments by their visitor share.

Alternative considered: one global score with a variety bonus. It is simpler, but it can't drive the visitor mix, and it can't explain *who* is unhappy.

### 2. Segments

The segments are skill × budget, plus freeriders. That makes 5 × 4 + 1 = 21 segments.

- **Skill shares** come from `visitors.md` §2: 10 / 20 / 40 / 22 / 8 %.
- **Budget shares** (assumption): economy 25 %, standard 45 %, premium 22 %, luxury 8 %.
- **Freeriders** are 5 % of all visitors. They take the place of 3 % of the advanced visitors and 2 % of the experts, so the advanced and expert skill shares shrink accordingly. Freeriders use standard-budget expectations.

| Segment trait | Changes |
|---|---|
| Skill | Terrain and Piste quality count only pistes this level can ski (effective colour, including moguls, `emergency-services.md` §4). Beginners and novices weigh Services (ski school, rental) ×2. |
| Budget | Economy weighs Value for money ×1.5. Premium and luxury raise their Accommodation, Food & drink and Lift comfort expectations by +10 / +20. |
| Freerider | Piste quality uses the freerider surface table (§4). Terrain counts red and black pistes and ungroomed terrain ×1.5. |

### 3. Factor formulas (starting values)

Every factor ends in a piecewise-linear curve over a ratio or a length. That keeps it explainable in the panel ("you have 0.6× the lift capacity you need").

**Peak demand D.** All demand-based factors compare supply with the expected peak visitors D. D is the highest of:
- the last 7 days' actual peak, once visitors exist;
- an estimate: catchment potential × peak-phase demand × reputation factor, plus beds.

Until a generator exists, the catchment potential is a tuning value (MVP: 500, `visitors.md` §9).

| Factor | Input | Curve |
|---|---|---|
| **Terrain** (per skill) | Open piste km the level can ski, L | log-km curve: 0 km → 0; 1 km → 25; 5 → 50; 20 → 70; 60 → 85; ≥150 → 100 (matches `financial.md` §7). Score = 0.8 × curve + 0.2 × variety (distinct pistes, saturating at 10). |
| **Lift service** | Capacity ratio r = uphill pph of open lifts ÷ (D × 0.8 on slopes × 3 rides/h) | r 0 → 0; 0.4 → 20; 0.7 → 50; 1.0 → 80; ≥1.2 → 100. Then × (0.8 + 0.2 × comfort). Comfort is the capacity-weighted mean of: drag 0.6, fixed chair 0.8, detachable 1.0, gondola or cable car 1.0. |
| **Piste quality** (per skill) | Length-weighted surface score of the level's pistes | Standard table: corduroy 100, packed 85, powder 70 (beginners 40), moguls 1 → 60, moguls 2–3 → 30, ice 25, slush 35. Freerider table: powder 100, moguls 2–3 → 95, moguls 1 → 75, corduroy 50. |
| **Snow conditions** (per skill) | Mean conditions score (`weather.md` §7) of the level's pistes × open share of that terrain | Linear. |
| **Food & drink** | Seat ratio = seats ÷ (D × 0.35) | Same curve as Lift service. +10 (capped at 100) when at least 30 % of the seats are on the mountain. |
| **Accommodation** | Bed ratio (beds ÷ stay demand) and budget match (share of each budget's guests with beds at a fitting star level) | 0.6 × ratio curve + 0.4 × match. Weighted per segment by its stay share (assumed 50 %; later from the generator). |
| **Services** | Rental, ski school, first aid, parking (spaces ÷ day-visitor peak) | Weighted checklist: 25 % each. Parking and first aid score as a ratio curve, rental and ski school as present / capacity. |
| **Value for money** | Price ÷ value (`financial.md` §7) | ≤ 0.8 → 100; 1.0 → 75; 1.2 → 50; 1.5 → 25; ≥ 2.0 → 0. |

**Availability.** Each factor reads its inputs through a provider interface. A factor is available when its provider is registered:

| Provider | Today |
|---|---|
| Lifts | Exists: `LiftRegistry` |
| Accommodation | Exists: apartments and hotels |
| Pistes | Future piste change |
| Weather / snow | Future weather service |
| Food & drink | Future restaurants change |
| Services | `game-play-build-service-buildings`, ski school |
| Prices | #17 |

Terrain, Piste quality and Snow conditions need the piste provider. So today only Lift service and Accommodation are available, and the resort value is computed from those two alone. That matches the spec requirement "Factors not available yet".

### 4. Segment appeal: asymmetric adjustment and essential cap

For segment s, with factor score x, expectation e and weight w (renormalised over the available factors):

```
adjusted a = e + 0.5 × (x − e)   if x ≥ e      (surplus counts half)
           = e − 2.0 × (e − x)   if x < e      (shortfall counts double), clamped to 0..100
A_raw      = Σ w × a
A_max      = Σ w × (e + 0.5 × (100 − e))     (value when every factor is 100)
appeal A_s = 100 × A_raw ÷ A_max, then capped at (min essential x) + 15
```

- The rescaling keeps a perfect resort at 100.
- The **essentials** are Terrain and Lift service. The cap makes sure that no amount of extras makes up for a missing lift or missing terrain. This gives the spec scenario: no lifts → value ≤ 15.
- Default expectations are 50 for every factor, with the budget offsets from §2.

Default weights (before trait multipliers and renormalisation):

| Factor | Weight |
|---|---|
| Terrain | 0.22 |
| Lift service | 0.18 |
| Piste quality | 0.12 |
| Snow conditions | 0.14 |
| Food & drink | 0.10 |
| Accommodation | 0.08 |
| Services | 0.06 |
| Value for money | 0.10 |

Alternative considered: a geometric mean, which punishes weak factors naturally. It was rejected because a single 0 collapses the result, even for minor factors, and its effect is harder to explain in the panel.

### 5. Resort value, stars and reasons

V = Σ share_s × A_s.

| V | Label | Stars |
|---|---|---|
| below 20 | Poor | ★ |
| 20–39 | Fair | ★★ |
| 40–59 | Good | ★★★ |
| 60–79 | Very good | ★★★★ |
| 80 and up | Excellent | ★★★★★ |

**Reasons.** For each (segment, factor) pair below expectation, the cost is share_s × w × (e − a) × 100 ÷ A_max. The game sums the costs per factor, picks the three most costly factors, and names the segment that contributes most to each. Each reason uses a text template per factor ("Not enough lift capacity: queues expected for everyone", "No pistes for beginners"). Ties are broken by fixed factor order, then by segment order, so the result is deterministic.

### 6. Reputation

- **Range and start.** Reputation runs from 0 to 100 and starts at 20.

  | Reputation | Label |
  |---|---|
  | below 25 | Unknown |
  | 25–44 | Known locally |
  | 45–64 | Well known |
  | 65–84 | Renowned |
  | 85 and up | World famous |

- **Nightly update.**
  - target = (1 − w_r) × V + w_r × mean day rating, with w_r = 0.6 × min(1, rated visitors ÷ 50). With no ratings, w_r = 0.
  - rep += k × (target − rep), with k = 0.03 when rising and 0.06 when falling.
  - From 20 towards 70, a week gets to about 30, and half the gap closes in about 23 nights. This makes reputation a season-long goal.
- **Trend.** A ring of the last 7 nightly values. The trend is "rising" when the reputation is more than 1 point above its value 7 nights ago, "falling" when it is more than 1 point below, and "steady" otherwise.
- **Contracts** in `Mogul.Simulation.Economy`:
  - `ReputationFactor` = 0.3 + 1.2 × rep ÷ 100.
  - `SegmentArrivalWeights`: share_s × (0.25 + 1.5 × A_s ÷ 100), normalised to sum to 1.
  - `EarlyLeaveRule`: a visitor whose mood is below 20 leaves for the day. A stay guest leaves early when their segment's A_s has been below 25 for three nights in a row (the rule keeps a per-segment counter).
- **Saved state.** Reputation, the 7-value ring and the per-segment low-appeal counters go into `SaveSnapshot`. The resort value and the factors are recomputed on load, not saved, because they derive from state.

### 7. When it runs

- `ResortValueService` is owned by `GameSession`.
- It recomputes the factors on a **resort changed** signal, which is raised by the build commands for lifts and accommodation and debounced to once per simulation step.
- Each night it recomputes everything, then updates reputation.
- Until a calendar with a day loop exists (the time and date work of #16 and the simulation work), there is no "night". A small `INightTick` hook is called by the calendar when it arrives. Development builds get a **Advance night** debug command so the reputation can be tested today.

### 8. Code shape

All calculation is plain C# in `Mogul.Simulation.Economy.ResortValue`. It allocates nothing in the nightly path beyond fixed arrays sized by segment and factor count. These are the parts:

- `ResortFactor` (enum)
- `IResortFactorProvider` implementations: `LiftServiceProvider`, `AccommodationProvider`, and later ones
- `SegmentTable`
- `ResortValueTuning`: a plain record of every number above, with code defaults used by the tests
- `SegmentAppealCalculator`
- `ResortValueResult`: factor scores, availability, appeals, V, stars, reasons
- `Reputation`
- `ResortValueService`

`ResortValueSettingsAsset` (under `Content/Settings/`) maps onto `ResortValueTuning` at start-up, the same way `CameraSettingsAsset` does. The UI reads results through a read-only `IResortValueView` with a `Changed` event.

## Risks / Trade-offs

- [Formulas tuned before the visitor simulation exists may feel wrong once visitors react to them] → Every number lives in `ResortValueTuning`. The doc marks them as starting values. Edit-mode tests assert relations (ordering, asymmetry, caps), not exact balance numbers, except for the documented worked examples.
- [Today only two factors are available, so the shown value swings strongly with a single lift] → The panel shows "Not available yet" for the others, so the player understands. Reputation moves slowly anyway.
- [21 segments × 8 factors may be too opaque] → The panel shows factors and three reasons, not segments. Segment detail stays in the doc and in a debug view.
- [The demand estimate D is circular: reputation raises D, which lowers ratios, which lowers the value] → This is intended as a soft brake on growth. The reputation factor's effect on D is applied with the previous night's reputation only, so there is no loop within a calculation.
- [Overlap with the economy issue #17 (prices, costs)] → This change only reads prices through a provider. #17 supplies them, and no requirement conflicts.

## Migration Plan

Reputation is new saved state. The save format version is bumped by one. Older saves load with reputation 20, an empty trend and zeroed counters, through the save system's version upgrade step.

## Open Questions

- Should exact numbers or only labels and stars be shown to the player? The specs show both for now. Hiding numbers later only changes the panel's formatting.
- Should reputation be split later (per region of origin, or a separate safety reputation)? It can be added beside this value without changing it.
- Off-season decay of reputation. It can be added to the season summary step when seasons exist.
