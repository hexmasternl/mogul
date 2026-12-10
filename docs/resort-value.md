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

Curves are piecewise linear between the listed points and flat outside them. A factor is **not available** when its game system does not exist yet, or when none of the features that feed it is available (see *Feeding features* below): it does not score 0, it is left out of every weighting, and the remaining weights are renormalised.

**Feeding features.** Each game keeps which buildable features are available (`GameSession.Features`, `Mogul.Simulation.Progression`): every lift type, regular and luxurious apartments and hotels, chalets, guesthouses, hostels, restaurants, bars, dancings, the ski school and ski garden, the service buildings, the parking lot, ski rental, sports shop and slopes. A feature is available when the research start set or an invented project lets the player build one of its items, or when no research project locks it (slopes, lodging); it never becomes locked again. Visitors judge the resort only on what the player could have built:

| Factor | Fed by |
|---|---|
| Terrain, Piste quality, Snow conditions | slopes |
| Lift service | any lift type |
| Food & drink | restaurants, bars or dancings |
| Accommodation | any accommodation |
| Services | ski school, rescue station, medical centre, parking lot, ski rental, toilets, lockers, or beds and parking spaces (Lift access) |
| Value for money | slopes and any lift type |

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
| **Lift service** | ratio curve(r) × (0.8 + 0.2 × relative comfort) × queue multiplier, r = uphill pph of running lifts ÷ (D × 0.8 on the slopes × 3 rides/h). Comfort is the capacity-weighted mean of drag 0.6, fixed chair 0.8, detachable 1.0, gondola/cable car 1.0; **relative comfort** = min(1, comfort ÷ the comfort of the most comfortable *available* lift type), so a resort that can only build drag lifts gets full comfort marks for them. In a new game drag lifts and fixed chairs are available, so a Button lift alone has relative comfort 0.6 ÷ 0.8 = 0.75. The queue multiplier comes from the previous complete day's average wait over all boardings ([lifts.md](lifts.md) §5): 1.0 up to 5 min, 0.9 at 10, 0.7 at 20, 0.5 at 30 min or more, linear between; 1.0 before the first complete day. Example: a Lift service of 80 with 20 min average wait yesterday scores 80 × 0.7 = **56**. No lifts: 0. |
| **Piste quality** (per skill) | Length-weighted surface score of the level's open pistes; 0 without pistes. Standard: corduroy 100, packed 85, powder 70 (beginners 40), moguls 1 → 60, moguls 2–3 → 30, ice 25, slush 35. Freerider: powder 100, moguls 2–3 → 95, moguls 1 → 75, packed 60, corduroy 50, slush 35, ice 25. |
| **Snow conditions** (per skill) | Length-weighted mean conditions score ([weather.md](weather.md) §7) of the level's pistes × open share of that length. |
| **Food & drink** | ratio curve(seats ÷ (D × 0.35)), +10 (max 100) when at least 30 % of the seats are on the mountain. Seats are the indoor and terrace places of the built venues; mountain seats those of mountain designs. When no venue that can stand on the mountain is available (no mountain design of an available kind, or every one still locked by research), any resort with seats gets the +10. |
| **Accommodation** (per budget) | 0.6 × ratio curve(beds ÷ stay demand) + 0.4 × budget match. Stay demand = D × stay share (50 %). Budget match = 100 × min(1, fitting beds ÷ (stay demand × class share)): regular beds fit economy and standard (class share 70 %), luxurious beds fit premium and luxury (30 %). Beds are the guests of apartments (luxurious by variant), lodging (chalet beds luxurious) and hotels (rooms × 2, luxurious by variant); the same beds count in D. When no luxurious accommodation is available (luxurious apartments, luxurious hotels and chalets all locked), the class split is dropped: every bed fits every budget, budget match = 100 × min(1, beds ÷ stay demand). The Accommodation weight is multiplied by stay share ÷ 50 %, so ×1 until the visitor generator supplies per-segment stay shares. |
| **Services** (per skill) | Mean of the checklist items whose systems exist and whose features are available (a checklist without items makes Services not available): ski school (100 with instructors, 50 without, 0 none), first aid (100 with a medical centre or rescue station), rental (beginners and novices only: 100 with a rental within 300 m straight-line of a ski school or ski garden, or any rental when neither is built; 50 when no rental is that near; 0 without a rental), parking (ratio curve of parking-lot capacity, 150 visitors per lot, ÷ D), toilets (the share of lift base stations and slope end zones with a toilet block or venue within 300 m, 0–100), lockers (ratio curve of lockers ÷ (30 % of the day-visitor peak); left out while there are no day visitors) and Lift access (100 × the beds and parking spaces whose building or lot lies within 300 m straight-line of a lift base station, or within 150 m of a bus stop on a shuttle line that also stops within 150 m of a lift base station, ÷ all beds and parking spaces; left out with no beds and no spaces). |
| **Value for money** (per skill) | Curve of price ÷ value: ≤ 0.8 → 100; 1.0 → 75; 1.2 → 50; 1.5 → 25; ≥ 2.0 → 0. Price = day-pass price; value = reference pass value(L) × (0.8 + 0.2 × relative comfort), reference value 0 km → Tl 0; 0.5 → 10; 1 → 15; 5 → 30; 20 → 45; 60 → 60; 150 → 75; ≥ 300 → 85 ([financial.md](financial.md) §7). Value 0 scores 0. |

**Available today.** Everything the player can build is valued: Terrain and Value for money (built slopes count as open, groomed pistes of their colour), Lift service (lifts), Food & drink (restaurants, bars and dancings), Accommodation (apartments, lodging and hotels) and Services (ski school, first aid, parking lots and, for beginners and novices, the rental item; the reason reads "No ski rental for beginners" or "The ski rental is far from the ski school" when the rental is their lowest item; "No toilets near the slopes", "Not enough lockers" or "Homes are far from the lifts" when that item is below 100 and the lowest). Piste quality and Snow conditions stay not available until grooming, surfaces and the conditions score exist. Because Terrain is an essential, a resort with lifts but no slopes is worth at most 15.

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
| Lift service | "No lifts yet: nobody can get up the mountain"; "Lift queues are too long (average wait {N} min)" when the queue multiplier costs more than capacity and comfort (base × (1 − multiplier) > 100 − base, N = yesterday's average wait in whole minutes); otherwise "Not enough lift capacity or comfort for {budget} guests", or "Not enough lift capacity for {budget} guests" when no more comfortable lift type is available |
| Piste quality | "Poor piste surfaces for {skill}" |
| Snow conditions | "Poor snow conditions for {skill}" |
| Food & drink | "Not enough places to eat and drink for {budget} guests" |
| Accommodation | "No beds: {budget} guests cannot stay overnight" or "Too few fitting beds for {budget} guests" |
| Services | "Missing services for {skill} ({items})", items = the available checklist items not fully met (ski school, first aid, parking, ski rental); a locked item is never named |
| Value for money | "Lift passes feel too expensive for {skill}", or "No pistes for {skill}, so lift passes are not worth their price" when that skill has no terrain |

Reasons and the panel's factor explanations name only available features: they never ask the player to build something that is still locked (for example no "medical centre or rescue station" hint while both are locked, and no "more comfortable lifts" when only drag lifts can be built).

## 6. Reputation

- Range 0–100, a new game starts at **20**. Labels: below 25 Unknown; 25–44 Known locally; 45–64 Well known; 65–84 Renowned; 85 and up World famous.
- **Night.** The night tick fires when the calendar's local date changes (midnight, during the fast-forwarded night). Each night the resort value is recomputed, then reputation is updated. Development builds have an **Advance night** debug command that runs the same step.
- **Update.** target = (1 − w_r) × V + w_r × mean day rating, w_r = 0.6 × min(1, rated visitors ÷ 50); without ratings w_r = 0. rep += k × (target − rep), k = 0.03 when rising and 0.06 when falling. From 20 towards 70 a week gets to about 29.6; half the gap closes in about 23 nights.
- **Day ratings come from visitors** (game-play-guest-reviews). Each visitor's mood at the end of their day (going home, going to the accommodation for the night, or leaving early) is one day rating, at most one per visitor per day ([visitors.md](visitors.md) §8). The service sums them during the day; the night update uses their mean and count, then starts a new sum. Example: 60 ratings averaging 80 with V = 50 give w_r = 0.6 and target 0.4 × 50 + 0.6 × 80 = 68. The sum and count are saved (save format 28), so a mid-day save gives the same night. Guest reviews show these ratings to the player but are not a separate input.
- **Trend.** Before each update the current reputation is pushed into a ring of 7. The trend compares the reputation with the oldest value in the ring (7 nights ago once full): more than 1 point above → rising, more than 1 below → falling, otherwise (or with an empty ring) steady.
- **Saved.** Reputation, the ring and the per-segment low-appeal counters (save format 7), and today's rating sum and count (save format 28). Older saves load with 20, an empty ring and zero counters. The value and factors are recomputed on load.

## 7. Contracts for the visitor simulation

- **Reputation factor** = 0.3 + 1.2 × rep ÷ 100 (0 → 0.3, 100 → 1.5; [visitors.md](visitors.md) §6).
- **Segment arrival weights**: share_s × (0.25 + 1.5 × A_s ÷ 100), normalised to sum to 1.
- **Early leave**: a visitor whose mood is below 20 goes home for the day. A segment's low-appeal counter counts consecutive nights with A_s below 25; at 3 or more its stay guests end their stay early.

## 8. When it runs

`ResortValueService` (on `GameSession`) recomputes after a **resort changed** signal (building a lift, slope, apartment, lodging, hotel, venue, service building, parking lot, ski school or garden, changing instructors), debounced to once per simulation step, and every night. A feature becoming available (an invention, or `FeatureAvailability.MakeAvailable`) raises the availability's `Changed` signal, which marks the resort changed, so the value follows on the next step without waiting for the night. Availability is not saved: a loaded game rebuilds it from the saved research. The UI reads `IResortValueView` and its `Changed` event.

**Panel.** Resort ▸ **Resort value** (the last entry, so below Settings, Save and Lift passes) opens a left-anchored, scrollable panel between the top HUD row and the bottom bar: the value with its label and stars, the reputation with its label and trend, one row per factor (bar and number, or "Not available yet") that expands on tap with what drives it, and the top reasons. It closes with its Close button, a tap outside it or Escape, and follows `Changed` while open.

## 9. Worked examples

**A. One-tow-lift starter resort without slopes** (a new game, where drag lifts and fixed chairs are the available lift types; one Button lift at its nominal 643 pph; a built line's carrier spacing gives slightly less; no slopes, beds, seats, services or parking; day pass Tl 30; reputation 20).

- D = 500 × 1.0 × 0.54 + 0 = 270. Needed capacity 270 × 2.4 = 648 pph; r = 642.9 ÷ 648 = 0.992 → ratio curve 79.2; relative comfort 0.6 ÷ 0.8 = 0.75 → × 0.95 → **Lift service 75.2**.
- Terrain, Food & drink, Accommodation, Services (ski school, first aid, parking and, for beginners and novices, the rental) and Value for money (no open km, so value 0) are available and score 0. Piste quality and Snow conditions are not available.
- Terrain is an essential and scores 0, so every segment's appeal is capped at 0 + 15 (without the cap standard intermediates would reach 20.3: weights 0.18 / 0.74 on Lift service's a = 62.6).
- **V = 15.0 → Poor, 1 star.** Reasons: "No suitable pistes for beginners, novices, intermediates, advanced skiers, experts and freeriders" (Terrain, cost 23.8), "No pistes for intermediates, so lift passes are not worth their price" (9.6), "Not enough places to eat and drink for standard guests" (9.2).

**B. Mid-size resort without green pistes, with a hotel** (every feature available, and Piste quality and Snow conditions counted as they will be once grooming and the conditions score exist; all pistes open and groomed corduroy, conditions 80: 3 blue pistes 4 km, 4 red 6 km, 1 black 2 km; lifts 4,800 pph, comfort 0.9; 400 regular apartment beds, a 50-room regular hotel (100 beds) and 100 luxurious beds; 300 seats, a third on the mountain; ski school with instructors, first aid, a rental near the ski school and 8 parking lots (1,200 spaces); day pass Tl 30; reputation 50).

- The hotel's beds count in D: D = 500 × 0.9 + 600 = 1,050. r = 4,800 ÷ 2,520 = 1.90 → 100 × 0.98 = **Lift service 98**. Food & drink: 300 ÷ 367.5 = 0.82 → 61.6 + 10 = **71.6**. Accommodation: 600 ÷ 525 = 1.14 → 94.3; match 100 (regular: 500 ÷ 367.5) and 63.5 (luxurious: 100 ÷ 157.5) → **96.6** economy/standard, **82.0** premium/luxury. Services: ski school 100, first aid 100, parking 1,200 ÷ 1,050 → 94.3 → **98.1**; beginners and novices add the rental (100) → **98.6**.
- Terrain: beginners 0, novices 4 km / 3 pistes → 41.0, intermediates 10 km / 7 → 59.3, advanced and experts 12 km / 8 → 63.5, freeriders 4 + 1.5 × 8 = 16 km / 8 → 67.7.
- The essential cap decides almost every segment: beginners 15, novices 56, intermediates 74.3, advanced and experts 78.5, freeriders 82.7. The hotel raises D, so Lift service, Food & drink and Accommodation need more capacity, but the cap hides it here.
- **V = 66.2 → Very good, 4 stars.** Top reason: "No suitable pistes for beginners" (Terrain, cost 19.1, most from standard novices), then Snow conditions and Piste quality (both from the beginners, who have no pistes).

### Lift access with a ski shuttle (game-play-parking-roads-shuttle)

- A resort has 100 beds in a hotel 100 m from a lift base station and 100 beds in apartments 1 km from every lift, and no shuttle line. Lift access = 100 × 100 ÷ 200 = **50**. With ski school 100 and first aid 100 as its other items, Services = (100 + 100 + 50) ÷ 3 = **83.3**, and the reason text, when Services is among the costliest factors and Lift access its lowest item, is "Homes are far from the lifts".
- The player builds a stop 100 m from the apartments and one 50 m from the lift base, and a shuttle line through both. Every bed now counts as near: Lift access = **100** and Services = **100**.
- A line whose stops are all more than 150 m from every lift base adds nothing: Lift access stays 50.
- A resort with no beds and no parking lots leaves Lift access out of the checklist.
