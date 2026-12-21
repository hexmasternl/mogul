# Proposal

> GitHub issue: [#81 [Game] - New game setup: Career, Scenario and Sandbox modes with difficulty settings](https://github.com/hexmasternl/mogul/issues/81)

## Why

Every new game starts the same way: the same money, the same prices, the same demand and no choice of how to play. Game plan §13 calls Mogul a sandbox with goals, and §16 still asks about scenarios. Players who want a gentler or a harder start, a finite challenge they can win or lose, or a free building toy have nothing to pick. The values that make a game easier or harder already sit in one place each (balance file, arrivals, weather, lift condition), so modes and difficulty cost a setup screen, a few multipliers and a goal check, not new systems.

## What Changes

- **New game setup:** the New game screen (added by `game-play-map-selection`) starts with a mode choice: **Career**, **Scenario** or **Sandbox**. Career and Sandbox then show the map cards, a **resort name** field and (Career only) a **difficulty** choice; Scenario shows a list of scenario cards. **Back** steps back, **Start** begins the game. Touch-ready: cards and buttons, 44 × 44 px targets, everything visible as text.
- **Career** is today's game, unchanged, and stays the default.
- **Difficulty:** presets **Easy**, **Normal** and **Hard**, plus **Custom**, setting five values: starting money, construction prices, visitor demand, weather harshness and breakdown rate. **Normal** equals today's game exactly. The values are multipliers on top of `balance.json` and the existing rules, chosen once at the start and fixed for the game.
- **Scenarios:** a data catalogue. Each scenario has a name, description, map, fixed difficulty, a start state (an empty valley, or a prebuilt resort from a committed start save), goals and a deadline date. Goals use the milestone metrics plus balance and reputation. All goals met before the deadline wins; the deadline passing or the resort going into administration loses. A win/lose screen lists the goals with their results and offers **Keep playing** (after a win), **Try again** and **Main menu**. Goals and the deadline are shown in the Goals panel.
- **Two scenarios ship:** *Rescue a failing resort* (prebuilt resort in debt with low reputation) and *Five thousand skiers* (empty valley, 5,000 daily visitors within 3 seasons).
- **Sandbox:** money is never charged (the money pill reads "Unlimited"), every feature is available, every area is unlocked, research is not needed and debt rules don't apply. Milestones still track progress.
- **Saved with the game:** mode, difficulty values, scenario id, goal progress and outcome. Saves from before this change load as Career, Normal.

Out of scope: new maps (`game-play-map-selection`, #82), achievements (#83), a scenario editor or user-made scenarios, changing difficulty during a game, sandbox time tools, a *Snow-poor winter* scenario (a good fit once `game-play-snowmaking` lands).

This is post-MVP work (game plan §15 has no modes or difficulty).

## Capabilities

### New Capabilities

- `new-game-setup`: the mode step of the New game screen, the resort name and difficulty steps, starting a game with the chosen setup, and saving that setup with the game.
- `game-difficulty`: the difficulty presets and Custom, the five values, and how each value changes the game.
- `game-scenarios`: the scenario catalogue, start states, goals, deadline, win and lose rules, the goals in the Goals panel and the win/lose screen.
- `sandbox-mode`: unlimited money, everything available and unlocked, no debt, and how the HUD shows it.

### Modified Capabilities

- `feature-availability`: "Starting availability" adds that a Sandbox game starts with every feature available.
- `lift-condition`: "Random breakdowns" scales the breakdown chances by the game's breakdown rate (Normal keeps 0.5 % / 3 % / 10 %).
- `visitor-arrivals`: "Reputation scales arrivals" also multiplies arrivals by the game's visitor demand.
- `save-game`: "Saves contain the full game state" adds the game setup (mode, difficulty, scenario state).

## Impact

- **Depends on** `game-play-map-selection` (New game screen, map cards, `MapChoice.Pending`). If it is not applied first, this change adds the New game screen itself with only the base map.
- **Simulation:** a `GameSetup` (mode, difficulty values, scenario id) handed to `GameSession` at creation; build-cost, starting-balance, arrival, weather and breakdown code read their multiplier from it; a scenario system evaluates goals with the milestone evaluation; the ledger skips charges in Sandbox.
- **UI:** New game screen gains mode, name and difficulty steps and scenario cards; a win/lose panel; Goals panel gains a scenario section; money pill shows "Unlimited" in Sandbox.
- **Content:** a scenario catalogue and one committed start save for *Rescue a failing resort* under `Content/Scenarios/`.
- **Saves:** new setup section; format version bump with a migration that fills Career, Normal for older saves.
- **Related:** #83 achievements (whether Sandbox or Easy games may earn them), `game-play-first-lift-tutorial` (runs in Career only, not in scenarios with a prebuilt resort or in Sandbox unless asked).

## Assumptions & open questions

- Assumed: Career is today's game and the default; Normal changes nothing, so balance tests and the starter-resort simulation keep passing.
- Assumed: difficulty is chosen once and cannot change during the game.
- Assumed: difficulty values are multipliers on top of `balance.json`, not override files; the balance file stays the single source and stays out of the save.
- Assumed: scenarios fix their own map and difficulty; the player only names the resort.
- Assumed: a prebuilt start state is a committed save made with the normal game, loaded and then renamed.
- Assumed: after a win the game continues as free play; after a loss the player can try again or leave, and a lost save opens on the lose screen.
- Assumed: Sandbox plays at Normal for demand, weather and breakdowns; the tutorial does not start in Sandbox.
- Open: what "optional free time controls" for Sandbox should mean (jump to a date, skip the off-season, freeze the weather); left out for now.
- Open: should Sandbox or Easy games earn achievements (#83)? Suggested: Sandbox earns none.
- Open: final preset numbers and scenario targets, to be tuned with the starter-resort simulation.
