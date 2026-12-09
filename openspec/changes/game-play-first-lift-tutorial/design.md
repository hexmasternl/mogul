# Design

## Context

New games start paused (`time-controls`), closed to public (`resort-opening`) and empty; guests only come once the resort has a ski loop and an apartment, hotel or parking lot. Game plan §5 and §15 item 7 ask for a guided first-lift tutorial. Everything the tutorial needs to observe already exists as events or state:

- `GameSession`: `TowLiftBuilt`, `GondolaLiftBuilt`, `CableCarBuilt` and the chairlift build events, `SlopeBuilt`, `ApartmentBuilt`, `HotelBuilt`, `ParkingLotBuilt`, `ResortOpenChanged`.
- UI: `BuildMenuController` (row open), `BuildToolRegistry.ActiveToolChanged`, `BuildStepBar` (`Confirmed`, `Back`, `Cancelled`), `SpeedControlsController.Changed`, `CameraRig` (view changes, `FocusOn(float2)`), `ResortMenuController.AddEntry`.
- Settings: `GameSettings` (immutable, `With…` methods) and `SettingsStore`.
- Saving: `SaveSnapshot`, `SaveFormat.Current` = 21 with `Migrations`.

## Goals / Non-Goals

**Goals:** a data-driven tutorial runner reusable for later tutorials; the first-lift tutorial as its first content; touch-safe guide card and highlights; skip, replay, preference and saving.

**Non-Goals:** blocking or dimming UI (a "spotlight" mask), scripted camera moves beyond Show me, voice-over, rewards, tutorials for other features.

## Decisions

### 1. Plain C# runner in `Mogul.Simulation.Tutorial`

`TutorialDefinition` (id, ordered `TutorialStep`s) and `TutorialStep` (id, title and instruction text keys, `TutorialAction` that completes it or `None` for button-only cards, highlight target ids, optional spot id). `TutorialRun` holds the definition id, current index, a `HashSet<TutorialAction>` of done actions and a collapsed flag. `TutorialRun.Record(action)` adds the action and advances while the current step's action is in the set. Pure C#, so the whole step logic, including out-of-order actions, is edit-mode tested.

*Alternative:* steps as predicates over game state ("a lift exists"). Rejected: a replay in a developed resort would skip every build step, and "earlier actions do not count" is easier to test with an action log.

### 2. Actions come from one adapter

`TutorialActionSource` (UI layer) subscribes to the events listed above and translates them to `TutorialAction` values: `CameraMoved`, `BuildRowOpened`, `LiftToolStarted`, `BaseStationConfirmed`, `LiftBuilt`, `SlopeBuilt`, `ReadyAccommodationBuilt` (apartment, hotel, parking lot), `ResortOpened`, `ClockStarted`. `CameraMoved` fires once the view's focus, distance, yaw or pitch has changed beyond a small threshold from the run's start, so a jitter does not count. `BaseStationConfirmed` comes from the lift tools' step bar Confirm in step 1; a lift build event records both `BaseStationConfirmed` and `LiftBuilt`, which covers tools with other flows (chairlifts, gondolas). Only the adapter knows about game types; the runner stays generic.

### 3. Highlights by element name

Each step lists highlight targets as an ordered fallback chain of `VisualElement` names, for example step 3: `build-option-lifts` → `build-button`. The overlay highlights the first one that is shown (`resolvedStyle.display != None`, in the panel, non-zero size). It is a `picking-mode="Ignore"` layer on top of the HUD that draws a ring (2 px `gold` outline with a `dusk` outer line, so it reads on both themes and without colour) and an arrow, repositioned on `GeometryChangedEvent` of the target. Step 8's chain is `open-to-public-switch` → `resort-pill`; step 3's second stage highlights the Button lift card once the type choice is shown.

### 4. Guide card placement

The card sits on the left edge, vertically below the top-left HUD group, max width 320 reference px, and collapses to a chip on the same edge. The Build button, build row and step bar are bottom-centre, so a left-edge card stays clear of them; a layout test checks bounds at 1280×720 to 3840×2160, 4:3 to 21:9, all UI scales. If a panel on the left (Resort value, Milestones, Research) opens, the card collapses to its chip automatically and reopens when the panel closes.

### 5. Suggested spot as content

`TutorialSpots` ScriptableObject under `Content/Tutorial/` holds terrain positions for the base station, top station, slope start/end and apartment, picked on the committed base map near the start village. A play-mode test builds the Button lift and apartment at those spots on a new game to prove they are valid; if the base map is regenerated the test fails, flagging the spot. The marker is a simple world-space billboard with a text label (design-system tokens), not part of the save.

### 6. Starting and replay

`GameSceneController` asks `TutorialService` on scene start: new game and `TutorialOnNewGames` On → start the first-lift run. Continue → restore the saved run, if any. The Resort menu's Tutorial entry calls `TutorialService.Restart("first-lift")`. Finish and Skip set the preference Off through `SettingsService`.

### 7. Saving

`SaveSnapshot.Tutorial` is an optional record `{ id, step, done[], collapsed }` with action names as strings (stable across enum reorders). `SaveFormat.Current` becomes the next free version (22 unless another change takes it first); the migration step adds nothing (absent = no run). Unknown step or action names on load end the run rather than failing the load.

## Risks / Trade-offs

- [Element names drift and a highlight silently disappears] → a play-mode test walks the whole tutorial and asserts each step's highlight resolves to a shown element.
- [Card covers something on very small or portrait screens] → automatic collapse when left panels open, plus the layout test; the chip is small.
- [Player cannot afford a step after a replay] → accepted; the build tools already show price feedback. Skip is always available.
- [Save format version collides with other open changes] → take the next free number when applying, as other changes do.

## Migration Plan

Older saves load without a run. The new preference defaults to On, so existing players see the tutorial on their next new game once; this is acceptable for a pre-release game.

## Open Questions

- Should Finish grant a reward (money or reputation)?
- Should the closing card wait for the first lift pass sale?
- Exact spot coordinates (task 6.1).
