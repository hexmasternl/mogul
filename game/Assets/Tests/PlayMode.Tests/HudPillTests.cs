using System.Collections;
using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    public sealed class FakeStatusSource : IResortStatusSource
    {
        public ResortStatus Current { get; set; } =
            new ResortStatus(1_000_000, -4.3f, 114.4f, 63.6f, 1_240, 380, Mogul.Simulation.Weather.SkyCondition.Snow, 32.6f);
    }

    /// <summary>The status pills read the source every 0.25 s of real time and write only changes (game-player-hud 3.1).</summary>
    public sealed class HudPillTests : HudFixture
    {
        private FakeStatusSource _source;

        [TearDown]
        public void RestoreTimeScale() => Time.timeScale = 1f;

        private IEnumerator NewGameWithFakeSource()
        {
            yield return NewGame();
            _source = new FakeStatusSource();
            Hud.UseStatus(_source);
            yield return Frames(2);
        }

        /// <summary>Changes the source and returns how much real time passed until <paramref name="label"/> showed <paramref name="expected"/>.</summary>
        private static IEnumerator Measure(System.Action change, HudLabel label, string expected, float[] seconds)
        {
            var start = Time.realtimeSinceStartup;
            change();
            while (label.Text != expected && Time.realtimeSinceStartup - start < 2f)
            {
                yield return null;
            }

            seconds[0] = Time.realtimeSinceStartup - start;
            Assert.AreEqual(expected, label.Text);
        }

        [UnityTest]
        public IEnumerator Pills_ShowTheSourceFigures_WithVisibleLabels()
        {
            yield return NewGameWithFakeSource();
            UseClearedScreenSize(1920, 1080); // room for the wind on the weather pill
            yield return Frames(4);
            Assert.AreEqual("Tl 1,000,000", Hud.Money.Value.Text);
            Assert.AreEqual(HudFormat.Minus + "4 °C", Hud.Weather.Temperature.Text);
            Assert.AreEqual("114 cm", Hud.Weather.SnowTop.Text);
            Assert.AreEqual("64 cm", Hud.Weather.SnowValley.Text);
            Assert.AreEqual("1,240", Hud.Visitors.Resort.Text);
            Assert.AreEqual("380", Hud.Visitors.Slopes.Text);

            // Labels are visible text, in order: Top before Valley, Resort before Slopes, each before its figure.
            var weather = Hud.WeatherPill.Query<Label>().ToList().ConvertAll(l => l.text);
            CollectionAssert.AreEqual(new[] { HudFormat.Minus + "4 °C", "33 km/h", "Top", "114 cm", "Valley", "64 cm" }, weather);
            Assert.AreEqual(Mogul.Simulation.Weather.SkyCondition.Snow, Hud.Weather.Sky, "snowing in the village shows the snow icon");
            Assert.IsTrue(Hud.WeatherPill.Q("weather-sky").ClassListContains("hud-icon--sky-snow"));
            var visitors = Hud.VisitorsPill.Query<Label>().ToList().ConvertAll(l => l.text);
            CollectionAssert.AreEqual(new[] { "Resort", "1,240", "Slopes", "380" }, visitors);
            foreach (var label in Hud.WeatherPill.Query<Label>().ToList())
            {
                Assert.IsTrue(IsShown(label) && label.layout.width > 0, label.text + " is shown");
            }

            // Night: everyone in their accommodation.
            _source.Current = new ResortStatus(1_000_000, -4f, 114f, 0f, 900, 0);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual("900", Hud.Visitors.Resort.Text);
            Assert.AreEqual("0", Hud.Visitors.Slopes.Text);
            Assert.AreEqual("0 cm", Hud.Weather.SnowValley.Text, "bare valley");
        }

        [UnityTest]
        public IEnumerator NegativeBalance_ShowsMinusAndWarningIcon()
        {
            yield return NewGameWithFakeSource();
            Assert.IsFalse(Hud.Money.ShowsWarning);
            _source.Current = _source.Current.WithBalance(-3_200);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(HudFormat.Minus + "Tl 3,200", Hud.Money.Value.Text);
            Assert.IsTrue(Hud.Money.ShowsWarning);
            Assert.IsTrue(IsShown(Hud.Money.Warning));
            Assert.AreEqual(Visibility.Visible, Hud.Money.Warning.resolvedStyle.visibility);
            Assert.Greater(Hud.Money.Warning.layout.width, 0f);

            _source.Current = _source.Current.WithBalance(10);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.IsFalse(Hud.Money.ShowsWarning);
            // Hidden but still laid out: the pill keeps the icon's room (game-ui-hud-stable-widths design §4).
            Assert.AreEqual(Visibility.Hidden, Hud.Money.Warning.resolvedStyle.visibility);
            Assert.Greater(Hud.Money.Warning.layout.width, 0f);
        }

        [UnityTest]
        public IEnumerator ChangedValue_ShowsWithinHalfASecond_WhenPaused()
        {
            yield return NewGameWithFakeSource();
            Time.timeScale = 0f;
            yield return Frames(2);
            var seconds = new float[1];
            yield return Measure(() => _source.Current = new ResortStatus(1_000_000, -4f, 114f, 64f, 1_250, 380),
                Hud.Visitors.Resort, "1,250", seconds);
            Assert.Less(seconds[0], 0.5f, "shown within 0.5 s at time scale 0");
        }

        [UnityTest]
        public IEnumerator ChangedValue_ShowsWithinHalfASecond_AtHighGameSpeed()
        {
            yield return NewGameWithFakeSource();
            Time.timeScale = 20f;
            yield return Frames(2);
            var seconds = new float[1];
            yield return Measure(() => _source.Current = _source.Current.WithBalance(1_000_480),
                Hud.Money.Value, "Tl 1,000,480", seconds);
            Assert.Less(seconds[0], 0.5f, "shown within 0.5 s at time scale 20");
        }

        [UnityTest]
        public IEnumerator UnchangedValue_DoesNotReassignText()
        {
            yield return NewGameWithFakeSource();
            var polls = Hud.Polls;
            var writes = new[]
            {
                Hud.Money.Value.Writes, Hud.Weather.Temperature.Writes, Hud.Weather.SnowTop.Writes,
                Hud.Weather.SnowValley.Writes, Hud.Visitors.Resort.Writes, Hud.Visitors.Slopes.Writes,
            };

            // Values that change but round to the same figures write nothing either.
            _source.Current = new ResortStatus(1_000_000, -4.1f, 114.2f, 64.4f, 1_240, 380);
            yield return new WaitForSecondsRealtime(1.1f);
            Assert.GreaterOrEqual(Hud.Polls - polls, 3, "the source is read every 0.25 s");
            CollectionAssert.AreEqual(writes, new[]
            {
                Hud.Money.Value.Writes, Hud.Weather.Temperature.Writes, Hud.Weather.SnowTop.Writes,
                Hud.Weather.SnowValley.Writes, Hud.Visitors.Resort.Writes, Hud.Visitors.Slopes.Writes,
            });
        }
    }
}
