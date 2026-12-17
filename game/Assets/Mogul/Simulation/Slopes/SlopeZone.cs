using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Slopes
{
    /// <summary>
    /// A round area where slopes start or end (slope-network spec, docs/slopes.md §4): a node of the slope network.
    /// Several slopes may share one zone. The lifts it connects to are derived from the built lifts (design §4) and
    /// never saved.
    /// </summary>
    public sealed class SlopeZone
    {
        private readonly List<int> _exitLifts = new List<int>();
        private readonly List<int> _entranceLifts = new List<int>();

        public SlopeZone(int id, float2 centre, float diameter, int hostSlopeId = 0, float hostDistance = 0f)
        {
            Id = id;
            Centre = centre;
            Diameter = diameter;
            HostSlopeId = hostSlopeId;
            HostDistance = hostSlopeId != 0 ? math.max(0f, hostDistance) : 0f;
        }

        public int Id { get; }

        /// <summary>
        /// The built slope this zone lies on when it is a junction zone (slope-junctions "Junction zones lie on a host
        /// slope"); 0 for an ordinary zone. Cleared when the host is demolished.
        /// </summary>
        public int HostSlopeId { get; private set; }

        /// <summary>Metres along the host's run, from its official start point, where the junction lies (0 without a host).</summary>
        public float HostDistance { get; private set; }

        /// <summary>Whether the zone is a junction zone on a host slope.</summary>
        public bool IsJunction => HostSlopeId != 0;

        /// <summary>Turns the zone back into an ordinary zone (its host was demolished; game-play-slope-merging design D7).</summary>
        internal void ClearHost()
        {
            HostSlopeId = 0;
            HostDistance = 0f;
        }

        /// <summary>Map position (X, Z) of the zone's centre.</summary>
        public float2 Centre { get; }

        /// <summary>Diameter in metres (40–160 m, <see cref="SlopeLimits"/>).</summary>
        public float Diameter { get; }

        public float Radius => Diameter * 0.5f;

        /// <summary>Lifts whose top-station exit lies in the zone: riders arrive here.</summary>
        public IReadOnlyList<int> ExitLifts => _exitLifts;

        /// <summary>Lifts whose base-station entrance (queue) lies in the zone: skiers can board here.</summary>
        public IReadOnlyList<int> EntranceLifts => _entranceLifts;

        public bool Contains(float2 point) => math.distancesq(point, Centre) <= Radius * Radius;

        internal void SetConnections(IEnumerable<int> exits, IEnumerable<int> entrances)
        {
            _exitLifts.Clear();
            _exitLifts.AddRange(exits);
            _entranceLifts.Clear();
            _entranceLifts.AddRange(entrances);
        }
    }

    /// <summary>The sizes and limits of slopes and zones (design §2, slope-creator spec).</summary>
    public static class SlopeLimits
    {
        /// <summary>A junction zone's diameter: the host's width rounded up to 10 m, 40–160 m (game-play-slope-merging design D2).</summary>
        public static float JunctionDiameter(float hostWidth) => math.clamp(math.ceil(hostWidth / ZoneStep - 1e-4f) * ZoneStep, ZoneMin, ZoneMax);

        public const float ZoneMin = 40f;
        public const float ZoneMax = 160f;
        public const float ZoneStep = 10f;
        public const float ZoneDefault = 60f;

        public const float WidthMin = 15f;
        public const float WidthMax = 80f;
        public const float WidthStep = 5f;
        public const float WidthDefault = 30f;

        /// <summary>Sampling distance along the centre line for heights (m).</summary>
        public const float SampleStep = 1f;

        /// <summary>Segment length (m).</summary>
        public const float SegmentLength = 10f;

        /// <summary>Steepness is measured along the line over this window, centred on the segment (m).</summary>
        public const float SteepnessWindow = 30f;

        /// <summary>A 30 m window rising more than this counts as uphill (m), a tolerance against height noise.</summary>
        public const float UphillTolerance = 0.5f;

        /// <summary>Upper bounds of green, blue and red (degrees); black runs to <see cref="MaxSteepness"/>.</summary>
        public const float GreenMax = 12f;
        public const float BlueMax = 20f;
        public const float RedMax = 28f;
        public const float MaxSteepness = 38f;

        /// <summary>A stretch flatter than <see cref="FlatDegrees"/> over at least <see cref="FlatLength"/> gets a warning.</summary>
        public const float FlatDegrees = 3f;
        public const float FlatLength = 100f;

        /// <summary>
        /// Length of each end section after the official start and before the official end (m); a run shorter than
        /// four times this gets a quarter of its length each (game-play-piste-lift-connections design §1).
        /// </summary>
        public const float EndSectionLength = 50f;

        /// <summary>Clearance the middle section keeps from tow lift tracks and stations (m; a tuning value).</summary>
        public const float TowClearance = 10f;

        /// <summary>Clearance the middle section keeps from aerial lift stations and towers (m; a tuning value).</summary>
        public const float AerialClearance = 5f;

        /// <summary>The next zone size by <paramref name="steps"/> (negative: smaller), clamped.</summary>
        public static float StepZone(float diameter, int steps) =>
            math.clamp(math.round(diameter / ZoneStep + steps) * ZoneStep, ZoneMin, ZoneMax);

        /// <summary>The next width by <paramref name="steps"/> (negative: narrower), clamped.</summary>
        public static float StepWidth(float width, int steps) =>
            math.clamp(math.round(width / WidthStep + steps) * WidthStep, WidthMin, WidthMax);
    }
}
