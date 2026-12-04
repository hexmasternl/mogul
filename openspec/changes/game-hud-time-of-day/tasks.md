# Tasks

## 1. Game calendar (Simulation)

- [ ] 1.1 Add `Mogul.Simulation/Time/GameClockSettings` and `GameCalendar` (design §1, §3, §4). Include:
  - `GameSeconds` counted from 1 November 2026 00:00 standard time
  - local date and time with summer time
  - weekday, `IsNight` and `DayOfYear`
  - `Advance(stepSeconds)` with the day rate of 60, the night fast-forward of about 10 s, and steps split at 21:00 and 08:00
  - Verify with edit-mode tests for every scenario in `specs/game-clock/spec.md` that does not need the scene:
    - new game at Sun 1 Nov 2026 08:00
    - 08:00 → 09:00 in 600 steps
    - the night lands on 08:00:00 the next day in 100 ± 10 steps
    - the year end, the leap day, and the summer-time night of 27/28 March 2027
- [ ] 1.2 Give `GameSession` a `Calendar`, advance it in each fixed step inside `Advance`, and expose it through a read-only `IGameClockView` (date parts, `IsSunUp`, sunrise and sunset). Physical motion keeps using simulation seconds (design §2).
  - Verify with edit-mode tests:
    - the same steps give the same time at different frame splits
    - a speed of zero leaves the calendar unchanged
    - speed 2 doubles the calendar rate
    - the assembly-boundary test still passes

## 2. Sun position (Simulation)

- [ ] 2.1 Add `Mogul.Simulation/Time/SunPosition` (NOAA elevation and azimuth, clock offset +30 or +90 min, latitude 46°) and `SunTimes` (sunrise and sunset at −0.833°, civil dawn and dusk at −6°, found by bisection) (design §5).
  - Verify with edit-mode tests that every row of the seasons.md §3 table matches within 3 minutes for the times and 1° for the noon elevation, including the 27 and 28 March summer-time rows.
- [ ] 2.2 Implement `IGameClockView.IsSunUp` from `SunPosition`.
  - Verify: down at 20:00 and up at 12:00 on 1 November 2026, and down at 17:00 on 21 December 2026.

## 3. Daylight (Presentation)

- [ ] 3.1 Add the `DaylightSettings` ScriptableObject (sun intensity ramp, golden-hour and day sun colours, night, twilight and day ambient, fog and sky palettes) and a default asset under `Content/` (design §6).
- [ ] 3.2 Add `Mogul.Presentation/Lighting/DaylightPresenter`. It interpolates the game time with `Alpha`, and sets the sun rotation, intensity, colour and shadows, the trilight ambient, the fog colour and the sky tint. Add it to the Game scene in `GameSceneSetup`, wired to the `Sun` light.
  - Verify with play-mode tests:
    - at 20:00 on 1 November the sun intensity is 0 and the ambient is at its night level
    - at 10:00 on 1 December the light comes from the south-east, below 20°
    - at 3° below the horizon the ambient lies between the night and day levels
    - over a night fast-forward, the frame-to-frame change in intensity stays below a small threshold, so there is no cut
- [ ] 3.3 Pin existing play-mode tests and screenshot setups that relied on the fixed afternoon sun to a fixed calendar time, or turn off the presenter in them.
  - Verify: the full play-mode suite passes.

## 4. Time pill (UI)

- [ ] 4.1 Draw the sun and moon icons (24 px grid, 2 px line) under `Content/UI/Icons/`, tinted from USS tokens.
- [ ] 4.2 Add `time-pill` to `hud-top-right` in `GameHud.uxml`, between `resort-pill` and `weather-pill`. Give it the icon, a `figure` label with tabular digits, and a minimum width for `Wed 30 Sep · 23:59`. Add the styles to the HUD USS (design §7).
  - Verify with play-mode tests:
    - the order Resort, Time, Weather, Visitors at 1920×1080
    - no overlaps at 1440×1080 at the largest UI scale, now including the time pill
    - the Night theme switches the pill in the same frame
    - tapping the pill opens nothing
- [ ] 4.3 Add `HudFormat.DateTime` and `TimePillController`, which reads `IGameClockView` on the HUD poll, sets the text only when the minute changes, and swaps the sun and moon icon.
  - Verify with edit-mode tests for the format (`Sun 1 Nov · 08:00`, `Wed 9 Dec · 14:37`).
  - Verify with a play-mode test that the pill shows `10:01` within 0.5 s after one real second at normal speed from 10:00, and shows the moon at 20:00.

## 5. Saving

- [ ] 5.1 Add `CalendarSnapshot` to `SaveSnapshot`, include the calendar in `GameSession.Capture` and `GameSession.Restore`, raise `SaveFormat.Current` to 2, and add the v1→v2 migration that sets 1 November 2026 08:00 (design §8).
  - Verify with edit-mode tests:
    - the round trip of a session advanced to Wed 9 Dec 2026 14:37 plus a partial step is byte-identical on re-encode
    - a v1 body migrates to 08:00 on 1 November 2026
    - the save-completeness test passes
- [ ] 5.2 Verify with a play-mode test that saving at a set time and then continuing resumes the pill and lighting at that moment.

## 6. Wrap-up

- [ ] 6.1 Run the edit-mode and play-mode suites and fix any failures. Check by hand in the Game scene that a full day from 08:00 to 21:00 takes about 13 real minutes, that the night passes in about 10 s, and that the scene is readable at night.
- [ ] 6.2 Record the outcome of the open questions in proposal.md:
  - the sunrise time versus the issue (design §9)
  - the seasons.md §2 rate and day window
  - the behaviour on 30 April

  Raise a docs follow-up for `docs/seasons.md` §2 if the 60× rate and the 08:00–21:00 day are confirmed.
