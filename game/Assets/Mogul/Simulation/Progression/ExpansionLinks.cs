using System;

namespace Mogul.Simulation.Progression
{
    /// <summary>
    /// The bridge between the Expansion panel (UI) and the map (presentation), which cannot see each other
    /// (game-play-area-unlocks design §8): the lock marker opens the panel; the dashed outline follows the panel; Show on
    /// map and a purchase move the camera. The UI sets the panel delegates; the presentation listens to the events.
    /// </summary>
    public static class ExpansionLinks
    {
        /// <summary>Opens the Expansion panel (set by the UI; null outside a game).</summary>
        public static Action OpenPanel { get; set; }

        /// <summary>Whether the Expansion panel is open (set by the UI).</summary>
        public static Func<bool> IsPanelOpen { get; set; }

        /// <summary>Told when the panel opens (true) or closes (false).</summary>
        public static event Action<bool> PanelOpenChanged;

        /// <summary>Show on map was pressed for an area id.</summary>
        public static event Action<string> ShowOnMap;

        /// <summary>An area was bought (the reveal fly-over).</summary>
        public static event Action<string> Bought;

        public static void RaisePanelOpenChanged(bool open) => PanelOpenChanged?.Invoke(open);

        public static void RaiseShowOnMap(string areaId) => ShowOnMap?.Invoke(areaId);

        public static void RaiseBought(string areaId) => Bought?.Invoke(areaId);

        /// <summary>Clears every link (play mode start without a domain reload, and tests).</summary>
        public static void Reset()
        {
            OpenPanel = null;
            IsPanelOpen = null;
            PanelOpenChanged = null;
            ShowOnMap = null;
            Bought = null;
        }
    }
}
