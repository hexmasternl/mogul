using Mogul.Simulation.Snow;
using UnityEngine;

namespace Mogul.Presentation.Buildings
{
    /// <summary>
    /// One per scene (apartment design §5, hotel design §7): classifies the snow on buildings (standing snow plus new
    /// snow from the running game's snow controls) and, only when the level changes, pushes it to every registered
    /// <see cref="IBuildingSnowView"/> (apartments, hotels).
    /// Views with an override keep their own level. Also offers the debug Snow panel an override cycle.
    /// </summary>
    public sealed class BuildingSnowPresenter : MonoBehaviour, IBuildingSnowDebug
    {
        [Tooltip("The apartment prefabs of this scene, for build tools and diagnostics.")]
        [SerializeField] private ApartmentPrefabSet _prefabs;

        [Tooltip("The hotel kit of this scene, for build tools and diagnostics.")]
        [SerializeField] private Hotels.HotelKitSet _hotelKit;

        [Tooltip("The food and drink prefabs of this scene, for build tools and diagnostics.")]
        [SerializeField] private FoodAndDrink.VenuePrefabSet _venues;

        private bool _hasOverride;
        private BuildingSnowLevel _override;

        public static BuildingSnowPresenter Current { get; private set; }

        public ApartmentPrefabSet Prefabs
        {
            get => _prefabs;
            set => _prefabs = value;
        }

        public Hotels.HotelKitSet HotelKit
        {
            get => _hotelKit;
            set => _hotelKit = value;
        }

        public FoodAndDrink.VenuePrefabSet Venues
        {
            get => _venues;
            set => _venues = value;
        }

        /// <summary>The level from the current snow depth.</summary>
        public BuildingSnowLevel Level { get; private set; } = BuildingSnow.Classify(BuildingSnow.DepthCm(0f));

        public BuildingSnowLevel DepthLevel => Level;

        public BuildingSnowLevel? Override => _hasOverride ? _override : (BuildingSnowLevel?)null;

        /// <summary>New snow since the start of the game, from the running game's snow controls (0 without any).</summary>
        public static float NewSnowCm => SnowControls.Current?.NewSnowCm ?? 0f;

        public void CycleOverride()
        {
            var next = BuildingSnowDebug.Next(Override);
            _hasOverride = next.HasValue;
            _override = next ?? default;
            foreach (var view in BuildingSnowViews.All)
            {
                view.SetSnowLevelOverride(next);
            }
        }

        private void Awake()
        {
            Current = this;
            BuildingSnowDebug.Current = this;
            Level = BuildingSnow.Classify(BuildingSnow.DepthCm(NewSnowCm));
            Push();
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }

            if (ReferenceEquals(BuildingSnowDebug.Current, this))
            {
                BuildingSnowDebug.Current = null;
            }
        }

        private void Update()
        {
            var level = BuildingSnow.Classify(BuildingSnow.DepthCm(NewSnowCm));
            if (level == Level)
            {
                return;
            }

            Level = level;
            Push();
        }

        private void Push()
        {
            foreach (var view in BuildingSnowViews.All)
            {
                view.SetSnowLevel(Level);
            }
        }
    }
}
