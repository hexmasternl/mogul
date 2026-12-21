using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Game
{
    /// <summary>
    /// Wait badges over the lifts (game-play-lift-queues design §4, lift-queues spec "Wait badge"): one pooled button per
    /// lift with a wait of 5 min or more, placed over its base station every frame and hidden behind the camera or for
    /// stopped lifts. It shows a band icon (5–9, 10–19, 20 min or more) and "N min", so the band never depends on colour
    /// alone; tapping or clicking it selects the lift, which opens its details panel. Contents refresh a few times a
    /// second; positions every frame.
    /// </summary>
    public sealed class LiftWaitBadges
    {
        public const int ShowFromMinutes = 5;
        public const string LayerName = "lift-wait-badges";
        public const string ClassName = "lift-wait-badge";

        /// <summary>Metres above the ground at the base station.</summary>
        public const float HeightAbove = 12f;

        /// <summary>Seconds between content refreshes.</summary>
        public const float RefreshSeconds = 0.25f;

        /// <summary>One badge: the button, its band icon and its text.</summary>
        public sealed class Badge
        {
            public Button Button;
            public VisualElement Icon;
            public Label Text;

            /// <summary>The text's width reservation (<c>00 min</c>, game-ui-hud-stable-widths design §7); it belongs to this pooled badge.</summary>
            public Mogul.UI.Hud.ReservedWidth Reserved;

            public int LiftId;
            public int Band;
            public Vector3 World;
        }

        private readonly Func<GameSession> _session;
        private readonly Dictionary<int, Badge> _shown = new Dictionary<int, Badge>();
        private readonly Stack<Badge> _pool = new Stack<Badge>();
        private readonly List<int> _gone = new List<int>();
        private float _sinceRefresh = float.MaxValue;

        public LiftWaitBadges(VisualElement root, Func<GameSession> session)
        {
            _session = session;
            Layer = new VisualElement { name = LayerName, pickingMode = PickingMode.Ignore };
            Layer.style.position = Position.Absolute;
            Layer.style.left = Layer.style.top = Layer.style.right = Layer.style.bottom = 0;
            var host = root?.Q("hud") ?? root;
            host?.Insert(0, Layer); // under the HUD panels, with the HUD's style sheets
        }

        public VisualElement Layer { get; }

        /// <summary>
        /// True while the queue times overlay is on (map-overlays spec "One wait label per lift"): the badges are hidden so
        /// each lift has one wait label, and come back when it is turned off.
        /// </summary>
        public bool Suppressed
        {
            get => _suppressed;
            set
            {
                _suppressed = value;
                Layer.style.display = value ? DisplayStyle.None : DisplayStyle.Flex;
                _sinceRefresh = float.MaxValue; // refresh as soon as they are back
            }
        }

        private bool _suppressed;

        /// <summary>Badges shown now, by lift id.</summary>
        public IReadOnlyDictionary<int, Badge> Shown => _shown;

        /// <summary>0 no badge, 1 for 5–9 min, 2 for 10–19 min, 3 for 20 min or more; Stopped and Closed have none.</summary>
        public static int BandOf(int wait) => !LiftQueueStats.IsNumber(wait) || wait < ShowFromMinutes ? 0 : wait < 10 ? 1 : wait < 20 ? 2 : 3;

        /// <summary>The band's icon class.</summary>
        public static string IconClass(int band) => band switch
        {
            3 => "hud-icon--urgent",
            2 => "hud-icon--warning",
            _ => "hud-icon--info",
        };

        /// <summary>The band's modifier class on the badge.</summary>
        public static string BandClass(int band) => band switch
        {
            3 => ClassName + "--very-long",
            2 => ClassName + "--long",
            _ => ClassName + "--short",
        };

        public static string Text(int wait) => wait.ToString(CultureInfo.InvariantCulture) + " min";

        /// <summary>Every frame: refreshes the set of badges now and then, and moves each over its base station.</summary>
        public void Tick(float deltaSeconds, Camera camera)
        {
            if (_suppressed)
            {
                return;
            }

            _sinceRefresh += deltaSeconds;
            if (_sinceRefresh >= RefreshSeconds)
            {
                _sinceRefresh = 0f;
                Refresh();
            }

            Place(camera);
        }

        /// <summary>Adds, updates and hides badges from the lifts' waits now.</summary>
        public void Refresh()
        {
            var session = _session();
            var network = session?.Visitors.Network;
            _gone.Clear();
            foreach (var id in _shown.Keys)
            {
                if (network == null || !network.Lifts.ContainsKey(id) || BandOf(session.Visitors.QueueStats.WaitOf(id)) == 0)
                {
                    _gone.Add(id);
                }
            }

            foreach (var id in _gone)
            {
                Release(_shown[id]);
                _shown.Remove(id);
            }

            if (network == null)
            {
                return;
            }

            foreach (var pair in network.Lifts)
            {
                var wait = session.Visitors.QueueStats.WaitOf(pair.Key);
                var band = BandOf(wait);
                if (band == 0)
                {
                    continue;
                }

                if (!_shown.TryGetValue(pair.Key, out var badge))
                {
                    _shown[pair.Key] = badge = Take(pair.Key);
                }

                var text = Text(wait);
                if (badge.Text.text != text)
                {
                    badge.Text.text = text;
                    badge.Reserved.Grow();
                }

                if (badge.Band != band)
                {
                    badge.Button.RemoveFromClassList(BandClass(badge.Band));
                    badge.Icon.RemoveFromClassList(IconClass(badge.Band));
                    badge.Band = band;
                    badge.Button.AddToClassList(BandClass(band));
                    badge.Icon.AddToClassList(IconClass(band));
                }

                badge.World = WorldOf(session, pair.Value);
            }
        }

        /// <summary>Above the base station: the network entrance moved up the line to the station, on the ground.</summary>
        public static Vector3 WorldOf(GameSession session, in NetworkLift lift)
        {
            var axis = lift.Exit - lift.Entrance;
            var length = math.length(axis);
            var at = length > LiftEnds.EntranceBehindBase ? lift.Entrance + axis / length * LiftEnds.EntranceBehindBase : lift.Entrance;
            var ground = session.Field != null ? session.Profile.ToWorldY(session.Field.AltitudeAt(at.x, at.y)) : 0f;
            return new Vector3(at.x, ground + HeightAbove, at.y);
        }

        private void Place(Camera camera)
        {
            foreach (var badge in _shown.Values)
            {
                var panel = badge.Button.panel;
                if (camera == null || panel == null)
                {
                    continue;
                }

                var screen = camera.WorldToScreenPoint(badge.World);
                var visible = screen.z > 0f;
                badge.Button.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                if (!visible)
                {
                    continue;
                }

                var p = Layer.WorldToLocal(RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y)));
                var size = badge.Button.layout;
                var w = float.IsNaN(size.width) ? 0f : size.width;
                var h = float.IsNaN(size.height) ? 0f : size.height;
                badge.Button.style.left = p.x - w * 0.5f;
                badge.Button.style.top = p.y - h;
            }
        }

        private Badge Take(int liftId)
        {
            var badge = _pool.Count > 0 ? _pool.Pop() : Create();
            badge.LiftId = liftId;
            badge.Button.name = ClassName + "-" + liftId;
            badge.Button.style.display = DisplayStyle.Flex;
            Layer.Add(badge.Button);
            return badge;
        }

        private void Release(Badge badge)
        {
            badge.Button.RemoveFromHierarchy();
            _pool.Push(badge);
        }

        private Badge Create()
        {
            var badge = new Badge();
            badge.Button = new Button(() => Select(badge.LiftId)) { text = string.Empty };
            badge.Button.AddToClassList(ClassName);
            badge.Button.style.position = Position.Absolute;
            badge.Icon = new VisualElement { name = "lift-wait-badge-icon", pickingMode = PickingMode.Ignore };
            badge.Icon.AddToClassList("hud-icon");
            badge.Icon.AddToClassList(ClassName + "__icon");
            badge.Text = new Label { name = "lift-wait-badge-text", pickingMode = PickingMode.Ignore };
            badge.Text.AddToClassList(ClassName + "__text");
            badge.Text.AddToClassList("hud-figure--reserved");
            badge.Reserved = new Mogul.UI.Hud.ReservedWidth(badge.Text, Mogul.UI.Hud.HudFormat.WaitTemplate);
            badge.Button.Add(badge.Icon);
            badge.Button.Add(badge.Text);
            return badge;
        }

        /// <summary>The same path as tapping the lift in the world: select it, which opens its details panel.</summary>
        private static void Select(int liftId) => WorldSelectionHub.Select(new SelectionTarget(SelectionKind.Lift, liftId));
    }
}
