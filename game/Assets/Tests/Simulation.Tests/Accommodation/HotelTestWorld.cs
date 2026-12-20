using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>A flat 600 m map for hotel builds (game-play-hotel-build-tool): no regions (all valley), optional trees.</summary>
    internal static class HotelTestWorld
    {
        public const float Floor = 1500f;
        public const string HotelsResearch = "research.hospitality.hotels";
        public const string LuxuryHotelsResearch = "research.hospitality.luxury-hotels";
        public static readonly float2 At = new float2(300f, 300f);

        /// <summary>A session on flat ground with the trees at <paramref name="trees"/>; both hotel research items invented when asked.</summary>
        public static GameSession Session(bool invented = true, long balance = 1_000_000_000L, params float2[] trees)
        {
            var field = ApartmentPlacementTests.Field((x, z) => Floor, 301, 2f);
            var cover = new MapCover();
            foreach (var p in trees ?? new float2[0])
            {
                cover.Trees.Add(new TreePlacement { Position = p, Scale = 1f });
            }

            var session = GameSession.FromMap(field, cover);
            if (invented)
            {
                session.Research.Invent(HotelsResearch);
                session.Research.Invent(LuxuryHotelsResearch);
            }

            session.BalanceTaler = balance;
            return session;
        }

        public static HotelLayout Layout(HotelSize size, HotelVariant variant, HotelShape shape, int left = 0, int right = 0) =>
            new HotelLayout(HotelCatalogue.Get(size, variant), shape, left, right);
    }
}
