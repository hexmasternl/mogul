# Design

## Context

Milestones (`docs/milestones.md`) already show the pattern for "a table of goals measured from the game": a code-side catalogue, a metric context over `GameSession`, evaluation every night and after builds, and notifications through the pill. Achievements reuse that pattern but differ in three ways: they are stored per player profile instead of per save, they have no in-game reward, and they must map onto platform achievements later. The player profile already has a home: `SettingsStore` writes `settings.json` to `Application.persistentDataPath` through a temp file.

## Goals / Non-goals

Goals: a checked catalogue of at least 20 achievements, unlocks that survive every game and restart, a clear main-menu panel, a platform seam, and a way to keep sandbox and cheated games out.

Non-goals: a Steam implementation, cloud sync, several profiles, rewards, in-game achievement UI.

## 1. Catalogue

`AchievementCatalogue.All` is an ordered, read-only list of `AchievementDefinition`:

| Field | Meaning |
| --- | --- |
| `Id` | Stable kebab-case id, used as the platform API name. Never reused or renamed once shipped. |
| `Name`, `Description` | Player-facing text. |
| `IconId` | Name of the badge icon sprite. |
| `Condition` | A metric (see §2) and a comparison, or a named season-end check. |
| `Target` | Whole-number target; `> 1` makes the achievement *counted* (progress is shown). |
| `Hidden` | Name and description are masked until unlocked. |

A catalogue test checks: ids unique and kebab-case, at least 20 rows, every metric known, every target ≥ 1, every icon present, at least two hidden rows.

## 2. Metrics

`AchievementContext.Of(GameSession)` gives read access, like `MilestoneContext`. Metrics are evaluated as "value ≥ target" unless stated.

| Metric | Measured from |
| --- | --- |
| Lifts of kind | Built lifts of a kind (tow, fixed-grip chair, detachable, gondola, cable car), or all. |
| Top station in summit band | 1 when a built lift's top station stands in the current map's summit band. |
| Slopes | Built slopes; optionally of a difficulty (black). |
| Daily visitors | Same count as the milestone metric. |
| Season visitors | Distinct visitor arrivals in the current season year (from `resort-statistics` day entries). |
| Resort value stars | Current star rating. |
| Reputation | Current reputation. |
| Balance | Current balance in Taler. |
| Loans repaid | Bank loans fully repaid in this game. |
| Areas unlocked | Unlocked areas; "all" compares against the map's area count. |
| Research completed | Completed research projects; "all" compares against the tree size. |
| Seasons completed | Season ends reached in this game. |
| Hotels | Built hotels. |
| Rescues | Injured visitors treated by the ski patrol in this game. |

Season-end checks (evaluated only at the season end, on the season that just ended):
- **No breakdowns:** at least 3 lifts operated during the season and none broke down.
- **Profitable season:** season profit > 0.
- **Comeback:** season profit > 0 after the previous season had a loss.

## 3. Launch set (starting values)

| Id | Name | Condition | Hidden |
| --- | --- | --- | --- |
| `first-lift` | Grand opening | Lifts ≥ 1 | |
| `first-chairlift` | Off the ground | Fixed-grip chairlifts ≥ 1 | |
| `first-detachable` | Detached | Detachable chairlifts ≥ 1 | |
| `first-gondola` | Cabin fever | Gondolas ≥ 1 | |
| `first-cable-car` | Up in the air | Cable cars ≥ 1 | |
| `lifts-10` | Lift network | Lifts ≥ 10 | |
| `summit` | Top of the world | Top station in summit band | |
| `slopes-20` | Piste planner | Slopes ≥ 20 | |
| `first-black` | Black diamond | Black slopes ≥ 1 | |
| `daily-1000` | Busy day | Daily visitors ≥ 1,000 | |
| `season-10000` | Crowd puller | Season visitors ≥ 10,000 (counted) | |
| `stars-5` | Five-star resort | Stars ≥ 5 | |
| `reputation-90` | Household name | Reputation ≥ 90 | |
| `no-breakdowns` | Clockwork | Season end: no breakdowns | |
| `profitable-season` | In the black | Season end: profit | |
| `balance-10m` | Taler tycoon | Balance ≥ Tl 10,000,000 | |
| `loan-repaid` | Debt free | Loans repaid ≥ 1 | |
| `first-hotel` | Room with a view | Hotels ≥ 1 | |
| `rescues-100` | Safe hands | Rescues ≥ 100 (counted) | |
| `all-areas` | The whole mountain | All areas unlocked | |
| `research-all` | Know-how | All research completed | |
| `seasons-5` | Old hand | Seasons completed ≥ 5 (counted) | |
| `comeback` | Comeback | Season end: comeback | yes |
| `lifts-25` | Lift empire | Lifts ≥ 25 | yes |

24 achievements, two hidden. Names, targets and the list are tuned after playtests. An achievement whose system does not exist yet in a build is not added until it does; the catalogue test's "at least 20" must still hold.

## 4. Evaluation and unlocking

`AchievementSystem` lives on the game session and evaluates at the milestone moments (every night after the milestones; straight after a lift, slope or building is built) and once at each season end for the season-end checks. It walks the catalogue in order, so the same state always gives the same result.

- Not evaluated while a save is restored; evaluated once after restore.
- Not evaluated when the game is ineligible (§6).
- For a counted achievement the current value is offered to the profile as progress; the profile keeps the maximum.
- When the condition holds and the profile does not have the id yet, the profile records the unlock with the current UTC date, the platform is told, and a notification is raised.
- Already unlocked ids are skipped, so an unlock happens at most once per profile.

## 5. Player profile store

`AchievementStore` reads and writes `achievements.json` in the same directory as `settings.json`, with the same temp-file-and-replace write. Content: a format version, and per id `unlockedUtc` (nullable) and `bestProgress`. Unknown ids are kept on rewrite (a downgrade does not lose unlocks); missing ids start locked. A missing, unreadable or malformed file is read as empty; a malformed file is first copied to `achievements.json.bad` so it is not silently overwritten. Writes happen on unlock and on progress increases at most once per evaluation.

`AchievementProfile` (an `AppRoot` service like `SettingsService`) owns the loaded state and is shared by the main menu and the game scene.

## 6. Eligibility

`GameSession.AchievementsEnabled` (default true) is saved. It becomes false:
- at game start when the new-game setup (#81) chooses sandbox mode;
- the first time a developer debug cheat changes the game (today: the debug money buttons), and stays false.

Once false it never becomes true again for that game. Older saves without the field load as true. `SaveFormat.Current` is bumped by one.

## 7. Notification

An unlock raises an Info notification titled "Achievement unlocked: <name>" with the description as the message and no action. More than 3 unlocks in one evaluation raise one "<N> achievements unlocked" notification listing the names.

## 8. Platform interface

```csharp
public interface IAchievementPlatform
{
    void Unlock(string id);
    void SetProgress(string id, int value, int target);
}
```

`LocalAchievementPlatform` does nothing (the local file is the source of truth). At startup, `AchievementProfile` calls `Unlock` for every unlocked id and `SetProgress` for every counted one, so a platform added later is brought up to date. Platform calls never throw into the game; failures are logged.

## 9. Achievements panel

The main menu gains an **Achievements** button between Continue and Settings. It opens a full-height panel over the menu (the menu background keeps running):

- Title bar "Achievements" with the count "7 / 24 unlocked" and a Back button.
- A scrolling list in catalogue order. Unlocked rows are not moved to the top, so each row keeps its place.
- Row: badge icon (48 px), name, description, and on the right: the unlock date for unlocked rows; a lock icon and dimmed text for locked rows; a progress bar with "4,120 / 10,000" for counted locked rows.
- Hidden locked rows show a "?" badge, the name "Hidden achievement" and the description "Keep playing to discover it."
- State is shown by icon and text, never by colour alone.
- Rows are at least 64 reference px high; Back is at least 44×44 px; the list scrolls by wheel, scroll bar and touch drag. Escape is an optional shortcut for Back.

Design-system tokens only; the `mogul-design-critic` agent reviews UXML, USS and the badge icons.

## Risks / trade-offs

- **Cheat detection is coarse:** only debug cheats and sandbox are caught; editing the JSON file is possible. Acceptable offline; a store platform has its own checks.
- **Metric drift:** achievement metrics reuse simulation counts; a later change to a count's meaning changes the achievement. The catalogue test pins the metric names, and statistics changes should mention achievements.
- **Ordering with #81 and map selection:** eligibility works without #81 (always on); the summit-band metric uses fixed base-map values until map selection lands.
