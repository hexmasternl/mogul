using System.Collections;
using Mogul.Presentation.Session;
using Mogul.Simulation.Session;
using Mogul.Simulation.Time;
using Mogul.Simulation.Weather;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The weather pill's snow depths follow the simulation (game-ui-hud-updates 2.4; game-hud "HUD values stay
    /// current", "Snow depth changes"): the hour that melts, settles or brings snow changes the Top and Valley texts
    /// within half a second of real time, and the open weather panel shows the same values.
    /// </summary>
    public sealed class HudSnowDepthTests : HudFixture
    {
        private const float LagSeconds = 0.5f;

        [UnityTest]
        public IEnumerator AnHourOfMeltSettlingOrSnow_ChangesThePill_WithinHalfASecond_AndThePanelAgrees()
        {
            yield return NewGame();
            UseClearedScreenSize(1920, 1080);
            var session = SimulationRunner.Current.Session;
            session.Speed.Select(GameSpeed.Paused);

            // Half a game minute before the next hour; the depths sit just across a rounding edge from where that
            // hour's weather takes them, so the shown whole centimetres change.
            var nextHour = (session.Calendar.GameSeconds / 3600L + 1) * 3600L;
            session.Calendar.Set(nextHour - 30);
            var local = GameCalendar.LocalDateTimeAt(nextHour - 3600L);
            var rates = session.Balance.Snow;
            var topStart = EdgeStart(session.Weather.At(local, session.WeatherHeights.Top), rates.MeltCmPerDegreeHour, rates.SettleFractionPerHour);
            var valleyStart = EdgeStart(session.Weather.At(local, session.WeatherHeights.Village), rates.MeltCmPerDegreeHour, rates.SettleFractionPerHour);
            session.SnowDepths.Restore(topStart, valleyStart);
            var topAfter = HudFormat.SnowDepth(SnowDepths.Step(topStart, session.Weather.At(local, session.WeatherHeights.Top),
                rates.MeltCmPerDegreeHour, rates.SettleFractionPerHour));
            var valleyAfter = HudFormat.SnowDepth(SnowDepths.Step(valleyStart, session.Weather.At(local, session.WeatherHeights.Village),
                rates.MeltCmPerDegreeHour, rates.SettleFractionPerHour));

            GameUi.WeatherPanel.Open();
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(HudFormat.SnowDepth(topStart), Hud.Weather.SnowTop.Text, "before the hour");
            Assert.AreNotEqual(topAfter, Hud.Weather.SnowTop.Text, "the hour changes the shown Top depth");
            Assert.AreNotEqual(valleyAfter, Hud.Weather.SnowValley.Text, "the hour changes the shown Valley depth");

            session.Speed.Select(GameSpeed.Play);
            var until = Time.realtimeSinceStartup + 20f;
            while (session.Calendar.GameSeconds < nextHour)
            {
                Assert.Less(Time.realtimeSinceStartup, until, "the game reaches the hour");
                yield return null;
            }

            var crossed = Time.realtimeSinceStartup;
            session.Speed.Select(GameSpeed.Paused);
            Assert.AreEqual(topAfter, HudFormat.SnowDepth(session.SnowDepths.TopCm), "the session stepped the hour as expected");
            while ((Hud.Weather.SnowTop.Text != topAfter || Hud.Weather.SnowValley.Text != valleyAfter)
                   && Time.realtimeSinceStartup - crossed <= LagSeconds)
            {
                yield return null;
            }

            Assert.AreEqual(topAfter, Hud.Weather.SnowTop.Text, "the pill's Top depth within half a second");
            Assert.AreEqual(valleyAfter, Hud.Weather.SnowValley.Text, "the pill's Valley depth within half a second");

            while ((PanelValue("Snow Top") != topAfter || PanelValue("Snow Valley") != valleyAfter)
                   && Time.realtimeSinceStartup - crossed <= LagSeconds)
            {
                yield return null;
            }

            Assert.AreEqual(Hud.Weather.SnowTop.Text, PanelValue("Snow Top"), "the weather panel shows the same Top depth");
            Assert.AreEqual(Hud.Weather.SnowValley.Text, PanelValue("Snow Valley"), "the weather panel shows the same Valley depth");
        }

        /// <summary>
        /// A depth near 100 cm that the hour of <paramref name="sample"/> moves across a whole-centimetre rounding edge:
        /// just above 100.5 cm when the hour lowers the depth, just below when it raises it.
        /// </summary>
        private static float EdgeStart(in WeatherSample sample, double melt, double settle)
        {
            var change = SnowDepths.Step(100.5f, sample, melt, settle) - 100.5f;
            Assert.AreNotEqual(0f, change, "every hour melts, settles or adds snow");
            return 100.5f - change * 0.5f;
        }

        /// <summary>The value text of the weather panel's Now row named <paramref name="name"/>.</summary>
        private static string PanelValue(string name)
        {
            foreach (var row in GameUi.WeatherPanel.Now.Children())
            {
                var label = row.Q<Label>(className: "weather-panel__name");
                if (label != null && label.text == name)
                {
                    return row.Q<Label>(className: "weather-panel__value")?.text;
                }
            }

            return null;
        }
    }
}
