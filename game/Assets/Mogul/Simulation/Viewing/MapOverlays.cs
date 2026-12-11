using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Viewing
{
    /// <summary>The ids of the map overlays this game ships (map-overlays spec); later overlays add their own.</summary>
    public static class MapOverlayIds
    {
        public const string Steepness = "steepness";
        public const string SnowDepth = "snow-depth";
        public const string GuestDensity = "guest-density";
        public const string QueueTimes = "queue-times";
        public const string LockedAreas = "locked-areas";

        /// <summary>Reach of the pass offices, locker rooms and toilets (game-play-guest-amenities); follows the built-in five.</summary>
        public const string Amenities = "amenities";

        /// <summary>The road network and the service road (game-ui-roads-overlay); its button follows Amenities.</summary>
        public const string Roads = "roads";

        /// <summary>The order of the five built-in buttons in the Overlays column.</summary>
        public static readonly IReadOnlyList<string> BuiltIn = new[] { Steepness, SnowDepth, GuestDensity, QueueTimes, LockedAreas };
    }

    /// <summary>
    /// One band of an overlay's legend (game-ui-map-overlays design §1, §5): a label with its numbers, the design token its
    /// swatch takes, an icon class so the band never depends on colour alone, and the terrain tint in the Day and Night
    /// themes (RGB plus opacity in <c>w</c>). A hatched band is also striped on the terrain.
    /// </summary>
    public readonly struct OverlayBand
    {
        public OverlayBand(string label, string range, string colourToken, string iconClass, float4 day, float4 night, bool hatch = false,
            float swatchOpacity = 1f)
        {
            Label = label;
            Range = range;
            ColourToken = colourToken;
            IconClass = iconClass;
            Day = day;
            Night = night;
            Hatch = hatch;
            SwatchOpacity = swatchOpacity;
        }

        /// <summary>The band's name ("Green", "Thin", "Crowded").</summary>
        public string Label { get; }

        /// <summary>Its numbers ("up to 12°", "60–100 cm"); may be empty.</summary>
        public string Range { get; }

        /// <summary>The design token of the swatch, without the <c>--color-</c> prefix ("piste-green").</summary>
        public string ColourToken { get; }

        /// <summary>The USS class of the band's icon (a <c>hud-icon--…</c> or an <c>overlay-mark--…</c>).</summary>
        public string IconClass { get; }

        public float4 Day { get; }

        public float4 Night { get; }

        public bool Hatch { get; }

        /// <summary>How strongly the swatch shows its token (ramps share one token at rising strengths).</summary>
        public float SwatchOpacity { get; }

        /// <summary>"Label Range", as the legend row reads.</summary>
        public string Text => string.IsNullOrEmpty(Range) ? Label : Label + " " + Range;

        public float4 Tint(bool night) => night ? Night : Day;
    }

    /// <summary>
    /// A map overlay (game-ui-map-overlays design §1): a terrain tint, world labels or both, shown one at a time through
    /// <see cref="MapOverlayService"/>. Later features (avalanche danger, weather) implement this and call
    /// <see cref="MapOverlayService.Register"/> to get a button in the Overlays column and a legend.
    /// </summary>
    public interface IMapOverlay
    {
        string Id { get; }

        /// <summary>The button's name and the legend's title.</summary>
        string Title { get; }

        /// <summary>The USS class of the button's icon (<c>hud-icon--…</c>).</summary>
        string IconClass { get; }

        /// <summary>False hides the button and refuses activation (e.g. no statistics to show yet).</summary>
        bool IsAvailable { get; }

        IReadOnlyList<OverlayBand> Legend { get; }

        void Activate();

        void Deactivate();

        /// <summary>Every frame while active, with the real (unscaled) frame time: the overlay keeps itself up to date.</summary>
        void Refresh(float realDeltaTime);
    }

    /// <summary>
    /// Owns the registered map overlays and the one that is on (game-ui-map-overlays design §1, map-overlays spec "One
    /// overlay at a time"). <see cref="SetActive"/> is the player's choice: it deactivates the overlay that is on first,
    /// and choosing the active one again turns it off. <see cref="PushOverride"/> lets a tool (the slope creator) force an
    /// overlay and <see cref="PopOverride"/> restores what was on before; a player choice in between ends the override,
    /// so that choice stays. Presentation and UI cannot see each other, so the service lives here and is shared through
    /// <see cref="Current"/> for the running Game scene. A view setting: never saved (design §7).
    /// </summary>
    public sealed class MapOverlayService
    {
        private static MapOverlayService _current;

        private readonly List<IMapOverlay> _overlays = new List<IMapOverlay>();
        private string _restore;
        private bool _night;

        /// <summary>The service of the running Game scene, made on first use; <see cref="Reset"/> drops it when the scene ends.</summary>
        public static MapOverlayService Current => _current ??= new MapOverlayService();

        /// <summary>Whether a service exists now (without making one).</summary>
        public static bool HasCurrent => _current != null;

        /// <summary>Turns the current service's overlay off and forgets it, so the next scene starts with a fresh one.</summary>
        public static void Reset()
        {
            _current?.Clear();
            _current = null;
        }

        /// <summary>Every registered overlay in button order.</summary>
        public IReadOnlyList<IMapOverlay> Overlays => _overlays;

        /// <summary>The overlay on now, or null.</summary>
        public IMapOverlay Active { get; private set; }

        public string ActiveId => Active?.Id;

        /// <summary>True while a tool's override is on and the player has not chosen another overlay since.</summary>
        public bool IsOverriding { get; private set; }

        /// <summary>The overlay that comes back when the override ends (null for none).</summary>
        public string RestoreId => _restore;

        /// <summary>Whether the Night palettes apply (set by the UI with the theme).</summary>
        public bool Night
        {
            get => _night;
            set
            {
                if (_night == value)
                {
                    return;
                }

                _night = value;
                ThemeChanged?.Invoke();
            }
        }

        /// <summary>Raised after the active overlay changed (including to none).</summary>
        public event Action ActiveChanged;

        /// <summary>Raised after an overlay was registered or removed.</summary>
        public event Action OverlaysChanged;

        /// <summary>Raised when <see cref="Night"/> changes, so tints and legends switch palettes in the same frame.</summary>
        public event Action ThemeChanged;

        public IMapOverlay Find(string id)
        {
            foreach (var overlay in _overlays)
            {
                if (overlay.Id == id)
                {
                    return overlay;
                }
            }

            return null;
        }

        /// <summary>
        /// Adds an overlay at <paramref name="index"/> (the end by default); one with the same id is replaced (turned off
        /// first when it was on).
        /// </summary>
        public void Register(IMapOverlay overlay, int index = -1)
        {
            if (overlay == null)
            {
                throw new ArgumentNullException(nameof(overlay));
            }

            var at = _overlays.FindIndex(o => o.Id == overlay.Id);
            if (at >= 0)
            {
                if (Active == _overlays[at])
                {
                    Switch(null);
                }

                _overlays.RemoveAt(at);
                index = index < 0 ? at : index;
            }

            if (index < 0)
            {
                // The five built-in overlays keep their button order whichever layer registers first; others follow them.
                var rank = Rank(overlay.Id);
                index = _overlays.FindIndex(o => Rank(o.Id) > rank);
            }

            if (index < 0 || index > _overlays.Count)
            {
                index = _overlays.Count;
            }

            _overlays.Insert(index, overlay);
            OverlaysChanged?.Invoke();
        }

        /// <summary>Removes an overlay (turning it off first when it is on).</summary>
        public bool Unregister(string id)
        {
            var overlay = Find(id);
            if (overlay == null)
            {
                return false;
            }

            if (Active == overlay)
            {
                Switch(null);
            }

            _overlays.Remove(overlay);
            OverlaysChanged?.Invoke();
            return true;
        }

        private static int Rank(string id)
        {
            for (var i = 0; i < MapOverlayIds.BuiltIn.Count; i++)
            {
                if (MapOverlayIds.BuiltIn[i] == id)
                {
                    return i;
                }
            }

            return int.MaxValue;
        }

        public bool IsActive(string id) => Active != null && Active.Id == id;

        /// <summary>
        /// The player's choice: turns <paramref name="id"/> on (the one that was on goes off first), turns it off when it is
        /// already on, and turns everything off for null. Ends a tool's override. False when the overlay is unknown or
        /// unavailable (nothing changes then).
        /// </summary>
        public bool SetActive(string id)
        {
            if (id == null)
            {
                IsOverriding = false;
                _restore = null;
                Switch(null);
                return true;
            }

            var overlay = Find(id);
            if (overlay == null || !overlay.IsAvailable)
            {
                return false;
            }

            IsOverriding = false;
            _restore = null;
            Switch(Active == overlay ? null : overlay);
            return true;
        }

        /// <summary>Turns <paramref name="id"/> on (no toggling) as the player's choice; false when it cannot be.</summary>
        public bool Show(string id) => IsActive(id) ? EndOverride() : SetActive(id);

        private bool EndOverride()
        {
            IsOverriding = false;
            _restore = null;
            return true;
        }

        /// <summary>A tool forces <paramref name="id"/> on and remembers what was on, for <see cref="PopOverride"/>.</summary>
        public bool PushOverride(string id)
        {
            var overlay = Find(id);
            if (overlay == null || !overlay.IsAvailable)
            {
                return false;
            }

            if (!IsOverriding)
            {
                _restore = ActiveId;
                IsOverriding = true;
            }

            if (Active != overlay)
            {
                Switch(overlay);
            }

            return true;
        }

        /// <summary>Ends a tool's override: what was on before comes back, unless the player has chosen since.</summary>
        public void PopOverride()
        {
            if (!IsOverriding)
            {
                return;
            }

            IsOverriding = false;
            var restore = _restore != null ? Find(_restore) : null;
            _restore = null;
            Switch(restore != null && restore.IsAvailable ? restore : null);
        }

        /// <summary>Every frame: refreshes the active overlay, and turns it off when it stopped being available.</summary>
        public void Tick(float realDeltaTime)
        {
            if (Active == null)
            {
                return;
            }

            if (!Active.IsAvailable)
            {
                IsOverriding = false;
                _restore = null;
                Switch(null);
                return;
            }

            Active.Refresh(realDeltaTime);
        }

        /// <summary>Turns the overlay off and forgets the override (a new or loaded game starts with none).</summary>
        public void Clear()
        {
            IsOverriding = false;
            _restore = null;
            Switch(null);
        }

        private void Switch(IMapOverlay next)
        {
            if (next == Active)
            {
                return;
            }

            var previous = Active;
            Active = null;
            previous?.Deactivate();
            Active = next;
            next?.Activate();
            ActiveChanged?.Invoke();
        }
    }
}
