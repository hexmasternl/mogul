using Unity.Mathematics;

namespace Mogul.Simulation.Infrastructure
{
    /// <summary>The fixed numbers of roads, lots and the shuttle (game-play-parking-roads-shuttle design D1–D7).</summary>
    public static class InfrastructureTuning
    {
        /// <summary>
        /// The valley road (design D2), chosen once from the committed base map: it enters at the middle of the map's
        /// south edge, where the valley opens, and runs north over the levelled valley floor (micro relief under 1 m,
        /// so well under 5°) to the valley floor's centre, clear of the service road that starts at x = 2650 m.
        /// </summary>
        public static readonly float2[] ValleyRoad = { new float2(2048f, 0f), new float2(2048f, 130f), new float2(2048f, 260f) };

        public const float MaxRoadSteepnessDegrees = 7f;

        /// <summary>A lot is connected when its entrance is this close to a reachable road (m).</summary>
        public const float LotConnectM = 5f;

        /// <summary>A bus stop stands this close to a road (m, from the road's centre line to the stop's centre).</summary>
        public const float StopRoadM = 10f;

        public static readonly float2 StopSizeM = new float2(12f, 4f);

        /// <summary>Places and lift bases this close to a stop walk to it (m).</summary>
        public const float StopWalkM = 150f;

        /// <summary>Lift access counts beds and spaces this close to a lift base (m, straight line).</summary>
        public const float LiftAccessM = 300f;

        public const float BusSpeed = 30f / 3.6f;
        public const float BusDwellSeconds = 30f;
        public const int BusSeats = 40;
        public const int MaxBusesPerLine = 4;
        public const double ServiceStartHour = 7.5;
        public const double ServiceEndHour = 18.5;

        public const float CarRoadSpeed = 50f / 3.6f;
        public const float CarLotSpeed = 10f / 3.6f;

        /// <summary>A car leaves the map edge no earlier than this game hour.</summary>
        public const double EarliestCarHour = 6.0;

        public const float LotMinSideM = 20f;
        public const float LotMaxSideM = 100f;
        public const float LotSideStepM = 5f;
        public const float SpacesPerSquareMetre = 0.06f;
    }
}

namespace Mogul.Simulation.Infrastructure
{
    /// <summary>The catalogue ids of roads, bus stops and shuttle lines (design D9).</summary>
    public static class InfrastructureItems
    {
        public const string Road = "infrastructure.road";
        public const string BusStop = "infrastructure.bus-stop";
        public const string ShuttleLine = "infrastructure.shuttle-line";

        /// <summary>The research node that unlocks the bus stop and the shuttle line.</summary>
        public const string ShuttleResearchId = "research.infrastructure.shuttle-bus";
    }
}
