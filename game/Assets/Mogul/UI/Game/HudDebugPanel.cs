#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using UnityEngine.UIElements;

namespace Mogul.UI.Game
{
    /// <summary>
    /// Development-only HUD controls (game-player-hud design §7): a "HUD (debug)" toggle in the bottom-right debug
    /// stack under a "Preview data" caption (the figures are placeholders until the simulation exists), opening
    /// buttons that raise a sample Info, Warning or Urgent notification and nudge the balance up or down, so the
    /// drawer and the income flash can be tried by click or tap. Compiled only into the editor and development builds.
    /// </summary>
    public sealed class HudDebugPanel
    {
        public const string ToggleName = "hud-debug-toggle";
        public const string PanelName = "hud-debug-panel";
        public const string PreviewName = "hud-debug-preview";
        public const string InfoName = "hud-debug-info";
        public const string WarningName = "hud-debug-warning";
        public const string UrgentName = "hud-debug-urgent";
        public const string MoneyUpName = "hud-debug-money-up";
        public const string MoneyDownName = "hud-debug-money-down";
        public const string AdvanceNightName = "hud-debug-advance-night";
        public const string SpawnVisitorsName = "hud-debug-spawn-visitors";
        public const string InjureVisitorName = "hud-debug-injure-visitor";
        public const string InjureVisitorText = "Injure a visitor";
        public const string PreviewText = "Preview data";

        /// <summary>How much one nudge changes the balance (Taler): large enough to afford a lift or a hotel in a few taps.</summary>
        public const long Nudge = 500_000;

        private static readonly (string Title, string Message)[] InfoSamples =
        {
            ("Dorfbahn reopened", "The Dorfbahn is running again after the wind hold. Queues should clear within a few minutes."),
            ("Fresh snow overnight", "12 cm of new snow fell overnight. The pistes are groomed and open."),
        };

        private static readonly (string Title, string Message)[] WarningSamples =
        {
            ("Queue at Dorfbahn: 16 min", "Skiers wait 16 minutes at the Dorfbahn valley station. A faster lift or a second line would spread them out."),
            ("Talabfahrt getting icy", "The lower Talabfahrt is turning icy in the afternoon sun. Grooming it tonight keeps it pleasant."),
        };

        private static readonly (string Title, string Message)[] UrgentSamples =
        {
            ("Skier injured on Talabfahrt", "A skier fell near the second turn of the Talabfahrt and needs help. The rescue team is on its way."),
            ("Dorfbahn stopped", "The Dorfbahn stopped with skiers on the line. The crew is checking the drive."),
        };

        private readonly HudSession _session;
        private readonly Func<double> _gameTime;
        private readonly VisualElement _panel;
        private int _raised;

        private HudDebugPanel(VisualElement host, HudSession session, Func<double> gameTime, Action advanceNight, Action spawnVisitors, Action injureVisitor)
        {
            _session = session;
            _gameTime = gameTime;
            Root = new VisualElement { name = "hud-debug", pickingMode = PickingMode.Ignore };
            Root.style.alignItems = Align.FlexEnd;

            _panel = new VisualElement { name = PanelName };
            _panel.AddToClassList("panel");
            _panel.style.marginBottom = 8;
            _panel.style.display = DisplayStyle.None;

            var title = new VisualElement();
            title.AddToClassList("panel__title-bar");
            var titleLabel = new Label("HUD (debug)");
            titleLabel.AddToClassList("label");
            titleLabel.AddToClassList("panel__title");
            title.Add(titleLabel);
            _panel.Add(title);

            var body = new VisualElement();
            body.AddToClassList("panel__body");
            var notifications = Row();
            notifications.Add(Action(InfoName, "Info", () => Raise(NotificationSeverity.Info, InfoSamples)));
            notifications.Add(Action(WarningName, "Warning", () => Raise(NotificationSeverity.Warning, WarningSamples)));
            notifications.Add(Action(UrgentName, "Urgent", () => Raise(NotificationSeverity.Urgent, UrgentSamples)));
            body.Add(notifications);
            var money = Row();
            money.Add(Action(MoneyUpName, "+" + HudFormat.Taler(Nudge), () => _session.AddToBalance(Nudge)));
            money.Add(Action(MoneyDownName, HudFormat.Minus + HudFormat.Taler(Nudge), () => _session.AddToBalance(-Nudge)));
            body.Add(money);
            if (advanceNight != null)
            {
                // Runs the nightly resort value recalculation and reputation update now (game-resort-value task 5.3).
                var night = Row();
                AdvanceNight = Action(AdvanceNightName, "Advance night", advanceNight);
                night.Add(AdvanceNight);
                body.Add(night);
            }

            if (spawnVisitors != null)
            {
                // Adds a stay group in a hotel and a day group at a parking lot now (game-play-visitor-spawning 5.3).
                var visitors = Row();
                SpawnVisitors = Action(SpawnVisitorsName, "Spawn visitors", spawnVisitors);
                visitors.Add(SpawnVisitors);
                if (injureVisitor != null)
                {
                    // A moderate injury for a random skier where they are, with the alarm (game-play-ski-patrol-rescue 5.2).
                    InjureVisitor = Action(InjureVisitorName, InjureVisitorText, injureVisitor);
                    visitors.Add(InjureVisitor);
                }

                body.Add(visitors);
            }

            _panel.Add(body);

            Preview = new Label(PreviewText) { name = PreviewName, pickingMode = PickingMode.Ignore };
            Preview.AddToClassList("caption");
            Preview.style.marginBottom = 4;

            Toggle = Action(ToggleName, "HUD (debug)", () => IsOpen = !IsOpen);
            Toggle.style.marginRight = 0;

            Root.Add(_panel);
            Root.Add(Preview);
            Root.Add(Toggle);
            host.Add(Root);
        }

        public VisualElement Root { get; }

        public Button Toggle { get; }

        /// <summary>The Advance night command; null when the panel was attached without one.</summary>
        public Button AdvanceNight { get; }

        /// <summary>The visitor spawn command; null when the panel was attached without one.</summary>
        public Button SpawnVisitors { get; }

        /// <summary>"Injure a visitor"; null when the panel was attached without it.</summary>
        public Button InjureVisitor { get; }

        /// <summary>Always shown in development builds: the HUD's figures are placeholders.</summary>
        public Label Preview { get; }

        public bool IsOpen
        {
            get => _panel.style.display == DisplayStyle.Flex;
            set => _panel.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Adds the controls to the HUD's debug stack (bottom right, inside its safe area).</summary>
        /// <param name="advanceNight">Runs one night of the running game (resort value and reputation); no button when null.</param>
        /// <param name="spawnVisitors">Spawns test visitors in the running game; no button when null.</param>
        /// <param name="injureVisitor">Injures a skiing visitor in the running game (needs spawnVisitors' row); no button when null.</param>
        public static HudDebugPanel Attach(VisualElement host, HudSession session, Func<double> gameTime, Action advanceNight = null,
            Action spawnVisitors = null, Action injureVisitor = null) =>
            new HudDebugPanel(host, session, gameTime, advanceNight, spawnVisitors, injureVisitor);

        private void Raise(NotificationSeverity severity, (string Title, string Message)[] samples)
        {
            var (title, message) = samples[_raised++ % samples.Length];
            _session.PlaceholderNotifications.Raise(severity, title, message, _gameTime());
        }

        private static VisualElement Row()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexWrap = Wrap.NoWrap;
            return row;
        }

        private static Button Action(string name, string text, Action clicked)
        {
            var button = new Button(clicked) { name = name, text = text };
            button.AddToClassList("mogul-button");
            // 48, not 44: layout snaps to physical pixels at the panel scale, which can shave a fraction off.
            button.style.minWidth = 48;
            button.style.minHeight = 48;
            button.style.flexShrink = 0;
            button.style.marginRight = 8;
            button.style.marginTop = 4;
            return button;
        }
    }
}
#endif
