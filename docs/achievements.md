# Achievements

Achievements are feats the player keeps across every game: they belong to the player's profile on this machine, not
to a resort. They are shown on the main menu (Achievements button and panel) and are raised as a notification in game
when one unlocks. How they differ from [milestones](milestones.md) is in §7.

The code is in `Mogul.Simulation.Achievements` (`AchievementCatalogue`, `AchievementMetrics`, `AchievementStore`,
`AchievementProfile`, `AchievementSystem`, `IAchievementPlatform`), wired into `GameSession.Achievements`
(`GameSession.Achievements.cs`). The profile is created by `AppRoot` and attached to the session by
`GameSceneController`. The panel is `Mogul.UI.MainMenu.AchievementsPanel`; the badge icons are in
`Content/UI/Icons/Achievements`.

## 1. Catalogue

`AchievementCatalogue.All` is a code-side table. Each row has a kebab-case id (stable: it is the key in the profile
file and on a platform), a name, a one-line description, a metric, a whole-number target, an optional lift kind, a
hidden flag and an icon id (the id itself by default). A target above 1 makes it a **counted** achievement with a
progress bar. Tests check the ids are unique and kebab-case, every target is positive and every icon id has a badge icon.

| Id | Name | Goal |
| --- | --- | --- |
| `first-lift` | Grand opening | Build your first lift. |
| `first-chairlift` | Off the ground | Build a fixed-grip chairlift. |
| `first-detachable` | Detached | Build a detachable chairlift. |
| `first-gondola` | Cabin fever | Build a gondola. |
| `first-cable-car` | Up in the air | Build a cable car. |
| `lifts-10` | Lift network | Run 10 lifts in one resort. |
| `summit` | Top of the world | Build a lift whose top station stands on the summit. |
| `slopes-20` | Piste planner | Build 20 slopes in one resort. |
| `first-black` | Black diamond | Build a black slope. |
| `daily-1000` | Busy day | Welcome 1,000 visitors in one day. |
| `season-10000` | Crowd puller | Welcome 10,000 visitors in one season. |
| `stars-5` | Five-star resort | Earn a resort value of 5 stars. |
| `reputation-90` | Household name | Reach a reputation of 90. |
| `no-breakdowns` | Clockwork | Run at least 3 lifts for a whole season without a breakdown. |
| `profitable-season` | In the black | End a season with a profit. |
| `balance-10m` | Taler tycoon | Hold Tl 10,000,000 in the bank. |
| `loan-repaid` | Debt free | Repay a bank loan in full. |
| `first-hotel` | Room with a view | Build your first hotel. |
| `rescues-100` | Safe hands | Let the ski patrol treat 100 injured visitors in one resort. |
| `all-areas` | The whole mountain | Unlock every area of the map. |
| `research-all` | Know-how | Complete every research project. |
| `seasons-5` | Old hand | Run one resort for 5 seasons. |
| `comeback` (hidden) | Comeback | End a season with a profit after a season with a loss. |
| `lifts-25` (hidden) | Lift empire | Run 25 lifts in one resort. |

A hidden achievement shows as "Hidden achievement" with a "?" badge and no progress until it unlocks.

## 2. Metrics

`AchievementMetrics.Measure` reads one number per metric from an `AchievementContext` (built from the session by
`AchievementContext.Of`): lifts (optionally of one kind), a top station in the summit band, slopes, black slopes,
today's visitors, this season's visitors, resort value stars, reputation, balance, loans repaid, all areas unlocked,
all research completed, seasons completed, hotels and rescues. Three counters that the session cannot read back are
kept in `AchievementCounters` and saved with the game: breakdowns this season, loans repaid and rescues.

The **season-end** metrics (`no-breakdowns`, `profitable-season`, `comeback`) are judged only when a season closes,
from `SeasonEndFacts` (lifts operated, breakdowns, profit and the previous season's profit).

## 3. Evaluation

`AchievementSystem.Evaluate` runs on every build event (lifts, slopes, buildings), once a game day, when a season
closes and once after loading. For each locked achievement it offers progress (counted ones; the best value is kept,
never lowered) and unlocks it when the target is reached. An unlock is permanent: demolishing the lift or losing the
money later does not take it back. A save never loses an unlock either, because unlocks live in the profile, not the
save. Evaluation is suspended while a save loads.

Each unlock raises a notification "Achievement unlocked: <name>" with the description (Info, no action). More than
three in one evaluation are grouped into one "<N> achievements unlocked" notification that lists their names.

## 4. Eligibility

A game counts for achievements unless it is marked ineligible. `GameSession.AchievementsEnabled` is saved with the game
(save format 48; older saves load as eligible). Two things turn it off for the rest of that resort, for good:

- **Debug cheats**: the HUD debug money buttons call `GameSession.DisableAchievements()` before they book the money.
  Debug invent and the other test helpers do not.
- **Sandbox games**: a sandbox game calls `GameSession.DisableAchievements()` when it starts. The sandbox setup
  (`game-play-new-game-setup`) is not built yet; this is the hook it will call.

An ineligible game still shows progress already earned in other games; it just never evaluates.

## 5. Profile file

The profile is `achievements.json` in the settings directory (next to the settings file), written by
`AchievementStore`:

```json
{ "formatVersion": 1, "achievements": { "first-lift": { "unlockedUtc": "2027-03-03T12:00:00Z", "bestProgress": 1 } } }
```

It is written atomically (a temporary file, then replace) once per evaluation that changed something (`Batch`). A
missing or unreadable file starts an empty profile; a malformed one is kept as `achievements.json.bad` and replaced by
an empty profile, with a warning in the log. Unknown ids are kept, so an older build does not drop newer unlocks.

## 6. Platform hook

`IAchievementPlatform` (`Unlock(id)`, `SetProgress(id, value, target)`) mirrors the profile to a store platform such
as Steam. The default is `LocalAchievementPlatform`, which does nothing. `AppRootOptions.AchievementPlatform` sets
another one. At start-up the profile pushes every unlock and every counted achievement's progress to the platform, so
a platform that was offline catches up; after that each unlock and progress change is forwarded. A platform that throws
is logged and never stops the game. The profile file stays the source of truth.

## 7. Achievements and milestones

| | Milestones | Achievements |
| --- | --- | --- |
| Belong to | One resort (saved in the game) | The player (profile file, every game) |
| Purpose | Direction in this resort | Feats to collect over many games |
| Reward | An in-game reward, claimed in the Goals panel | None in game; a badge on the main menu |
| Shown | Goals pill and Milestones panel in the HUD | Achievements panel on the main menu; a notification on unlock |
| Sandbox and cheats | Not affected by the achievements switch | Turned off for that resort |
