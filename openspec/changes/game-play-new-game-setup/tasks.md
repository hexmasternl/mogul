# Tasks

## 1. Game setup and saves

- [x] 1.1 Add `GameSetup` (mode, `DifficultyValues`, optional `ScenarioState`) with `GameSetup.CareerNormal`, pass it to `GameSession` at creation and through `GameSetupChoice.Pending` to the Game scene (design §1); verify with an EditMode test that a session created without a setup reports Career, Normal.
- [x] 1.2 Add the `setup` section to the save, bump the save format version with a migration that writes Career + Normal for older saves, and put the mode in the save header (design §6); verify with tests for spec "Setup round trip", "Older save" and that every committed test save still loads.

## 2. Difficulty

- [x] 2.1 Add `Content/Resources/Game/difficulty.json` with the three levels of the five values, its loader and check, and `DifficultyValues` storing levels and resolved numbers (design §2); verify with a test that the shipped table matches the spec table and a broken table is reported.
- [x] 2.2 Apply starting money and construction prices through the new-game init and the shared build-price function (lifts, buildings, options, slopes, terrain work, land); verify with tests for "Easy start", "Hard T-bar" and one build of each type on Hard where preview, card and booking agree.
- [x] 2.3 Apply visitor demand in arrival generation and breakdown rate in the breakdown roll; verify with tests for "Fewer visitors on Hard", "Easy demand", "Easy lifts" and "Hard breakdown rate".
- [x] 2.4 Apply weather harshness in `WeatherPhysics` (precipitation, temperature offset, wind) on top of the map climate preset; verify with a fixed-seed season test for "Harsh season" and that Mild and Harsh stay deterministic.
- [x] 2.5 Add the "Normal changes nothing" test: the starter-resort daily money report and a fixed-seed weather season on Normal equal recorded pre-change output.
- [x] 2.6 Show the game's difficulty (preset name and five levels, read-only) in the Resort settings panel; verify with a UI test for "Shown in settings" and run `mogul-design-critic` on the changed UXML/USS.

## 3. New game screen

- [x] 3.1 Turn `NewGamePanel` into a step flow: Mode step (Career, Scenario, Sandbox cards, Career selected, Next, Back to main menu) and Setup step (map cards when #82 is applied, otherwise `base`; resort name field; difficulty for Career only) (design §3); verify with UI tests for "Mode cards", "Back to the main menu", "Career setup" and "Sandbox setup has no difficulty".
- [x] 3.2 Add the resort name field with the resort-identity rules and slug check, and the difficulty control (Easy / Normal / Hard / Custom, Custom expanding five three-level rows with their values as text); verify with tests for "Valid name", "Slug already used", "Preset fills every value" and "Custom mix".
- [x] 3.3 Start the game with the chosen setup; verify with a PlayMode test for "Hard career".
- [x] 3.4 Add keyboard extras (arrows, Enter, Escape steps back), 44 × 44 px targets and scrolling at 1280 × 720; verify by playing the flow with touch simulation only and keyboard only ("Touch only", "Escape steps back"), and run `mogul-design-critic` on the new UXML/USS.

## 4. Scenarios

- [x] 4.1 Add `ScenarioCatalogue` / `ScenarioEntry` and the catalogue check (unique ids, known map, start save present and on the right map checksum, at least one goal) (design §4); verify with a test for "Catalogue check".
- [x] 4.2 Add the balance and reputation goal metrics and `ScenarioSystem` inside the milestone evaluation, with won when all goals are met at once, lost at the day change after the deadline or on administration, outcome latched; verify with tests for "Balance goal", "Won", "Not all at once", "Deadline passes" and "Administration".
- [x] 4.3 Add the Scenario step to the New game screen (scenario cards with name, description, map, difficulty, deadline; resort name) and start a scenario from an empty start or a start save renamed to the player's resort; verify with tests for "Scenario list" and "Scenario start".
- [x] 4.4 Add the outcome panel (won/lost, reason, goals with final values, date; Keep playing, Try again, Main menu) that pauses the game, and reopen the lose panel when a lost save loads; verify with tests for "Keep playing after a win", "Try again" and "Continue a lost scenario", and run `mogul-design-critic` on it.
- [x] 4.5 Add the scenario section to the Goals panel (name, deadline and days left, goals with bar and text); verify with a UI test for "Progress visible" and run `mogul-design-critic` on it.
- [x] 4.6 Create *Five thousand skiers* and *Rescue a failing resort* (build the rescue start save in the game: lifts and buildings, negative balance, reputation below 50; commit it under `Content/Scenarios/`); verify with tests for "Rescue start state", a do-nothing run that loses each scenario, and a scripted play-through that wins each ("Can be won"); tune targets if needed.
- [x] 4.7 Add the scenario state save round trip; verify with a test for the game-scenarios "Round trip" scenario.

## 5. Sandbox

- [x] 5.1 Make the ledger book entries without moving the balance and allow every purchase in Sandbox, and show "Unlimited" in the money pill (design §5); verify with tests for "Expensive build" and "HUD".
- [x] 5.2 On Sandbox start and load, make every feature available, every research node invented without notifications and every area unlocked, with a note in the Research and Land panels; verify with tests for "Build menu", "Whole map open" and the feature-availability "Sandbox game" scenario.
- [x] 5.3 Switch off debt rules and loans in Sandbox with a note in the Bank panel, record milestone Taler rewards as income without moving the balance, and skip the first-lift tutorial if it exists; verify with tests for "No warnings", "Visitors still judge the resort" and "Tutorial skipped".

## 6. Integration and docs

- [ ] 6.1 Play one game of each mode (Career Hard, Sandbox, each scenario until it ends), save and continue each, and fix anything that ignores the setup.
- [ ] 6.2 Update `docs/game-plan.md` §13 (modes, scenarios) and §16 (scenarios decided), `docs/financial.md` (difficulty multipliers, Sandbox money), `docs/milestones.md` (scenario goals) and `docs/engine.md` §7 (save setup section); verify the docs name the modes, the difficulty table and the two scenarios.
