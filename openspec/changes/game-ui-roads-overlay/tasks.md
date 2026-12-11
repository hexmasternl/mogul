# Tasks

## 1. Tokens and icon

- [x] 1.1 Add the `road`, `service-road` and `overlay-dim` tokens with Day and Night values to `design-system/tokens.json`, document them in `design-system/mogul-design.md`, regenerate the USS tokens, and add the `hud-icon--road` icon and its USS class (design §5). Verify with an edit-mode test that both themes define the three tokens and that `road` has a contrast ratio of at least 3:1 against `snow` in each theme.
  - Notes: `road` #2b3644 / #4f5d70 (about 12:1 and 6.7:1 against `snow`), `service-road` #b86e12 / #e0962a (amber), `overlay-dim` #0d2a4a / #03080f (a dark tint in both themes, since Night `ink` is light; used at 25 %). USS regenerated with `-executeMethod Mogul.Editor.Tokens.TokenStylesheetGenerator.GenerateMenu`. Icons `road.svg` and `service-road.svg` with `hud-icon--road` and `hud-icon--service-road`; the three tokens also go into `OverlayTokens.Values` (kept in step with the USS by an existing test). Test `DesignTokenTests.TheRoadsOverlayTokens_AreThemed_AndRoadStandsOutAgainstSnow`; tests written, run in final session pass.

## 2. Simulation side

- [x] 2.1 Add `MapOverlayIds.Roads = "roads"` and the Roads legend in `OverlayLegends` ("Road" — "Drivable, 6 m", `road` token, road icon; "Service road" — "Groomers only", `service-road` token, its own icon, hatched) plus the dim palette entry (design §2). Verify with an edit-mode test that the legend has the two bands with distinct icons and labels.
  - Notes: `OverlayLegends.Roads` (Road 85 %, Service road 60 % hatched, icons `hud-icon--road` / `hud-icon--service-road`) and `OverlayLegends.RoadsPalette` (Dimmed `overlay-dim` at 25 % first, then the two bands). Test `RoadsOverlayLegendTests` (in `Viewing/RoadsOverlayTests.cs`, committed with 2.2 since the file also holds the raster tests); tests written, run in final session pass.
- [x] 2.2 Add `RoadRaster` in `Simulation/Viewing` that marks the cells of a polyline of a given width on a cell grid by the centre-distance rule and the centre-line walk (design §3). Verify with edit-mode tests: a straight 6 m road along x marks exactly the cells within 3 m of its centre line; a 45° diagonal leaves no gap along its centre line; a 1 m wide polyline still marks every cell its centre line crosses; nothing outside the grid is written.
  - Notes: `RoadRaster.Mark` (bounding box per segment by the centre-distance rule, then a grid walk along the centre line). Tests `RoadRasterTests` (straight 6 m road, 45° diagonal, 1 m polyline, writes outside the grid); tests written, run in final session pass.

## 3. Overlay

- [ ] 3.1 Add `Presentation/Overlays/RoadsOverlay.cs` (a `TerrainTintOverlay` on a 2 m grid) that fills every cell as Dimmed, the service road from the map cover as Service road and the road network as Road, ignores the play mask, listens to `RoadNetwork.Changed` while bound and rebuilds within one second while on, or on the next activation when off (design §1–§4). Register it after Amenities in `MapOverlayPresenter`. Verify with play-mode tests in `MapOverlayTests`: the overlay registers with the id `roads` and the button shows last in the column; tapping it turns it on and off; switching from Steepness leaves only Roads on; on a new game on the committed base map the classified Road cells are exactly those `RoadRaster` gives for the road network and the Service road cells those for the service road; building a road while on tints it within one second; building one while off shows it on activation.
- [ ] 3.2 Check the overlay budget and the texture upload (design §1, Risks). Verify with a play-mode test that turning the overlay on and panning for 300 frames allocates no managed memory per frame after activation and that the overlay's per-frame cost is within 1 ms; record the activation upload time in the task notes and fall back to 3 m cells if it is above 50 ms.

## 4. UI checks

- [ ] 4.1 Verify the touch and layout rules for the new button: play-mode tests that the Roads button and the legend controls are at least 44×44 reference pixels, that opening the column, turning on Roads, collapsing the legend and closing it works with touch input only, and that the column with seven buttons and the legend open does not overlap the Build button, build row, camera controls or HUD pills at 1440×1080 at the largest UI scale.
- [ ] 4.2 Verify the theme rule: a play-mode test that switching to Night with the roads overlay on changes the tint palette and the legend swatches in the same frame; take Day and Night screenshots of the overlay over the valley and add them to the task notes.
- [ ] 4.3 Verify the overlay is not saved: a play-mode test that saving with the roads overlay on and continuing the game starts with no overlay on.
