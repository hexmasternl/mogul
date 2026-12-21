using System;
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

        /// <summary>Restores the last run report (loading a save, or a test setting one up); null for none.</summary>
        public void RestoreReport(GroomingRunReport report) => _lastRunReport = report;

        /// <summary>Whether tonight's run is under way (from 19:00 until 08:00).</summary>
        public bool RunInProgress => CurrentRun != null;

        /// <summary>The slope and reason pairs that raised a first-failure notification (design D4); never cleared by grooming.</summary>
        private readonly HashSet<(int SlopeId, GroomingNightResult Reason)> _notifiedFailures = new HashSet<(int, GroomingNightResult)>();

        /// <summary>Raised at 19:00, once per reason, for slopes skipped for the first time for that reason (design D3).</summary>
        public event Action<FirstGroomingFailure> FirstGroomingFailureRaised;

        /// <summary>Whether slope <paramref name="slopeId"/> has been notified for skip reason <paramref name="reason"/>.</summary>
        public bool IsNotified(int slopeId, GroomingNightResult reason)
        {
            Sync();
            return _notifiedFailures.Contains((slopeId, reason));
        }

        /// <summary>The notified slope and reason pairs, in slope id then reason order.</summary>
        public List<(int SlopeId, GroomingNightResult Reason)> NotifiedFailures()
        {
            Sync();
            var list = new List<(int SlopeId, GroomingNightResult Reason)>(_notifiedFailures);
            list.Sort();
            return list;
        }

        /// <summary>Whether a skip reason can raise a first-failure notification (not No maintenance garage).</summary>
        public static bool IsNotifiable(GroomingNightResult reason) =>
            reason == GroomingNightResult.NeedsWinch || reason == GroomingNightResult.NoDriver || reason == GroomingNightResult.NoTimeLeft;

        /// <summary>
        /// After the night results of <paramref name="run"/> are recorded: the slopes skipped for a notifiable reason they
        /// were not notified for before count as notified, and one event per reason is raised, in the order the reasons
        /// first appear among <paramref name="candidates"/> (design D3).
        /// </summary>
        private void RaiseFirstFailures(NightGroomingRun run, List<GroomingCandidate> candidates)
        {
            var skipped = new HashSet<int>(run.SkippedSlopeIds);
            var reasons = new List<GroomingNightResult>();
            var byReason = new Dictionary<GroomingNightResult, List<int>>();
            foreach (var c in candidates)
            {
                if (!skipped.Contains(c.SlopeId))
                {
                    continue;
                }

                var reason = Of(c.SlopeId)?.LastNightResult ?? GroomingNightResult.None;
                if (!IsNotifiable(reason) || !_notifiedFailures.Add((c.SlopeId, reason)))
                {
                    continue;
                }

                if (!byReason.TryGetValue(reason, out var ids))
                {
                    byReason[reason] = ids = new List<int>();
                    reasons.Add(reason);
                }

                ids.Add(c.SlopeId);
            }

            foreach (var reason in reasons)
            {
                var ids = byReason[reason];
                var slope = _session.SlopeNetwork.FindSlope(ids[0]);
                var location = slope != null ? slope.Profile.PointAt(slope.Length * 0.5f) : default;
                FirstGroomingFailureRaised?.Invoke(new FirstGroomingFailure(ids[0], ids.Count - 1, reason, location, WinchInvented));
            }
        }

        /// <summary>
        /// Drops slopes that are no longer built (not in <paramref name="built"/>) from the report, tonight's pending list
        /// and the notified pairs, the same way the grooming records follow the slopes by id; the report becomes a new object.
        /// </summary>
        private void DropFromReport(HashSet<int> built)
        {
            _pendingReport?.RemoveAll(id => !built.Contains(id));
            _notifiedFailures.RemoveWhere(p => !built.Contains(p.SlopeId));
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
