using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using Mogul.UI.Settings;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// Where the HUD sits and that nothing overlaps at any supported window shape and UI scale (spec game-hud,
    /// player-notifications; game-player-hud tasks 2.4 and 4.3).
    /// </summary>
    public sealed class HudLayoutTests : HudFixture
    {
        private const string LongTitle =
            "Queue at Dorfbahn valley station is now 16 minutes long and still growing while the lift runs at half speed";

        private static readonly Vector2Int[] Screens =
        {
            new(1280, 720), new(1920, 1080), new(3840, 2160), new(1440, 1080), new(2560, 1080),
        };

        private static int SmallestScale => GameSettings.AllowedUiScales[0];

        private static int LargestScale => GameSettings.AllowedUiScales[GameSettings.AllowedUiScales.Count - 1];

        /// <summary>The safe area inside the HUD's padding: content minus nothing (content is the safe-area child).</summary>
        private static Rect SafeContent => HudRoot.Q("content").worldBound;

        private void SetScale(int percent) => App.Settings.Set(App.Settings.Current.WithUiScale(percent));

        private static Dictionary<string, Rect> Elements()
        {
            var result = new Dictionary<string, Rect>
            {
                ["money pill"] = Hud.MoneyPill.worldBound,
                ["Goals pill"] = Hud.GoalsPill.worldBound, // game-play-milestones 4.2
                ["speed controls"] = GameUi.SpeedControls.Root.worldBound, // game-hud-time-controls 3.2
                ["Resort pill"] = HudRoot.Q("resort-pill").worldBound,
                ["time pill"] = Hud.TimePill.worldBound,
                ["weather pill"] = Hud.WeatherPill.worldBound,
                ["visitors pill"] = Hud.VisitorsPill.worldBound,
                ["notification pill"] = Hud.NotificationPill.worldBound,
                ["Build button"] = GameUi.BuildMenu.BuildButton.worldBound,
                ["Home button"] = Hud.HomeButton.worldBound,
                ["compass button"] = HudRoot.Q("camera-controls-strip").worldBound, // the toggle; the panel is hidden (game-ui-hud-updates)
            };
            var debug = HudRoot.Q("debug-stack");
            if (debug != null)
            {
                for (var i = 0; i < debug.childCount; i++)
                {
                    var shown = debug[i].Query<Button>().Where(IsShown).ToList();
                    result["debug " + debug[i].name] = shown[shown.Count - 1].worldBound; // the toggle; its panel is closed
                }
            }

            return result;
        }

        private static void AssertLaidOutWithoutOverlap(string where)
        {
            Assert.IsTrue(Hud.Drawer.Pill.Visible, $"{where}: the notification pill shows");
            var safe = SafeContent;
            var elements = new List<KeyValuePair<string, Rect>>(Elements());
            foreach (var (name, rect) in elements)
            {
                Assert.Greater(rect.width, 0f, $"{where}: {name} has a size");
                AssertInside(safe, rect, $"{where}: {name}");
            }

            for (var i = 0; i < elements.Count; i++)
            {
                for (var j = i + 1; j < elements.Count; j++)
                {
                    Assert.IsFalse(elements[i].Value.Overlaps(elements[j].Value),
                        $"{where}: {elements[i].Key} {elements[i].Value} overlaps {elements[j].Key} {elements[j].Value}");
                }
            }

            // The title is cut off on one line, never wrapped: the line is no taller than a hit target plus a little.
            Assert.LessOrEqual(Hud.Pill.Label.layout.height, 30f, $"{where}: the title stays on one line");

            // The Home button and the compass button are at least 44 × 44 reference px (game-ui-hud-updates 5.1).
            foreach (var button in new[] { Hud.HomeButton, GameUi.CameraControlsPanel.Toggle })
            {
                Assert.GreaterOrEqual(button.layout.width, 44f - 0.5f, $"{where}: {button.name} width");
                Assert.GreaterOrEqual(button.layout.height, 44f - 0.5f, $"{where}: {button.name} height");
            }
        }

        /// <summary>
        /// game-ui-hud-updates 5.1: with the camera controls panel open (beside the compass button) nothing overlaps
        /// either, at the narrowest and the smallest supported windows at the largest UI scale.
        /// </summary>
        [UnityTest]
        public IEnumerator OpenCameraPanel_OverlapsNothing_At1280x720And1440x1080_LargestScale()
        {
            yield return NewGameWithLongNotification();
            SetScale(LargestScale);
            var camera = GameUi.CameraControlsPanel;
            Click(camera.Toggle);
            yield return null;
            Assert.IsFalse(camera.IsCollapsed, "the compass button opened the panel");
            foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1440, 1080) })
            {
                var texture = UseClearedScreenSize(size.x, size.y);
                yield return Frames(4);
                var where = $"{size.x}×{size.y} at {LargestScale}% with the camera panel open";
                AssertLaidOutWithoutOverlap(where); // the strip now holds the compass button and the panel
                Assert.Less(camera.Body.worldBound.xMax, camera.Toggle.worldBound.xMin + 0.5f, $"{where}: the panel lies left of the compass button");
                Capture(texture, $"hud-camera-open-{size.x}x{size.y}");
                App.Ui.Panel.targetTexture = null;
                Object.Destroy(texture);
            }
        }

        private IEnumerator NewGameWithLongNotification()
        {
            yield return NewGame();
            var feed = new PlaceholderNotificationFeed();
            Hud.UseNotifications(feed);
            feed.Raise(NotificationSeverity.Warning, LongTitle, "Details.");
            yield return new WaitForSecondsRealtime(0.3f);
        }

        [UnityTest]
        public IEnumerator HudShowsInTheGame_AndNotOnTheMainMenu()
        {
            Boot();
            yield return LoadMainMenu();
            Assert.IsNull(Menu.Root.panel.visualTree.Q("hud-top"), "no HUD on the main menu");
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Hud != null, "Game scene");
            yield return Frames(2);
            foreach (var element in new[] { Hud.MoneyPill, Hud.WeatherPill, Hud.VisitorsPill, GameUi.BuildMenu.BuildButton })
            {
                Assert.IsTrue(IsShown(element) && element.worldBound.width > 0, element.name + " is shown");
            }
        }

        [UnityTest]
        public IEnumerator Pills_SitInTheCorners_24PxFromTheSafeArea()
        {
            yield return NewGame();
            var texture = UseClearedScreenSize(1920, 1080);
            yield return Frames(3);

            var safe = SafeContent;
            var home = Hud.HomeButton.worldBound;
            var money = Hud.MoneyPill.worldBound;
            var weather = Hud.WeatherPill.worldBound;
            var visitors = Hud.VisitorsPill.worldBound;
            Assert.AreEqual(safe.xMin + 24f, home.xMin, 0.5f, "Home left");
            Assert.AreEqual(safe.yMin + 24f, home.yMin, 0.5f, "Home top");
            Assert.AreEqual(home.xMax + 8f, money.xMin, 0.5f, "money directly right of Home (space-2 gap)");
            Assert.AreEqual(safe.yMin + 24f, money.yMin, 0.5f, "money top");
            Assert.AreEqual(safe.xMax - 24f, visitors.xMax, 0.5f, "visitors right");
            Assert.AreEqual(safe.yMin + 24f, visitors.yMin, 0.5f, "visitors top");
            Assert.AreEqual(visitors.xMin - 8f, weather.xMax, 0.5f, "weather directly left of visitors (space-2 gap)");
            Assert.AreEqual(visitors.yMin, weather.yMin, 0.5f, "side by side");

            // Resort, Time, Weather, Visitors (game-hud-time-of-day time-pill spec).
            var resort = HudRoot.Q("resort-pill").worldBound;
            var time = Hud.TimePill.worldBound;
            Assert.AreEqual(weather.xMin - 8f, time.xMax, 0.5f, "time directly left of weather");
            Assert.AreEqual(time.xMin - 8f, resort.xMax, 0.5f, "Resort directly left of time");
            Assert.AreEqual(visitors.yMin, time.yMin, 0.5f, "time on the same row");
            Assert.AreEqual(visitors.yMin, resort.yMin, 0.5f, "Resort on the same row");
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator NotchedScreen_KeepsEveryPillInsideTheSafeArea()
        {
            yield return NewGame();
            var texture = UseClearedScreenSize(1280, 720);
            var inset = new Rect(120, 40, 1280 - 120 - 30, 720 - 60 - 40);
            App.Ui.SafeAreaSource = () => new SafeAreaInfo(inset, new Vector2(1280, 720));
            yield return new WaitForSecondsRealtime(0.4f); // the safe-area container re-reads every 0.25 s
            yield return Frames(2);

            var screen = HudRoot.panel.visualTree.worldBound;
            var safe = HudRoot.Q("safe-area").contentRect;
            var scale = screen.width / 1280f;
            var expected = new Rect(inset.x * scale, (720 - inset.yMax) * scale, inset.width * scale, inset.height * scale);
            Assert.AreEqual(expected.xMin, SafeContent.xMin, 1f, "the HUD content starts at the safe area");
            foreach (var pill in new[] { Hud.HomeButton, Hud.MoneyPill, HudRoot.Q("resort-pill"), Hud.TimePill, Hud.WeatherPill, Hud.VisitorsPill })
            {
                AssertInside(expected, pill.worldBound, pill.name);
            }

            Assert.AreEqual(expected.xMin + 24f, Hud.HomeButton.worldBound.xMin, 1f);
            Assert.AreEqual(expected.yMin + 24f, Hud.HomeButton.worldBound.yMin, 1f);
            Assert.AreEqual(expected.yMin + 24f, Hud.MoneyPill.worldBound.yMin, 1f);
            Assert.AreEqual(expected.xMax - 24f, Hud.VisitorsPill.worldBound.xMax, 1f);
            Capture(texture, "hud-notched");
            _ = safe;
        }

        /// <summary>The weather pill with its widest figures fits at 4:3 and the largest scale (game-play-weather task 4.2).</summary>
        [UnityTest]
        public IEnumerator WidestWeatherFigures_FitAt1440x1080_LargestScale()
        {
            yield return NewGameWithLongNotification();
            Hud.UseStatus(new FakeStatusSource
            {
                Current = new Mogul.Simulation.Views.ResortStatus(2_000_000, -12f, 999f, 999f, 0, 0, Mogul.Simulation.Weather.SkyCondition.PartlyCloudy, 65f),
            });
            SetScale(LargestScale);
            var texture = UseClearedScreenSize(1440, 1080);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Frames(4);
            Assert.AreEqual(HudFormat.Minus + "12 °C", Hud.Weather.Temperature.Text);
            Assert.AreEqual("65 km/h", Hud.Weather.Wind.Text);
            Assert.AreEqual("999 cm", Hud.Weather.SnowTop.Text);
            AssertLaidOutWithoutOverlap("1440×1080 at the largest scale with the widest weather");
            Assert.GreaterOrEqual(Hud.WeatherPill.layout.height, 43.5f, "the pill is a 44 reference px hit target (to layout rounding)");
            Assert.GreaterOrEqual(Hud.WeatherPill.layout.width, 44f);
            Capture(texture, "hud-weather-widest-1440x1080");
        }

        /// <summary>
        /// game-ui-hud-stable-widths 3.4 (spec game-hud "Reserved widths follow the UI scale"): from 100% to 130% every
        /// shown reservation still matches its template measured now, and nothing overlaps.
        /// </summary>
        [UnityTest]
        public IEnumerator ReservedWidths_FollowTheUiScale_From100To130()
        {
            yield return NewGameWithLongNotification();
            Hud.Notifications.Acknowledge(); // the count state, so the notification pill reserves its count
            Hud.Goals.ShowCount(3); // the badge is laid out
            SetScale(100);
            var texture = UseClearedScreenSize(1920, 1080);
            yield return Frames(4);
            AssertReservationsMatchTheirTemplates("1920×1080 at 100%");

            SetScale(130);
            yield return Frames(4);
            AssertReservationsMatchTheirTemplates("1920×1080 at 130%");
            AssertLaidOutWithoutOverlap("1920×1080 at 130% with reserved widths");
            App.Ui.Panel.targetTexture = null;
            Object.Destroy(texture);
        }

        private static void AssertReservationsMatchTheirTemplates(string where)
        {
            var reservations = new[]
            {
                Hud.Money.Value.Reserved, Hud.Time.Text.Reserved, Hud.Weather.Temperature.Reserved, Hud.Weather.Wind.Reserved,
                Hud.Weather.SnowTop.Reserved, Hud.Weather.SnowValley.Reserved, Hud.Visitors.Resort.Reserved,
                Hud.Visitors.Slopes.Reserved, Hud.Goals.Reserved, Hud.Pill.Reserved,
            };
            foreach (var r in reservations)
            {
                if (!IsShown(r.Label))
                {
                    continue; // a compact step hid it (the wind at a short row)
                }

                var expected = 0f;
                foreach (var template in r.Templates)
                {
                    var size = r.Label.MeasureTextSize(r.WithWidestDigit(template), 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                    var s = r.Label.resolvedStyle;
                    expected = Mathf.Max(expected, Mathf.Ceil(size.x + s.paddingLeft + s.paddingRight + s.borderLeftWidth + s.borderRightWidth));
                }

                expected = Mathf.Max(expected, r.Minimum);
                Assert.AreEqual(expected, r.TemplateWidth > r.Minimum ? r.TemplateWidth : r.Minimum, 0.5f, $"{where}: {r.Label.name} template");
                Assert.GreaterOrEqual(r.Label.resolvedStyle.minWidth.value + 0.5f, expected, $"{where}: {r.Label.name} reserves its template");
                // Layout snaps to physical pixels at the panel scale, which can shave up to a pixel off.
                Assert.GreaterOrEqual(r.Label.layout.width + 1f, expected, $"{where}: {r.Label.name} is at least as wide as its template");
            }
        }

        [UnityTest]
        public IEnumerator NothingOverlaps_AtEverySupportedShape_AtTheSmallestAndLargestUiScale()
        {
            yield return NewGameWithLongNotification();
            foreach (var scale in GameSettings.AllowedUiScales) // every UI scale, with the Goals pill (game-play-milestones 4.2)
            {
                SetScale(scale);
                foreach (var size in Screens)
                {
                    var texture = UseClearedScreenSize(size.x, size.y);
                    yield return Frames(4);
                    AssertLaidOutWithoutOverlap($"{size.x}×{size.y} at {scale}%");
                    if (scale == LargestScale && (size.x == 1440 || size.x == 2560))
                    {
                        Capture(texture, $"hud-layout-{size.x}x{size.y}-{scale}");
                    }

                    App.Ui.Panel.targetTexture = null;
                    Object.Destroy(texture);
                }
            }
        }

        /// <summary>
        /// The five-button speed group with its factor labels fits the HUD at the sizes game-play-game-speeds 3.4 names, at
        /// the largest UI scale, in Day and Night: every HUD element inside the safe area and clear of the others, each button
        /// at least 44 reference px and each factor label on its button.
        /// </summary>
        [UnityTest]
        public IEnumerator FiveSpeedButtons_WithFactors_Fit_At1280To3840_LargestScale_DayAndNight()
        {
            yield return NewGameWithLongNotification();
            SetScale(LargestScale);
            foreach (var theme in new[] { Theme.Day, Theme.Night })
            {
                App.Settings.Set(App.Settings.Current.WithTheme(theme));
                foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1440, 1080), new Vector2Int(2560, 1080), new Vector2Int(3840, 2160) })
                {
                    var texture = UseClearedScreenSize(size.x, size.y);
                    yield return Frames(4);
                    var where = $"{size.x}×{size.y} at {LargestScale}% ({theme})";
                    AssertLaidOutWithoutOverlap(where);
                    foreach (var speed in SpeedControlsController.Order)
                    {
                        var button = GameUi.SpeedControls.ButtonOf(speed).worldBound;
                        // Half a pixel of slack: at 130 % the absolutely placed group lands on a fractional offset and snaps to 43.85.
                        Assert.GreaterOrEqual(button.width, 44f - 0.5f, $"{where}: {speed} width");
                        Assert.GreaterOrEqual(button.height, 44f - 0.5f, $"{where}: {speed} height");
                        AssertInside(SafeContent, button, $"{where}: {speed} button");
                    }

                    if (size.x == 1440)
                    {
                        Capture(texture, $"hud-speed-group-{size.x}x{size.y}-{theme}");
                    }

                    App.Ui.Panel.targetTexture = null;
                    Object.Destroy(texture);
                }
            }
        }

        /// <summary>
        /// The open build row with its four tiles (Slopes, Lifts, Accommodation, Services; game-play-build-service-buildings
        /// design §7) stays inside the safe area and clear of the bottom corners at every shape and scale.
        /// </summary>
        [UnityTest]
        public IEnumerator OpenBuildRow_FitsTheSafeArea_AtEverySupportedShape_AtTheSmallestAndLargestUiScale()
        {
            yield return NewGame();
            var menu = GameUi.BuildMenu;
            foreach (var scale in new[] { SmallestScale, LargestScale })
            {
                SetScale(scale);
                foreach (var size in Screens)
                {
                    var texture = UseClearedScreenSize(size.x, size.y);
                    yield return Frames(2);
                    menu.Open();
                    yield return new WaitForSecondsRealtime(0.3f);
                    yield return Frames(2);
                    var where = $"{size.x}×{size.y} at {scale}%";
                    Assert.IsTrue(menu.IsOpen, where);
                    var safe = SafeContent;
                    var tiles = Mogul.UI.Build.BuildMenuController.Order.Select(c => (Name: c.ToString(), Rect: menu.TileOf(c).worldBound)).ToList();
                    for (var i = 0; i < tiles.Count; i++)
                    {
                        AssertInside(safe, tiles[i].Rect, $"{where}: {tiles[i].Name} tile");
                        AssertNoOverlap(tiles[i].Rect, Hud.HomeButton.worldBound, $"{where}: {tiles[i].Name} tile and Home");
                        AssertNoOverlap(tiles[i].Rect, menu.BuildButton.worldBound, $"{where}: {tiles[i].Name} tile and Build");
                        for (var j = i + 1; j < tiles.Count; j++)
                        {
                            AssertNoOverlap(tiles[i].Rect, tiles[j].Rect, $"{where}: {tiles[i].Name} and {tiles[j].Name}");
                        }
                    }

                    if (scale == LargestScale && size.x == 1280)
                    {
                        Capture(texture, "hud-build-row-1280x720-" + scale);
                    }

                    menu.Close();
                    yield return new WaitForSecondsRealtime(0.3f);
                    App.Ui.Panel.targetTexture = null;
                    Object.Destroy(texture);
                }
            }
        }

        [UnityTest]
        public IEnumerator OpenDetailsPanel_FitsTheSafeArea_ClearOfTheHud_At1280x720LargestScale()
        {
            yield return NewGameWithLongNotification();
            SetScale(LargestScale);
            var texture = UseClearedScreenSize(1280, 720);
            yield return Frames(2);
            var lift = WorldSelectionTests.ChairInView();
            Assert.IsTrue(Mogul.Simulation.Viewing.WorldSelectionHub.Select(
                new Mogul.Simulation.Viewing.SelectionTarget(Mogul.Simulation.Viewing.SelectionKind.Lift, lift)));
            yield return Frames(3);
            var details = GameUi.Details;
            Assert.IsTrue(details.IsOpen);
            var panel = details.Panel.worldBound;
            AssertInside(SafeContent, panel, "details panel");
            foreach (var (name, rect) in Elements())
            {
                AssertNoOverlap(panel, rect, $"details panel and {name}");
            }

            foreach (var button in details.Container.Query<Button>().Where(IsShown).ToList())
            {
                Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, $"{button.name} width");
                Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, $"{button.name} height");
            }

            Capture(texture, "details-panel-1280x720-" + LargestScale);
            details.Close();
            App.Ui.Panel.targetTexture = null;
            Object.Destroy(texture);
        }

        /// <summary>
        /// game-play-structure-details task 5.6: the longest panel, a Luxurious hotel with 8 options under the common
        /// facts, fits the safe area clear of the HUD at 1280×720 at the largest UI scale, its content scrolls, and every
        /// control is at least 44×44 px.
        /// </summary>
        [UnityTest]
        public IEnumerator LuxuriousHotelPanel_FitsClearOfTheHud_Scrolls_AndHas44PxControls_At1280x720LargestScale()
        {
            yield return NewGameWithLongNotification();
            SetScale(LargestScale);
            var texture = UseClearedScreenSize(1280, 720);
            yield return Frames(2);
            var session = Mogul.Presentation.Session.SimulationRunner.Current.Session;
            var hotel = session.AddHotel(Mogul.Simulation.Accommodation.Hotels.HotelCatalogue.IdOf(
                Mogul.Simulation.Accommodation.Hotels.HotelSize.Large, Mogul.Simulation.Accommodation.Hotels.HotelVariant.Luxurious), 120);
            Assert.IsTrue(Mogul.Simulation.Viewing.WorldSelectionHub.Select(
                new Mogul.Simulation.Viewing.SelectionTarget(Mogul.Simulation.Viewing.SelectionKind.Hotel, hotel.Id)));
            yield return Frames(3);
            var details = GameUi.Details;
            Assert.IsTrue(details.IsOpen);
            Assert.AreEqual(8, ((Mogul.UI.Details.AccommodationDetailsContent)details.Content).OptionCount);
            var panel = details.Panel.worldBound;
            AssertInside(SafeContent, panel, "details panel");
            foreach (var (name, rect) in Elements())
            {
                AssertNoOverlap(panel, rect, $"details panel and {name}");
            }

            var body = details.Body;
            Assert.Greater(body.contentContainer.layout.height, body.contentViewport.layout.height + 1f, "the content is taller than the panel");
            body.scrollOffset = new Vector2(0f, body.contentContainer.layout.height);
            yield return Frames(2);
            Assert.Greater(body.scrollOffset.y, 0f, "the content scrolls");

            var buttons = details.Container.Query<Button>().Where(IsShown).ToList();
            Assert.GreaterOrEqual(buttons.Count, 9, "8 option switches and the close button");
            foreach (var button in buttons)
            {
                Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, $"{button.name} width");
                Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, $"{button.name} height");
            }

            Capture(texture, "details-hotel-1280x720-" + LargestScale);
            details.Close();
            App.Ui.Panel.targetTexture = null;
            Object.Destroy(texture);
        }

        /// <summary>
        /// game-play-ski-rental-and-shop task 7.2: the Ski rental and Sports shop panels open by selection, fit the safe
        /// area clear of the HUD at 1280×720 at the largest UI scale with 44 px controls, and the rental price field
        /// takes the text-input focus that turns the game's keyboard shortcuts off.
        /// </summary>
        [UnityTest]
        public IEnumerator RetailPanels_FitClearOfTheHud_At1280x720LargestScale_PriceFieldBlocksShortcuts()
        {
            yield return NewGameWithLongNotification();
            SetScale(LargestScale);
            var texture = UseClearedScreenSize(1280, 720);
            yield return Frames(2);
            var session = Mogul.Presentation.Session.SimulationRunner.Current.Session;
            var placed = new Mogul.Simulation.Services.ServiceBuildingPlacementResult(Mogul.Simulation.Services.ServicePlacementIssue.None, 1200f, 1200f, null, null);
            var rental = session.Retail.Add(Mogul.Simulation.Services.Retail.RetailCatalogue.SkiRentalId, new Unity.Mathematics.float2(50f, 50f), 0f, placed);
            var shop = session.Retail.Add(Mogul.Simulation.Services.Retail.RetailCatalogue.SportsShopId, new Unity.Mathematics.float2(90f, 50f), 0f, placed);
            foreach (var id in new[] { rental.Id, shop.Id })
            {
                Assert.IsTrue(Mogul.Simulation.Viewing.WorldSelectionHub.Select(
                    new Mogul.Simulation.Viewing.SelectionTarget(Mogul.Simulation.Viewing.SelectionKind.Retail, id)));
                yield return Frames(3);
                var details = GameUi.Details;
                Assert.IsTrue(details.IsOpen);
                var content = (Mogul.UI.Details.RetailDetailsContent)details.Content;
                Assert.AreEqual(id, content.RetailId);
                var panel = details.Panel.worldBound;
                AssertInside(SafeContent, panel, "details panel");
                foreach (var (name, rect) in Elements())
                {
                    AssertNoOverlap(panel, rect, $"details panel and {name}");
                }

                foreach (var button in details.Container.Query<Button>().Where(IsShown).ToList())
                {
                    Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, $"{button.name} width");
                    Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, $"{button.name} height");
                }

                if (id == rental.Id)
                {
                    Assert.IsNotNull(content.PriceField);
                    content.PriceField.Focus();
                    yield return Frames(2);
                    Assert.IsTrue(Mogul.Simulation.Viewing.TextInputFocus.Active, "game shortcuts are off while the price field has focus");
                    content.PriceField.Blur();
                    yield return Frames(1);
                    Capture(texture, "details-rental-1280x720-" + LargestScale);
                }
                else
                {
                    Assert.IsNotNull(content.SalesLabel, "the shop shows its sales today");
                    Capture(texture, "details-shop-1280x720-" + LargestScale);
                }

                details.Close();
                yield return Frames(1);
            }

            App.Ui.Panel.targetTexture = null;
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator NarrowWindow_PillStaysClearOfThePills_At1440x1080LargestScale()
        {
            yield return NewGameWithLongNotification();
            SetScale(LargestScale);
            var texture = UseClearedScreenSize(1440, 1080);
            yield return Frames(4);
            var line = Hud.NotificationPill.worldBound;
            foreach (var pill in new[] { Hud.HomeButton, Hud.MoneyPill, HudRoot.Q("resort-pill"), Hud.TimePill, Hud.WeatherPill, Hud.VisitorsPill })
            {
                AssertNoOverlap(line, pill.worldBound, "line and " + pill.name);
            }

            Assert.GreaterOrEqual(Hud.NotificationPill.layout.width, 176f - 0.5f, "the pill keeps at least its minimum width (icon, handle, OK)");
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator TooNarrowForTheCentreSlot_PillMovesUnderThePills_AndBack()
        {
            yield return NewGameWithLongNotification();
            SetScale(LargestScale);
            var texture = UseClearedScreenSize(800, 1000); // narrower than any supported shape (portrait), to force the wrap
            yield return Frames(4);

            Assert.Less(Hud.TopCentre.layout.width, HudController.MinCentreWidth);
            Assert.IsTrue(Hud.LineWrapped, "the line moves to its own row");
            var line = Hud.NotificationPill.worldBound;
            foreach (var pill in new[] { Hud.HomeButton, Hud.MoneyPill, HudRoot.Q("resort-pill"), Hud.TimePill, Hud.WeatherPill })
            {
                AssertNoOverlap(line, pill.worldBound, "wrapped line and " + pill.name);
                Assert.GreaterOrEqual(line.yMin, pill.worldBound.yMax, "the line is under the pills");
            }

            // This narrow, the visitors pill moves to the right end of the second row too (game-ui-hud-stable-widths):
            // the line then fills the room left of it instead of centring on the row.
            AssertNoOverlap(line, Hud.VisitorsPill.worldBound, "wrapped line and visitors pill");
            if (Hud.VisitorsWrapped)
            {
                Assert.AreSame(Hud.TopSecondRow, Hud.VisitorsPill.parent);
                Assert.Less(line.xMax, Hud.VisitorsPill.worldBound.xMin + 0.5f, "the line ends before the visitors pill");
            }
            else
            {
                Assert.GreaterOrEqual(line.yMin, Hud.VisitorsPill.worldBound.yMax, "the line is under the pills");
                Assert.AreEqual(Hud.TopSecondRow.worldBound.center.x, line.center.x, 1f, "centred on its row");
            }
            Capture(texture, "hud-layout-wrapped");

            App.Ui.Panel.targetTexture = null;
            Object.Destroy(texture);
            // With reserved widths, 21:9 at 130 % wraps too (game-ui-hud-stable-widths); at 100 % there is room again.
            SetScale(100);
            texture = UseClearedScreenSize(2560, 1080);
            yield return Frames(4);
            Assert.IsFalse(Hud.VisitorsWrapped, "the visitors pill is back in the top bar");
            Assert.AreSame(Hud.TopRight, Hud.VisitorsPill.parent);
            Assert.IsFalse(Hud.LineWrapped, "back in the top bar when there is room");
            Assert.AreSame(Hud.TopCentre, Hud.NotificationPill.parent);
            Object.Destroy(texture);
        }

        /// <summary>
        /// game-hud "Wide window at 130 %" (game-ui-hud-stable-widths): with reserved widths the centre slot is too narrow
        /// for the notification pill at 21:9 and the largest scale, so it moves to the second row, cleanly.
        /// </summary>
        [UnityTest]
        public IEnumerator WideWindow_AtTheLargestScale_PillWrapsCleanly()
        {
            yield return NewGameWithLongNotification();
            SetScale(LargestScale);
            var texture = UseClearedScreenSize(2560, 1080);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(Hud.LineWrapped, "the notification pill is on the second row");
            Assert.IsFalse(Hud.VisitorsWrapped, "the visitors pill stays in the top bar");
            AssertLaidOutWithoutOverlap($"2560x1080 at {LargestScale} %");
            Capture(texture, "hud-layout-wide-pill-" + LargestScale);
            App.Ui.Panel.targetTexture = null;
            Object.Destroy(texture);
        }

        /// <summary>game-hud "Wide window" (game-ui-notification-pill 4.1): the pill stretches between the money group and Resort, up to 115 %.</summary>
        [UnityTest]
        public IEnumerator WideWindow_PillStretchesBetweenTheMoneyGroupAndResort_WithSpace4Gaps([Values(100, 115)] int scale)
        {
            yield return NewGameWithLongNotification();
            SetScale(scale);
            var texture = UseClearedScreenSize(2560, 1080);
            yield return new WaitForSecondsRealtime(0.5f);
            var pill = Hud.NotificationPill.worldBound;
            var left = Hud.GoalsPill.worldBound;
            var resort = HudRoot.Q("resort-pill").worldBound;
            var px = HudRoot.worldBound.width / HudRoot.layout.width;
            Assert.IsFalse(Hud.LineWrapped);
            Assert.AreEqual(16f, (pill.xMin - left.xMax) / px, 1f, "space-4 after the money and Goals pills");
            Assert.AreEqual(16f, (resort.xMin - pill.xMax) / px, 1f, "space-4 before the Resort pill");
            Assert.AreEqual(resort.yMin, pill.yMin, 2f, "on the Resort pill's row");
            AssertLaidOutWithoutOverlap($"2560x1080 at {scale} %");
            Capture(texture, "hud-layout-wide-pill-" + scale);
            App.Ui.Panel.targetTexture = null;
            Object.Destroy(texture);
        }
    }
}
