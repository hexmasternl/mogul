using System;
using System.Collections.Generic;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Game
{
    /// <summary>One world label an overlay wants: a key unique within its source, where it stands, its text and its band.</summary>
    public struct OverlayLabelData
    {
        public int Key;
        public Vector3 World;
        public string Text;

        /// <summary>The band icon (<c>hud-icon--…</c> or <c>overlay-mark--…</c>).</summary>
        public string IconClass;

        /// <summary>The design token the label's ring takes ("valid", "invalid"…).</summary>
        public string ColourToken;
    }

    /// <summary>
    /// What an overlay shows as world labels (game-ui-map-overlays design §3): slope snow depths, lift waits, area names.
    /// <see cref="OverlayLabelLayer"/> asks the source of the active overlay a few times a second and calls
    /// <see cref="Clicked"/> when a label is tapped. A later overlay with labels adds its own source.
    /// </summary>
    public interface IOverlayLabelSource
    {
        /// <summary>The overlay whose labels these are.</summary>
        string OverlayId { get; }

        /// <summary>Adds the labels for the game now to <paramref name="into"/> (cleared by the caller).</summary>
        void Collect(GameSession session, List<OverlayLabelData> into);

        /// <summary>A label was clicked or tapped (the same path as tapping its object in the world).</summary>
        void Clicked(int key);
    }

    /// <summary>
    /// The pooled world labels of the map overlays (game-ui-map-overlays design §3): UI Toolkit buttons placed at the
    /// projection of a world point every frame, hidden behind the camera and off-screen, with text refreshed at most four
    /// times a second. Each label is at least 44 × 44 reference pixels, carries a band icon and text, and is a button, so a
    /// tap never passes through to the world. The layer sits under the HUD panels. Steady state allocates nothing: labels
    /// come from a pool and texts from the sources' caches.
    /// </summary>
    public sealed class OverlayLabelLayer
    {
        public const string LayerName = "overlay-labels";
        public const string ClassName = "overlay-label";

        /// <summary>Seconds between text refreshes (at most 4 Hz).</summary>
        public const float RefreshSeconds = 0.25f;

        /// <summary>Labels further than this outside the screen edge are hidden (px).</summary>
        public const float ScreenMargin = 40f;

        /// <summary>One label: the button, its icon and its text.</summary>
        public sealed class Item
        {
            public Button Button;
            public VisualElement Icon;
            public Label Text;
            public int Key;
            public Vector3 World;
            public string IconClass;
            public string ColourClass;
            public bool Visible;
        }

        private readonly Func<GameSession> _session;
        private readonly MapOverlayService _service;
        private readonly List<IOverlayLabelSource> _sources = new List<IOverlayLabelSource>();
        private readonly Dictionary<int, Item> _shown = new Dictionary<int, Item>();
        private readonly Stack<Item> _pool = new Stack<Item>();
        private readonly List<OverlayLabelData> _wanted = new List<OverlayLabelData>();
        private readonly HashSet<int> _keep = new HashSet<int>();
        private readonly List<int> _gone = new List<int>();
        private IOverlayLabelSource _source;
        private float _sinceRefresh = float.MaxValue;

        public OverlayLabelLayer(VisualElement root, Func<GameSession> session, MapOverlayService service)
        {
            _session = session;
            _service = service;
            Layer = new VisualElement { name = LayerName, pickingMode = PickingMode.Ignore };
            Layer.style.position = Position.Absolute;
            Layer.style.left = Layer.style.top = Layer.style.right = Layer.style.bottom = 0;
            var host = root?.Q("hud") ?? root;
            host?.Insert(0, Layer); // under the HUD panels, with the HUD's style sheets
            if (_service != null)
            {
                _service.ActiveChanged += OnActiveChanged;
            }
        }

        public VisualElement Layer { get; }

        /// <summary>Labels shown now, by key.</summary>
        public IReadOnlyDictionary<int, Item> Shown => _shown;

        /// <summary>The source whose labels are shown, or null.</summary>
        public IOverlayLabelSource Source => _source;

        public void AddSource(IOverlayLabelSource source)
        {
            _sources.Add(source ?? throw new ArgumentNullException(nameof(source)));
            OnActiveChanged();
        }

        public void Dispose()
        {
            if (_service != null)
            {
                _service.ActiveChanged -= OnActiveChanged;
            }

            Layer.RemoveFromHierarchy();
        }

        /// <summary>Every frame: refreshes the labels now and then and moves each to its world point.</summary>
        public void Tick(float realDeltaTime, Camera camera)
        {
            if (_source == null)
            {
                return;
            }

            _sinceRefresh += realDeltaTime;
            if (_sinceRefresh >= RefreshSeconds)
            {
                Refresh();
            }

            Place(camera);
        }

        /// <summary>Asks the active source for its labels now.</summary>
        public void Refresh()
        {
            _sinceRefresh = 0f;
            _wanted.Clear();
            _keep.Clear();
            var session = _session?.Invoke();
            if (_source != null && session != null)
            {
                _source.Collect(session, _wanted);
            }

            foreach (var data in _wanted)
            {
                _keep.Add(data.Key);
                if (!_shown.TryGetValue(data.Key, out var item))
                {
                    _shown[data.Key] = item = Take(data.Key);
                }

                Apply(item, data);
            }

            _gone.Clear();
            foreach (var key in _shown.Keys)
            {
                if (!_keep.Contains(key))
                {
                    _gone.Add(key);
                }
            }

            foreach (var key in _gone)
            {
                Release(_shown[key]);
                _shown.Remove(key);
            }
        }

        /// <summary>Moves the labels to the projection of their world points; hides those behind the camera or off-screen.</summary>
        public void Place(Camera camera)
        {
            foreach (var item in _shown.Values)
            {
                var panel = item.Button.panel;
                if (camera == null || panel == null)
                {
                    continue;
                }

                var screen = camera.WorldToScreenPoint(item.World);
                var visible = screen.z > 0f && screen.x > -ScreenMargin && screen.y > -ScreenMargin
                              && screen.x < Screen.width + ScreenMargin && screen.y < Screen.height + ScreenMargin;
                if (visible != item.Visible)
                {
                    item.Visible = visible;
                    item.Button.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                }

                if (!visible)
                {
                    continue;
                }

                var p = Layer.WorldToLocal(RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y)));
                var size = item.Button.layout;
                var w = float.IsNaN(size.width) ? 0f : size.width;
                var h = float.IsNaN(size.height) ? 0f : size.height;
                item.Button.style.left = p.x - w * 0.5f;
                item.Button.style.top = p.y - h;
            }
        }

        private void OnActiveChanged()
        {
            var id = _service?.ActiveId;
            IOverlayLabelSource next = null;
            foreach (var source in _sources)
            {
                if (source.OverlayId == id)
                {
                    next = source;
                    break;
                }
            }

            if (next == _source)
            {
                return;
            }

            _source = next;
            foreach (var item in _shown.Values)
            {
                Release(item);
            }

            _shown.Clear();
            _sinceRefresh = float.MaxValue; // the new overlay's labels come on the next tick
        }

        private static void Apply(Item item, in OverlayLabelData data)
        {
            item.World = data.World;
            if (item.Text.text != data.Text)
            {
                item.Text.text = data.Text;
            }

            if (item.IconClass != data.IconClass)
            {
                if (item.IconClass != null)
                {
                    item.Icon.RemoveFromClassList(item.IconClass);
                }

                item.IconClass = data.IconClass;
                if (data.IconClass != null)
                {
                    item.Icon.AddToClassList(data.IconClass);
                }

                var mark = data.IconClass != null && data.IconClass.StartsWith("overlay-mark", StringComparison.Ordinal);
                item.Icon.EnableInClassList("hud-icon", !mark);
                item.Icon.EnableInClassList("overlay-mark", mark);
            }

            var colour = data.ColourToken != null ? OverlayStyle.RingClass(data.ColourToken) : null;
            if (item.ColourClass != colour)
            {
                if (item.ColourClass != null)
                {
                    item.Button.RemoveFromClassList(item.ColourClass);
                }

                item.ColourClass = colour;
                if (colour != null)
                {
                    item.Button.AddToClassList(colour);
                }
            }
        }

        private Item Take(int key)
        {
            var item = _pool.Count > 0 ? _pool.Pop() : Create();
            item.Key = key;
            item.Visible = true;
            item.Button.name = ClassName + "-" + key;
            item.Button.style.display = DisplayStyle.Flex;
            Layer.Add(item.Button);
            return item;
        }

        private void Release(Item item)
        {
            item.Button.RemoveFromHierarchy();
            _pool.Push(item);
        }

        private Item Create()
        {
            var item = new Item();
            item.Button = new Button(() => _source?.Clicked(item.Key)) { text = string.Empty };
            item.Button.AddToClassList(ClassName);
            item.Button.style.position = Position.Absolute;
            item.Icon = new VisualElement { name = ClassName + "-icon", pickingMode = PickingMode.Ignore };
            item.Icon.AddToClassList(ClassName + "__icon");
            item.Text = new Label { name = ClassName + "-text", pickingMode = PickingMode.Ignore };
            item.Text.AddToClassList(ClassName + "__text");
            item.Button.Add(item.Icon);
            item.Button.Add(item.Text);
            return item;
        }
    }

    /// <summary>USS class names shared by the overlay labels, buttons and legend.</summary>
    public static class OverlayStyle
    {
        private static readonly Dictionary<string, string> Rings = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> Swatches = new Dictionary<string, string>();

        /// <summary>The class that gives a label or button a ring in <paramref name="token"/> (cached: no allocation per call).</summary>
        public static string RingClass(string token) => Cached(Rings, "overlay-ring--", token);

        /// <summary>The class that fills a legend swatch with <paramref name="token"/>.</summary>
        public static string SwatchClass(string token) => Cached(Swatches, "overlay-swatch--", token);

        private static string Cached(Dictionary<string, string> cache, string prefix, string token)
        {
            if (!cache.TryGetValue(token, out var name))
            {
                cache[token] = name = prefix + token;
            }

            return name;
        }
    }
}
