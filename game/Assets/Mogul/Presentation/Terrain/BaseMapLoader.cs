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

        [Tooltip("The shipped maps; the entry of the loaded map gives its id, play areas and start view.")]
        [SerializeField] private MapCatalogue _catalogue;

        private MapEntry _entry;
        private bool _entryGiven;
        private bool _choiceApplied;

        [Header("Terrain quality")]
        [SerializeField] private float _treeDistance = 5000f;
        [SerializeField] private float _heightmapPixelError = 6f;
        [SerializeField] private float _basemapDistance = 1500f;

        private readonly List<TerrainData> _clones = new List<TerrainData>();
        private readonly List<GameObject> _shacks = new List<GameObject>();

        public BaseMapDefinition Map
        {
            get => _map;
            set
            {
                _map = value;
                if (_entry != null && _entry.Map != value)
                {
                    _entry = null; // a map set on its own is looked up in the catalogue again
                }
            }
        }

        public MapCatalogue Catalogue
        {
            get => _catalogue;
            set => _catalogue = value;
        }

        /// <summary>
        /// The catalogue entry of the map this loader puts in the scene (game-play-map-selection design §6). Set it
        /// before <see cref="Load"/> to play another catalogue map: it sets <see cref="Map"/> too. Unset, it is the
        /// catalogue's entry for <see cref="Map"/> (the default entry when no map is set); null without a catalogue.
        /// </summary>
        public MapEntry Entry
        {
            get
            {
                if (_entry == null && _catalogue != null)
                {
                    _entry = _map != null ? _catalogue.EntryFor(_map) : _catalogue.Default;
                }

                return _entry;
            }
            set
            {
                _entry = value;
                _entryGiven = value != null;
                if (value != null && value.Map != null)
                {
                    _map = value.Map;
                }
            }
        }

        /// <summary>The loaded map's catalogue id; the base map's id when the loader has no catalogue entry.</summary>
        public string MapId => Entry != null && !string.IsNullOrEmpty(Entry.Id) ? Entry.Id : MapCatalogue.BaseId;

        /// <summary>The loaded map's named areas and start area, or null when it has no catalogue entry (use the scene's own).</summary>
        public Mogul.Presentation.Viewing.PlayAreaSettingsAsset PlayAreas => Entry != null ? Entry.PlayAreas : null;

        /// <summary>The view a new game on the loaded map opens with, or null when it has no catalogue entry.</summary>
        public Mogul.Simulation.Viewing.CameraView? StartView =>
            Entry != null && Entry.StartView.Distance > 0f ? Entry.StartView : (Mogul.Simulation.Viewing.CameraView?)null;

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
        public float WorldY(float altitude) => Profile.ToWorldY(altitude);

        /// <summary>The altitude profile of the loaded map (the base map's while no map is set).</summary>
        public MapProfile Profile => _map != null ? _map.Profile : MapProfile.Base;

        /// <summary>Altitude (m) at a world position, from the height field.</summary>
        public float AltitudeAt(Vector3 world) => Heights.AltitudeAt(world.x, world.z);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => MapChoice.Reset();

        private void Awake() => Load();

        /// <summary>
        /// Picks the map this game is played on (game-play-map-selection design §6–7), once, before it loads: a continued
        /// game uses the map its save's header names (<see cref="Mogul.Simulation.Saving.SaveHub.PendingLoad"/>), a new
        /// game the one chosen on the New game screen (<see cref="MapChoice.Pending"/>, default the base map). An entry
        /// set on the loader by code wins over both. A save whose map is not in the catalogue loads the default map
        /// here; the save service then refuses the save with "This save's map is not available".
        /// </summary>
        private void ApplyChoice()
        {
            if (_choiceApplied)
            {
                return;
            }

            _choiceApplied = true;
            var pendingSave = Mogul.Simulation.Saving.SaveHub.PendingLoad;
            var chosen = MapChoice.Take(); // a choice is for one game only, even when a save overrides it
            if (_entryGiven || _catalogue == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(pendingSave))
            {
                var savedId = Mogul.Presentation.Saving.SaveService.MapIdOf(pendingSave);
                var saved = savedId != null ? _catalogue.Find(savedId) : null;
                if (saved != null)
                {
                    Entry = saved;
                }

                return;
            }

            if (chosen == null)
            {
                return; // no choice made: the scene's own map (the base map)
            }

            var entry = _catalogue.Resolve(chosen);
            if (entry == null)
            {
                UnityEngine.Debug.LogWarning($"BaseMapLoader: no catalogue map '{chosen}'; starting on the default map.", this);
                entry = _catalogue.Default;
            }

            if (entry != null)
            {
                Entry = entry;
            }
        }

        public void Load()
        {
            if (!IsLoaded)
            {
                ApplyChoice();
            }

            if (_map == null && Entry != null)
            {
                _map = Entry.Map;
            }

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
            // Small cover (game-art-detail-nature 5.5): shrubs sit 5 cm into the snow, logs on it.
            Trees.SetSmallCover(_map.LoadSmallCover(), _map.SmallCoverPrefabs, p => WorldY(Heights.AltitudeAt(p.x, p.y)) - 0.05f);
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
                    go.transform.position = _map.TileOrigin(tx, tz);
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

        private TreeInstance[][] _originalTrees;
        private List<(int Tile, int Instance)> _treeIndex;
        private List<(int Tile, int Instance)> _rockIndex;
        private HashSet<int>[] _removedTrees;

        /// <summary>
        /// Where cover tree <paramref name="coverIndex"/> (<c>MapCover.Trees</c>, as <see cref="BaseMapDefinition.BuildCover"/>
        /// lists them: tiles row by row, each tile's instances in order, rocks skipped) lives in the terrain tiles.
        /// </summary>
        public (int Tile, int Instance) TreeInstanceOf(int coverIndex)
        {
            EnsureTreeIndex();
            return _treeIndex[coverIndex];
        }

        /// <summary>Number of cover trees (standing or removed); equals <c>MapCover.Trees.Count</c>.</summary>
        public int CoverTreeCount
        {
            get
            {
                EnsureTreeIndex();
                return _treeIndex.Count;
            }
        }

        /// <summary>
        /// Takes these cover trees off the terrain (tow lifts task 5.4: a lift corridor was cleared) and redraws the
        /// forest. Indices keep meaning the same trees however many are removed. Returns how many were standing.
        /// </summary>
        public int RemoveTrees(IEnumerable<int> coverIndices)
        {
            EnsureTreeIndex();
            return RemoveCover(coverIndices, _treeIndex);
        }

        /// <summary>
        /// Takes these cover rocks (<c>MapCover.Rocks</c> indices: boulders and outcrops in the order
        /// <see cref="BaseMapDefinition.BuildCover"/> lists them) off the terrain (game-play-terrain-editor: a flatten
        /// cleared them). Returns how many were standing.
        /// </summary>
        public int RemoveRocks(IEnumerable<int> rockIndices)
        {
            EnsureTreeIndex();
            return RemoveCover(rockIndices, _rockIndex);
        }

        /// <summary>Where cover rock <paramref name="rockIndex"/> lives in the terrain tiles.</summary>
        public (int Tile, int Instance) RockInstanceOf(int rockIndex)
        {
            EnsureTreeIndex();
            return _rockIndex[rockIndex];
        }

        /// <summary>Number of cover rocks (standing or removed); equals <c>MapCover.Rocks.Count</c>.</summary>
        public int CoverRockCount
        {
            get
            {
                EnsureTreeIndex();
                return _rockIndex.Count;
            }
        }

        /// <summary>
        /// Highlights these cover trees and rocks (cover indices) in the tree renderer: what a pending edit would
        /// remove (game-play-terrain-editor task 3.2). Null or empty arrays clear the highlight.
        /// </summary>
        public void HighlightCover(IReadOnlyList<int> trees, IReadOnlyList<int> rocks)
        {
            EnsureTreeIndex();
            var positions = new List<Vector3>();
            AddPositions(trees, _treeIndex, positions);
            AddPositions(rocks, _rockIndex, positions);
            Trees.Highlight(positions);
        }

        /// <summary>World position of an original tree instance (standing or removed).</summary>
        private Vector3 InstancePosition(int tile, int instance)
        {
            var terrain = Terrains[tile];
            return terrain.transform.position + Vector3.Scale(_originalTrees[tile][instance].position, terrain.terrainData.size);
        }

        private void AddPositions(IReadOnlyList<int> indices, List<(int Tile, int Instance)> index, List<Vector3> positions)
        {
            if (indices == null)
            {
                return;
            }

            foreach (var i in indices)
            {
                var (tile, instance) = index[i];
                positions.Add(InstancePosition(tile, instance));
            }
        }

        /// <summary>The one cover-removal path over all tree instances, trees and rocks alike.</summary>
        private int RemoveCover(IEnumerable<int> indices, List<(int Tile, int Instance)> index)
        {
            var touched = new HashSet<int>();
            var removed = 0;
            foreach (var i in indices)
            {
                var (tile, instance) = index[i];
                if (_removedTrees[tile].Add(instance))
                {
                    touched.Add(tile);
                    removed++;
                }
            }

            foreach (var tile in touched)
            {
                var original = _originalTrees[tile];
                var standing = new List<TreeInstance>(original.Length);
                for (var i = 0; i < original.Length; i++)
                {
                    if (!_removedTrees[tile].Contains(i))
                    {
                        standing.Add(original[i]);
                    }
                }

                Terrains[tile].terrainData.SetTreeInstances(standing.ToArray(), false);
            }

            if (removed > 0)
            {
                Trees.SetRemovedCover(RemovedCoverPositions());
            }

            if (removed > 0)
            {
                Trees.Refresh();
            }

            return removed;
        }

        /// <summary>Map positions (x, z) of every removed tree and rock, for the small-cover visibility.</summary>
        private List<Unity.Mathematics.float2> RemovedCoverPositions()
        {
            var positions = new List<Unity.Mathematics.float2>();
            for (var tile = 0; tile < _removedTrees.Length; tile++)
            {
                foreach (var instance in _removedTrees[tile])
                {
                    var p = InstancePosition(tile, instance);
                    positions.Add(new Unity.Mathematics.float2(p.x, p.z));
                }
            }

            return positions;
        }

        private void EnsureTreeIndex()
        {
            if (_treeIndex != null)
            {
                return;
            }

            _originalTrees = new TreeInstance[Terrains.Length][];
            _removedTrees = new HashSet<int>[Terrains.Length];
            _treeIndex = new List<(int, int)>();
            _rockIndex = new List<(int, int)>();
            for (var tile = 0; tile < Terrains.Length; tile++)
            {
                _removedTrees[tile] = new HashSet<int>();
                _originalTrees[tile] = Terrains[tile] != null ? Terrains[tile].terrainData.treeInstances : new TreeInstance[0];
                for (var i = 0; i < _originalTrees[tile].Length; i++)
                {
                    var kind = _map.PrototypeKinds[_originalTrees[tile][i].prototypeIndex];
                    if (kind != PrototypeKind.Boulder && kind != PrototypeKind.Outcrop)
                    {
                        _treeIndex.Add((tile, i));
                    }
                    else
                    {
                        _rockIndex.Add((tile, i));
                    }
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
