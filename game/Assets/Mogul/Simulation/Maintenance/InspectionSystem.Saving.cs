using System;
using System.Collections.Generic;
using Mogul.Simulation.Saving;

namespace Mogul.Simulation.Maintenance
{
    /// <summary>Saving and loading inspections (game-play-lift-inspections design §9, lift-inspections "Inspections are saved").</summary>
    public sealed partial class InspectionSystem
    {
        /// <summary>Writes every certificate, the reminder year and the inspection stream into <paramref name="s"/>.</summary>
        public void CaptureInto(SaveSnapshot s)
        {
            Sync();
            var snapshot = new InspectionSnapshot { ReminderYear = ReminderYear };
            foreach (var c in _certificates)
            {
                var saved = new LiftCertificateSnapshot
                {
                    LiftId = c.LiftId,
                    State = c.State.ToString(),
                    ExpiresAt = c.ExpiresAt,
                    BuiltAt = c.BuiltAt,
                    HasBooking = c.HasBooking,
                    BookedKind = c.BookedKind.ToString(),
                    BookedAt = c.BookedAt,
                    Work = c.Work.ToString(),
                    WorkDone = c.WorkDone,
                    BreakdownStartedAt = c.BreakdownStartedAt,
                    IncidentChecked = c.IncidentChecked,
                    IncidentRaised = c.IncidentRaised,
                };
                saved.Findings.AddRange(c.Findings);
                saved.BreakdownTimes.AddRange(c.BreakdownTimes);
                foreach (var h in c.History)
                {
                    saved.History.Add(new InspectionRecordSnapshot { At = h.At, Kind = h.Kind.ToString(), Passed = h.Passed, FeeTaler = h.FeeTaler });
                }

                snapshot.Certificates.Add(saved);
            }

            s.Inspections = snapshot;
            s.Random.Streams[StreamName] = StreamState;
        }

        /// <summary>
        /// Restores the inspections after the lifts and maintenance are back. A lift without a saved certificate (a save from
        /// before this feature) is certified until the 31 October that ends the season year of the save's date, with no
        /// booking and an empty history; a lift without a valid certificate stays stopped; a missing stream starts from the seed.
        /// </summary>
        public void RestoreFrom(SaveSnapshot s)
        {
            Clear();
            var book = s.Inspections ?? new InspectionSnapshot();
            ReminderYear = book.ReminderYear;
            foreach (var saved in book.Certificates ?? new List<LiftCertificateSnapshot>())
            {
                if (_session.Maintenance.State.Find(saved.LiftId) == null || _byId.ContainsKey(saved.LiftId))
                {
                    continue;
                }

                var c = new LiftCertificate(saved.LiftId)
                {
                    State = Enum.TryParse<CertificateState>(saved.State, out var state) ? state : CertificateState.Valid,
                    ExpiresAt = saved.ExpiresAt,
                    BuiltAt = saved.BuiltAt,
                    HasBooking = saved.HasBooking,
                    BookedKind = Enum.TryParse<InspectionKind>(saved.BookedKind, out var kind) ? kind : InspectionKind.Reinspection,
                    BookedAt = saved.BookedAt,
                    Work = Enum.TryParse<RequiredWork>(saved.Work, out var work) ? work : RequiredWork.None,
                    WorkDone = saved.WorkDone,
                    BreakdownStartedAt = saved.BreakdownStartedAt,
                    IncidentChecked = saved.IncidentChecked,
                    IncidentRaised = saved.IncidentRaised,
                };
                c.Findings.AddRange(saved.Findings ?? new List<string>());
                c.BreakdownTimes.AddRange(saved.BreakdownTimes ?? new List<long>());
                foreach (var h in saved.History ?? new List<InspectionRecordSnapshot>())
                {
                    c.AddHistory(new InspectionRecord(h.At, Enum.TryParse<InspectionKind>(h.Kind, out var k) ? k : InspectionKind.Yearly, h.Passed, h.FeeTaler));
                }

                Insert(c);
            }

            var now = _session.Calendar.GameSeconds;
            var conditions = _session.Maintenance.Conditions;
            for (var i = 0; i < conditions.Count; i++)
            {
                var id = conditions[i].LiftId;
                if (!_byId.ContainsKey(id))
                {
                    Insert(new LiftCertificate(id)
                    {
                        State = CertificateState.Valid,
                        BuiltAt = BuildDateOf(id) ?? now,
                        ExpiresAt = ExpiryEndingSeasonYear(now),
                    });
                }
            }

            foreach (var c in _certificates)
            {
                Apply(c);
                if (!MayRun(c.LiftId))
                {
                    _session.Maintenance.State.Find(c.LiftId)?.Lift.Stop(); // a lift without a valid certificate stays stopped
                }
            }

            StreamState = s.Random != null && s.Random.Streams.TryGetValue(StreamName, out var stream) ? (uint)stream : InspectionSeed;
        }
    }
}
