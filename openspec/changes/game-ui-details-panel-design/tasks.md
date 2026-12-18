# Tasks

## 1. Design system

- [x] 1.1 Add a *Details panel* component section to `design-system/mogul-design.md` (anatomy, tokens, type, spacing, sizing, anchoring, touch rules) as in design §1. Verify by reading it back against the *Dorfbahn* sketch and the token tables.
- [ ] 1.2 Add at least four details panel examples to the "In the game" section of `design-system/showcase.html` in the existing design: a building with facts and actions, a slope, a visitor, a lift with Upgrades and Certificate blocks, and a panel at its maximum height that scrolls. Verify in a browser in Day and Night, regenerate `showcase.pdf` if it is kept in sync, and update the design system artifact.

## 2. Panel sizing and colours

- [ ] 2.1 Find and remove the cause of the dark details panel body so it shows `surface-200` with `ink` text from the tokens in both themes (design §3). Verify with a PlayMode test that reads the resolved background colour of the panel body and the title bar in Day and Night and compares them with the token values.
- [ ] 2.2 Make the panel take its height from its content: `DetailsPanel.Layout()` sets `top`, `right`, `width` and `maxHeight` instead of `bottom`; update `DetailsPanel.uss`/`.uxml` so the body scrolls only past the maximum and the title bar and confirm strip never shrink (design §2). Verify with PlayMode tests: a panel with few facts is shorter than a lift panel with blocks; neither is taller than the free space; an overflowing panel scrolls and keeps its close button visible, at 1280×720 and every UI scale.

## 3. Compact rows

- [ ] 3.1 Update `DetailsRows` and `DetailsPanel.uss` for compact fact rows (14px `ink-muted` keys, semibold right-aligned values, `space-1` gap, no 44px min height), `h3` section headers and a `details-panel__control-row` class that keeps 44px for rows with controls (design §4). Verify with a PlayMode test that a fact row is shorter than 44 reference px and every button in the panel is at least 44×44.
- [ ] 3.2 Go through every `*DetailsContent.cs` and `*Block.cs` in `UI/Details/`: remove inline sizes, margins and font sizes that bypass the shared classes and move control rows to `details-panel__control-row`. Verify the existing details PlayMode tests (`DetailsPanelTests`, `StructureDetailsTests`, `LodgingDetailsTests`, `RetailDetailsTests`) pass, and record a screenshot of a lift, building, slope and visitor panel in the task notes.

## 4. Panels with the same look

- [ ] 4.1 Apply the compact rows to `StaffPanel` and `LiftPassesPanel`, keeping 44px on every button, field and stepper (design §5). Verify with their PlayMode tests and a hit-target check.
- [ ] 4.2 Apply the compact rows and type to `MilestonesPanel` while keeping its anchoring and 44px Claim buttons. Verify the milestones PlayMode tests, updated for "every control" instead of "every row", pass.

## 5. Verification

- [ ] 5.1 Run the full EditMode and PlayMode suites and check the details and HUD tests at every UI scale. Verify all pass.
