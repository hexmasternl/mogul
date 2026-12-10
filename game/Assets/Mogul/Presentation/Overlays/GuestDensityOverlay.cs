using System;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;

namespace Mogul.Presentation.Overlays
{
    /// <summary>
    /// Guest density (map-overlays spec "Guest density overlay", design §2): a heat map of the visitors on the ground on
    /// the 25 m <see cref="GuestDensityGrid"/>, recounted every 0.25 s of real time (also while paused, so the map keeps
    /// its last values), smoothed over the 3 × 3 neighbourhood and shown in five bands. After a recount only the cells
    /// around changed counts are reclassified, so only they reach the upload.
    /// </summary>
    public sealed class GuestDensityOverlay : TerrainTintOverlay
    {
        private GuestDensityGrid _density;
        private float _sinceRecount = float.MaxValue;

        public GuestDensityOverlay(MapOverlayService service, TerrainOverlayRenderer renderer, Func<GameSession> session)
            : base(MapOverlayIds.GuestDensity, "Guest density", "hud-icon--visitors", OverlayLegends.GuestDensity, service, renderer, session)
        {
        }

        public GuestDensityGrid Density => _density;

        /// <summary>Recounts since the overlay was made.</summary>
        public int Recounts { get; private set; }

        /// <summary>The class a smoothed count is drawn in: none when empty, else its band + 1.</summary>
        public static byte ClassOf(float smoothed)
        {
            var band = GuestDensityGrid.BandOf(smoothed);
            return band == 0 ? (byte)0 : (byte)(band + 1);
        }

        protected override OverlayClassGrid MakeGrid() => MapGrid(GuestDensityGrid.CellSize);

        protected override void OnActivate()
        {
            _density ??= new GuestDensityGrid();
            Recount(true);
        }

        protected override void OnRefresh(float realDeltaTime)
        {
            _sinceRecount += realDeltaTime;
            if (_sinceRecount >= GuestDensityGrid.RecountSeconds)
            {
                Recount(false);
            }
        }

        /// <summary>Counts the visitors now and reclassifies every cell (<paramref name="all"/>) or the ones around changes.</summary>
        public void Recount(bool all)
        {
            _sinceRecount = 0f;
            Recounts++;
            _density.Recount(Session?.Visitors.Registry);
            var cx = _density.CellsX;
            var cz = _density.CellsZ;
            for (var z = 0; z < cz; z++)
            {
                for (var x = 0; x < cx; x++)
                {
                    if (all)
                    {
                        Grid.Set(x, z, ClassOf(_density.SmoothedAt(x, z)));
                    }
                    else if (_density.ChangedAt(z * cx + x))
                    {
                        Around(x, z);
                    }
                }
            }
        }

        private void Around(int x, int z)
        {
            for (var dz = -1; dz <= 1; dz++)
            {
                var zz = z + dz;
                if (zz < 0 || zz >= _density.CellsZ)
                {
                    continue;
                }

                for (var dx = -1; dx <= 1; dx++)
                {
                    var xx = x + dx;
                    if (xx >= 0 && xx < _density.CellsX)
                    {
                        Grid.Set(xx, zz, ClassOf(_density.SmoothedAt(xx, zz)));
                    }
                }
            }
        }
    }
}
