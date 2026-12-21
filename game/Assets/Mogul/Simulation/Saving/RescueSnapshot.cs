using System.Collections.Generic;

namespace Mogul.Simulation.Saving
{
    /// <summary>
    /// The ski patrol (format 46, game-play-ski-patrol-rescue design §10): patrollers, open rescues, today's statistics,
    /// the rescues not yet counted in a nightly reputation update and each medical centre's day. Null in older saves:
    /// no patrollers, rescues or patients.
    /// </summary>
    public sealed class RescueSnapshot
    {
        public List<PatrollerSnapshot> Patrollers = new List<PatrollerSnapshot>();
        public List<RescueRecordSnapshot> Rescues = new List<RescueRecordSnapshot>();
        public List<PendingRescueSnapshot> Pending = new List<PendingRescueSnapshot>();
        public List<ClinicDaySnapshot> Clinics = new List<ClinicDaySnapshot>();
        public int NextPatrollerId = 1;
        public int NextRescueId = 1;
        public long LastWageDay = -1;
        public long StatsDay = -1;
        public int RescuesToday;
        public double ResponseSecondsToday;
    }

    public sealed class PatrollerSnapshot
    {
        public int Id;
        public int StationId;
        public int Spot;

        /// <summary>The <c>PatrollerActivity</c> name.</summary>
        public string Activity = "";
        public int RescueId;
        public int PatientVisitorId = -1;
        public int DestinationId;
        public Vec3 Position;
        public float Heading;
        public Vec3 RouteStart;
        public Vec3 Target;
        public double RemainingSeconds;
    }

    public sealed class RescueRecordSnapshot
    {
        public int Id;
        public int VisitorId;
        public float PointX;
        public float PointZ;
        public int SlopeId = -1;
        public long AlarmTime;
        public int ClaimedBy;
        public bool Valley;
        public bool Warned;
        public bool Reached;
        public double ResponseSeconds;
    }

    public sealed class PendingRescueSnapshot
    {
        public double Minutes;
        public bool Valley;
    }

    public sealed class ClinicDaySnapshot
    {
        public int ClinicId;
        public int Patients;
        public long FeesTaler;
    }
}
