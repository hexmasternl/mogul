using System;
using System.Collections.Generic;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Viewing;

namespace Mogul.Presentation.Overlays
{
    /// <summary>
    /// Roads (map-overlays spec "Roads overlay", game-ui-roads-overlay design §1–§4): on a 2 m grid over the whole map
    /// (the play mask is ignored) every cell starts Dimmed, the base map's service road is drawn as Service road (hatched)
    /// and the road network (valley road and built roads, <see cref="RoadNetwork.Width"/> wide) as Road on top, so a
    /// junction shows as Road. Redone when <see cref="RoadNetwork.Changed"/> fires: on the next frame while on, or on the
    /// next activation while off. The legend lists Road and Service road; the dim class is only in <see cref="Palette"/>.
    /// </summary>
    public sealed class RoadsOverlay : TerrainTintOverlay
    {
        public const float CellSize = 2f;
        public const byte Dimmed = 1;
        public const byte Road = 2;
        public const byte ServiceRoad = 3;

        private RoadNetwork _network;
        private bool _dirty = true;
        private byte[] _scratch;

        public RoadsOverlay(MapOverlayService service, TerrainOverlayRenderer renderer, Func<GameSession> session)
            : base(MapOverlayIds.Roads, "Roads", OverlayLegends.IconRoad, OverlayLegends.Roads, service, renderer, session)
        {
        }

        public override IReadOnlyList<OverlayBand> Palette => OverlayLegends.RoadsPalette;

        /// <summary>Times the classes were redone.</summary>
        public int Updates { get; private set; }

        /// <summary>Whether the road network changed since the classes were last made.</summary>
        public bool IsDirty => _dirty;

        protected override OverlayClassGrid MakeGrid() => MapGrid(CellSize);

        protected override void OnActivate()
        {
            if (_dirty || Updates == 0)
            {
                Classify();
            }
        }

        protected override void OnRefresh(float realDeltaTime)
        {
            if (_dirty)
            {
                Classify();
            }
        }

        protected override void OnBind(GameSession session)
        {
            _network = session.Roads;
            _network.Changed += OnNetworkChanged;
            _dirty = true;
        }

        protected override void OnUnbind(GameSession session)
        {
            if (_network != null)
            {
                _network.Changed -= OnNetworkChanged;
                _network = null;
            }

            _dirty = true;
        }

        private void OnNetworkChanged() => _dirty = true;

        /// <summary>
        /// Writes the classes of the whole map into <paramref name="target"/> (row-major, as <paramref name="grid"/>): Dimmed
        /// everywhere, then the service road, then the road network.
        /// </summary>
        public static void Classify(OverlayClassGrid grid, MapCover cover, RoadNetwork network, byte[] target)
        {
            Array.Fill(target, Dimmed);
            if (cover != null)
            {
                foreach (var track in cover.Tracks)
                {
                    if (track.Kind == TrackKind.Road && track.Points.Count > 0)
                    {
                        RoadRaster.Mark(track.Points, track.Width, grid.Origin, grid.CellSize, grid.CellsX, grid.CellsZ, target, ServiceRoad);
                    }
                }
            }

            if (network != null)
            {
                foreach (var road in network.Roads)
                {
                    RoadRaster.Mark(road.Points, RoadNetwork.Width, grid.Origin, grid.CellSize, grid.CellsX, grid.CellsZ, target, Road);
                }
            }
        }

        /// <summary>Redoes every class from the road network and the service road now.</summary>
        public void Classify()
        {
            Updates++;
            _dirty = false;
            _scratch ??= new byte[Grid.CellsX * Grid.CellsZ];
            Classify(Grid, Session?.Cover, Session != null ? Session.Roads : null, _scratch);

            // Only changed cells are copied, and only their bounding rectangle reaches the upload.
            var classes = Grid.Classes;
            var width = Grid.CellsX;
            int xMin = width, zMin = Grid.CellsZ, xMax = -1, zMax = -1;
            for (var z = 0; z < Grid.CellsZ; z++)
            {
                var row = z * width;
                for (var x = 0; x < width; x++)
                {
                    var i = row + x;
                    if (classes[i] == _scratch[i])
                    {
                        continue;
                    }

                    classes[i] = _scratch[i];
                    if (x < xMin) xMin = x;
                    if (x > xMax) xMax = x;
                    if (z < zMin) zMin = z;
                    zMax = z;
                }
            }

            if (xMax >= 0)
            {
                Grid.MarkDirty(new CellRect(xMin, zMin, xMax + 1, zMax + 1));
            }
        }
    }
}
