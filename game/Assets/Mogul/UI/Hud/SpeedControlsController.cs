using System.Collections.Generic;
using Mogul.Simulation.Session;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The HUD speed control group (game-hud-time-controls design §3, time-controls spec): four non-focusable buttons
    /// below the money pill that select Pause, Play, Fast forward and Hyper speed on the session's
    /// <see cref="GameSpeedControl"/>. Only the selected button carries <see cref="SelectedClass"/>. Follows a newly
    /// published session (continue from the main menu) through <see cref="Use"/>.
    /// </summary>
    public sealed class SpeedControlsController
    {
        public const string SelectedClass = "speed-button--selected";

        /// <summary>The speeds in the order of the buttons, left to right.</summary>
        public static readonly GameSpeed[] Order = { GameSpeed.Paused, GameSpeed.Play, GameSpeed.FastForward, GameSpeed.Hyper };

        /// <summary>The accessible label of each speed (also the button's tooltip).</summary>
        public static string LabelOf(GameSpeed speed)
        {
            switch (speed)
            {
                case GameSpeed.Paused: return "Pause";
                case GameSpeed.Play: return "Play";
                case GameSpeed.FastForward: return "Fast forward";
                default: return "Hyper speed";
            }
        }

        public static string NameOf(GameSpeed speed)
        {
            switch (speed)
            {
                case GameSpeed.Paused: return "speed-pause";
                case GameSpeed.Play: return "speed-play";
                case GameSpeed.FastForward: return "speed-fast-forward";
                default: return "speed-hyper";
            }
        }

        private readonly Dictionary<GameSpeed, Button> _buttons = new Dictionary<GameSpeed, Button>();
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
            }

            Refresh();
        }

        public VisualElement Root { get; }

        /// <summary>The session whose speed the group shows and sets; null outside a game.</summary>
        public GameSession Session => _session;

        public Button ButtonOf(GameSpeed speed) => _buttons[speed];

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
            foreach (var pair in _buttons)
            {
                var selected = pair.Key == current;
                pair.Value.EnableInClassList(SelectedClass, selected);
                pair.Value.tooltip = selected ? LabelOf(pair.Key) + " (selected)" : LabelOf(pair.Key);
            }
        }
    }
}
