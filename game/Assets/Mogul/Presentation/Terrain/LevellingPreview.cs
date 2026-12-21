using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Terrain.Editing;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Terrain
{
    /// <summary>
    /// The planned station levellings of a lift preview (lift-station-levelling "Levelling shown in the preview"): each
    /// levelled area and its blend band drawn like the terrain editor's flatten mask, a refused one in the invalid style
    /// (dashed and hatched, not only red), and the trees and rocks the accepted ones clear marked like a flatten's.
    /// It only draws: the terrain, trees and rocks stay as they are until the lift is confirmed.
    /// </summary>
    public sealed class LevellingPreview : IDisposable
    {
        private readonly Transform _parent;
        private readonly Material _marker;
        private readonly Func<BaseMapLoader> _loader;
        private readonly List<FlattenMaskView> _masks = new List<FlattenMaskView>();
        private bool _highlighting;

        public LevellingPreview(Transform parent, Material marker, Func<BaseMapLoader> loader = null)
        {
            _parent = parent;
            _marker = marker;
            _loader = loader;
        }

        /// <summary>The masks drawn now (accepted first, then refused).</summary>
        public IReadOnlyList<FlattenMaskView> Shown => _shown;

        /// <summary>Trees (cover indices) marked for clearing now.</summary>
        public int[] MarkedTrees { get; private set; } = Array.Empty<int>();

        /// <summary>Rocks (cover indices) marked for clearing now.</summary>
        public int[] MarkedRocks { get; private set; } = Array.Empty<int>();

        private readonly List<FlattenMaskView> _shown = new List<FlattenMaskView>();

        /// <summary>Draws <paramref name="accepted"/> (valid style) and <paramref name="refused"/> (invalid style) on <paramref name="terrain"/>.</summary>
        public void Show(IReadOnlyList<StationLevellingPlan> accepted, IReadOnlyList<StationLevellingPlan> refused, ITowTerrain terrain, Mogul.Simulation.Terrain.MapProfile profile)
        {
            _shown.Clear();
            var count = 0;
            var trees = new SortedSet<int>();
            var rocks = new SortedSet<int>();
            if (terrain != null)
            {
                Func<float, float, float> altitude = terrain.AltitudeAt;
                if (accepted != null)
                {
                    foreach (var plan in accepted)
                    {
                        Mask(count++).ShowRect(plan.Area, plan.Band, true, altitude, terrain.Size, profile);
                        trees.UnionWith(plan.Trees);
                        rocks.UnionWith(plan.Rocks);
                    }
                }

                if (refused != null)
                {
                    foreach (var plan in refused)
                    {
                        Mask(count++).ShowRect(plan.Area, plan.Band, false, altitude, terrain.Size, profile);
                    }
                }
            }

            for (var i = count; i < _masks.Count; i++)
            {
                _masks[i].Hide();
            }

            for (var i = 0; i < count; i++)
            {
                _shown.Add(_masks[i]);
            }

            MarkedTrees = new int[trees.Count];
            trees.CopyTo(MarkedTrees);
            MarkedRocks = new int[rocks.Count];
            rocks.CopyTo(MarkedRocks);
            Highlight();
        }

        /// <summary>Hides every mask and clears the marks.</summary>
        public void Clear() => Show(null, null, null, null);

        public void Dispose()
        {
            Clear();
            foreach (var mask in _masks)
            {
                if (mask != null)
                {
                    if (Application.isPlaying)
                    {
                        UnityEngine.Object.Destroy(mask.gameObject);
                    }
                    else
                    {
                        UnityEngine.Object.DestroyImmediate(mask.gameObject);
                    }
                }
            }

            _masks.Clear();
        }

        private FlattenMaskView Mask(int i)
        {
            while (_masks.Count <= i)
            {
                var mask = FlattenMaskView.Create(_parent, _marker);
                mask.name = "Station levelling";
                _masks.Add(mask);
            }

            return _masks[i];
        }

        private void Highlight()
        {
            var loader = _loader?.Invoke();
            if (loader == null || !loader.IsLoaded)
            {
                return;
            }

            if (MarkedTrees.Length == 0 && MarkedRocks.Length == 0)
            {
                if (_highlighting)
                {
                    loader.HighlightCover(null, null);
                    _highlighting = false;
                }

                return;
            }

            if (loader.Trees != null && loader.Trees.HighlightMarker == null)
            {
                loader.Trees.HighlightMarker = _marker;
            }

            loader.HighlightCover(MarkedTrees, MarkedRocks);
            _highlighting = true;
        }
    }
}
