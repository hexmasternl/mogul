# Tasks

## 1. Design, prices, research and placement

- [ ] 1.1 Add `Mogul.Simulation.Services.Heli` with `HeliTuning` (all provisional numbers of design §3–§8) and `HelipadDesign` (`service.helipad`, 30 × 20 m, 4 guest seats) (design §1). Verify with edit-mode tests: the design id, footprint and seats; tuning defaults match the spec.
- [ ] 1.2 Add the helipad to `DefaultPrices` (Tl 2,500,000 / Tl 400 per hour) and the node `research.infrastructure.heli-skiing` (needs `research.hospitality.luxury-hotels`, cost above it) to the research data file, with the helipad lock in `research-locks`. Verify with edit-mode tests: price-list completeness covers the helipad; the node is Locked without luxury hotels; the tree consistency check passes.
- [ ] 1.3 Implement helipad placement with the valley rules (5°, 1.5 m relief, plinth, overlap both ways, trees removed), reusing the existing valley placement helpers, plus `HelipadRegistry` and `BuildHelipadCommand` on `GameSession`. Verify with edit-mode tests: valid on flat valley ground; "too steep" at 9°; overlap with a hotel is "space taken" both ways; building with Tl 3,000,000 leaves Tl 500,000; too little money changes nothing.
- [ ] 1.4 Add the Helipad card to the Services picker, locked until researched, placed with the service build tool flow (on the shared build card if `game-ui-build-cards` has landed). Verify with edit-mode UI tests: the locked card cannot start a placement; it becomes placeable on invention; a touch-only build works; Cancel over a forest keeps every tree and the balance; every control is at least 44×44 reference pixels.

## 2. Helicopter and job queue

- [ ] 2.1 Add `Helicopter` with its states and a FIFO `HeliJob` queue (kind `HeliDrop`), with position and state derived from the job start time and distances at 180 km/h, 150 m above the terrain, and 3 + 3 minutes for loading and unloading (design §2, §5). Verify with edit-mode tests: a 6 km job started at 10:00 unloads at 10:08 and is back at 10:10; a second job waits for the first; 1× and 3× runs end in the same state.
- [ ] 2.2 Book the helipad's hourly running cost and Tl 250 fuel per job start through `RunningCosts`. Verify with edit-mode tests: one hour with two job starts books Tl 400 + Tl 500; bookings may overdraw.

## 3. Drop zones

- [ ] 3.1 Add `DropZone` and `DropZoneValidator` with the nine checks in order and the descent sampled every 5 m (design §3). Verify with edit-mode tests on a fake terrain: each failing reason is reported for its case and only the first one is shown; a valid zone passes; repeated checks give the same result.
- [ ] 3.2 Add drop zone commands (create, open, close, remove with Confirm) and the "Closed: no way back" rule when the return slope or lift is removed; removing a helipad removes its drop zones. Verify with edit-mode tests: closing stops new bookings; demolishing the return slope closes the zone and Open is refused; at most 3 per helipad.
- [ ] 3.3 Add `DropZoneTool` (tap drop point, tap return point, preview flag, dashed descent, drop and length, reason; **Confirm / Back / Cancel**) started from the Helipad panel, and the flag marker that opens the drop zone panel (design §9). Verify with edit-mode UI tests: a touch-only marking creates the zone; a tap never confirms; Back returns to step one; Cancel changes nothing; the descent clears no trees and adds no slope.

## 4. Bookings, flights and descents

- [ ] 4.1 Add `VisitorSystem.Heli.cs`: the seeded 30% wish for Expert visitors with a Premium or Luxury group budget, the fee check against Tl 450 × tolerance, choosing a drop zone by seeded draw, walking to the helipad, and refusals counted per helipad (design §4). Verify with edit-mode tests on the fake world: only expert premium/luxury visitors book; day visitors never book; a Tl 900 fee is refused at tolerance 1.5; two runs from one save give the same bookings.
- [ ] 4.2 Add waiting per drop zone, job creation at 4 guests or after 15 minutes, the fee paid at loading through the new `IncomeCategories` Heli-skiing category per helipad, and leaving without paying at 15:00 (design §5). Verify with edit-mode tests: 4 guests make a full job at once; 2 guests leave at +15 minutes; 4 guests at Tl 300 book Tl 1,200; guests still waiting at 15:00 pay nothing and go to a lift; a fee raised while waiting is the fee paid.
- [ ] 4.3 Move dropped guests along the descent at the expert slope speed and hand them over at the return point as at a slope end; from 16:00 they head home from there (design §6). Verify with edit-mode tests: a guest reaches a lift base return point and joins its queue; a slope-start return point starts that slope; a guest past 16:00 heads home.

## 5. Grounding and notification

- [ ] 5.1 Add `HeliGrounding`: the 10-minute and pre-job checks for lightning (only when the weather service reports thunder), wind ≥ 50 km/h at the drop point, Poor/Whiteout visibility, and avalanche danger ≥ 4 (only when `game-play-avalanche-control` has landed), the helipad Grounded state and its reason, and waiting guests leaving unpaid (design §7). Verify with edit-mode tests with a stub weather service: 55 km/h grounds with "strong wind"; Poor visibility grounds with "poor visibility"; a flight in the air completes; with avalanche danger absent that check never grounds.
- [ ] 5.2 Raise one Warning "Heli-skiing grounded: <reason>" with Show me to the helipad per grounding spell. Verify with edit-mode tests: three grounded hours raise one notification; a flyable spell then a new grounding raises a second one.

## 6. Resort value

- [ ] 6.1 Add the heli-skiing flag to the Terrain provider: +10 for expert segments and freeriders, +5 more for Premium and Luxury experts, capped at 100, unaffected by grounding (design §8). Verify with edit-mode tests: an expert luxury Terrain of 60 becomes 75; intermediate segments are unchanged; a closed or "no way back" zone gives no bonus; grounding keeps the bonus.

## 7. Panels and presentation

- [ ] 7.1 Add the Helipad facts and controls (state, waiting, flights and guests today, refusals, income today, fee − / + in steps of Tl 10 from 0 to 2,000, drop zone list, Mark drop zone) and the drop zone panel (height, drop, length, drops today, status, Open/Close, Remove) through `structure-details`. Verify with edit-mode UI tests: values update live; every control works by tap and is at least 44×44 reference pixels; nothing needs hover or a right-click.
- [ ] 7.2 Build the helipad (pad with "H", hangar and lounge, wind sock, four snow levels), helicopter (turning rotors) and flag marker models with the editor prefab builder pattern and the shared palette, and animate flights and descending guests from the simulation state. Verify in the gallery scene and with an edit-mode test for footprint fit, triangle budget and shared materials.

## 8. Saving and docs

- [ ] 8.1 Add the heli save section (helipads, drop zones, fee, helicopter and job queue, waiting and descending guests, today's counts, grounding state), bump `SaveFormat.Current` to the next free version, add the migration (empty section, fee Tl 300) and ship the new fixture (design §10). Verify with edit-mode tests: save, load and save again gives identical content; a mid-flight and mid-descent state resumes; the previous fixture loads with no helipads.
- [ ] 8.2 Update `docs/game-plan.md` §8, `docs/resort-value.md` §3, `docs/financial.md` and `docs/weather.md` §8 with the helipad, the Terrain bonus, the fee and costs, and the grounding rules. Verify by reading the pages against the specs of this change.
