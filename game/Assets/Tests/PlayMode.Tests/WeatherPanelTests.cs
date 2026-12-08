using System.Collections;
using Mogul.Presentation.Lighting;
using Mogul.Presentation.Session;
using Mogul.Presentation.Weather;
using Mogul.Simulation.Time;
using Mogul.Simulation.Weather;
using Mogul.UI.Hud;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The weather pill, the weather panel and the weather visuals (game-play-weather tasks 4.2, 5.1, 5.2, 6.1, 6.2).</summary>
    public sealed class WeatherPanelTests : HudFixture
    {
        private static WeatherPanel Panel => GameUi.WeatherPanel;

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.3f); }

        private static void Send(EventBase evt, VisualElement target)
        {
            using (evt)
            {
                target.SendEvent(evt);
            }
        }

        [UnityTest]
        public IEnumerator Pill_OpensAndClosesThePanel_ByClickOrTap_AndHoverDoesNothing([Values(false, true)] bool touch)
        {
            yield return NewGame();
            UseClearedScreenSize(1920, 1080);
            yield return Frames(3);
            using (var move = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseMove, mousePosition = Hud.WeatherPill.worldBound.center }))
            {
                Hud.WeatherPill.panel.visualTree.SendEvent(move); // the panel dispatches the hover to the pill
            }

            yield return Settle();
            Assert.IsFalse(Panel.IsOpen, "hovering opens nothing");

            Click(Hud.WeatherPill, touch);
            yield return Settle();
            Assert.IsTrue(Panel.IsOpen, "a click opens the panel");
            Assert.AreEqual(3, Panel.ShownForecast.DaysAhead.Length);
            Assert.Greater(Panel.Now.childCount, 5, "the Now section is filled");

            Click(Hud.WeatherPill, touch);
            yield return Settle();
            Assert.IsFalse(Panel.IsOpen, "a second click closes it");
        }

        [UnityTest]
        public IEnumerator OpeningClosesTheResortMenu_AndCloseTapOutsideEscapeCloseIt()
        {
            yield return NewGame();
            UseClearedScreenSize(1920, 1080);
            yield return Frames(3);
            Click(GameUi.ResortMenu.Pill, true);
            yield return Settle();
            Assert.IsTrue(GameUi.ResortMenu.IsOpen);
            Panel.Open();
            yield return Settle();
            Assert.IsFalse(GameUi.ResortMenu.IsOpen, "opening the weather panel closes the Resort menu");

            Click(Panel.CloseButton, touch: true);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "Close button");

            Panel.Open();
            yield return Frames(2);
            Click(Panel.Container, touch: true); // the screen centre, left of the right-anchored panel
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "tap outside");

            Panel.Open();
            yield return Frames(2);
            Send(NavigationCancelEvent.GetPooled(), Panel.Panel);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "Escape");
        }

        [UnityTest]
        public IEnumerator At1280x720LargestScale_ThePanelFitsBelowTheHud_AndScrolls()
        {
            yield return NewGame();
            App.Settings.Set(App.Settings.Current.WithUiScale(Mogul.UI.Settings.GameSettings.AllowedUiScales[Mogul.UI.Settings.GameSettings.AllowedUiScales.Count - 1]));
            var texture = UseClearedScreenSize(1280, 720);
            yield return Frames(3);
            Panel.Open();
            yield return Settle();
            var frame = Panel.Frame.worldBound;
            var safe = HudRoot.Q("content").worldBound;
            Assert.GreaterOrEqual(frame.yMin, Hud.WeatherPill.worldBound.yMax, "below the HUD row");
            Assert.GreaterOrEqual(frame.xMin, safe.xMin - 0.5f);
            Assert.LessOrEqual(frame.xMax, safe.xMax + 0.5f);
            Assert.LessOrEqual(frame.yMax, safe.yMax + 0.5f);
            Assert.GreaterOrEqual(Panel.CloseButton.layout.height, 44f);
            Assert.GreaterOrEqual(Panel.CloseButton.layout.width, 44f);
            Body(out var content, out var viewport);
            if (content > viewport)
            {
                Panel.Body.scrollOffset = new Vector2(0f, content);
                yield return Frames(2);
                Assert.Greater(Panel.Body.scrollOffset.y, 0f, "the rest is reachable by scrolling");
            }

            Capture(texture, "weather-panel-1280x720");
            Panel.Close();
        }

        private static void Body(out float content, out float viewport)
        {
            content = Panel.Body.contentContainer.layout.height;
            viewport = Panel.Body.contentViewport.layout.height;
        }

        [UnityTest]
        public IEnumerator OpenAcrossTheNight_ShowsTheNewForecastAt0800_WithoutReopening()
        {
            yield return NewGame();
            UseClearedScreenSize(1920, 1080);
            yield return Frames(3);
            Panel.Open();
            yield return Settle();
            var first = Panel.ShownForecast.IssueDate;
            var refreshes = Panel.ForecastRefreshes;
            var game = SimulationRunner.Current.Session;
            var target = game.Calendar.GameSeconds + GameCalendar.SecondsPerDay;
            while (game.Calendar.GameSeconds < target)
            {
                game.Step();
            }

            yield return Settle();
            Assert.IsTrue(Panel.IsOpen);
            Assert.AreEqual(first.AddDays(1), Panel.ShownForecast.IssueDate, "the new day's forecast");
            Assert.AreEqual(first.AddDays(2), Panel.ShownForecast.DaysAhead[0].Date, "tomorrow of the new date first");
            Assert.Greater(Panel.ForecastRefreshes, refreshes);
            Panel.Close();
        }

        [UnityTest]
        public IEnumerator Visuals_FollowTheWeatherValues()
        {
            yield return NewGame();
            yield return Frames(2);
            var weather = WeatherPresenter.Current;
            Assert.IsNotNull(weather, "the Game scene has the weather presenter");
            var daylight = Object.FindAnyObjectByType<DaylightPresenter>();
            Assert.IsNotNull(daylight);

            // Overcast: a fully overcast noon has at most 30% of the clear sun.
            var noon = 9 * GameCalendar.SecondsPerDay + 12 * 3600L;
            daylight.Overcast = 0f;
            daylight.Apply(noon);
            var clear = daylight.Sun.intensity;
            daylight.Overcast = 1f;
            daylight.Apply(noon);
            Assert.LessOrEqual(daylight.Sun.intensity, clear * 0.3f + 1e-4f);

            // The presenter reads the weather every frame; take it over for the rest of the test.
            weather.enabled = false;
            weather.Show(3f, 1f, 3000f, 10f, 270f);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.Greater(weather.Rain.particleCount, 0, "rain falls");
            weather.Show(0f, 1f, 20000f, 10f, 270f);
            yield return new WaitForSecondsRealtime(5f);
            Assert.AreEqual(0, weather.Rain.particleCount, "the rain is gone within 5 s after it stops");

            weather.Show(0f, 1f, 100f, 10f, 270f);
            Assert.IsTrue(RenderSettings.fog);
            Assert.Greater(RenderSettings.fogDensity, 0.01f, "inside the cloud the fog is thick");
            weather.Show(0f, 0f, 20000f, 10f, 270f);
            Assert.AreEqual(0f, weather.FogDensity, "Good visibility adds no fog");

            var calm = weather.Wind.windMain;
            weather.Show(0f, 0f, 20000f, 50f, 270f);
            Assert.Greater(weather.Wind.windMain, calm * 4f, "50 km/h sways much more than 10 km/h");
            Assert.AreEqual(1f, Shader.GetGlobalFloat(WeatherPresenter.WindStrengthId), 1e-4f);
            weather.enabled = true;
        }
    }
}
