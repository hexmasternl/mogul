# Tasks

Apply after `game-play-weather` (#43) is applied.

## 1. Closures for slopes and lifts

- [ ] 1.1 Add the closure set per slope and lift (reasons Player, AvalancheDanger, Avalanche, AvalancheControl; open = no reasons; status text by priority; `Changed` event) in the simulation. Verify with edit-mode tests: a new slope is open; two reasons need both cleared; the status text follows the priority order of the `slope-lift-closures` spec.
- [ ] 1.2 Add the Closed lift state: closing stops boarding, carries riders to the top, then stops smoothly; opening starts smoothly; condition states show first; a closed lift does not wear and can still be serviced. Verify with edit-mode tests on a chairlift with riders and a queue, and a closed lift that keeps its condition over 5 game hours.
- [ ] 1.3 Make `ResortNetwork` leave closed slopes and lifts out of planning and re-plan queued visitors when their lift closes; skiers on a closing slope finish it. Verify with edit-mode tests for the "Another way down", "Skier on the slope" and "Reopen during the day" scenarios, and a stuck-visitor case with no open route.
- [ ] 1.4 Add `GameSession` commands to close and open a slope or lift (works while paused; Open refused while a reason the player can't clear is present). Verify with edit-mode tests.
- [ ] 1.5 Save and load the closure sets (closed lifts load stopped) with the save format bump and migration (no reasons on older saves). Verify with a round-trip test and a migration test on an older save fixture.

## 2. Slope selection and details panels

- [ ] 2.1 Add slope hit testing to `WorldSelectionHub` (inside the outline, skipped while a build tool is open) and the thicker dashed selection outline. Verify with play-mode tests: tapping a slope selects it, tapping during slope drawing does not.
- [ ] 2.2 Build the slope details panel (Slope <id>, colour word and icon, length, status with reason, Open/Close) with the details panel layout, live updates and 44×44 reference-pixel buttons. Verify with edit-mode UI tests for close, reopen and a status change while open.
- [ ] 2.3 Add the closure status and Open/Close button to the lift panel, disabled with its reason when needed. Verify with edit-mode UI tests for the `object-details-panel` scenarios "Close from the panel" and "Closed by an avalanche".

## 3. Avalanche danger

- [ ] 3.1 Add `AvalancheTuning` (thresholds, exposure angle and distance, incident chances, control price and duration, reputation penalty) and the `IAvalancheWeather` adapter over the weather service with its 72-hour rolling history, stepped hourly including the night fast-forward. Verify with edit-mode tests using a scripted weather: sums over 24 and 72 hours, max wind and max temperature are right after a fast-forwarded night.
- [ ] 3.2 Implement the exposure scan and area-of-highest-point per slope and lift, cached and refreshed on build, change and terrain edits. Verify with edit-mode tests: a slope 30 m below a 35° face is exposed; a valley tow lift is not; a terrain edit that flattens the face clears exposure.
- [ ] 3.3 Implement the 06:00 rating (raw level, one-step fall, level 1 at start, only revealed areas) and the effective danger. Verify with edit-mode tests for every scenario of "Daily danger level per area", "Level from new snow, wind and warming", "Danger falls one step a day" and "Effective danger of a slope or lift".
- [ ] 3.4 Implement auto-close and auto-reopen in the 06:00 step and the warning notification (one per morning, higher severity at 4+). Verify with edit-mode tests for the auto-close scenarios, "Player closure kept", "Two areas considerable" and "Quiet day".
- [ ] 3.5 Add the Confirm / Cancel step when opening an exposed slope or lift at effective danger 4+. Verify with an edit-mode UI test: Cancel leaves it closed, Confirm opens it.
- [ ] 3.6 Implement hourly incidents inside opening hours on the seeded stream, with closure reason Avalanche, caught visitors going home with the lowest day rating, the reputation penalty clamped at 0 and the critical notification with Show me. Verify with edit-mode tests: no incidents on closed slopes or below level 4; about 4% of hours at level 5 over 10,000 seeded hours; reputation 50 becomes 45; Open is disabled with "Avalanche control needed".
- [ ] 3.7 Save and load area levels, previous levels, weather history, auto-close and the auto-close and avalanche reasons. Verify with round-trip and older-save migration tests.

## 4. Avalanche control

- [ ] 4.1 Implement the job queue: order (one per target), one job at a time in order, 3 game hours, closure reason AvalancheControl at the start, Tl 4,000 booked at the start, cancel only while queued, jobs dropped on demolish. Verify with edit-mode tests for the "Two jobs", "Charge at start" and cancel scenarios.
- [ ] 4.2 Implement the effect: controlled with the level at completion, reopening unless the player closed it, losing control when a morning rating goes above that level, and the info notification. Verify with edit-mode tests for every scenario of "Effect of control".
- [ ] 4.3 Add the avalanche controls to the slope and lift panels: the "Avalanche terrain · <area> · <n> <word>" line, Avalanche control with Confirm / Cancel (price, duration, closure note), "queued", "<minutes> min left" and Cancel control. Verify with edit-mode UI tests for the panel scenarios in `avalanche-control` and `object-details-panel`.
- [ ] 4.4 Save and load the queue, the running job's time left and controlled targets. Verify with a round-trip test that a job with 1 hour left finishes after 1 game hour and is not charged again.

## 5. Showing the danger

- [ ] 5.1 Add the avalanche section to the weather panel (area rows as number and word, auto-close switch, overlay toggle, live updates, 44×44 controls). Verify with edit-mode UI tests for "Reading the danger" and "Switching auto-close".
- [ ] 5.2 Build the avalanche overlay (area shading by level with number labels, effective-danger badges over exposed slopes and lifts, on/off from the toggle). Verify with a play-mode test that turning it on shows a label per revealed area and a badge per exposed slope and lift, and that turning it off removes them.
- [ ] 5.3 Update `docs/weather.md` §6 and `docs/emergency-services.md` with the first version of avalanche danger and control (abstract team, numbers from `AvalancheTuning`). Verify the docs match the tuning defaults.

## 6. Integration

- [ ] 6.1 Play a scenario in the Game scene by touch alone: build an exposed red slope under a steep face, force 75 cm of snow with wind, wait for 06:00, check the warning, the auto-closure and the overlay, order control from the slope panel, run until it reopens, then turn auto-close off, open an exposed lift at level 4 with Confirm, and save and continue. Verify levels, closures, the job state and the balance are as expected after the reload.
