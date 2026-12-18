using Mogul.Presentation.Session;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using UnityEngine;

namespace Mogul.Presentation.Overlays
{
    /// <summary>
    /// The Game scene's map overlays on the presentation side (game-ui-map-overlays design §1–§2): makes the shared
    /// <see cref="TerrainOverlayRenderer"/>, registers the four terrain-tint overlays (Steepness, Snow depth, Guest density,
    /// Locked areas) with <see cref="MapOverlayService.Current"/> and ticks the service every frame with the real frame
    /// time. The UI adds the label-only Queue times overlay, the buttons and the legend. Added by the play-area host next to
    /// the running game; ending the scene turns the tint off and drops the service (the active overlay is never saved).
    /// </summary>
    public sealed class MapOverlayPresenter : MonoBehaviour
    {
        public static MapOverlayPresenter Current { get; private set; }

        public MapOverlayService Service { get; private set; }

        public TerrainOverlayRenderer Renderer { get; private set; }

        public SteepnessOverlay Steepness { get; private set; }

        public SnowDepthOverlay SnowDepth { get; private set; }

        public GuestDensityOverlay GuestDensity { get; private set; }

        public LockedAreasOverlay LockedAreas { get; private set; }

        /// <summary>The Amenities overlay (game-play-guest-amenities task 7.3), after the built-in five.</summary>
        public AmenitiesOverlay Amenities { get; private set; }

        /// <summary>The Roads overlay (game-ui-roads-overlay), after Amenities: the last button in the column.</summary>
        public RoadsOverlay Roads { get; private set; }

        private static GameSession Game => SimulationRunner.Current != null ? SimulationRunner.Current.Session : null;

        private void Awake()
        {
            Current = this;
            Service = MapOverlayService.Current;
            Renderer = new TerrainOverlayRenderer();
            Renderer.Hide();
            Steepness = new SteepnessOverlay(Service, Renderer, () => Game);
            SnowDepth = new SnowDepthOverlay(Service, Renderer, () => Game);
            GuestDensity = new GuestDensityOverlay(Service, Renderer, () => Game);
            LockedAreas = new LockedAreasOverlay(Service, Renderer, () => Game);
            Service.Register(Steepness);
            Service.Register(SnowDepth);
            Service.Register(GuestDensity);
            Service.Register(LockedAreas);
            Amenities = new AmenitiesOverlay(() => Game, transform);
            Service.Register(Amenities);
            Roads = new RoadsOverlay(Service, Renderer, () => Game);
            Service.Register(Roads);
        }

        private void Start()
        {
            // Bind now, so terrain edits before the overlay is first turned on already reach the steepness classes.
            Steepness.Bind();
            SnowDepth.Bind();
            Roads.Bind(); // so a road built before the overlay is first turned on is drawn from its first frame
        }

        private void Update()
        {
            if (MapOverlayService.HasCurrent && MapOverlayService.Current == Service)
            {
                Service.Tick(Time.unscaledDeltaTime);
            }
        }

        private void OnDestroy()
        {
            if (Service != null && MapOverlayService.HasCurrent && MapOverlayService.Current == Service)
            {
                MapOverlayService.Reset();
            }

            Steepness?.Dispose();
            SnowDepth?.Dispose();
            GuestDensity?.Dispose();
            LockedAreas?.Dispose();
            Amenities?.Dispose();
            Roads?.Dispose();
            Renderer?.Dispose();
            if (Current == this)
            {
                Current = null;
            }
        }
    }
}
