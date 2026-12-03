using Mogul.Presentation.Session;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using UnityEngine;

namespace Mogul.Presentation.Terrain
{
    /// <summary>
    /// Draws terrain edits (game-play-terrain-editor design §3). On <see cref="GameSession.TerrainEdited"/> it copies the
    /// edited samples of the session's height field into every terrain tile the region overlaps. Tiles share their
    /// border samples, so a border sample is written in each tile that has it and the seam stays closed. Each tile
    /// is written with <c>SetHeightsDelayLOD</c> and synced once. It also takes cleared trees and rocks off the
    /// terrain. Only the loader's cloned tiles change; the committed map never does.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public sealed class TerrainEditPresenter : MonoBehaviour
    {
        [SerializeField] private SimulationRunner _runner;

        private GameSession _session;

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        /// <summary>How many tiles the last edit wrote (for tests).</summary>
        public int LastTilesWritten { get; private set; }

        private BaseMapLoader Loader => _runner != null ? _runner.Loader : null;

        private void Start() => Attach();

        /// <summary>Hooks onto the runner's session (safe to call again; Start does it).</summary>
        public void Attach()
        {
            if (_runner == null)
            {
                _runner = FindFirstObjectByType<SimulationRunner>();
            }

            var session = _runner != null ? _runner.EnsureSession() : null;
            if (session == null || session == _session)
            {
                return;
            }

            Detach();
            _session = session;
            _session.TerrainEdited += OnTerrainEdited;
            _session.TreesCleared += OnTreesCleared;
            _session.RocksCleared += OnRocksCleared;
        }

        private void Detach()
        {
            if (_session == null)
            {
                return;
            }

            _session.TerrainEdited -= OnTerrainEdited;
            _session.TreesCleared -= OnTreesCleared;
            _session.RocksCleared -= OnRocksCleared;
            _session = null;
        }

        private void OnDestroy() => Detach();

        private void OnTerrainEdited(SampleRect region)
        {
            var loader = Loader;
            if (loader == null || !loader.IsLoaded || _session.Field == null)
            {
                return;
            }

            LastTilesWritten = WriteTiles(loader, _session.Field, region);
        }

        /// <summary>Copies <paramref name="region"/> of <paramref name="field"/> into the tiles; returns how many tiles changed.</summary>
        public static int WriteTiles(BaseMapLoader loader, HeightField field, SampleRect region)
        {
            const int perSide = BaseMapDefinition.TilesPerSide;
            var written = 0;
            for (var tz = 0; tz < perSide; tz++)
            {
                for (var tx = 0; tx < perSide; tx++)
                {
                    var terrain = loader.Terrains[tz * perSide + tx];
                    if (terrain == null)
                    {
                        continue;
                    }

                    var data = terrain.terrainData;
                    var res = data.heightmapResolution;
                    var x0 = tx * (res - 1);
                    var z0 = tz * (res - 1);
                    // The region in this tile's sample indices, clipped to the tile (border samples included).
                    var minX = Mathf.Max(region.XMin, x0);
                    var minZ = Mathf.Max(region.YMin, z0);
                    var maxX = Mathf.Min(region.XMax - 1, x0 + res - 1);
                    var maxZ = Mathf.Min(region.YMax - 1, z0 + res - 1);
                    if (minX > maxX || minZ > maxZ)
                    {
                        continue;
                    }

                    var heights = new float[maxZ - minZ + 1, maxX - minX + 1];
                    for (var z = minZ; z <= maxZ; z++)
                    {
                        for (var x = minX; x <= maxX; x++)
                        {
                            heights[z - minZ, x - minX] = Mathf.Clamp01((field[x, z] - MapAltitude.StoredMin) / BaseMapDefinition.TileHeight);
                        }
                    }

                    data.SetHeightsDelayLOD(minX - x0, minZ - z0, heights);
                    data.SyncHeightmap();
                    written++;
                }
            }

            return written;
        }

        private void OnTreesCleared(int[] trees)
        {
            var loader = Loader;
            if (loader != null && loader.IsLoaded)
            {
                loader.RemoveTrees(trees);
            }
        }

        private void OnRocksCleared(int[] rocks)
        {
            var loader = Loader;
            if (loader != null && loader.IsLoaded)
            {
                loader.RemoveRocks(rocks);
            }
        }
    }
}
