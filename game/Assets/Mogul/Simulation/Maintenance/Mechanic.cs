using Unity.Mathematics;

namespace Mogul.Simulation.Maintenance
{
    /// <summary>What a mechanic is doing (design §3).</summary>
    public enum MechanicActivity
    {
        /// <summary>At the garage, waiting for work.</summary>
        Idle,

        /// <summary>On the snowmobile, riding to a lift's top station.</summary>
        Riding,

        /// <summary>Getting off the snowmobile at the station (10 game s).</summary>
        SteppingOff,

        /// <summary>Servicing or repairing the claimed lift.</summary>
        Working,

        /// <summary>Getting back on the snowmobile (10 game s).</summary>
        SteppingOn,

        /// <summary>Riding back to the garage.</summary>
        Returning,

        /// <summary>
        /// Driving a groomer tonight (game-play-mechanic-pool design §2), including the snowmobile ride to and from
        /// another garage; takes no lift jobs and is idle at home again by 08:00.
        /// </summary>
        DrivingGroomer,
    }

    /// <summary>The kind of job a mechanic has claimed.</summary>
    public enum MechanicJob
    {
        None,
        Service,
        Repair,
    }

    /// <summary>
    /// A mechanic (design §3), based at a maintenance garage with one snowmobile (a <c>BuiltVehicle</c> of that
    /// garage). Positions are map metres (x, altitude, z); <see cref="Heading"/> is degrees clockwise from +Z.
    /// </summary>
    public sealed class Mechanic
    {
        public Mechanic(int id, int garageId, int snowmobileVehicleId, float3 home, float homeHeading)
        {
            Id = id;
            GarageId = garageId;
            SnowmobileVehicleId = snowmobileVehicleId;
            Home = home;
            HomeHeading = homeHeading;
            Position = home;
            Heading = homeHeading;
            Target = home;
            RouteStart = home;
        }

        public int Id { get; }

        public int GarageId { get; }

        /// <summary>Id of the mechanic's snowmobile among the garage's vehicles.</summary>
        public int SnowmobileVehicleId { get; }

        /// <summary>Where the snowmobile parks at the garage.</summary>
        [Mogul.Simulation.Saving.NotSaved("Rebuilt from the garage and the snowmobile's parking spot.")]
        public float3 Home { get; internal set; }

        [Mogul.Simulation.Saving.NotSaved("Rebuilt from the garage and the snowmobile's parking spot.")]
        public float HomeHeading { get; internal set; }

        public MechanicActivity Activity { get; internal set; } = MechanicActivity.Idle;

        /// <summary>The lift whose job this mechanic has claimed; 0 for none.</summary>
        public int ClaimedLiftId { get; internal set; }

        public MechanicJob Job { get; internal set; }

        /// <summary>Where the mechanic (or, while riding, the snowmobile) is now.</summary>
        public float3 Position { get; internal set; }

        /// <summary>Heading, degrees clockwise from +Z (north).</summary>
        public float Heading { get; internal set; }

        /// <summary>Where the current ride started (the route is rebuilt from it and <see cref="Target"/>).</summary>
        public float3 RouteStart { get; internal set; }

        /// <summary>The end of the current or last ride: a top station's standing point, or home.</summary>
        public float3 Target { get; internal set; }

        /// <summary>Game seconds left in the current activity (riding: left of the ride; idle: 0).</summary>
        public double RemainingSeconds { get; internal set; }

        /// <summary>The terrain-projected route of the current ride.</summary>
        [Mogul.Simulation.Saving.NotSaved("Rebuilt from RouteStart and Target over the height field.")]
        internal TerrainRoute Route { get; set; }

        /// <summary>On the snowmobile: riding out or back.</summary>
        public bool IsRiding => Activity == MechanicActivity.Riding || Activity == MechanicActivity.Returning;

        /// <summary>At a top station (off the snowmobile or getting on or off).</summary>
        public bool IsAtStation =>
            Activity == MechanicActivity.SteppingOff || Activity == MechanicActivity.Working || Activity == MechanicActivity.SteppingOn;
    }
}
