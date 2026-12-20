using System.Collections.Generic;
using Mogul.Simulation.Maintenance;
using Unity.Mathematics;

namespace Mogul.Simulation.Rescue
{
    /// <summary>What a patroller is doing (game-play-ski-patrol-rescue design §1).</summary>
    public enum PatrollerActivity
    {
        Idle,
        RidingToVictim,
        SteppingOff,
        Treating,
        SteppingOn,
        RidingDown,
        HandingOver,
        Returning,
    }

    /// <summary>A hired ski patroller with their snowmobile with rescue sled, based at a rescue station.</summary>
    public sealed class Patroller
    {
        public Patroller(int id, int stationId, int spot, float3 home, float homeHeading)
        {
            Id = id;
            StationId = stationId;
            Spot = spot;
            Home = home;
            HomeHeading = homeHeading;
            Position = home;
            Heading = homeHeading;
            RouteStart = home;
            Target = home;
        }

        public int Id { get; }

        public int StationId { get; }

        /// <summary>The station's parking spot (catalogue index) the patroller's sled stands in.</summary>
        public int Spot { get; }

        /// <summary>Where the sled stands when parked (floor altitude).</summary>
        public float3 Home { get; internal set; }

        public float HomeHeading { get; internal set; }

        public PatrollerActivity Activity { get; internal set; } = PatrollerActivity.Idle;

        /// <summary>The claimed rescue; 0: none.</summary>
        public int RescueId { get; internal set; }

        /// <summary>The visitor on the sled; −1: none.</summary>
        public int PatientVisitorId { get; internal set; } = -1;

        /// <summary>The medical centre the patient goes to; 0: the patroller's own station (valley ambulance).</summary>
        public int DestinationId { get; internal set; }

        public float3 Position { get; internal set; }

        /// <summary>Degrees clockwise from +Z.</summary>
        public float Heading { get; internal set; }

        public float3 RouteStart { get; internal set; }

        public float3 Target { get; internal set; }

        /// <summary>Game seconds left in the current activity.</summary>
        public double RemainingSeconds { get; internal set; }

        [Mogul.Simulation.Saving.NotSaved("Rebuilt from RouteStart and Target.")]
        internal TerrainRoute Route;

        public bool IsRiding => Activity == PatrollerActivity.RidingToVictim || Activity == PatrollerActivity.RidingDown || Activity == PatrollerActivity.Returning;

        /// <summary>Free for a new rescue: idle at the station or riding back to it.</summary>
        public bool IsFree => Activity == PatrollerActivity.Idle || Activity == PatrollerActivity.Returning;
    }

    /// <summary>One alarm: an injured visitor waiting for, or in the hands of, the ski patrol (design §1, §5).</summary>
    public sealed class Rescue
    {
        public int Id;

        public int VisitorId;

        /// <summary>Where the injured visitor lies (map position).</summary>
        public float2 Point;

        public int SlopeId = -1;

        /// <summary>The calendar game second of the alarm.</summary>
        public long AlarmTime;

        /// <summary>The patroller on it; 0: waiting.</summary>
        public int ClaimedBy;

        /// <summary>Taken by the valley rescue (no patroller was employed at the alarm).</summary>
        public bool Valley;

        /// <summary>The "still waiting" warning was raised.</summary>
        public bool Warned;

        /// <summary>Someone reached the visitor; <see cref="ResponseSeconds"/> is set.</summary>
        public bool Reached;

        public double ResponseSeconds;
    }

    /// <summary>One rescue's response for tonight's reputation update.</summary>
    public struct PendingRescue
    {
        public PendingRescue(double minutes, bool valley)
        {
            Minutes = minutes;
            Valley = valley;
        }

        public double Minutes;

        public bool Valley;
    }

    /// <summary>A medical centre's day (medical-treatment "Medical centre statistics").</summary>
    public sealed class ClinicDay
    {
        public int ClinicId;

        public int Patients;

        public long FeesTaler;
    }

    /// <summary>The saved ski patrol state (design §1): patrollers, open rescues, today's statistics and pending penalties.</summary>
    public sealed class RescueState
    {
        public readonly List<Patroller> Patrollers = new List<Patroller>();

        public readonly List<Rescue> Rescues = new List<Rescue>();

        public readonly List<PendingRescue> Pending = new List<PendingRescue>();

        public readonly List<ClinicDay> Clinics = new List<ClinicDay>();

        public int NextPatrollerId = 1;

        public int NextRescueId = 1;

        /// <summary>The day index wages were last paid for; −1 before the first step.</summary>
        public long LastWageDay = -1;

        /// <summary>The day index today's statistics belong to; −1: none yet.</summary>
        public long StatsDay = -1;

        public int RescuesToday;

        public double ResponseSecondsToday;

        public Patroller FindPatroller(int id) => Patrollers.Find(p => p.Id == id);

        public Rescue FindRescue(int id) => Rescues.Find(r => r.Id == id);

        public ClinicDay ClinicDayOf(int clinicId)
        {
            var day = Clinics.Find(c => c.ClinicId == clinicId);
            if (day == null)
            {
                day = new ClinicDay { ClinicId = clinicId };
                Clinics.Add(day);
            }

            return day;
        }

        public void Clear()
        {
            Patrollers.Clear();
            Rescues.Clear();
            Pending.Clear();
            Clinics.Clear();
            NextPatrollerId = 1;
            NextRescueId = 1;
            LastWageDay = -1;
            StatsDay = -1;
            RescuesToday = 0;
            ResponseSecondsToday = 0;
        }
    }

    /// <summary>The nightly reputation loss of slow rescues (ski-patrol "Slow rescues lower reputation").</summary>
    public static class RescuePenalty
    {
        public const double SlowFromMinutes = 20.0;
        public const double VerySlowAfterMinutes = 40.0;
        public const double Slow = 0.5;
        public const double VerySlow = 1.5;
        public const double ValleyRescue = 2.0;
        public const double MaxPerNight = 5.0;

        public static double For(IEnumerable<PendingRescue> rescues)
        {
            var sum = 0.0;
            foreach (var r in rescues)
            {
                sum += r.Valley ? ValleyRescue : r.Minutes > VerySlowAfterMinutes ? VerySlow : r.Minutes >= SlowFromMinutes ? Slow : 0.0;
            }

            return System.Math.Min(MaxPerNight, sum);
        }
    }
}
