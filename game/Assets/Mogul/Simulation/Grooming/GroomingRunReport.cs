using System.Collections.Generic;

namespace Mogul.Simulation.Grooming
{
    /// <summary>One slope of the last run report: its id and what the run did with it (grooming-run-report "Last run report").</summary>
    public readonly struct GroomingRunReportEntry
    {
        public GroomingRunReportEntry(int slopeId, GroomingNightResult result)
        {
            SlopeId = slopeId;
            Result = result;
        }

        public int SlopeId { get; }

        /// <summary>Groomed when the run finished the slope, else the reason it was skipped.</summary>
        public GroomingNightResult Result { get; }

        /// <summary>Whether the slope was groomed that night (Completed); otherwise it Failed with <see cref="Result"/> as the reason.</summary>
        public bool Completed => Result == GroomingNightResult.Groomed;
    }

    /// <summary>
    /// The report of the last night grooming run (game-ui-grooming-run-report design D1, D2): every slope that had grooming
    /// on when the run was planned, in the run's candidate order, taken when the run closed at 08:00. Never changed after
    /// it is made; a demolished slope gives a new report without it.
    /// </summary>
    public sealed class GroomingRunReport
    {
        private readonly List<GroomingRunReportEntry> _entries;

        public GroomingRunReport(IEnumerable<GroomingRunReportEntry> entries) => _entries = new List<GroomingRunReportEntry>(entries);

        /// <summary>The run's slopes in candidate order.</summary>
        public IReadOnlyList<GroomingRunReportEntry> Entries => _entries;
    }
}
