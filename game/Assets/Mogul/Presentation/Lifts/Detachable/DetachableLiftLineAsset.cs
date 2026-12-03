using System;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Lifts.Detachable
{
    /// <summary>
    /// A detachable chairlift line stored as an asset (design §8): the type, the two terminal positions on the map,
    /// the towers and whether the chairs have covers. Used by the detachable sandbox until the player can build them.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Detachable lift line", fileName = "DetachableLiftLine")]
    public sealed class DetachableLiftLineAsset : ScriptableObject
    {
        [Serializable]
        public struct Tower
        {
            public float DistanceAlong;
            public int Height;
            public bool Compression;
        }

        [SerializeField] private string _typeId = DetachableLiftCatalogue.QuadId;
        [SerializeField] private Vector2 _base;
        [SerializeField] private Vector2 _top;
        [SerializeField] private Tower[] _towers = Array.Empty<Tower>();
        [SerializeField] private bool _covered;

        public string TypeId => _typeId;

        public Vector2 Base => _base;

        public Vector2 Top => _top;

        public Tower[] Towers => _towers;

        /// <summary>Whether the lift starts with weather covers fitted.</summary>
        public bool Covered
        {
            get => _covered;
            set => _covered = value;
        }

        public DetachableLiftLine ToLine()
        {
            var towers = new ChairTower[_towers.Length];
            for (var i = 0; i < towers.Length; i++)
            {
                var t = _towers[i];
                towers[i] = new ChairTower(t.DistanceAlong, t.Height, t.Compression ? ChairTowerHead.Compression : ChairTowerHead.Support);
            }

            return new DetachableLiftLine(_typeId, new float2(_base.x, _base.y), new float2(_top.x, _top.y), towers);
        }

        public void Set(DetachableLiftLine line, bool covered)
        {
            _typeId = line.TypeId;
            _base = new Vector2(line.BaseGround.x, line.BaseGround.y);
            _top = new Vector2(line.TopGround.x, line.TopGround.y);
            _covered = covered;
            _towers = new Tower[line.Towers.Count];
            for (var i = 0; i < _towers.Length; i++)
            {
                var t = line.Towers[i];
                _towers[i] = new Tower { DistanceAlong = t.DistanceAlong, Height = t.Height, Compression = t.Head == ChairTowerHead.Compression };
            }
        }
    }
}
