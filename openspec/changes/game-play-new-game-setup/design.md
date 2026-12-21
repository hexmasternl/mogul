# Design

## Context

Today `MainMenuController.StartNewGame` clears `SaveHub.PendingLoad` and loads the Game scene; `GameSession` then starts with the base map, the balance file's starting balance, the research start set and the default availability. The open change `game-play-map-selection` (#82) puts a New game screen (`NewGamePanel`, map cards, Start and Back) in front of that and hands the chosen map to the Game scene through `MapChoice.Pending`.

The values a difficulty touches already live in one place each:

- starting balance and every construction price: `balance.json` (`balance-parameters`), read once per session;
- daily arrivals: `visitor-arrivals`, season demand × day of week × reputation factor;
- weather: `WeatherPhysics` / `WeatherService` (`weather-service`), with the map's climate preset after #82;
- breakdown chance: `lift-condition` (0.5 % / 3 % / 10 % per running hour, from a saved random stream).

Money flows through the ledger (`finance-records`), debt through `debt-rules`, availability through `feature-availability`, `research-tree` and `area-unlocks`, and goals through `MilestoneSystem` (evaluated nightly and after builds).

## Goals / Non-Goals

**Goals:** a mode step before the map step; difficulty that is one set of multipliers read by the systems above; Normal equal to today bit for bit; scenarios as data with a win/lose check that reuses the milestone evaluation; a Sandbox that changes money, availability and debt only; setup saved with the game.

**Non-Goals:** new maps, achievements (#83), a scenario editor, changing difficulty mid-game, sandbox time tools, balance override files per difficulty.

## Decisions

### 1. `GameSetup` is part of the session

A `GameSetup` record (mode, `DifficultyValues`, optional `ScenarioState`) is created by the New game screen, handed to the Game scene next to the map choice (`GameSetupChoice.Pending`, like `MapChoice.Pending`), and passed to `GameSession` at creation. Systems read it from the session; nothing reads a global. A Continue without setup data gets `GameSetup.CareerNormal`.

*Alternative:* one balance override file per difficulty (the `balance-parameters` merge already exists). Rejected: demand, weather and breakdowns are not balance values, Custom would need 3⁵ combinations, and balance values must stay out of saves while difficulty must be saved.

### 2. Difficulty is five multipliers in one table

`Content/Resources/Game/difficulty.json` holds the three levels of each value (Easy / Normal / Hard). `DifficultyValues` stores the chosen *level* per value plus the resolved numbers; the save stores both, so tuning the table later doesn't change running games. Where they apply:

| Value | Applied in |
|---|---|
| Starting money | `GameSession` new-game init (after start-state load for empty starts only), rounded with `price-rounding` |
| Construction prices | the one build-price function every preview, card and booking uses (lift, building, option, slope, terrain work, land); Normal returns the unmultiplied value |
| Visitor demand | arrival generation, next to the reputation factor |
| Weather harshness | `WeatherPhysics`: precipitation factor, temperature offset and wind factor, stacked on the map climate preset |
| Breakdown rate | the per-minute breakdown roll in `MaintenanceSystem` / `LiftWearTable` |

Normal must be exact: every multiplier at 1 and offsets at 0 must be skipped or be identity in floating point, and a test compares the starter-resort daily report and a fixed-seed weather season against recorded pre-change output.

### 3. The New game screen becomes a small step flow

`NewGamePanel` gets steps: **Mode** → **Setup** (map cards from #82, resort name, difficulty) or **Scenario** (scenario cards, resort name). Next/Start and Back sit in the same footer. The difficulty control is a segmented row Easy / Normal / Hard / Custom; Custom expands five rows, each a three-segment control with its level and multiplier as text. All targets ≥ 44 × 44 px, cards scroll, design-system tokens only; run `mogul-design-critic` on the UXML/USS.

The resort name field uses the `resort-identity` rules and slug uniqueness; the suggested name is the one a new game gets today.

If #82 is not applied yet, the Setup step shows no map cards and uses `base`.

### 4. Scenarios are data plus a start save

`Content/Scenarios/ScenarioCatalogue.asset` lists `ScenarioEntry` (id, name, description, map id, difficulty levels, start save asset or none, goals, deadline). A prebuilt start is a normal `.mgl` made in the game on the scenario's map, committed as a binary asset; starting the scenario decodes it through the normal load path, then replaces the resort identity with the player's name and sets the setup. The start save's map checksum must match, or the catalogue test fails.

Goals reuse `MilestoneMetrics` plus two new metrics (balance, reputation). `ScenarioSystem` runs inside the milestone evaluation (nightly and after builds), computes every goal from one snapshot, and decides **won** when all are met. **Lost** is decided at the day change after the deadline date, or on the administration event from `debt-rules`. The outcome is latched; on outcome the game pauses (time controls set to Pause) and raises an event the UI turns into the outcome panel.

*Keep playing* clears the deadline (mode stays Scenario, outcome Won). *Try again* starts the same scenario with a slug-unique version of the name. A lost save opens on the lose panel and cannot be unpaused.

### 5. Sandbox is a ledger and availability switch

- **Money:** the ledger books every entry as usual but does not move the balance when the mode is Sandbox; affordability checks return true. The money pill shows "Unlimited". The balance stays at the start value, so Finance and Statistics still show income and expense lines.
- **Availability:** on start and on load, every feature is made available, every research node marked invented (no notifications) and every area unlocked.
- **Debt:** `debt-rules` and loans check the mode and do nothing in Sandbox; Bank and Research panels show a one-line note.
- Sandbox uses Normal difficulty and skips the first-lift tutorial (if that change has landed).

### 6. Saves

The save gets a `setup` section; `SaveFormat` version bumps and a migration writes Career + Normal levels for older saves. The save header gains the mode (and scenario name) so a save list can show it later; Continue itself is unchanged.

## Risks / Trade-offs

- **Normal drifts from today** through floating-point multiplications → identity shortcuts at Normal and the recorded-output test.
- **Many price call sites** may miss the construction multiplier → route all through the existing build-cost function; a test builds one of each type on Hard and compares preview, card and booking.
- **Prebuilt start saves go stale** as the save format or map changes → catalogue test loads every start save; migrations keep them loading; regenerate when the map checksum changes.
- **Rescue scenario tuning** may be impossible or trivial → a scripted play-through test for a win and a do-nothing run for a loss on each scenario.
- **Sandbox balance semantics** (balance never changes) may confuse Finance charts → acceptable; the charts show flows, and the pill says Unlimited.
- **Depends on #82** for the New game screen; the fallback in §3 keeps this change applicable alone.

## Open Questions

- What "optional free time controls" for Sandbox means (jump to a date, skip the off-season, freeze the weather); left out.
- Should Sandbox or Easy games earn achievements (#83)? Suggested: Sandbox none; `GameSetup` exposes the mode so #83 can decide.
- Final preset numbers and scenario targets, tuned with the starter-resort simulation.
- Should a *Snow-poor winter* scenario follow once snowmaking exists?
