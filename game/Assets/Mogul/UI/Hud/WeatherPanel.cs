using System;
using System.Globalization;
using Mogul.Simulation.Session;
using Mogul.Simulation.Weather;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The weather panel (game-play-weather design §7; weather-forecast spec): current conditions (Now) and the 3-day
    /// forecast by morning and afternoon with confidence. Right-anchored below the top HUD row, scrollable, closed by
    /// its Close button, a tap outside or Escape; one of the HUD's top popups. The Now section refreshes every game
    /// hour, the Forecast section when a forecast is issued.
    /// </summary>
    public sealed class WeatherPanel
    {
        public const string InstanceName = "weather-instance";
        public const string HiddenClass = "hud--hidden";
        public const float Gap = 8f;
        public const float MaxWidth = 380f;

        private readonly VisualElement _hud;
        private readonly Func<GameSession> _session;
        private readonly HudPopups _popups;
        private long _shownHour = long.MinValue;
        private DateTime _shownIssue = DateTime.MinValue;

        public WeatherPanel(VisualElement root, Func<GameSession> session, HudPopups popups = null)
        {
            _hud = root;
            _session = session;
            _popups = popups;
            Container = root.Q(InstanceName);
            Frame = Container.Q("weather-frame");
            Panel = Container.Q("weather-panel");
            CloseButton = Container.Q<Button>("weather-close");
            Body = Container.Q<ScrollView>("weather-body");
            Now = Container.Q("weather-now");
            ForecastRows = Container.Q("weather-forecast");
            CloseButton.clicked += Close;
            Panel.RegisterCallback<NavigationCancelEvent>(evt =>
            {
                evt.StopPropagation();
                Close();
            });
            Panel.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            Container.RegisterCallback<PointerDownEvent>(OnPointerDown); // a tap outside the frame closes
            Container.RegisterCallback<GeometryChangedEvent>(_ => Layout());
            Container.style.display = DisplayStyle.None;
            Container.schedule.Execute(Poll).Every(250);
            _popups?.Register(HudPopup.Weather, Close);
        }

        public VisualElement Container { get; }
        public VisualElement Frame { get; }
        public VisualElement Panel { get; }
        public Button CloseButton { get; }
        public ScrollView Body { get; }
        public VisualElement Now { get; }
        public VisualElement ForecastRows { get; }
        public bool IsOpen { get; private set; }

        /// <summary>Times the Now section and the Forecast section were rebuilt (for tests).</summary>
        public int NowRefreshes { get; private set; }

        public int ForecastRefreshes { get; private set; }

        /// <summary>The forecast shown, or null.</summary>
        public WeatherForecast ShownForecast { get; private set; }

        public event Action Opened;
        public event Action Closed;

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        public void Open()
        {
            if (IsOpen || _session() == null)
            {
                return;
            }

            IsOpen = true;
            _shownHour = long.MinValue;
            _shownIssue = DateTime.MinValue;
            Poll();
            Container.RemoveFromClassList(HiddenClass);
            Container.style.display = DisplayStyle.Flex;
            Body.scrollOffset = Vector2.zero;
            Layout();
            Panel.Focus();
            _popups?.Opened(HudPopup.Weather);
            Opened?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            Container.style.display = DisplayStyle.None;
            _popups?.Closed(HudPopup.Weather);
            Closed?.Invoke();
        }

        /// <summary>Refreshes Now when the game hour changed and the Forecast when a new one was issued.</summary>
        public void Poll()
        {
            var game = _session();
            if (!IsOpen || game == null)
            {
                return;
            }

            var hour = game.Calendar.GameSeconds / 3600L;
            if (hour != _shownHour)
            {
                _shownHour = hour;
                ShowNow(game);
            }

            var forecast = game.Forecast;
            if (forecast.IssueDate != _shownIssue)
            {
                _shownIssue = forecast.IssueDate;
                ShowForecast(forecast);
            }
        }

        private void ShowNow(GameSession game)
        {
            NowRefreshes++;
            var h = game.WeatherHeights;
            var village = game.WeatherAt(h.Village);
            var summit = game.WeatherAt(h.Summit);
            Now.Clear();
            Now.Add(Row(WeatherPillController.SkyIconClass(village.Sky), WeatherPillController.SkyName(village.Sky), ""));
            Now.Add(Row("hud-icon--temperature", "Village", HudFormat.Temperature(village.AirC) + " · feels " + HudFormat.Temperature(village.FeelsLikeC)));
            Now.Add(Row("hud-icon--top", "Summit", HudFormat.Temperature(summit.AirC) + " · feels " + HudFormat.Temperature(summit.FeelsLikeC)));
            Now.Add(Row("hud-icon--wind", "Wind village", HudFormat.Wind(village.WindKmh) + " " + Compass(village.WindDirectionDeg)));
            Now.Add(Row("hud-icon--wind", "Wind summit", HudFormat.Wind(summit.WindKmh) + " " + Compass(summit.WindDirectionDeg)));
            Now.Add(Row(null, "Visibility", village.Visibility.ToString()));
            Now.Add(Row("hud-icon--top", "Snow Top", HudFormat.SnowDepth(game.SnowDepths.TopCm)));
            Now.Add(Row("hud-icon--valley", "Snow Valley", HudFormat.SnowDepth(game.SnowDepths.ValleyCm)));
            Now.Add(Row(null, "Fresh snow 24 h (Top)", HudFormat.SnowDepth(FreshSnow24h(game))));
        }

        private static float FreshSnow24h(GameSession game)
        {
            var now = game.Calendar.LocalDateTime;
            var sum = 0f;
            for (var i = 1; i <= 24; i++)
            {
                sum += game.Weather.At(now.AddHours(-i), game.WeatherHeights.Top).SnowCm;
            }

            return sum;
        }

        private void ShowForecast(WeatherForecast forecast)
        {
            ForecastRefreshes++;
            ShownForecast = forecast;
            ForecastRows.Clear();
            foreach (var day in forecast.DaysAhead)
            {
                var header = new Label(day.Date.ToString("dddd d MMM", CultureInfo.InvariantCulture) + " · confidence " + day.Confidence)
                    { pickingMode = PickingMode.Ignore };
                header.AddToClassList("body");
                header.AddToClassList("weather-panel__day");
                ForecastRows.Add(header);
                var cells = new VisualElement { pickingMode = PickingMode.Ignore };
                cells.AddToClassList("weather-panel__cells");
                cells.Add(Cell("Morning", day.Morning));
                cells.Add(Cell("Afternoon", day.Afternoon));
                ForecastRows.Add(cells);
            }
        }

        private static VisualElement Cell(string title, in ForecastHalf half)
        {
            var cell = new VisualElement { pickingMode = PickingMode.Ignore };
            cell.AddToClassList("weather-panel__cell");
            cell.Add(Text(title, "caption"));
            cell.Add(Row(WeatherPillController.SkyIconClass(half.Sky), WeatherPillController.SkyName(half.Sky), ""));
            cell.Add(Text("Village " + HudFormat.Temperature(half.VillageMinC) + " to " + HudFormat.Temperature(half.VillageMaxC), "body"));
            cell.Add(Text("Summit " + HudFormat.Temperature(half.SummitMinC) + " to " + HudFormat.Temperature(half.SummitMaxC), "body"));
            cell.Add(Text("Wind " + HudFormat.Wind(half.WindKmh), "body"));
            cell.Add(Text("Snow Top " + HudFormat.SnowDepth(half.FreshSnowTopCm), "body"));
            return cell;
        }

        private static Label Text(string text, string cls)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(cls);
            return label;
        }

        private static VisualElement Row(string icon, string name, string value)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("weather-panel__row");
            if (icon != null)
            {
                var i = new VisualElement { pickingMode = PickingMode.Ignore };
                i.AddToClassList("hud-icon");
                i.AddToClassList(icon);
                row.Add(i);
            }

            var n = Text(name, "body");
            n.AddToClassList("weather-panel__name");
            row.Add(n);
            if (!string.IsNullOrEmpty(value))
            {
                var v = Text(value, "figure");
                v.AddToClassList("weather-panel__value");
                row.Add(v);
            }

            return row;
        }

        /// <summary>The 8-point compass name of a wind direction (where it comes from).</summary>
        public static string Compass(float degrees)
        {
            string[] names = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            var i = (int)Mathf.Repeat(Mathf.Round(degrees / 45f), 8f);
            return names[i];
        }

        /// <summary>Keeps the panel right-anchored below the top HUD row and above the bottom bar at any window shape and UI scale.</summary>
        public void Layout()
        {
            var area = Container.worldBound;
            if (float.IsNaN(area.width) || area.width <= 0f)
            {
                return;
            }

            var top = Mathf.Max(area.yMin + 24f, Bottom("hud-top-area"), Bottom("notification-line"));
            var bottom = Mathf.Min(area.yMax - 24f, Top("build"), Top("main-menu"));
            var strip = _hud.Q("camera-controls-strip");
            if (strip != null && strip.resolvedStyle.display != DisplayStyle.None && strip.worldBound.width > 0f && strip.worldBound.yMin < bottom)
            {
                bottom = Mathf.Min(bottom, strip.worldBound.yMin - Gap);
            }

            Frame.style.top = top - area.yMin;
            Frame.style.bottom = Mathf.Max(0f, area.yMax - bottom);
            Frame.style.right = 24f;
            Frame.style.left = StyleKeyword.Auto;
            Frame.style.width = Mathf.Max(0f, Mathf.Min(MaxWidth, area.width - 48f));
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (IsOpen && evt.target == Container)
            {
                evt.StopPropagation();
                Close();
            }
        }

        private void OnKey(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape)
            {
                evt.StopPropagation();
                Close();
            }
        }

        private float Bottom(string name)
        {
            var e = _hud.Q(name);
            return e != null && e.worldBound.height > 0f && !float.IsNaN(e.worldBound.yMax) ? e.worldBound.yMax + Gap : float.MinValue;
        }

        private float Top(string name)
        {
            var e = _hud.Q(name);
            return e != null && e.worldBound.height > 0f && !float.IsNaN(e.worldBound.yMin) ? e.worldBound.yMin - Gap : float.MaxValue;
        }
    }
}
