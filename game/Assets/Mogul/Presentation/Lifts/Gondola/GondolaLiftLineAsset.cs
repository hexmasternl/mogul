using System;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Gondola;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Lifts.Gondola
{
    /// <summary>
    /// A gondola line stored as an asset (task 3.3): the type, the base and top station positions on the map, the
    /// mid-station (distance along the line, or none) and the towers. Used by the gondola sandbox.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Gondola lift line", fileName = "GondolaLiftLine")]
    public sealed class GondolaLiftLineAsset : ScriptableObject
    {
        [Serializable]
        public struct Tower
        {
            public float DistanceAlong;
            public int Height;
            public bool Compression;
        }

        [SerializeField] private string _typeId = GondolaLiftCatalogue.Gondola8Id;
        [SerializeField] private Vector2 _base;
        [SerializeField] private Vector2 _top;
        [SerializeField] private bool _hasMidStation;
        [SerializeField] private float _midStationAlong;
        [SerializeField] private Tower[] _towers = Array.Empty<Tower>();
        [SerializeField] private int _cabinColour;

        public string TypeId => _typeId;

        public Vector2 Base => _base;

        public Vector2 Top => _top;

        public bool HasMidStation => _hasMidStation;

        public Tower[] Towers => _towers;

        /// <summary>The colour the sandbox starts the lift in (GondolaCabinColours index).</summary>
        public int CabinColour
        {
            get => _cabinColour;
            set => _cabinColour = value;
        }

        public GondolaLiftLine ToLine()
        {
            var towers = new ChairTower[_towers.Length];
            for (var i = 0; i < towers.Length; i++)
            {
                var t = _towers[i];
                towers[i] = new ChairTower(t.DistanceAlong, t.Height, t.Compression ? ChairTowerHead.Compression : ChairTowerHead.Support);
            }

            return new GondolaLiftLine(_typeId, new float2(_base.x, _base.y), new float2(_top.x, _top.y), towers, _hasMidStation ? _midStationAlong : float.NaN);
        }

        public void Set(GondolaLiftLine line, int colour = 0)
        {
            _typeId = line.TypeId;
            _base = new Vector2(line.BaseGround.x, line.BaseGround.y);
            _top = new Vector2(line.TopGround.x, line.TopGround.y);
            _hasMidStation = line.HasMidStation;
            _midStationAlong = line.HasMidStation ? line.MidStationAlong : 0f;
            _cabinColour = colour;
            _towers = new Tower[line.Towers.Count];
            for (var i = 0; i < _towers.Length; i++)
            {
                var t = line.Towers[i];
                _towers[i] = new Tower { DistanceAlong = t.DistanceAlong, Height = t.Height, Compression = t.Head == ChairTowerHead.Compression };
            }
        }
    }
}
