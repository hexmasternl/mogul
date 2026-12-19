using System;
using System.Collections.Generic;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Terrain
{
    /// <summary>
    /// Small cover (game-art-detail-nature design D5): shrubs and fallen logs drawn as extra prototypes in the same
    /// cells as the trees and rocks. They are decoration bound to a host tree or rock: hidden when the host was removed
    /// or when removed cover lies within <see cref="SmallCoverVisibility.ClearedRadius"/> (built ground), recomputed
    /// from the removed cover on load and on every removal (<see cref="SetRemovedCover"/>), never per frame. Items with a
    /// highlighted host take the highlight tint. Never terrain tree instances, never obstacles, never saved.
    /// </summary>
    public sealed partial class TerrainTreeRenderer
    {
        private int _treePrototypeCount;
        private List<SmallCoverPlacement> _cover = new List<SmallCoverPlacement>();
        private bool[] _coverHidden = Array.Empty<bool>();
        private Func<float2, float> _groundY;

        /// <summary>Small-cover items on the map, standing or hidden.</summary>
        public int SmallCoverCount => _cover.Count;

        /// <summary>Small-cover items hidden by removed cover.</summary>
        public int HiddenSmallCover { get; private set; }

        /// <summary>Small-cover items drawn in the last rebuild of the draw lists.</summary>
        public int VisibleSmallCover { get; private set; }

        /// <summary>Whether small-cover item <paramref name="index"/> is hidden.</summary>
        public bool IsSmallCoverHidden(int index) => _coverHidden[index];

        /// <summary>
        /// Adds the map's small cover: its prefabs (in <see cref="SmallCoverKind"/> order) become extra prototypes and
        /// each item stands on the ground at <paramref name="groundY"/> of its map position.
        /// </summary>
        public void SetSmallCover(IReadOnlyList<SmallCoverPlacement> items, GameObject[] prefabs, Func<float2, float> groundY)
        {
            if (_prototypes == null || items == null || prefabs == null || prefabs.Length == 0 || Array.IndexOf(prefabs, null) >= 0)
            {
                return;
            }

            var cover = BuildPrototypes(prefabs);
            var all = new Prototype[_treePrototypeCount + cover.Length];
            Array.Copy(_prototypes, all, _treePrototypeCount);
            Array.Copy(cover, 0, all, _treePrototypeCount, cover.Length);
            _prototypes = all;
            _cover = new List<SmallCoverPlacement>(items);
            _coverHidden = new bool[_cover.Count];
            _groundY = groundY;
            Refresh();
        }

        /// <summary>Recomputes which small cover is hidden from the map positions of every removed tree and rock.</summary>
        public void SetRemovedCover(IEnumerable<float2> removed)
        {
            _coverHidden = SmallCoverVisibility.Hidden(_cover, removed);
            var hidden = 0;
            foreach (var h in _coverHidden)
            {
                hidden += h ? 1 : 0;
            }

            HiddenSmallCover = hidden;
        }

        private void AddSmallCover(Vector2 min, int columns, int rows)
        {
            for (var i = 0; i < _cover.Count; i++)
            {
                if (_coverHidden[i])
                {
                    continue;
                }

                var item = _cover[i];
                var p = _treePrototypeCount + (int)item.Kind;
                if (p >= _prototypes.Length)
                {
                    continue;
                }

                var position = new Vector3(item.Position.x, _groundY(item.Position), item.Position.y);
                var matrix = Matrix4x4.TRS(position, Quaternion.Euler(0f, item.RotationDegrees, 0f), Vector3.one * item.Scale);
                var cx = Mathf.Clamp((int)((position.x - min.x) / CellSize), 0, columns - 1);
                var cz = Mathf.Clamp((int)((position.z - min.y) / CellSize), 0, rows - 1);
                var cell = _cells[cz * columns + cx] ??= new Cell(_prototypes.Length);
                var size = _prototypes[p].Size * item.Scale;
                var bounds = new Bounds(position + Vector3.up * size * 0.5f, Vector3.one * size);
                if (!cell.HasBounds)
                {
                    cell.Bounds = bounds;
                    cell.HasBounds = true;
                }
                else
                {
                    cell.Bounds.Encapsulate(bounds);
                }

                cell.ByPrototype[p].Add(new Instance
                {
                    Matrix = matrix,
                    Position = position,
                    Scale = item.Scale,
                    IsCover = true,
                    Host = new Vector2(item.Host.x, item.Host.y),
                });
            }
        }
    }
}
