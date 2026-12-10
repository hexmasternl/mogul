using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Session;
using Mogul.Simulation.Time;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The HUD speed control group (game-hud-time-controls design §3, game-play-game-speeds design §3–§4, time-controls
    /// spec): five non-focusable buttons below the money pill that select Pause, Play, Fast, Faster and Fastest on the
    /// session's <see cref="GameSpeedControl"/>. Each running speed shows its game-time factor (speed factor × the
    /// daytime clock rate: 15×, 60×, 120×, 300× by default) as visible text; Pause shows only its icon. Only the
    /// selected button carries <see cref="SelectedClass"/>. Follows a newly published session (continue from the main
    /// menu) through <see cref="Use"/>.
    /// </summary>
    public sealed class SpeedControlsController
    {
        public const string SelectedClass = "speed-button--selected";

        /// <summary>The speeds in the order of the buttons, left to right.</summary>
        public static readonly GameSpeed[] Order = { GameSpeed.Paused, GameSpeed.Play, GameSpeed.Fast, GameSpeed.Faster, GameSpeed.Fastest };

        /// <summary>The name of each speed.</summary>
        public static string LabelOf(GameSpeed speed)
        {
            switch (speed)
            {
                case GameSpeed.Paused: return "Pause";
                case GameSpeed.Play: return "Play";
                case GameSpeed.Fast: return "Fast";
                case GameSpeed.Faster: return "Faster";
                default: return "Fastest";
            }
        }

        public static string NameOf(GameSpeed speed)
        {
            switch (speed)
            {
                case GameSpeed.Paused: return "speed-pause";
                case GameSpeed.Play: return "speed-play";
                case GameSpeed.Fast: return "speed-fast";
                case GameSpeed.Faster: return "speed-faster";
                default: return "speed-fastest";
            }
        }

        /// <summary>
        /// The visible factor text of <paramref name="speed"/> with <paramref name="factors"/> and the daytime clock rate
        /// <paramref name="dayRate"/>: "15×" for Play by default, empty for Pause.
        /// </summary>
        public static string FactorText(GameSpeed speed, GameSpeedControl factors, int dayRate = GameClockSettings.DayRate) =>
            speed == GameSpeed.Paused ? string.Empty
                : factors.GameTimeFactorOf(speed, dayRate).ToString("0.##", CultureInfo.InvariantCulture) + "×";

        /// <summary>
        /// The accessible label of <paramref name="speed"/> (also the button's tooltip): the name, plus the factor in words
        /// for a running speed ("Fast, 60 times").
        /// </summary>
        public static string AccessibleLabelOf(GameSpeed speed, GameSpeedControl factors, int dayRate = GameClockSettings.DayRate) =>
            speed == GameSpeed.Paused ? LabelOf(speed)
                : LabelOf(speed) + ", " + factors.GameTimeFactorOf(speed, dayRate).ToString("0.##", CultureInfo.InvariantCulture) + " times";

        /// <summary>The factors shown while no session is published (the defaults).</summary>
        private static readonly GameSpeedControl DefaultFactors = new GameSpeedControl();

        private readonly Dictionary<GameSpeed, Button> _buttons = new Dictionary<GameSpeed, Button>();
        private readonly Dictionary<GameSpeed, Label> _factors = new Dictionary<GameSpeed, Label>();
        private GameSession _session;

        public SpeedControlsController(VisualElement root)
        {
            Root = root;
            foreach (var speed in Order)
            {
                var button = root.Q<Button>(NameOf(speed));
                var picked = speed;
                button.focusable = false; // Space stays the shortcut's, never a click on the last pressed button
                button.tooltip = LabelOf(speed);
                button.clicked += () => _session?.Speed.Select(picked);
                _buttons[speed] = button;
                var factor = root.Q<Label>(NameOf(speed) + "-factor");
                if (factor != null)
                {
                    _factors[speed] = factor;
                }
            }

            Refresh();
        }

        public VisualElement Root { get; }

        /// <summary>The session whose speed the group shows and sets; null outside a game.</summary>
        public GameSession Session => _session;

        public Button ButtonOf(GameSpeed speed) => _buttons[speed];

        /// <summary>The visible factor label of <paramref name="speed"/>'s button; null for Pause.</summary>
        public Label FactorLabelOf(GameSpeed speed) => _factors.TryGetValue(speed, out var label) ? label : null;

        /// <summary>True when <paramref name="speed"/>'s button shows (and reports) the selected state.</summary>
        public bool IsSelected(GameSpeed speed) => _buttons[speed].ClassListContains(SelectedClass);

        /// <summary>Shows and controls <paramref name="session"/>'s speed (a new game or a continued one).</summary>
        public void Use(GameSession session)
        {
            if (ReferenceEquals(session, _session))
            {
                return;
            }

            if (_session != null)
            {
                _session.Speed.Changed -= OnChanged;
            }

            _session = session;
            if (_session != null)
            {
                _session.Speed.Changed += OnChanged;
            }

            Refresh();
        }

        private void OnChanged(GameSpeed speed) => Refresh();

        private void Refresh()
        {
            var current = _session != null ? _session.Speed.Current : GameSpeed.Paused;
            var factors = _session != null ? _session.Speed : DefaultFactors;
            foreach (var pair in _buttons)
            {
                var selected = pair.Key == current;
                var label = AccessibleLabelOf(pair.Key, factors);
                pair.Value.EnableInClassList(SelectedClass, selected);
                pair.Value.tooltip = selected ? label + " (selected)" : label;
                if (_factors.TryGetValue(pair.Key, out var factor))
                {
                    factor.text = FactorText(pair.Key, factors);
                }
            }
        }
    }
}
