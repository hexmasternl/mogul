# Resort value and reputation

> How visitors value the resort: factor scores, visitor segments, the resort value with stars and reasons, and the slow reputation that follows it. Every number here is a **starting value**; they all live in `ResortValueTuning` (code defaults) and `ResortValueSettings` (the designer asset) so they can be tuned without code changes.

Code: `Mogul.Simulation.Economy.ResortValue` (game-resort-value). Related: [visitors.md](visitors.md) §2, §6, §8; [financial.md](financial.md) §7; [simulator.md](simulator.md) §11.

## 1. Three layers

1. **Factors** measure the resort (0–100 each). Terrain, Piste quality, Snow conditions and Value for money depend on the skill level; Accommodation depends on the budget.
2. **Segment appeal** applies a segment's weights and expectations to the factors.
3. **Resort value** V averages the segment appeals by their visitor share.

The calculation is deterministic: the same state always gives the same factors, appeals, value and reasons, at every game speed.

## 2. Segments

21 segments: 5 skill levels × 4 budgets, plus freeriders.

| Skill | Share | | Budget | Share |
|---|---|---|---|---|
| Beginner | 10 % | | Economy | 25 % |
| Novice | 20 % | | Standard | 45 % |
| Intermediate | 40 % | | Premium | 22 % |
| Advanced | 19 % (22 − 3) | | Luxury | 8 % |
| Expert | 6 % (8 − 2) | | | |

- A segment's share is skill share × budget share. **Freeriders** are 5 % of all visitors; they take the place of 3 % of the advanced visitors and 2 % of the experts. They use standard-budget expectations and ski everything an expert skis. The shares sum to 1.
- **Skill:** Terrain, Piste quality, Snow conditions and Value for money count only open pistes the level can ski by **effective colour** ([simulator.md](simulator.md) §4: from mogul level 2 a piste skis one colour harder, black stays black). Beginner: green; novice: up to blue; intermediate: up to red; advanced, expert and freerider: all.
- **Beginners and novices** weigh Services ×2.
- **Economy** weighs Value for money ×1.5.
- **Premium** and **luxury** raise their expectation for Accommodation, Food & drink and Lift service by +10 / +20.
- **Freeriders** use the freerider surface table (§3) and count red and black pistes and ungroomed pistes ×1.5 for Terrain.

## 3. Factors

Curves are piecewise linear between the listed points and flat outside them. A factor whose game system does not exist yet is **not available**: it does not score 0, it is left out of every weighting, and the remaining weights are renormalised.

**Peak demand D.** The demand-based factors compare supply with the expected peak visitors:

```
D = max( highest daily visitor peak of the last 7 days,          (once visitors exist)
         catchment potential × peak-phase demand × reputation factor + beds )
```

Catchment potential 500 (MVP map, [visitors.md](visitors.md) §9), peak-phase demand 1.0. The reputation factor uses the previous night's reputation, so there is no loop within one calculation.

**Ratio curve** (Lift service, Food & drink, Accommodation, parking): r 0 → 0; 0.4 → 20; 0.7 → 50; 1.0 → 80; ≥ 1.2 → 100.

| Factor | Formula |
|---|---|
| **Terrain** (per skill) | 0.8 × km curve(L) + 0.2 × variety. L = open km the level can ski. km curve: 0 → 0; 1 → 25; 5 → 50; 20 → 70; 60 → 85; ≥ 150 → 100. Variety = 100 × min(1, distinct pistes ÷ 10). |
| **Lift service** | ratio curve(r) × (0.8 + 0.2 × comfort) × queue multiplier, r = uphill pph of running lifts ÷ (D × 0.8 on the slopes × 3 rides/h). Comfort is the capacity-weighted mean of drag 0.6, fixed chair 0.8, detachable 1.0, gondola/cable car 1.0. The queue multiplier comes from the previous complete day's average wait over all boardings ([lifts.md](lifts.md) §5): 1.0 up to 5 min, 0.9 at 10, 0.7 at 20, 0.5 at 30 min or more, linear between; 1.0 before the first complete day. Example: a Lift service of 80 with 20 min average wait yesterday scores 80 × 0.7 = **56**. No lifts: 0. |
| **Piste quality** (per skill) | Length-weighted surface score of the level's open pistes; 0 without pistes. Standard: corduroy 100, packed 85, powder 70 (beginners 40), moguls 1 → 60, moguls 2–3 → 30, ice 25, slush 35. Freerider: powder 100, moguls 2–3 → 95, moguls 1 → 75, packed 60, corduroy 50, slush 35, ice 25. |
| **Snow conditions** (per skill) | Length-weighted mean conditions score ([weather.md](weather.md) §7) of the level's pistes × open share of that length. |
| **Food & drink** | ratio curve(seats ÷ (D × 0.35)), +10 (max 100) when at least 30 % of the seats are on the mountain. |
| **Accommodation** (per budget) | 0.6 × ratio curve(beds ÷ stay demand) + 0.4 × budget match. Stay demand = D × stay share (50 %). Budget match = 100 × min(1, fitting beds ÷ (stay demand × class share)): regular beds fit economy and standard (class share 70 %), luxurious beds fit premium and luxury (30 %). The Accommodation weight is multiplied by stay share ÷ 50 %, so ×1 until the visitor generator supplies per-segment stay shares. |
| **Services** (per skill) | Mean of the checklist items whose systems exist: ski school (100 with instructors, 50 without, 0 none), first aid (100 with a medical centre or rescue station), rental (beginners and novices only: 100 with a rental within 300 m straight-line of a ski school or ski garden, or any rental when neither is built; 50 when no rental is that near; 0 without a rental), parking (ratio curve of spaces ÷ day-visitor peak). |
| **Value for money** (per skill) | Curve of price ÷ value: ≤ 0.8 → 100; 1.0 → 75; 1.2 → 50; 1.5 → 25; ≥ 2.0 → 0. Price = day-pass price; value = reference pass value(L) × (0.8 + 0.2 × comfort), reference value 0 km → Tl 0; 0.5 → 10; 1 → 15; 5 → 30; 20 → 45; 60 → 60; 150 → 75; ≥ 300 → 85 ([financial.md](financial.md) §7). Value 0 scores 0. |

**Available today.** Lift service (lifts), Accommodation (apartments; hotels count once they can be built) and Services (ski school, first aid and, for beginners and novices, the rental item; the reason reads "No ski rental for beginners" or "The ski rental is far from the ski school" when the rental is their lowest item; parking is left out of the checklist until it exists). Terrain, Piste quality, Snow conditions and Value for money wait for pistes; Food & drink waits for built venues.

## 4. Segment appeal

For segment s, factor score x, expectation e and weight w (after trait multipliers, renormalised over the available factors):

```
a     = e + 0.5 × (x − e)        when x ≥ e   (a surplus counts half)
      = e − 2.0 × (e − x)        when x < e   (a shortfall counts double), clamped to 0..100
A_raw = Σ w × a
A_max = Σ w × (e + 0.5 × (100 − e))           (A_raw when every factor is 100)
A_s   = 100 × A_raw ÷ A_max, capped at (lowest available essential x) + 15
```

The **essentials** are Terrain and Lift service: no amount of extras makes up for a missing lift (no lifts → value ≤ 15). Default expectation 50 for every factor (plus the budget offsets).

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

## 5. Resort value, stars and reasons

V = Σ share_s × A_s.

| V | Label | Stars |
|---|---|---|
| below 20 | Poor | 1 |
| 20–39 | Fair | 2 |
| 40–59 | Good | 3 |
| 60–79 | Very good | 4 |
| 80 and up | Excellent | 5 |

**Reasons.** For each (segment, factor) with a < e the cost is share_s × w × (e − a) × 100 ÷ A_max. When the essential cap lowers a segment's appeal, the amount it removes (× share) is added to the cost of the lowest essential (Terrain on a tie). Costs are summed per factor; the three most costly factors (cost > 0) are the reasons, each naming the segment that contributes most. Ties go by factor order (Terrain, Lift service, Piste quality, Snow conditions, Food & drink, Accommodation, Services, Value for money), then segment order (skill, then budget, freeriders last). Texts:

| Factor | Text |
|---|---|
| Terrain | "No suitable pistes for {levels without terrain}" or "Too little terrain for {skill}" |
| Lift service | "No lifts yet: nobody can get up the mountain"; "Lift queues are too long (average wait {N} min)" when the queue multiplier costs more than capacity and comfort (base × (1 − multiplier) > 100 − base, N = yesterday's average wait in whole minutes); otherwise "Not enough lift capacity or comfort for {budget} guests" |
| Piste quality | "Poor piste surfaces for {skill}" |
| Snow conditions | "Poor snow conditions for {skill}" |
| Food & drink | "Not enough places to eat and drink for {budget} guests" |
| Accommodation | "No beds: {budget} guests cannot stay overnight" or "Too few fitting beds for {budget} guests" |
| Services | "Missing services for {skill} (ski school, first aid)" |
| Value for money | "Lift passes feel too expensive for {skill}" |

## 6. Reputation

- Range 0–100, a new game starts at **20**. Labels: below 25 Unknown; 25–44 Known locally; 45–64 Well known; 65–84 Renowned; 85 and up World famous.
- **Night.** The night tick fires when the calendar's local date changes (midnight, during the fast-forwarded night). Each night the resort value is recomputed, then reputation is updated. Development builds have an **Advance night** debug command that runs the same step.
- **Update.** target = (1 − w_r) × V + w_r × mean day rating, w_r = 0.6 × min(1, rated visitors ÷ 50); without ratings w_r = 0. rep += k × (target − rep), k = 0.03 when rising and 0.06 when falling. From 20 towards 70 a week gets to about 29.6; half the gap closes in about 23 nights.
- **Trend.** Before each update the current reputation is pushed into a ring of 7. The trend compares the reputation with the oldest value in the ring (7 nights ago once full): more than 1 point above → rising, more than 1 below → falling, otherwise (or with an empty ring) steady.
- **Saved.** Reputation, the ring and the per-segment low-appeal counters (save format 7). Older saves load with 20, an empty ring and zero counters. The value and factors are recomputed on load.

## 7. Contracts for the visitor simulation

- **Reputation factor** = 0.3 + 1.2 × rep ÷ 100 (0 → 0.3, 100 → 1.5; [visitors.md](visitors.md) §6).
- **Segment arrival weights**: share_s × (0.25 + 1.5 × A_s ÷ 100), normalised to sum to 1.
- **Early leave**: a visitor whose mood is below 20 goes home for the day. A segment's low-appeal counter counts consecutive nights with A_s below 25; at 3 or more its stay guests end their stay early.

## 8. When it runs

`ResortValueService` (on `GameSession`) recomputes after a **resort changed** signal (building a lift, apartment, service building, ski school or garden, changing instructors), debounced to once per simulation step, and every night. The UI reads `IResortValueView` and its `Changed` event.

**Panel.** Resort ▸ **Resort value** (the last entry, so below Settings, Save and Lift passes) opens a left-anchored, scrollable panel between the top HUD row and the bottom bar: the value with its label and stars, the reputation with its label and trend, one row per factor (bar and number, or "Not available yet") that expands on tap with what drives it, and the top reasons. It closes with its Close button, a tap outside it or Escape, and follows `Changed` while open.

## 9. Worked examples

**A. One-tow-lift starter resort** (one Button lift at its nominal 643 pph; a built line's carrier spacing gives slightly less; no beds, no services; reputation 20).

- D = 500 × 1.0 × 0.54 + 0 = 270. Needed capacity 270 × 2.4 = 648 pph; r = 642.9 ÷ 648 = 0.992 → ratio curve 79.2; comfort 0.6 → × 0.92 → **Lift service 72.9**.
- Accommodation 0 (no beds), Services 0. The other five factors are not available.
- Standard intermediate: weights 0.18 / 0.08 / 0.06 → 0.5625 / 0.25 / 0.1875. a = 61.4 / 0 / 0. A = 100 × 34.6 ÷ 75 = **46.1** (cap 87.9 does not bite). Beginners weigh Services double: 38.8. Premium beginners (expectations 60): 40.1.
- **V = 44.3 → Good, 3 stars.** Reasons: "No beds: standard guests cannot stay overnight" (cost 16.7), "Missing services for intermediates (ski school, first aid)" (14.8). Lift service has no cost, so there are two reasons.

**B. Mid-size resort without green pistes** (all open and groomed corduroy, conditions 80: 3 blue pistes 4 km, 4 red 6 km, 1 black 2 km; lifts 4,800 pph, comfort 0.9; 400 regular and 100 luxurious beds; 300 seats, a third on the mountain; ski school with instructors and first aid; day pass Tl 30; reputation 50).

- D = 500 × 0.9 + 500 = 950. r = 4,800 ÷ 2,280 = 2.1 → 100 × 0.98 = **Lift service 98**. Food & drink: 300 ÷ 332.5 = 0.90 → 70.2 + 10 = **80.2**. Accommodation: 500 ÷ 475 = 1.05 → 85.3; match 100 (regular) and 70.2 (luxurious: 100 ÷ 142.5) → **91.2** economy/standard, **79.2** premium/luxury. Services **100**.
- Terrain: beginners 0, novices 4 km / 3 pistes → 41.0, intermediates 10 km / 7 → 59.3, advanced and experts 12 km / 8 → 63.5, freeriders 4 + 1.5 × 8 = 16 km / 8 → 67.7.
- The essential cap decides almost every segment: beginners 15, novices 56, intermediates 74.3, advanced and experts 78.5, freeriders 82.7.
- **V = 66.2 → Very good, 4 stars.** Top reason: "No suitable pistes for beginners" (Terrain, cost 19.5, most from standard novices), then Snow conditions and Piste quality (both from the beginners, who have no pistes).
