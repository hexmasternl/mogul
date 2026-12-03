using System;
using Mogul.Simulation.Lifts.Chair;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Lifts.Chair
{
    /// <summary>
    /// A chairlift line stored as an asset (chair design §8): the type, the two station positions on the map and
    /// the towers. Used by the chairlift sandbox until the player can build chairlifts.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Chairlift line", fileName = "ChairLiftLine")]
    public sealed class ChairLiftLineAsset : ScriptableObject
    {
        [Serializable]
        public struct Tower
        {
            public float DistanceAlong;
            public int Height;
            public bool Compression;
        }

        [SerializeField] private string _typeId = ChairLiftCatalogue.DoubleId;
        [SerializeField] private Vector2 _base;
        [SerializeField] private Vector2 _top;
        [SerializeField] private Tower[] _towers = Array.Empty<Tower>();

        public string TypeId => _typeId;

        public Vector2 Base => _base;

        public Vector2 Top => _top;

        public Tower[] Towers => _towers;

        public ChairLiftLine ToLine()
        {
            var towers = new ChairTower[_towers.Length];
            for (var i = 0; i < towers.Length; i++)
            {
                var t = _towers[i];
                towers[i] = new ChairTower(t.DistanceAlong, t.Height, t.Compression ? ChairTowerHead.Compression : ChairTowerHead.Support);
            }

            return new ChairLiftLine(_typeId, new float2(_base.x, _base.y), new float2(_top.x, _top.y), towers);
        }

        public void Set(ChairLiftLine line)
        {
            _typeId = line.TypeId;
            _base = new Vector2(line.BaseGround.x, line.BaseGround.y);
            _top = new Vector2(line.TopGround.x, line.TopGround.y);
            _towers = new Tower[line.Towers.Count];
            for (var i = 0; i < _towers.Length; i++)
            {
                var t = line.Towers[i];
                _towers[i] = new Tower { DistanceAlong = t.DistanceAlong, Height = t.Height, Compression = t.Head == ChairTowerHead.Compression };
            }
        }
    }
}
