# Proposal

> GitHub issue: [#139 Explain what each land purchase requirement means and how to meet it](https://github.com/hexmasternl/mogul/issues/139)

## Why

The Expansion (Land) panel lists the requirements for the next area as bare labels and counts ("Lifts 1 / 2", "Best daily skiers 40 / 150", "Reputation 31 / 40"). Players don't know what each one means, what counts towards it or how to raise it, so buying land feels blocked for no clear reason. The rules behind the labels are not obvious: "Lifts" leaves out gondolas and cable cars, "Best daily skiers" is a one-day record of different lift riders, and reputation changes only overnight. On top of that, the reason under a disabled Buy land button is the generic "Meet every requirement first", although `expansion-panel` asks it to name the missing requirements.

## What Changes

- **Goal sentence per requirement.** Every requirement row says in plain words what to do, built from its kind, filter and target: "Build 2 lifts (tow, chair or detachable)", "Have 150 different skiers ride a lift on one day", "Reach a reputation of 40 (out of 100)", "Build 1 Maintenance garage".
- **Expandable "How to" hint.** Tapping or clicking a row expands it to show what counts and how to raise it; tapping again collapses it. No hover.
- **Action button.** An expanded lift, slope or building row offers **Open Build menu**; daily skiers and reputation rows offer **Open Statistics**.
- **Live context.** The daily skiers row also shows today's count so far; the reputation row shows its trend (rising, steady, falling).
- **Named missing requirements.** With unmet requirements, the text under Buy land lists what is still missing ("Still needed: 1 more slope, 110 more daily skiers, reputation +9"), replacing "Meet every requirement first".
- **Player-facing requirement texts** for every requirement kind (also buildings and research) live with the requirement definitions in the simulation, so the Milestones panel can reuse them.

No requirement, target or price changes.

## Assumptions & open questions

- **Assumption:** the "four milestones" in the issue are the four requirements of the Lower slopes offer in the Expansion panel, not the Goals / Milestones panel.
- **Assumption:** the problem is that the requirements are unexplained, not that they are too hard. Balance stays with the other open issues (#140, #141).
- **Assumption:** the action buttons open the Build menu or the Statistics panel at their default view; jumping to a category or tab is done only where those panels already allow it.
- **Assumption:** only one row is expanded at a time, and rows start collapsed every time the panel opens.
- **Open:** should the Lifts requirement also count gondolas and cable cars? Today it doesn't, and the hint says so. Changing the count is out of scope here.
- **Open:** should land requirements also show in the Goals / Milestones panel, or should a notification point new players to the Land panel?

## Capabilities

### New Capabilities

_None._

### Modified Capabilities

- `area-unlocks`: requirements gain a player-facing goal sentence, a "how to" hint and a "still missing" phrase per kind.
- `expansion-panel`: requirement rows show the goal sentence, expand to a hint with an action button, show today's skiers and the reputation trend; the disabled reason names the missing requirements.

## Impact

- **Code:** `Mogul.Simulation.Progression` (`AreaRequirement` texts, a missing-amount phrase on `RequirementProgress`); `Mogul.UI.Hud.ExpansionPanel` (+ `.uxml` / `.uss`) for the row layout, expansion, action buttons and reason text; wiring in `GameSceneController` to open the Build menu and Statistics panel from the Expansion panel.
- **Tests:** edit-mode tests for the texts per kind; play-mode tests for row expansion, the action buttons, the reason text and layout at 1280×720 and the largest UI scale.
- **Save format:** unchanged.
