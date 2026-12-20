using System.Collections.Generic;

namespace Mogul.Simulation.Grooming
{
    /// <summary>The last grooming run report (game-ui-grooming-run-report design D1, D2).</summary>
    public sealed partial class GroomingSystem
    {
        /// <summary>Tonight's candidate slope ids in planning order, while a run is in progress; null otherwise.</summary>
        private List<int> _pendingReport;

        private GroomingRunReport _lastRunReport;

        /// <summary>The report of the last run that ended at 08:00; null before the first run has ended.</summary>
        public GroomingRunReport LastRunReport
        {
            get
            {
                Sync();
                return _lastRunReport;
            }
        }

        /// <summary>Whether tonight's run is under way (from 19:00 until 08:00).</summary>
        public bool RunInProgress => CurrentRun != null;

        /// <summary>
        /// Drops slopes that are no longer built (not in <paramref name="built"/>) from the report and tonight's pending
        /// list, the same way the grooming records follow the slopes by id; the report becomes a new object.
        /// </summary>
        private void DropFromReport(HashSet<int> built)
        {
            _pendingReport?.RemoveAll(id => !built.Contains(id));
            if (_lastRunReport == null)
            {
                return;
            }

            var kept = new List<GroomingRunReportEntry>(_lastRunReport.Entries.Count);
            foreach (var e in _lastRunReport.Entries)
            {
                if (built.Contains(e.SlopeId))
                {
                    kept.Add(e);
                }
            }

            if (kept.Count != _lastRunReport.Entries.Count)
            {
                _lastRunReport = new GroomingRunReport(kept);
            }
        }

        /// <summary>Keeps tonight's candidates in the run's order as the run is planned, for the report at 08:00.</summary>
        private void StartReport(List<GroomingCandidate> candidates)
        {
            _pendingReport = new List<int>(candidates.Count);
            foreach (var c in candidates)
            {
                _pendingReport.Add(c.SlopeId);
            }
        }

        /// <summary>
        /// Turns tonight's candidates into the last run report as the run closes at 08:00: Completed for a groomed slope,
        /// else Failed with its night result. A run without candidates kept (an older save made mid-run) leaves the report.
        /// </summary>
        private void CloseReport()
        {
            if (_pendingReport == null)
            {
                return;
            }

            var entries = new List<GroomingRunReportEntry>(_pendingReport.Count);
            foreach (var id in _pendingReport)
            {
                var g = Of(id);
                if (g != null)
                {
                    entries.Add(new GroomingRunReportEntry(id, g.LastNightResult));
                }
            }

            _lastRunReport = new GroomingRunReport(entries);
            _pendingReport = null;
        }
    }
}
