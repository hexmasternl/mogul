using System.Collections.Generic;
using Mogul.Simulation.Snow;

namespace Mogul.Presentation.Buildings
{
    /// <summary>
    /// A building that shows one of the four roof snow levels (hotel design §7): apartments and hotels. The
    /// <see cref="BuildingSnowPresenter"/> pushes the level from the snow depth to every registered view; a view
    /// with an override keeps showing the override.
    /// </summary>
    public interface IBuildingSnowView
    {
        /// <summary>The level being shown: the override if there is one, otherwise the level from the snow depth.</summary>
        BuildingSnowLevel SnowLevel { get; }

        BuildingSnowLevel? SnowLevelOverride { get; }

        /// <summary>The level from the snow depth; ignored for display while an override is set.</summary>
        void SetSnowLevel(BuildingSnowLevel level);

        /// <summary>Sets a level directly (previews, gallery, debugging), or clears it with null.</summary>
        void SetSnowLevelOverride(BuildingSnowLevel? level);
    }

    /// <summary>Every enabled building snow view, registered by the views themselves.</summary>
    public static class BuildingSnowViews
    {
        private static readonly List<IBuildingSnowView> Registered = new List<IBuildingSnowView>();

        public static IReadOnlyList<IBuildingSnowView> All => Registered;

        /// <summary>Adds a view (once) and gives it the current level when a presenter is running.</summary>
        public static void Register(IBuildingSnowView view)
        {
            if (view == null || Registered.Contains(view))
            {
                return;
            }

            Registered.Add(view);
            if (BuildingSnowPresenter.Current != null)
            {
                view.SetSnowLevel(BuildingSnowPresenter.Current.Level);
            }
        }

        public static void Unregister(IBuildingSnowView view) => Registered.Remove(view);
    }
}
