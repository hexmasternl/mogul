using Mogul.Simulation.Views;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The in-game HUD (game-player-hud design §1): finds the top bar, drawer overlay and bottom bar in the Game
    /// scene's HUD document and owns one plain-C# controller per element. The Game scene's
    /// <c>GameSceneController</c> hosts it, registers the document with the theme and drives <see cref="Tick"/>.
    /// </summary>
    public sealed class HudController
    {
        /// <summary>Elements with this class take pointer input, so the camera ignores presses on them.</summary>
        public const string PickableClass = "hud-pill";

        /// <summary>How often the status source is read, in real seconds (design §3: shown within 0.5 s).</summary>
        public const double PollSeconds = 0.25;

        private double _nextPoll = double.NegativeInfinity;
        private double _now;
        private System.Action _stopListening;

        public HudController(VisualElement root)
        {
            Root = root;
            TopBar = root.Q("hud-top");
            TopLeft = root.Q("hud-top-left");
            TopCentre = root.Q("hud-top-centre");
            TopRight = root.Q("hud-top-right");
            TopSecondRow = root.Q("hud-top-second-row");
            DrawerOverlay = root.Q("hud-drawer-overlay");
            BottomBar = root.Q("hud-bottom");
            BottomLeft = root.Q("hud-bottom-left");
            BottomCentre = root.Q("hud-bottom-centre");
            BottomRight = root.Q("hud-bottom-right");
            MoneyPill = root.Q("money-pill");
            WeatherPill = root.Q("weather-pill");
            VisitorsPill = root.Q("visitors-pill");
            MainMenuButton = root.Q<Button>("main-menu");
            Money = new MoneyPillController(MoneyPill);
            Weather = new WeatherPillController(WeatherPill);
            Visitors = new VisitorsPillController(VisitorsPill);
            Notifications = new NotificationQueue(() => _now);
            Drawer = new NotificationDrawerController(root, Notifications);
        }

        public VisualElement Root { get; }

        public VisualElement TopBar { get; }

        public VisualElement TopLeft { get; }

        public VisualElement TopCentre { get; }

        public VisualElement TopRight { get; }

        public VisualElement TopSecondRow { get; }

        public VisualElement DrawerOverlay { get; }

        public VisualElement BottomBar { get; }

        public VisualElement BottomLeft { get; }

        public VisualElement BottomCentre { get; }

        public VisualElement BottomRight { get; }

        public VisualElement MoneyPill { get; }

        public VisualElement WeatherPill { get; }

        public VisualElement VisitorsPill { get; }

        public Button MainMenuButton { get; }

        public MoneyPillController Money { get; }

        public WeatherPillController Weather { get; }

        public VisitorsPillController Visitors { get; }

        /// <summary>The unread notifications and the drawer's rules.</summary>
        public NotificationQueue Notifications { get; }

        /// <summary>The collapsed line and the open drawer.</summary>
        public NotificationDrawerController Drawer { get; }

        /// <summary>Where the pills read their figures from.</summary>
        public IResortStatusSource Status { get; private set; }

        /// <summary>How many times the status source was read (for tests).</summary>
        public int Polls { get; private set; }

        /// <summary>Reads figures from <paramref name="status"/> from now on, starting with the next tick.</summary>
        public void UseStatus(IResortStatusSource status)
        {
            Status = status;
            _nextPoll = double.NegativeInfinity;
        }

        /// <summary>Takes notifications from <paramref name="feed"/> from now on (and no longer from the previous feed).</summary>
        public void UseNotifications(INotificationFeed feed)
        {
            _stopListening?.Invoke();
            _stopListening = feed != null ? Notifications.Listen(feed) : null;
        }

        /// <summary>Connects the HUD to a game's data and shows it straight away.</summary>
        public void Bind(HudSession session)
        {
            UseStatus(session.Status);
            UseNotifications(session.Notifications);
            Poll();
        }

        /// <summary>Reads the status source once, outside the clock (no income flash).</summary>
        public void Poll() => Poll(double.NaN);

        /// <summary>Reads the status source at real time <paramref name="now"/> (s) and updates every pill.</summary>
        public void Poll(double now)
        {
            if (Status == null)
            {
                return;
            }

            Polls++;
            var status = Status.Current;
            Money.Show(status.BalanceTaler, now);
            Weather.Show(status.VillageTemperatureC, status.SnowDepthTopCm, status.SnowDepthValleyCm);
            Visitors.Show(status.VisitorsInResort, status.VisitorsOnSlopes);
        }

        /// <summary>Advances the HUD by real (unscaled) time; called once per frame.</summary>
        public void Tick(double realSeconds)
        {
            _now = realSeconds;
            if (Status != null && realSeconds >= _nextPoll)
            {
                _nextPoll = realSeconds + PollSeconds;
                Poll(realSeconds);
            }

            Money.Tick(realSeconds);
            Notifications.Tick();
        }
    }
}
