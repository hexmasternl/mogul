using System.Collections.Generic;
using System.Diagnostics;
using Mogul.Presentation.Weather;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Terrain
{
    /// <summary>
    /// Puts the committed base map in the Game scene (design §7). Every game gets clones of the terrain tiles, so
    /// edits during play (and in Play mode in the editor) never reach the committed assets. Also places the shacks
    /// and the backdrop, builds the height field the simulation reads and sets the snow globals.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public sealed class BaseMapLoader : MonoBehaviour
    {
        [SerializeField] private BaseMapDefinition _map;

        [Header("Terrain quality")]
        [SerializeField] private float _treeDistance = 5000f;
        [SerializeField] private float _heightmapPixelError = 6f;
        [SerializeField] private float _basemapDistance = 1500f;

        private readonly List<TerrainData> _clones = new List<TerrainData>();
        private readonly List<GameObject> _shacks = new List<GameObject>();

        public BaseMapDefinition Map
        {
            get => _map;
            set => _map = value;
        }

        public bool IsLoaded { get; private set; }

        /// <summary>The four tiles, index = tz * 2 + tx.</summary>
        public UnityEngine.Terrain[] Terrains { get; } = new UnityEngine.Terrain[BaseMapDefinition.TilesPerSide * BaseMapDefinition.TilesPerSide];

        /// <summary>The terrain heights as the simulation reads them (altitude in metres above sea level).</summary>
        public HeightField Heights { get; private set; }

        public IReadOnlyList<GameObject> Shacks => _shacks;

        /// <summary>Draws the tiles' trees and rocks (the terrain's own tree drawing is off).</summary>
        public TerrainTreeRenderer Trees { get; private set; }

        public GameObject Backdrop { get; private set; }

        /// <summary>How long <see cref="Load"/> took, in seconds.</summary>
        public float LoadSeconds { get; private set; }

        /// <summary>World Y of an altitude: the valley floor is at Y = 0.</summary>
        public static float WorldY(float altitude) => altitude - MapAltitude.ValleyFloor;

        /// <summary>Altitude (m) at a world position, from the height field.</summary>
        public float AltitudeAt(Vector3 world) => Heights.AltitudeAt(world.x, world.z);

        private void Awake() => Load();

        public void Load()
        {
            if (IsLoaded || _map == null)
            {
                if (_map == null)
                {
                    UnityEngine.Debug.LogError("BaseMapLoader: no base map assigned.", this);
                }

                return;
            }

            var watch = Stopwatch.StartNew();
            CreateTiles();
            Trees = gameObject.AddComponent<TerrainTreeRenderer>();
            Trees.Initialise(Terrains);
            CreateShacks();
            CreateBackdrop();
            Heights = _map.LoadHeightField();
            SnowGlobals.SetMask(_map.SnowMask, MapAltitude.MapSize);
            IsLoaded = true;
            LoadSeconds = (float)watch.Elapsed.TotalSeconds;
        }

        private void CreateTiles()
        {
            const int n = BaseMapDefinition.TilesPerSide;
            for (var tz = 0; tz < n; tz++)
            {
                for (var tx = 0; tx < n; tx++)
                {
                    var source = _map.Tiles[tz * n + tx];
                    var clone = Instantiate(source);
                    clone.name = source.name + " (game)";
                    _clones.Add(clone);

                    var go = UnityEngine.Terrain.CreateTerrainGameObject(clone);
                    go.name = $"Tile {tx},{tz}";
                    go.transform.SetParent(transform, false);
                    go.transform.position = BaseMapDefinition.TileOrigin(tx, tz);
                    go.isStatic = true;

                    var terrain = go.GetComponent<UnityEngine.Terrain>();
                    terrain.materialTemplate = _map.TerrainMaterial;
                    terrain.drawInstanced = true;
                    terrain.treeDistance = _treeDistance;
                    terrain.heightmapPixelError = _heightmapPixelError;
                    terrain.basemapDistance = _basemapDistance;
                    terrain.shadowCastingMode = ShadowCastingMode.On;
                    terrain.allowAutoConnect = false;
                    terrain.groupingID = 1;
                    Terrains[tz * n + tx] = terrain;
                }
            }

            for (var tz = 0; tz < n; tz++)
            {
                for (var tx = 0; tx < n; tx++)
                {
                    UnityEngine.Terrain At(int x, int z) => x >= 0 && z >= 0 && x < n && z < n ? Terrains[z * n + x] : null;
                    Terrains[tz * n + tx].SetNeighbors(At(tx - 1, tz), At(tx, tz + 1), At(tx + 1, tz), At(tx, tz - 1));
                }
            }
        }

        private void CreateShacks()
        {
            var root = new GameObject("Shacks");
            root.transform.SetParent(transform, false);
            foreach (var shack in _map.Shacks)
            {
                var prefab = shack.Kind == ShackKind.HayBarn ? _map.HayBarn : _map.MountainHut;
                if (prefab == null)
                {
                    continue;
                }

                // The models' fronts face +Z; the generator's yaw turns +Z downhill.
                var position = new Vector3(shack.Position.x, WorldY(shack.Altitude), shack.Position.y);
                var instance = Instantiate(prefab, position, Quaternion.Euler(0f, shack.RotationDegrees, 0f), root.transform);
                instance.name = prefab.name;
                _shacks.Add(instance);
            }
        }

        private void CreateBackdrop()
        {
            if (_map.Backdrop == null)
            {
                return;
            }

            Backdrop = new GameObject("Backdrop", typeof(MeshFilter), typeof(MeshRenderer));
            Backdrop.transform.SetParent(transform, false);
            Backdrop.isStatic = true;
            Backdrop.GetComponent<MeshFilter>().sharedMesh = _map.Backdrop;
            var renderer = Backdrop.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _map.BackdropMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void OnDestroy()
        {
            foreach (var clone in _clones)
            {
                if (clone == null)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    Destroy(clone);
                }
                else
                {
                    DestroyImmediate(clone);
                }
            }

            _clones.Clear();
            if (IsLoaded)
            {
                SnowGlobals.Clear(); // leave no map-wide snow state behind for the next scene
            }
        }
    }
}
