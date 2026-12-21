using System;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.Tow;
using UnityEngine;

namespace Mogul.Tools.Lifts
{
    /// <summary>
    /// The gondola tool's station levelling preview (lift-station-levelling "Levelling shown in the preview"): the base
    /// station's levelling in step 1, then the levellings of the line so far (base, mid and end stations), drawn like the
    /// flatten mask with the trees and rocks they clear marked. It only draws; nothing changes before Confirm.
    /// </summary>
    public sealed class GondolaLevellingPreview : IGondolaPreview
    {
        private readonly Func<ITowTerrain> _terrain;
        private readonly Func<Mogul.Simulation.Terrain.MapProfile> _profile;

        public GondolaLevellingPreview(Transform parent, Material marker, Func<BaseMapLoader> loader, Func<ITowTerrain> terrain,
            Func<Mogul.Simulation.Terrain.MapProfile> profile)
        {
            Levelling = new LevellingPreview(parent, marker, loader);
            _terrain = terrain;
            _profile = profile;
        }

        public LevellingPreview Levelling { get; }

        public void Show(GondolaBuildTool tool)
        {
            if (tool.State == GondolaToolState.Idle)
            {
                Levelling.Clear();
                return;
            }

            if (tool.State == GondolaToolState.PlaceBase || tool.Plan == null)
            {
                Levelling.Show(tool.BaseLevellings, tool.BaseRefusedLevellings, _terrain(), _profile());
                return;
            }

            Levelling.Show(tool.Plan.Levellings, tool.Plan.RefusedLevellings, _terrain(), _profile());
        }

        public void Dispose() => Levelling.Dispose();
    }
}
