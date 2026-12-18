# Tasks

## 1. Design system

- [x] 1.1 Add a *Details panel* component section to `design-system/mogul-design.md` (anatomy, tokens, type, spacing, sizing, anchoring, touch rules) as in design §1. Verify by reading it back against the *Dorfbahn* sketch and the token tables.
- [x] 1.2 Add at least four details panel examples to the "In the game" section of `design-system/showcase.html` in the existing design: a building with facts and actions, a slope, a visitor, a lift with Upgrades and Certificate blocks, and a panel at its maximum height that scrolls. Verify in a browser in Day and Night, regenerate `showcase.pdf` if it is kept in sync, and update the design system artifact.

## 2. Panel sizing and colours

- [x] 2.1 Find and remove the cause of the dark details panel body so it shows `surface-200` with `ink` text from the tokens in both themes (design §3). Verify with a PlayMode test that reads the resolved background colour of the panel body and the title bar in Day and Night and compares them with the token values.
  - Notes: the dark body did not reproduce on this branch. In Day and Night the panel resolves to `surface-200`, the title bar to `dusk`, the title to `gold` and the values to `ink`, and nothing in the body paints over the panel (`DetailsPanelDesignTests.Colours_FollowTheTokens_InDayAndNight` checks every visible fill outside controls). The bug that did show was a squashed title bar (title cut off, close button overlapping it), fixed with `flex-shrink: 0` on the header. Captures: `game/Logs/details-lift-day.png`, `details-lift-night.png`.
- [x] 2.2 Make the panel take its height from its content: `DetailsPanel.Layout()` sets `top`, `right`, `width` and `maxHeight` instead of `bottom`; update `DetailsPanel.uss`/`.uxml` so the body scrolls only past the maximum and the title bar and confirm strip never shrink (design §2). Verify with PlayMode tests: a panel with few facts is shorter than a lift panel with blocks; neither is taller than the free space; an overflowing panel scrolls and keeps its close button visible, at 1280×720 and every UI scale.
  - Notes: `Layout()` sets `top`, `right`, `width` and `maxHeight` (only when they change); the header and confirm strip don't shrink, the body does and scrolls. Pixel snapping can make a panel 0.5 px taller than `maxHeight`, so the tests allow 1 px.

## 3. Compact rows

- [x] 3.1 Update `DetailsRows` and `DetailsPanel.uss` for compact fact rows (14px `ink-muted` keys, semibold right-aligned values, `space-1` gap, no 44px min height), `h3` section headers and a `details-panel__control-row` class that keeps 44px for rows with controls (design §4). Verify with a PlayMode test that a fact row is shorter than 44 reference px and every button in the panel is at least 44×44.
  - Notes: controls use a 48 px minimum (`details-panel__control`), not 44: at 85 % UI scale layout snaps to physical pixels and shaved 44 px buttons to 42.9 px. The design system now says so.
- [x] 3.2 Go through every `*DetailsContent.cs` and `*Block.cs` in `UI/Details/`: remove inline sizes, margins and font sizes that bypass the shared classes and move control rows to `details-panel__control-row`. Verify the existing details PlayMode tests (`DetailsPanelTests`, `StructureDetailsTests`, `LodgingDetailsTests`, `RetailDetailsTests`) pass, and record a screenshot of a lift, building, slope and visitor panel in the task notes.
  - Notes: inline sizes, margins, bold and colours moved to shared classes (`details-panel__control`, `__strong`, `__item`, `__group`, `__icon`, `__bar`, `__bar-fill`, swatch check classes); control rows get `details-panel__control-row`. EditMode tests that read inline sizes now check the class; the PlayMode design test measures the real size. Screenshots (1280×720, Day and Night): `game/Logs/details-3.2-{lift,building,slope,visitor}-{day,night}.png`, from `DetailsPanelDesignTests.Screenshots_OfALift_ABuilding_ASlope_AndAVisitor`.

## 4. Panels with the same look

- [x] 4.1 Apply the compact rows to `StaffPanel` and `LiftPassesPanel`, keeping 44px on every button, field and stepper (design §5). Verify with their PlayMode tests and a hit-target check.
  - Notes: both keep their own anchoring (the design system's table now says so). Their rows use `details-panel__row` / `details-panel__control-row`, steppers and buttons `details-panel__control`. `LiftPassesPanelTests.AtTheLargestScale_…(1440)` fails, but identically on `development` (pre-existing).
- [x] 4.2 Apply the compact rows and type to `MilestonesPanel` while keeping its anchoring and 44px Claim buttons. Verify the milestones PlayMode tests, updated for "every control" instead of "every row", pass.
  - Notes: rows are a compact title row (Claim or the claimed date on the right) and a detail row in the `label` style; separators between milestones dropped in favour of `space-2`. Close button shares `details-panel__close`.

## 5. Verification

- [x] 5.1 Run the full EditMode and PlayMode suites and check the details and HUD tests at every UI scale. Verify all pass.
  - Notes: EditMode 4,385 run, all passed (3 shards, 20 min; two placement timing tests failed only under the parallel load and passed alone). PlayMode 980 run, 945 passed: the 15 failures (Ski school presentation, Research panel, Resort value, Lift passes overlap at 1440, visitor feed, speed controls save) fail identically on `development` and predate this change; two more passed when rerun alone. The details-related classes (DetailsPanelDesign, DetailsPanel, StructureDetails, LodgingDetails, RetailDetails, Milestones, LiftPasses, VisitorInspect) were rerun after the design critic fixes: only the two pre-existing failures remain. A final full PlayMode run after the last fixes was stopped on request.
