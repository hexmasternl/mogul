using Mogul.Simulation.Snow;
using UnityEngine;

namespace Mogul.Presentation.Buildings
{
    /// <summary>
    /// One per scene (apartment design §5): classifies the snow on buildings (standing snow plus new snow from the
    /// running game's snow controls) and, only when the level changes, pushes it to every registered apartment.
    /// Views with an override keep their own level. Also offers the debug Snow panel an override cycle.
    /// </summary>
    public sealed class ApartmentSnowPresenter : MonoBehaviour, IBuildingSnowDebug
    {
        [Tooltip("The apartment prefabs of this scene, for build tools and diagnostics.")]
        [SerializeField] private ApartmentPrefabSet _prefabs;

        private bool _hasOverride;
        private ApartmentSnowLevel _override;

        public static ApartmentSnowPresenter Current { get; private set; }

        public ApartmentPrefabSet Prefabs
        {
            get => _prefabs;
            set => _prefabs = value;
        }

        /// <summary>The level from the current snow depth.</summary>
        public ApartmentSnowLevel Level { get; private set; } = BuildingSnow.Classify(BuildingSnow.DepthCm(0f));

        public ApartmentSnowLevel DepthLevel => Level;

        public ApartmentSnowLevel? Override => _hasOverride ? _override : (ApartmentSnowLevel?)null;

        /// <summary>New snow since the start of the game, from the running game's snow controls (0 without any).</summary>
        public static float NewSnowCm => SnowControls.Current?.NewSnowCm ?? 0f;

        public void CycleOverride()
        {
            var next = BuildingSnowDebug.Next(Override);
            _hasOverride = next.HasValue;
            _override = next ?? default;
            foreach (var view in ApartmentView.All)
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
            foreach (var view in ApartmentView.All)
            {
                view.SetSnowLevel(Level);
            }
        }
    }
}
