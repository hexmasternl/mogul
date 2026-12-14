using System;
using Mogul.Simulation.Views;
using Unity.Profiling;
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

        /// <summary>
        /// Below this width (reference px) the centre slot gives the notification pill a row of its own: the pill's minimum
        /// width (severity icon, handle and OK; game-ui-notification-pill design risks).
        /// </summary>
        public const float MinCentreWidth = 176f;

        /// <summary>The top-bar class for the last step when the row is still short of room: the empty centre slot drops its space-4 margins and the pills narrow their inner gaps from space-4 to space-2.</summary>
        public const string TightClass = "hud-top--tight";

        /// <summary>What <see cref="TightClass"/> gives back: the centre slot's two space-4 margins and two pill gaps narrowed by space-2.</summary>
        const float TightSaving = 48f;

        /// <summary>Profiler marker around <see cref="Tick"/>; the HUD's share of the 1 ms UI budget (design: UI budget).</summary>
        public const string TickMarkerName = "Mogul.Hud.Tick";

        private static readonly ProfilerMarker TickMarker = new(TickMarkerName);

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
            TimePill = root.Q("time-pill");
            WeatherPill = root.Q("weather-pill");
            VisitorsPill = root.Q("visitors-pill");
            GoalsPill = root.Q("goals-pill");
            HomeButton = root.Q<Button>("home");
            Money = new MoneyPillController(MoneyPill);
            Time = new TimePillController(TimePill);
            Weather = new WeatherPillController(WeatherPill);
            Visitors = new VisitorsPillController(VisitorsPill);
            Goals = new GoalsPillController(GoalsPill);
            Notifications = new NotificationHistory(() => _now);
            NotificationPill = root.Q("notification-pill");
            Pill = new NotificationPillController(NotificationPill, Notifications);
            Drawer = new NotificationDrawerController(root, Notifications, Pill);
            TopCentre.RegisterCallback<GeometryChangedEvent>(_ => UpdateWrap());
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

        /// <summary>The time pill (game-hud-time-of-day design §7).</summary>
        public VisualElement TimePill { get; }

        public VisualElement WeatherPill { get; }

        public VisualElement VisitorsPill { get; }

        /// <summary>The round Home button left of the money pill (game-ui-hud-updates design §3): asks before leaving.</summary>
        public Button HomeButton { get; }

        public MoneyPillController Money { get; }

        public TimePillController Time { get; }

        /// <summary>The game clock the time pill reads; none until a game is running.</summary>
        public Mogul.Simulation.Time.IGameClockView Clock { get; private set; }

        public WeatherPillController Weather { get; }

        public VisitorsPillController Visitors { get; }

        /// <summary>The Goals pill right of the money pill (game-play-milestones design §6).</summary>
        public VisualElement GoalsPill { get; }

        public GoalsPillController Goals { get; }

        /// <summary>The notification history: the pill's and the drawer's rules.</summary>
        public NotificationHistory Notifications { get; }

        /// <summary>The notification pill in the top bar (game-ui-notification-pill design §3).</summary>
        public VisualElement NotificationPill { get; }

        public NotificationPillController Pill { get; }

        /// <summary>The notification drawer under the pill.</summary>
        public NotificationDrawerController Drawer { get; }

        /// <summary>True while the notification pill sits on its own row under the pills.</summary>
        public bool LineWrapped { get; private set; }

        /// <summary>True while the top row uses <see cref="TightClass"/> because it did not fit otherwise.</summary>
        public bool Tight => TopBar.ClassListContains(TightClass);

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
        /// <summary>Reads the game date and time from <paramref name="clock"/> on every poll.</summary>
        public void UseClock(Mogul.Simulation.Time.IGameClockView clock)
        {
            Clock = clock;
            Time.Show(clock);
        }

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
            Time.Show(Clock);
            if (Status == null)
            {
                return;
            }

            Polls++;
            var status = Status.Current;
            Money.Show(status.BalanceTaler, now);
            Weather.Show(status.VillageTemperatureC, status.SnowDepthTopCm, status.SnowDepthValleyCm, status.Sky, status.WindKmh);
            Visitors.Show(status.VisitorsInResort, status.VisitorsOnSlopes);
        }

        /// <summary>
        /// Moves the notification pill under the other pills when the centre slot is narrower than <see cref="MinCentreWidth"/>,
        /// and back when it is wide enough again. The slot keeps its flex share either way, so its width is the test.
        /// </summary>
        public void UpdateWrap()
        {
            var width = TopCentre.layout.width;
            if (float.IsNaN(width))
            {
                return;
            }

            // The weather pill drops its wind first when the row is short of room (game-play-weather design risks).
            var overflow = !float.IsNaN(TopRight.worldBound.xMax) && TopRight.worldBound.xMax > TopBar.worldBound.xMax + 0.5f;
            // Then the Goals pill drops its caption (game-play-milestones 4.2); room comes back in the opposite order.
            if (overflow || width < MinCentreWidth)
            {
                if (!Weather.Compact && Weather.Wind != null)
                {
                    Weather.SetCompact(true); // the row lays out again and calls back
                    TopBar.schedule.Execute(UpdateWrap); // the centre may stay at 0 while the right group still overflows
                }
                else if (overflow && !Goals.Compact)
                {
                    Goals.SetCompact(true);
                }
                else if (overflow && !Tight)
                {
                    // Last: tighter margins and gaps (the Home button made the row 54 px longer).
                    TopBar.AddToClassList(TightClass);
                }
                else if (!overflow && Tight && width >= TightSaving + 8f)
                {
                    TopBar.RemoveFromClassList(TightClass); // room for the margins and gaps again, with a little slack
                }
            }
            else if (Tight)
            {
                TopBar.RemoveFromClassList(TightClass);
            }
            else if (Goals.Compact)
            {
                if (width - Math.Max(Goals.CaptionWidth, 48f) >= MinCentreWidth + 16f) // a little slack, so it never flips back and forth
                {
                    Goals.SetCompact(false);
                }
            }
            else if (Weather.Compact && width - Weather.WindWidth >= MinCentreWidth + 24f)
            {
                // Slack for the wind label's gap (about 10 px beyond WindWidth): without it the centre lands just under
                // MinCentreWidth, the row wraps, and the wind flips back and forth in one layout pass.
                Weather.SetCompact(false);
            }

            var wrap = width < MinCentreWidth;
            if (wrap == LineWrapped)
            {
                return;
            }

            LineWrapped = wrap;
            (wrap ? TopSecondRow : TopCentre).Add(NotificationPill);
            TopSecondRow.EnableInClassList("hud--hidden", !wrap);
        }

        /// <summary>Advances the HUD by real (unscaled) time; called once per frame.</summary>
        public void Tick(double realSeconds)
        {
            using var _ = TickMarker.Auto();
            _now = realSeconds;
            if ((Status != null || Clock != null) && realSeconds >= _nextPoll)
            {
                _nextPoll = realSeconds + PollSeconds;
                Poll(realSeconds);
            }

            Money.Tick(realSeconds);
            Notifications.Tick();
        }
    }
}
