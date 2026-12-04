# Proposal

## Why

Once the Game scene shows a mountain, the player needs to see at a glance how the resort is doing: how much money they have, what the weather and snow are like, how many visitors are around, and what needs their attention. They also need one obvious place to start building. Today the Game scene (from `game-engine-scaffolding`) has only a Main menu button. Every MVP feature after this (drag-lift building, piste drawing, skier simulation, lift-pass income) needs this HUD to show its results and to start its tools, so it should land first.

## What Changes

- An **in-game HUD** over the 3D world in the Game scene, built from the design system (`surface-200` pills, `figure` numbers, `radius-pill`, `shadow-panel`), anchored to the screen edges inside the safe area, and working with mouse and touch.
- **Money pill (top left):** the player's current balance in Taler, for example `Tl 1,000,000`, with a short `ember` flash when money comes in and a clear sign when the balance is negative.
- **Weather pill (top right):** the current temperature and the snow depth high on the mountain and down in the valley, for example `−4 °C · 114 cm / 64 cm`. Each snow figure is labelled (Top / Valley) so it is clear without hover.
- **Visitors pill (top right, next to the weather pill):** the total number of visitors in the resort (including guests in their accommodation) and the number out on the slopes (skiing, queueing or riding a lift), each labelled (Resort / Slopes).
- **Notification drawer (top centre):** hidden while there is nothing to show. A new notification slides in as a single line (severity icon and title). Tapping it opens the drawer with the complete message. Notifications follow the severity rules in `docs/simulator.md` §10: Urgent and Warning stay until the player opens them; Info fades on its own after a few seconds. Several notifications queue up, with an unread count.
- **Build button (bottom centre):** tapping it folds up a row of build options: **Slopes**, **Lifts** and **Accommodation**. Tapping Build again folds the row away. Choosing an option starts that build tool. Options whose tool does not exist yet are shown disabled with "Coming soon". While a build tool is running, the Build button steps aside for the tool's own Confirm / Cancel controls.
- The HUD reads its values from read-only views of the resort state and a notification feed. Until the simulation exists, a placeholder source supplies fixed starting values (Tl 1,000,000, no visitors), and development builds get a debug command to raise sample notifications.
- The existing Game-scene **Main menu** button moves to the bottom-left corner so the top edge belongs to the HUD.

Out of scope: details panels behind the pills (weather panel, finance panel, visitor stats), today's income next to the balance, a notification history or log, "Show me" camera jumps and suggested fixes in notifications (they need the camera rig and the network checks), the build tools themselves, time and speed controls, overlays.

## Capabilities

### New Capabilities

- `game-hud`: the always-visible status read-outs over the game world (money, weather and snow, visitors): what each shows, how values are formatted and labelled, where they sit on screen and how they stay readable and touch-safe at every supported window shape.
- `player-notifications`: how notifications reach the player in the game: the top-centre drawer, its collapsed one-line and expanded full-message states, queueing and unread count, severity-driven lifetime and dismissal.
- `build-menu`: the entry point to building: the Build button, the fold-up row of build categories (Slopes, Lifts, Accommodation), how categories start or show as unavailable, and how the menu gives way while a build tool is active.

### Modified Capabilities

None. There are no accepted specs yet. The Game-scene Main menu button comes from `main-menu` in the in-flight change `game-engine-scaffolding`; its requirement does not fix a position, so moving it to the bottom-left needs no spec change.

## Impact

- **Depends on** `game-engine-scaffolding` (Unity project, Game scene, `Mogul.UI`, generated tokens, fonts, `AppRoot`, `ThemeService`, safe-area root). Implement after it.
- **Code:** `Mogul.Simulation` gains small read-only view contracts (resort status, notifications) with no logic behind them yet. `Mogul.UI` gains the HUD document (UXML/USS), its controllers, value formatters, the notification queue, the build-menu category registry and the placeholder status source. `Mogul.Tools` will register build tools against the registry in later changes.
- **Assets:** HUD icons (temperature, mountain top, valley, visitors, skier, severity icons, build categories) as vector images. The design system's icon set is still open, so these are drawn to its stated rule (2px line icons on a 24px grid) and replaced when a set is chosen.
- **Docs:** `docs/weather.md` §9 describes the HUD weather widget as sky icon, temperature and wind that opens the weather panel; it is updated to match this pill and to defer the panel. `docs/financial.md` §9 notes today's income as a later addition to the HUD.
- **Tests:** edit-mode tests for formatting and the notification queue; play-mode tests for layout, touch sizes, the drawer and the build menu.
