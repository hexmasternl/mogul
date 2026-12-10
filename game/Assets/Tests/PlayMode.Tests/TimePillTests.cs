using System.Collections;
using Mogul.Presentation.Session;
using Mogul.Simulation.Time;
using Mogul.UI.Hud;
using Mogul.UI.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The HUD's time pill (game-hud-time-of-day tasks 4.2 and 4.3, time-pill spec).</summary>
    public sealed class TimePillTests : HudFixture
    {
        private static GameCalendar Calendar => SimulationRunner.Current.Session.Calendar;

        private static Label Text => Hud.TimePill.Q<Label>("time-text");

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        private static long At(int month, int day, int hour, int minute)
        {
            var year = month >= 11 ? 2026 : 2027;
            return (long)(new System.DateTime(year, month, day, hour, minute, 0) - GameClockSettings.Epoch).TotalSeconds;
        }

        [UnityTest]
        public IEnumerator ANewGame_ShowsSunday1November0800_WithTheSun()
        {
            yield return NewGame();
            yield return new WaitForSecondsRealtime(0.3f);

            StringAssert.StartsWith("Sun 1 Nov · 08:0", Text.text);
            Assert.IsTrue(Hud.Time.ShowsSun);
            Assert.IsTrue(Hud.Time.Icon.ClassListContains(TimePillController.SunClass));
            Assert.That(Text.resolvedStyle.minWidth.value, Is.GreaterThan(100f), "the pill reserves its widest text");
        }

        [UnityTest]
        public IEnumerator FourRealSecondsFrom1000_Show1001_WithinHalfASecond()
        {
            yield return NewGame();
            SimulationRunner.Current.GameSpeed = 1f;
            SimulationRunner.Current.Session.Speed.Select(Mogul.Simulation.Session.GameSpeed.Play); // games start paused (game-hud-time-controls)
            Calendar.Set(At(11, 1, 10, 0));
            yield return new WaitForSecondsRealtime(0.3f);
            StringAssert.EndsWith("10:00", Text.text);

            Calendar.Set(At(11, 1, 10, 0));
            var start = Time.realtimeSinceStartupAsDouble;
            while (!Text.text.EndsWith("10:01") && Time.realtimeSinceStartupAsDouble - start < 6.0)
            {
                yield return null;
            }

            var elapsed = Time.realtimeSinceStartupAsDouble - start;
            StringAssert.EndsWith("10:01", Text.text);
            Assert.That(elapsed, Is.LessThanOrEqualTo(4.5), "10:01 shows within half a second of the minute passing (4 real seconds at Play)");
        }

        [UnityTest]
        public IEnumerator OneRealSecondAtFastest_From1000_Shows1005_WithinHalfASecond()
        {
            yield return NewGame();
            SimulationRunner.Current.GameSpeed = 1f;
            SimulationRunner.Current.Session.Speed.Select(Mogul.Simulation.Session.GameSpeed.Fastest);
            Calendar.Set(At(11, 1, 10, 0));
            var start = Time.realtimeSinceStartupAsDouble;
            // A slow batch-mode frame can carry the clock past 10:05 in one go, so wait for 10:05 or later.
            int Minute() => int.Parse(Text.text.Substring(Text.text.Length - 2));
            while (!(Text.text.Contains("10:") && Minute() >= 5) && Time.realtimeSinceStartupAsDouble - start < 3.0)
            {
                yield return null;
            }

            var elapsed = Time.realtimeSinceStartupAsDouble - start;
            StringAssert.Contains("10:0", Text.text, "10:05 shows by the time 1 real second has passed");
            Assert.That(Minute(), Is.InRange(5, 9));
            Assert.That(elapsed, Is.LessThanOrEqualTo(1.5), "10:05 shows within half a second of 1 real second at Fastest (300 game seconds)");
        }

        [UnityTest]
        public IEnumerator At2000_ShowsTheMoon_AndAtNoon_TheSun()
        {
            yield return NewGame();
            SimulationRunner.Current.GameSpeed = 0f;
            Calendar.Set(At(11, 1, 20, 0));
            yield return new WaitForSecondsRealtime(0.3f);

            Assert.AreEqual("Sun 1 Nov · 20:00", Text.text);
            Assert.IsFalse(Hud.Time.ShowsSun);
            Assert.IsTrue(Hud.Time.Icon.ClassListContains(TimePillController.MoonClass));
            Assert.IsFalse(Hud.Time.Icon.ClassListContains(TimePillController.SunClass));

            Calendar.Set(At(11, 1, 12, 0));
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsTrue(Hud.Time.ShowsSun);
            Assert.IsTrue(Hud.Time.Icon.ClassListContains(TimePillController.SunClass));
        }

        [UnityTest]
        public IEnumerator NightTheme_SwitchesTheTimePill_InTheSameFrame()
        {
            yield return NewGame();
            var body = Hud.TimePill.Q(className: "hud-pill__body");
            Assert.AreEqual(Hex("#eaf3fc"), body.resolvedStyle.backgroundColor, "Day surface-200");

            App.Settings.Set(App.Settings.Current.WithTheme(Theme.Night));
            yield return null;

            Assert.AreEqual(Hex("#12263f"), body.resolvedStyle.backgroundColor, "Night surface-200 on the time pill");
            Assert.AreEqual(Hex("#e4eefa"), Text.resolvedStyle.color, "Night ink on the time");
            Assert.AreEqual(Hud.MoneyPill.Q(className: "hud-pill__body").resolvedStyle.backgroundColor, body.resolvedStyle.backgroundColor,
                "the same frame as the other pills");
        }

        [UnityTest]
        public IEnumerator TappingThePill_OpensNothing([Values(false, true)] bool touch)
        {
            yield return NewGame();
            SimulationRunner.Current.Session.Speed.Select(Mogul.Simulation.Session.GameSpeed.Play); // games start paused (game-hud-time-controls)
            var before = Calendar.GameSeconds;
            Click(Hud.TimePill, touch);
            yield return Frames(3);

            Assert.AreEqual(HudPopup.None, GameUi.Popups.Current, "no menu or panel opens");
            Assert.IsFalse(GameUi.ResortMenu.IsOpen);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.Greater(Calendar.GameSeconds, before, "the game carries on");
        }
    }
}
