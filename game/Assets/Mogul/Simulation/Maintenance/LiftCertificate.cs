using System.Collections.Generic;

namespace Mogul.Simulation.Maintenance
{
    /// <summary>A lift's safety certificate state (lift-inspections spec "Lift certificate"). Only Valid lets the lift run.</summary>
    public enum CertificateState
    {
        Valid,
        Withdrawn,
        Expired,
    }

    /// <summary>Why an inspection was held (lift-inspections spec "Certificate section in the lift panel").</summary>
    public enum InspectionKind
    {
        Acceptance,
        Yearly,
        Reinspection,
        Incident,
    }

    /// <summary>The work a failed inspection requires before the re-inspection.</summary>
    public enum RequiredWork
    {
        None,
        FullService,
        Repair,
    }

    /// <summary>One inspection in a lift's history.</summary>
    public sealed class InspectionRecord
    {
        public InspectionRecord(long at, InspectionKind kind, bool passed, long feeTaler)
        {
            At = at;
            Kind = kind;
            Passed = passed;
            FeeTaler = feeTaler;
        }

        /// <summary>Calendar game seconds the inspection was held.</summary>
        public long At { get; }

        public InspectionKind Kind { get; }

        public bool Passed { get; }

        /// <summary>The fee taken, in Taler (0 for the acceptance inspection).</summary>
        public long FeeTaler { get; }
    }

    /// <summary>
    /// One lift's certificate (game-play-lift-inspections design §1), keyed by lift id in <see cref="InspectionSystem"/>:
    /// the state and expiry, the booked inspection, the last failure's findings and required work, the history of the
    /// last 5 inspections, the breakdown times of the last 90 game days and the incident state of the current breakdown.
    /// </summary>
    public sealed class LiftCertificate
    {
        /// <summary>The history keeps this many inspections, the newest last.</summary>
        public const int HistorySize = 5;

        public LiftCertificate(int liftId) => LiftId = liftId;

        public int LiftId { get; }

        public CertificateState State { get; internal set; }

        /// <summary>The first moment the certificate no longer holds (1 November 00:00), in calendar game seconds.</summary>
        public long ExpiresAt { get; internal set; }

        /// <summary>When the lift was built when no build date is recorded, in calendar game seconds.</summary>
        public long BuiltAt { get; internal set; }

        /// <summary>An inspection is booked.</summary>
        public bool HasBooking { get; internal set; }

        public InspectionKind BookedKind { get; internal set; }

        /// <summary>When the booked inspection runs (a 07:00), in calendar game seconds.</summary>
        public long BookedAt { get; internal set; }

        /// <summary>The findings of the last failed inspection; empty when the certificate is Valid.</summary>
        public List<string> Findings { get; } = new List<string>();

        /// <summary>The work the last failed inspection requires; None when nothing is required.</summary>
        public RequiredWork Work { get; internal set; }

        /// <summary>A mechanic finished the required work.</summary>
        public bool WorkDone { get; internal set; }

        /// <summary>The last inspections, the oldest first.</summary>
        public List<InspectionRecord> History { get; } = new List<InspectionRecord>();

        /// <summary>When the lift broke down within the last 90 game days, the oldest first.</summary>
        public List<long> BreakdownTimes { get; } = new List<long>();

        /// <summary>When the open breakdown started; -1 when the lift is not broken down.</summary>
        public long BreakdownStartedAt { get; internal set; } = -1;

        /// <summary>The 4-hour check of the open breakdown was made (so a major incident is raised at most once).</summary>
        public bool IncidentChecked { get; internal set; }

        /// <summary>The open breakdown became a major incident: the lift needs an inspection before it runs again.</summary>
        public bool IncidentRaised { get; internal set; }

        /// <summary>Required work is outstanding: it is not done yet.</summary>
        public bool HasOutstandingWork => Work != RequiredWork.None && !WorkDone;

        internal void AddHistory(InspectionRecord record)
        {
            History.Add(record);
            while (History.Count > HistorySize)
            {
                History.RemoveAt(0);
            }
        }
    }

    /// <summary>What an inspection would find now: the pass chance and each deduction that applies.</summary>
    public sealed class InspectionAssessment
    {
        public InspectionAssessment(double chance, bool autoFail, List<string> findings, RequiredWork work)
        {
            Chance = chance;
            AutoFail = autoFail;
            Findings = findings;
            Work = work;
        }

        /// <summary>The pass chance in percent, 0-100.</summary>
        public double Chance { get; }

        /// <summary>The lift fails without a roll: Critical, broken down or closed for safety.</summary>
        public bool AutoFail { get; }

        public List<string> Findings { get; }

        /// <summary>The work a failure would require: Repair when broken down, else Full service.</summary>
        public RequiredWork Work { get; }
    }
}
