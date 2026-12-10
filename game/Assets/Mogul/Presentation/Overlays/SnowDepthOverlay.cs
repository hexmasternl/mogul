using System;
using Mogul.Simulation.Session;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain.Editing;
using Mogul.Simulation.Viewing;
using Unity.Mathematics;

namespace Mogul.Presentation.Overlays
{
    /// <summary>
    /// Snow depth (map-overlays spec "Snow depth overlay", design §4): the play area shaded by the natural depth at each
    /// cell's height (<see cref="SnowDepthAtHeight"/>) in five bands. Depth only depends on height, so each cell's height
    /// is read once (again after a terrain edit there) and the classes are redone when the Top or Valley depth moved by
    /// 1 cm or more, at most once a second. The slope labels are the UI's (<c>SnowDepthLabels</c>).
    /// </summary>
    public sealed class SnowDepthOverlay : TerrainTintOverlay
    {
        public const float CellSize = 8f;
        public const float ChangeCm = 1f;
        public const float MinSecondsBetween = 1f;

        private float[] _heights;
        private float _shownTop = float.NaN;
        private float _shownValley = float.NaN;
        private float _sinceUpdate;
        private bool _forced;

        public SnowDepthOverlay(MapOverlayService service, TerrainOverlayRenderer renderer, Func<GameSession> session)
            : base(MapOverlayIds.SnowDepth, "Snow depth", "hud-icon--sky-snow", OverlayLegends.SnowDepth, service, renderer, session)
        {
        }

        /// <summary>The Top and Valley depths the shading shows now.</summary>
        public float ShownTopCm => _shownTop;

        public float ShownValleyCm => _shownValley;

        /// <summary>Times the classes were redone (tests: at most once a second).</summary>
        public int Updates { get; private set; }

        /// <summary>The natural depth at a world point of the running game.</summary>
        public static float DepthAt(GameSession session, float2 at)
        {
            var h = session.WeatherHeights;
            return SnowDepthAtHeight.Depth(session.Field.AltitudeAt(at.x, at.y), h.Village, session.SnowDepths.ValleyCm, h.Top, session.SnowDepths.TopCm);
        }

        protected override OverlayClassGrid MakeGrid() => MapGrid(CellSize);

        protected override void OnBind(GameSession session)
        {
            _heights = null;
            session.TerrainEdited += OnTerrainEdited;
        }

        protected override void OnUnbind(GameSession session) => session.TerrainEdited -= OnTerrainEdited;

        protected override void OnActivate() => Classify();

        protected override void OnMaskChanged() => _forced = true;

        protected override void OnRefresh(float realDeltaTime)
        {
            _sinceUpdate += realDeltaTime;
            if (Session == null || _sinceUpdate < MinSecondsBetween)
            {
                return;
            }

            var depths = Session.SnowDepths;
            if (_forced || math.abs(depths.TopCm - _shownTop) >= ChangeCm || math.abs(depths.ValleyCm - _shownValley) >= ChangeCm)
            {
                Classify();
            }
        }

        /// <summary>Redoes every class from the depths now.</summary>
        public void Classify()
        {
            _forced = false;
            _sinceUpdate = 0f;
            Updates++;
            if (Session?.Field == null)
            {
                Grid.Fill(0);
                return;
            }

            var heights = Session.WeatherHeights;
            var depths = Session.SnowDepths;
            _shownTop = depths.TopCm;
            _shownValley = depths.ValleyCm;
            var n = Grid.CellsX * Grid.CellsZ;
            if (_heights == null || _heights.Length != n)
            {
                _heights = new float[n];
                Array.Fill(_heights, float.NaN);
            }

            for (var z = 0; z < Grid.CellsZ; z++)
            {
                for (var x = 0; x < Grid.CellsX; x++)
                {
                    var i = z * Grid.CellsX + x;
                    if (PlayMask != null && PlayMask[i] == 0)
                    {
                        Grid.Set(x, z, 0);
                        continue;
                    }

                    if (float.IsNaN(_heights[i]))
                    {
                        var c = Grid.CentreOf(x, z);
                        _heights[i] = Session.Field.AltitudeAt(c.x, c.y);
                    }

                    var cm = SnowDepthAtHeight.Depth(_heights[i], heights.Village, depths.ValleyCm, heights.Top, depths.TopCm);
                    Grid.Set(x, z, (byte)(SnowDepthAtHeight.BandOf(cm) + 1));
                }
            }
        }

        private void OnTerrainEdited(SampleRect samples)
        {
            if (_heights == null || Grid == null || Session?.Field == null)
            {
                return;
            }

            var spacing = Session.Field.Spacing;
            var cells = Grid.CellsCovering(new float2(samples.XMin, samples.YMin) * spacing, new float2(samples.XMax, samples.YMax) * spacing);
            for (var z = cells.ZMin; z < cells.ZMax; z++)
            {
                for (var x = cells.XMin; x < cells.XMax; x++)
                {
                    _heights[z * Grid.CellsX + x] = float.NaN;
                }
            }

            _forced = true;
        }
    }
}
