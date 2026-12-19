using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>
    /// Direction signs at slope starts (game-art-detail-infrastructure task 6.2, design D8): one post per start zone,
    /// boards sorted by number, at most six per post, the post out of every zone, the arrow along the first leg in 8
    /// directions, and nothing left when the last slope of a start is removed.
    /// </summary>
    public sealed class SlopeSignsTests
    {
        private static HeightField Field()
        {
            const int size = 129;
            var heights = new float[size * size];
            for (var z = 0; z < size; z++)
            {
                for (var x = 0; x < size; x++)
                {
                    heights[z * size + x] = 1500f + z * 8f * 0.4f;
                }
            }

            return new HeightField(size, size, 8f, heights);
        }

        private static (GameSession Session, SlopeZone Top) Network(int slopes, float spreadDeg = 12f)
        {
            var field = Field();
            var session = GameSession.FromMap(field, new MapCover());
            var network = session.SlopeNetwork;
            var top = network.AddZone(new float2(512f, 800f), 60f);
            for (var i = 0; i < slopes; i++)
            {
                var a = math.radians(-90f + (i - (slopes - 1) * 0.5f) * spreadDeg);
                var end = top.Centre + new float2(math.cos(a), math.sin(a)) * 400f;
                var bottom = network.AddZone(end, 40f);
                network.AddSlope(new Slope(network.NextSlopeId, top.Id, bottom.Id, new[] { top.Centre, bottom.Centre }, 30f, field));
            }

            return (session, top);
        }

        [Test]
        public void OneSlope_HasOneSignWithOneBoard_OutOfEveryZone()
        {
            var (session, top) = Network(1);
            var signs = SlopeSigns.Place(session.SlopeNetwork, session.Field);
            Assert.AreEqual(1, signs.Count);
            Assert.AreEqual(1, signs[0].Boards.Count);
            Assert.AreEqual(session.SlopeNetwork.Slopes[0].Id, signs[0].Boards[0].Number, "the slope's number");
            foreach (var z in session.SlopeNetwork.Zones)
            {
                Assert.Greater(math.distance(z.Centre, signs[0].Position), z.Radius, "outside every start and end zone");
            }

            Assert.Less(math.distance(top.Centre, signs[0].Position), top.Radius + 30f, "at the start");
            Assert.AreEqual(0, signs[0].Boards[0].Arrow, "straight ahead for a slope going the way the board faces from");
        }

        [Test]
        public void ASharedStart_HasOnePost_WithBoardsSortedByNumber()
        {
            var (session, _) = Network(3, 45f);
            var signs = SlopeSigns.Place(session.SlopeNetwork, session.Field);
            Assert.AreEqual(1, signs.Count, "one sign per start zone");
            Assert.AreEqual(3, signs[0].Boards.Count);
            for (var i = 1; i < 3; i++)
            {
                Assert.Less(signs[0].Boards[i - 1].Number, signs[0].Boards[i].Number, "sorted by number");
            }

            CollectionAssert.AllItemsAreUnique(new[] { signs[0].Boards[0].Arrow, signs[0].Boards[1].Arrow, signs[0].Boards[2].Arrow },
                "slopes going different ways show different arrows");
        }

        [Test]
        public void ASeventhSlope_GetsASecondPostBesideTheFirst()
        {
            var (session, _) = Network(7, 8f);
            var signs = SlopeSigns.Place(session.SlopeNetwork, session.Field);
            Assert.AreEqual(2, signs.Count);
            Assert.AreEqual(6, signs[0].Boards.Count, "at most six per post");
            Assert.AreEqual(1, signs[1].Boards.Count);
            Assert.AreEqual(SlopeSigns.PostSpacing, math.distance(signs[0].Position, signs[1].Position), 0.01f);
        }

        [Test]
        public void AStartWithoutSlopes_HasNoSign()
        {
            var (session, _) = Network(0);
            Assert.IsEmpty(SlopeSigns.Place(session.SlopeNetwork, session.Field));
        }

        [Test]
        public void Arrows_AreQuantisedToEightDirections()
        {
            var facing = new float2(0f, 1f); // the board faces +Z: straight ahead for the viewer is −Z
            Assert.AreEqual(0, SlopeSigns.Arrow(new float2(0f, -1f), facing));
            Assert.AreEqual(4, SlopeSigns.Arrow(new float2(0f, 1f), facing));
            Assert.AreEqual(2, SlopeSigns.Arrow(new float2(-1f, 0f), facing), "the viewer's right");
            Assert.AreEqual(6, SlopeSigns.Arrow(new float2(1f, 0f), facing));
            Assert.AreEqual(1, SlopeSigns.Arrow(new float2(-0.6f, -1f), facing), "40° snaps to 45°");
        }
    }
}
