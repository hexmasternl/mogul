using System;
using System.Diagnostics;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Editing;
using Mogul.Simulation.Viewing;

namespace Mogul.Presentation.Overlays
{
    /// <summary>
    /// Steepness (map-overlays spec "Steepness overlay"): the play area tinted by the piste colour a slope there would get,
    /// and hatched where it is too steep. Classes come from <see cref="SteepnessClasses"/>, worked out within a time budget
    /// per frame and again only where the terrain was edited (even while the overlay is off, so it is ready for the slope
    /// creator). Replaces the slope creator's own 1.2 km tint (design §6).
    /// </summary>
    public sealed class SteepnessOverlay : TerrainTintOverlay
    {
        /// <summary>Cells worked out between two budget checks.</summary>
        public const int Batch = 1024;

        public SteepnessOverlay(MapOverlayService service, TerrainOverlayRenderer renderer, Func<GameSession> session)
            : base(MapOverlayIds.Steepness, "Steepness", "hud-icon--slopes", OverlayLegends.Steepness, service, renderer, session)
        {
        }

        public SteepnessClasses Classes { get; private set; }

        /// <summary>Whether every cell in the play area has its class.</summary>
        public bool IsComplete => Classes != null && Classes.IsComplete;

        protected override OverlayClassGrid MakeGrid() => MapGrid(SteepnessClasses.CellSize);

        protected override void OnBind(GameSession session)
        {
            Classes = session.Field != null ? new SteepnessClasses(session.Field) : null;
            session.TerrainEdited += OnTerrainEdited;
        }

        protected override void OnUnbind(GameSession session)
        {
            session.TerrainEdited -= OnTerrainEdited;
            Classes = null;
        }

        protected override void OnActivate()
        {
            if (Classes == null)
            {
                Grid.Fill(0);
                return;
            }

            Classes.WriteAll(Grid, PlayMask);
            Work();
        }

        protected override void OnMaskChanged()
        {
            Classes?.Requeue();
        }

        protected override void OnRefresh(float realDeltaTime) => Work();

        /// <summary>Works out every remaining class now (tests).</summary>
        public void CompleteNow()
        {
            if (Grid != null)
            {
                Classes?.Complete(Grid, PlayMask);
            }
        }

        private void Work()
        {
            if (Classes == null || Classes.IsComplete)
            {
                return;
            }

            var start = Stopwatch.GetTimestamp();
            do
            {
                Classes.Step(Batch, Grid, PlayMask);
            }
            while (!Classes.IsComplete && !OverBudget(start));
        }

        private void OnTerrainEdited(SampleRect samples)
        {
            if (Classes != null)
            {
                Classes.Invalidate(Classes.CellsOf(samples));
            }
        }
    }
}
