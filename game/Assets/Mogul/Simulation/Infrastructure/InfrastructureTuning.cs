using Unity.Mathematics;

namespace Mogul.Simulation.Infrastructure
{
    /// <summary>The fixed numbers of roads, lots and the shuttle (game-play-parking-roads-shuttle design D1–D7).</summary>
    public static class InfrastructureTuning
    {
        /// <summary>
        /// The main road (game-play-main-road-cars design D1), picked once from the committed base map: it enters at the
        /// west map edge on the side ridge's terrace, bends left onto a ramp that runs north down the ridge towards the
        /// mountain (at most 6°, the steepest ground on the route), turns right along the foot of the mountain at
        /// z = 465 m (valley floor, clear of the apron), turns right again at x = 2,560 m (clear of the service road that
        /// starts at (2640, 552)) and runs south to the south map edge. Turns have a radius of at least 60 m and are
        /// sampled about every 6 to 10 m. <c>MainRoadMapTests</c> checks every constraint against the committed map.
        /// </summary>
        public static readonly float2[] MainRoad =
        {
            new float2(0.0f, 30.2f),
            new float2(100.0f, 30.2f),
            new float2(110.0f, 30.2f),
            new float2(116.0f, 30.5f),
            new float2(122.0f, 31.3f),
            new float2(128.0f, 32.7f),
            new float2(134.0f, 34.6f),
            new float2(140.0f, 37.2f),
            new float2(146.0f, 40.4f),
            new float2(152.0f, 44.4f),
            new float2(156.0f, 47.7f),
            new float2(160.0f, 51.4f),
            new float2(164.0f, 55.9f),
            new float2(168.0f, 61.2f),
            new float2(172.0f, 67.7f),
            new float2(176.0f, 75.8f),
            new float2(180.0f, 85.1f),
            new float2(182.0f, 90.2f),
            new float2(186.0f, 101.3f),
            new float2(190.0f, 113.5f),
            new float2(194.0f, 126.8f),
            new float2(198.0f, 140.8f),
            new float2(202.0f, 155.4f),
            new float2(206.0f, 170.7f),
            new float2(210.0f, 186.3f),
            new float2(214.0f, 202.1f),
            new float2(226.0f, 250.5f),
            new float2(230.0f, 266.5f),
            new float2(234.0f, 282.3f),
            new float2(238.0f, 297.9f),
            new float2(242.0f, 313.1f),
            new float2(246.0f, 328.0f),
            new float2(250.0f, 342.6f),
            new float2(254.0f, 356.5f),
            new float2(258.0f, 369.7f),
            new float2(262.0f, 382.2f),
            new float2(266.0f, 394.0f),
            new float2(270.0f, 404.9f),
            new float2(274.0f, 414.7f),
            new float2(278.0f, 423.3f),
            new float2(282.0f, 430.9f),
            new float2(286.0f, 436.8f),
            new float2(290.0f, 441.6f),
            new float2(294.0f, 445.7f),
            new float2(298.0f, 449.2f),
            new float2(302.0f, 452.2f),
            new float2(308.0f, 455.9f),
            new float2(314.0f, 458.9f),
            new float2(320.0f, 461.2f),
            new float2(326.0f, 463.0f),
            new float2(332.0f, 464.2f),
            new float2(338.0f, 464.8f),
            new float2(344.0f, 465.0f),
            new float2(2480.0f, 465.0f),
            new float2(2487.0f, 464.7f),
            new float2(2493.9f, 463.8f),
            new float2(2500.7f, 462.3f),
            new float2(2507.4f, 460.2f),
            new float2(2513.8f, 457.5f),
            new float2(2520.0f, 454.3f),
            new float2(2525.9f, 450.5f),
            new float2(2531.4f, 446.3f),
            new float2(2536.6f, 441.6f),
            new float2(2541.3f, 436.4f),
            new float2(2545.5f, 430.9f),
            new float2(2549.3f, 425.0f),
            new float2(2552.5f, 418.8f),
            new float2(2555.2f, 412.4f),
            new float2(2557.3f, 405.7f),
            new float2(2558.8f, 398.9f),
            new float2(2559.7f, 392.0f),
            new float2(2560.0f, 385.0f),
            new float2(2560.0f, 0.0f)
        };

        /// <summary>
        /// The valley road stub of game-play-parking-roads-shuttle: older saves keep it as a connector when something was
        /// joined to it (design D3).
        /// </summary>
        public static readonly float2[] LegacyValleyRoad = { new float2(2048f, 0f), new float2(2048f, 130f), new float2(2048f, 260f) };

        /// <summary>The steepest the main road gets along its length (the ramp down the west side ridge).</summary>
        public const float MainRoadMaxDegrees = 6f;

        public const float MaxRoadSteepnessDegrees = 7f;

        /// <summary>A lot is connected when the end of its entry road is this close to a reachable road (m).</summary>
        public const float LotConnectM = 5f;

        /// <summary>A lot's entry road runs this far out of the middle of its front edge (game-play-parking-lot-upgrade D2).</summary>
        public const float LotEntryRoadM = 8f;

        /// <summary>The ramp from the ground up to a lot's raised surface: the inner part of the entry road (D3).</summary>
        public const float LotRampM = 4f;

        /// <summary>A lot's surface lies at least this far above the ground under it (D3).</summary>
        public const float LotRaiseM = 0.5f;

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

        /// <summary>
        /// The car speed on roads as seen on screen by day at Play (m per real second; 80 km/h). The tunable value
        /// (game-play-car-road-speed D1, motion-time "Cars drive at real road speed at Play").
        /// </summary>
        public const float CarRoadSpeedReal = 80f / 3.6f;

        /// <summary>The car speed inside parking lots as seen on screen by day at Play (m per real second; 10 km/h).</summary>
        public const float CarLotSpeedReal = 10f / 3.6f;

        /// <summary>
        /// The car speed on roads in m per game (calendar) second: the real-world speed divided by the daytime clock rate,
        /// so a car still drives at 80 km/h on screen at Play while cars advance by calendar time.
        /// </summary>
        public const float CarRoadSpeed = CarRoadSpeedReal / Mogul.Simulation.Time.GameClockSettings.DayRate;

        /// <summary>The car speed inside parking lots in m per game (calendar) second.</summary>
        public const float CarLotSpeed = CarLotSpeedReal / Mogul.Simulation.Time.GameClockSettings.DayRate;

        /// <summary>The game-time speed for a real-world speed at a daytime clock rate (m per game second).</summary>
        public static float GameTimeSpeed(float realSpeed, int dayRate) => realSpeed / dayRate;

        /// <summary>The colours of the car palette (design-system tokens.json, group "car"; game-play-main-road-cars D5).</summary>
        public const int CarPaletteSize = 8;

        /// <summary>A car leaves the map edge no earlier than this game hour.</summary>
        public const double EarliestCarHour = 6.0;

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
