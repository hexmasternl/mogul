using System;
using System.Collections.Generic;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;

namespace Mogul.Presentation.Overlays
{
    /// <summary>
    /// Locked areas (map-overlays spec "Locked areas overlay"): every area that is not revealed is greyed and hatched, the
    /// area on offer (game-play-area-unlocks) gets the <c>ember</c> "For sale" hatch, and the edge of the play area is
    /// outlined by the renderer's class-edge line. Ground outside every area counts as locked. Redone on the play area's
    /// change event (a reveal), so it follows within a frame. The area names are the UI's (<c>LockedAreaLabels</c>).
    /// </summary>
    public sealed class LockedAreasOverlay : TerrainTintOverlay
    {
        public const float CellSize = 8f;
        public const byte Revealed = 0;
        public const byte Locked = 1;
        public const byte ForSale = 2;

        private readonly List<float> _crossings = new List<float>();
        private string _offered;

        public LockedAreasOverlay(MapOverlayService service, TerrainOverlayRenderer renderer, Func<GameSession> session)
            : base(MapOverlayIds.LockedAreas, "Locked areas", "hud-icon--lock", OverlayLegends.LockedAreas, service, renderer, session)
        {
        }

        /// <summary>Times the classes were redone.</summary>
        public int Updates { get; private set; }

        protected override OverlayClassGrid MakeGrid() => MapGrid(CellSize);

        protected override void OnActivate() => Classify();

        protected override void OnMaskChanged() => Classify();

        protected override void OnRefresh(float realDeltaTime)
        {
            if (Offered() != _offered)
            {
                Classify();
            }
        }

        private string Offered() => Session?.Unlocks?.OfferedAreaId;

        /// <summary>Redoes every class from the play area now.</summary>
        public void Classify()
        {
            Updates++;
            var area = Session?.PlayArea;
            _offered = Offered();
            if (area == null)
            {
                Grid.Fill(Revealed);
                return;
            }

            // Written into a scratch copy, then set cell by cell, so only changed cells reach the upload.
            var classes = Scratch();
            Array.Fill(classes, Locked);
            foreach (var a in area.Definition.Areas)
            {
                if (!area.IsRevealed(a.Id))
                {
                    AreaRaster.Fill(a.Outline, Grid.Origin, Grid.CellSize, Grid.CellsX, Grid.CellsZ, classes, a.Id == _offered ? ForSale : Locked, _crossings);
                }
            }

            foreach (var a in area.Definition.Areas)
            {
                if (area.IsRevealed(a.Id))
                {
                    AreaRaster.Fill(a.Outline, Grid.Origin, Grid.CellSize, Grid.CellsX, Grid.CellsZ, classes, Revealed, _crossings);
                }
            }

            for (var z = 0; z < Grid.CellsZ; z++)
            {
                for (var x = 0; x < Grid.CellsX; x++)
                {
                    Grid.Set(x, z, classes[z * Grid.CellsX + x]);
                }
            }
        }

        private byte[] _scratch;

        private byte[] Scratch() => _scratch ??= new byte[Grid.CellsX * Grid.CellsZ];
    }
}
