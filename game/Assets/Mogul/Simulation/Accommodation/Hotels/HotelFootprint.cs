using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Buildings;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation.Hotels
{
    /// <summary>
    /// A hotel's footprint for occupancy (game-play-hotel-build-tool design D3): one <see cref="BuildingFootprint"/>
    /// per module of <see cref="HotelGeometry"/>, in world space for an entrance position and yaw, so an Angled hotel
    /// takes no more ground than its modules. The Angled entrance wedge is covered by its bounding rectangle in the
    /// hotel frame (its back is about 20 m wide, the wings overlap most of the extra). Pure; the same inputs always
    /// give the same rectangles.
    /// </summary>
    public static class HotelFootprint
    {
        public static BuildingFootprint[] For(in HotelLayout layout, float2 position, float yawDegrees) =>
            For(HotelGeometry.Build(layout), position, yawDegrees);

        public static BuildingFootprint[] For(HotelLayoutGeometry geometry, float2 position, float yawDegrees)
        {
            var modules = geometry.Modules;
            var result = new BuildingFootprint[modules.Length];
            for (var i = 0; i < modules.Length; i++)
            {
                result[i] = Of(modules[i], position, yawDegrees);
            }

            return result;
        }

        /// <summary>One module's rectangle on the map.</summary>
        public static BuildingFootprint Of(in HotelModule module, float2 position, float yawDegrees)
        {
            if (module.Kind == HotelModuleKind.EntranceAngled)
            {
                // The wedge's bounding box in the hotel frame: front edge at z = 0, back at −Depth.
                var minX = math.min(module.FrontLeft.x, module.BackLeft.x);
                var maxX = math.max(module.FrontRight.x, module.BackRight.x);
                var localCentre = new float2((minX + maxX) * 0.5f, -HotelGeometry.Depth * 0.5f);
                return new BuildingFootprint(HotelPlacement.ToWorld(position, yawDegrees, localCentre), yawDegrees,
                    new float2(maxX - minX, HotelGeometry.Depth));
            }

            var centre = (module.FrontLeft + module.BackRight) * 0.5f;
            return new BuildingFootprint(HotelPlacement.ToWorld(position, yawDegrees, centre), yawDegrees + module.YawDegrees,
                new float2(module.Width, HotelGeometry.Depth));
        }

        /// <summary>True when any rectangle of <paramref name="footprint"/> overlaps any of <paramref name="others"/>.</summary>
        public static bool OverlapsAny(IReadOnlyList<BuildingFootprint> footprint, IReadOnlyList<BuildingFootprint> others)
        {
            if (footprint == null || others == null || others.Count == 0)
            {
                return false;
            }

            for (var i = 0; i < footprint.Count; i++)
            {
                if (footprint[i].OverlapsAny(others))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The standing trees (ascending, each once) whose trunks lie inside any rectangle of <paramref name="footprint"/>.</summary>
        public static int[] TreesInside(IReadOnlyList<BuildingFootprint> footprint, TreeGridIndex trees, ICollection<int> removedTrees = null)
        {
            if (footprint == null || trees == null || trees.Count == 0)
            {
                return System.Array.Empty<int>();
            }

            var set = new SortedSet<int>();
            for (var i = 0; i < footprint.Count; i++)
            {
                foreach (var t in footprint[i].TreesInside(trees, removedTrees))
                {
                    set.Add(t);
                }
            }

            var result = new int[set.Count];
            set.CopyTo(result);
            return result;
        }
    }
}
