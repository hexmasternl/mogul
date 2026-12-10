using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Tow
{
    /// <summary>
    /// Why a tow lift line cannot be built, in the order the spec shows them (terrain checks, then obstacles).
    /// The enum order is the priority order.
    /// </summary>
    public enum TowLineIssueKind : byte
    {
        OutsideMap,
        NotUphill,
        TooShort,
        TooLong,
        TooSteep,
        Downhill,
        BaseGround,
        TopGround,

        /// <summary>Levelling the base station would raise or lower some ground by more than 8 m (lift-station-levelling).</summary>
        BaseTooSteepToLevel,

        /// <summary>Levelling the top station would raise or lower some ground by more than 8 m.</summary>
        TopTooSteepToLevel,

        /// <summary>
        /// A station's levelling touches something it may not: <see cref="TowLineIssue.Actual"/> holds the
        /// <c>LevellingIssue</c>, <see cref="TowLineIssue.Limit"/> the station (0 base, 1 top).
        /// </summary>
        Levelling,
        CableClearance,
        Shack,
        Rocks,
        Road,
        OtherLift,

        /// <summary>A station or the track comes within 10 m of a built slope's middle section (slope-network "Lifts built later respect slopes").</summary>
        Slope,

        /// <summary>Part of it lies outside the revealed play area (game-play-area-unlocks design §7).</summary>
        OutsidePlayArea,

        /// <summary>A station stands on a building (checked when a lift is replaced on its line; lift-replacement spec).</summary>
        Building,
    }

    /// <summary>One failed check: its kind, where it is, and the actual and allowed values where there are any.</summary>
    public readonly struct TowLineIssue
    {
        public TowLineIssue(TowLineIssueKind kind, float2 position, float distanceAlong, float actual = 0f, float limit = 0f)
        {
            Kind = kind;
            Position = position;
            DistanceAlong = distanceAlong;
            Actual = actual;
            Limit = limit;
        }

        public TowLineIssueKind Kind { get; }

        /// <summary>Map position (X, Z) to mark.</summary>
        public float2 Position { get; }

        /// <summary>Horizontal distance along the line from the base bullwheel (for ordering).</summary>
        public float DistanceAlong { get; }

        public float Actual { get; }

        public float Limit { get; }

        public override string ToString() => $"{Kind} at {DistanceAlong:0} m ({Actual:0.#} / {Limit:0.#})";
    }

    /// <summary>A support pole: where it stands, the ground under it and its height from the ground to the cable.</summary>
    public readonly struct TowPole
    {
        public TowPole(float distanceAlong, float2 position, float groundAltitude, float height)
        {
            DistanceAlong = distanceAlong;
            Position = position;
            GroundAltitude = groundAltitude;
            Height = height;
        }

        /// <summary>Horizontal distance from the base bullwheel.</summary>
        public float DistanceAlong { get; }

        /// <summary>Map position of the mast axis (on the line centre).</summary>
        public float2 Position { get; }

        public float GroundAltitude { get; }

        /// <summary>Ground to cable (the head's pivot), 4.5–10 m.</summary>
        public float Height { get; }

        public float CableAltitude => GroundAltitude + Height;
    }

    /// <summary>What the player asks for: a type and the base and top bullwheel positions on the map.</summary>
    public readonly struct TowLineRequest
    {
        public TowLineRequest(TowLiftType type, float2 basePosition, float2 topPosition)
        {
            Type = type;
            Base = basePosition;
            Top = topPosition;
        }

        public TowLiftType Type { get; }

        public float2 Base { get; }

        public float2 Top { get; }
    }

    /// <summary>
    /// The solved line (design §3): validity and every issue, the poles, the station frames, the corridor and
    /// footprints, the line figures and the trees that building it clears. Pure data, equal for equal inputs.
    /// </summary>
    public sealed class TowLinePlan
    {
        internal TowLinePlan(TowLineRequest request)
        {
            Request = request;
            Frame = new LineFrame(request.Base, request.Top);
        }

        public TowLineRequest Request { get; }

        public TowLiftType Type => Request.Type;

        public LineFrame Frame { get; }

        /// <summary>Ground altitude at the base and top bullwheel axes.</summary>
        public float BaseAltitude { get; internal set; }

        public float TopAltitude { get; internal set; }

        /// <summary>Bullwheel centres (map X, altitude, map Z).</summary>
        public float3 BaseWheel => new float3(Request.Base.x, BaseAltitude + TowLineSolver.StationCableHeight, Request.Base.y);

        public float3 TopWheel => new float3(Request.Top.x, TopAltitude + TowLineSolver.StationCableHeight, Request.Top.y);

        /// <summary>Base station heading: looks up the line (degrees clockwise from north). The top station looks the other way.</summary>
        public float YawDegrees => Frame.YawDegrees;

        public float HorizontalLength => Frame.HorizontalLength;

        /// <summary>3D distance between the bullwheel centres.</summary>
        public float Length { get; internal set; }

        public float Rise => TopAltitude - BaseAltitude;

        public float AverageGradientDeg => HorizontalLength > 0f ? math.degrees(math.atan(Rise / HorizontalLength)) : 0f;

        /// <summary>Steepest 10 m stretch of the up-track (degrees; negative if the track only goes down).</summary>
        public float SteepestGradientDeg { get; internal set; }

        public TowPole[] Poles { get; internal set; } = new TowPole[0];

        /// <summary>Lowest and highest up-cable clearance over the up-track (m).</summary>
        public float MinClearance { get; internal set; }

        public float MaxClearance { get; internal set; }

        public OrientedRect BaseFootprint { get; internal set; }

        public OrientedRect TopFootprint { get; internal set; }

        public OrientedRect Corridor { get; internal set; }

        public List<TowLineIssue> Issues { get; } = new List<TowLineIssue>();

        public bool IsValid => Issues.Count == 0;

        /// <summary>
        /// The station levellings the line needs, base first (lift-station-levelling); empty when both stations stand on
        /// ground that passes. Refused levellings are not listed (their issue is).
        /// </summary>
        public List<Mogul.Simulation.Terrain.Editing.StationLevellingPlan> Levellings { get; } = new List<Mogul.Simulation.Terrain.Editing.StationLevellingPlan>();

        /// <summary>Levellings planned for a station but refused (their issue says why); the preview draws them in the invalid style.</summary>
        public List<Mogul.Simulation.Terrain.Editing.StationLevellingPlan> RefusedLevellings { get; } = new List<Mogul.Simulation.Terrain.Editing.StationLevellingPlan>();

        /// <summary>Indices into <c>MapCover.Trees</c> that building this line removes, ascending.</summary>
        public int[] ClearedTrees { get; internal set; } = new int[0];

        /// <summary>Cable loop length estimate: both sides over every span (with sag) plus the two wheel half circles.</summary>
        public float LoopLength { get; internal set; }

        public int CarrierCount => Type.NominalSpacing > 0f ? (int)math.floor(LoopLength / Type.NominalSpacing) : 0;

        public float CarrierSpacing => CarrierCount > 0 ? LoopLength / CarrierCount : 0f;

        public float CapacityAtFullSpeed => TowLiftFigures.Capacity(Type, Type.MaxSpeed, CarrierSpacing);

        public float RideTimeAtFullSpeed => TowLiftFigures.RideTimeSeconds(Length, Type.MaxSpeed);

        /// <summary>The ground footprints and corridor this line takes, for the lift registry.</summary>
        public OrientedRect[] Occupied => new[] { BaseFootprint, Corridor, TopFootprint };

        /// <summary>Cable altitude of the up side at a horizontal distance along the line (chord plus sag per span).</summary>
        public float CableAltitudeAt(float distanceAlong)
        {
            var from = 0;
            return CableAltitudeAt(Supports(), distanceAlong, ref from);
        }

        /// <summary>
        /// Cable altitude over <paramref name="supports"/>; the search starts at span <paramref name="from"/> and leaves it
        /// at the span found, so walking up the line in order costs one step per sample.
        /// </summary>
        public static float CableAltitudeAt((float Distance, float Cable)[] supports, float distanceAlong, ref int from)
        {
            for (var i = math.min(from, supports.Length - 2); i < supports.Length - 1; i++)
            {
                var (da, ca) = supports[i];
                var (db, cb) = supports[i + 1];
                if (distanceAlong <= db || i == supports.Length - 2)
                {
                    from = i;
                    var span = db - da;
                    var t = span > 0f ? math.saturate((distanceAlong - da) / span) : 0f;
                    return ca + (cb - ca) * t - TowLineSolver.SagFraction * 4f * span * t * (1f - t);
                }
            }

            return supports.Length > 0 ? supports[0].Cable : 0f;
        }

        /// <summary>(distance along, cable altitude) for the base wheel, every pole and the top wheel.</summary>
        public (float Distance, float Cable)[] Supports()
        {
            var s = new (float, float)[Poles.Length + 2];
            s[0] = (0f, BaseWheel.y);
            for (var i = 0; i < Poles.Length; i++)
            {
                s[i + 1] = (Poles[i].DistanceAlong, Poles[i].CableAltitude);
            }

            s[s.Length - 1] = (HorizontalLength, TopWheel.y);
            return s;
        }
    }
}
