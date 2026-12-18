using Mogul.Simulation.Infrastructure;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>The road graph (game-play-parking-roads-shuttle 1.1).</summary>
    public sealed class RoadNetworkTests
    {
        private static RoadNetwork Valley()
        {
            var net = new RoadNetwork();
            net.Add(new[] { new float2(0f, 0f), new float2(0f, 200f) }, true);
            return net;
        }

        [Test]
        public void ARoadStartingOnAnEdge_SplitsIt()
        {
            var net = Valley();
            Assert.AreEqual(1, net.Edges.Count);
            net.Add(new[] { new float2(0.5f, 100f), new float2(80f, 100f) });
            Assert.AreEqual(3, net.Edges.Count, "the valley road is split at the junction");
            Assert.AreEqual(4, net.Nodes.Count);
            Assert.IsTrue(net.IsReachable(new float2(80f, 100f), 1f));
        }

        [Test]
        public void CrossingRoads_JoinAtANewNode()
        {
            var net = Valley();
            net.Add(new[] { new float2(0f, 50f), new float2(100f, 50f) });
            net.Add(new[] { new float2(50f, 0f), new float2(50f, 100f) });
            Assert.AreEqual(6, net.Edges.Count, "valley 2, first road 2, crossing road 2");
            var route = net.Route(new float2(0f, 0f), new float2(50f, 100f));
            Assert.IsNotNull(route, "the crossing road is reached through the crossing");
            Assert.AreEqual(50f + 50f + 50f, RoadNetwork.LengthOf(route), 0.01f);
            Assert.IsTrue(net.IsReachable(new float2(50f, 100f), 1f));
        }

        [Test]
        public void Route_IsTheShortest()
        {
            var net = Valley();
            net.Add(new[] { new float2(0f, 0f), new float2(100f, 0f), new float2(100f, 200f), new float2(0f, 200f) });
            var route = net.Route(new float2(100f, 1f), new float2(0f, 199f));
            Assert.AreEqual(300f, RoadNetwork.LengthOf(route), 0.5f, "round the loop, not further");
            Assert.AreEqual(new float2(0f, 199f).y, route[route.Count - 1].y, 0.01f);
        }

        [Test]
        public void TheMainRoad_HasTwoMapEdgeEnds()
        {
            var net = new RoadNetwork();
            net.SetFixed(new[] { new float2(0f, 100f), new float2(300f, 100f), new float2(300f, 0f) });
            Assert.AreEqual(2, net.MapEdgeNodes.Count);
            Assert.AreEqual(new float2(0f, 100f), net.MapEdgePointOf(0), "the west end");
            Assert.AreEqual(new float2(300f, 0f), net.MapEdgePointOf(1), "the south end");
            Assert.AreEqual(net.MapEdgePointOf(0), net.MapEdgePoint);
        }

        [Test]
        public void AJoinedRoad_IsReachableFromBothEnds()
        {
            var net = new RoadNetwork();
            net.SetFixed(new[] { new float2(0f, 100f), new float2(300f, 100f), new float2(300f, 0f) });
            net.Add(new[] { new float2(150f, 100f), new float2(150f, 250f) });
            foreach (var end in net.MapEdgeNodes)
            {
                Assert.IsNotNull(net.Route(net.Nodes[end].Position, new float2(150f, 250f)), "a route from each end");
            }

            Assert.IsTrue(net.IsReachable(new float2(150f, 250f), 1f));
        }

        [Test]
        public void TheLegacyStub_IsNotTheMainRoad()
        {
            var net = new RoadNetwork();
            net.SetFixed(new[] { new float2(0f, 100f), new float2(300f, 100f) });
            net.Restore(RoadNetwork.LegacyStubId, new[] { new float2(150f, 0f), new float2(150f, 100f) }, true);
            Assert.AreEqual(RoadNetwork.MainRoadId, net.MainRoad.Id);
            Assert.AreEqual(new float2(0f, 100f), net.MapEdgePoint);
            Assert.IsTrue(net.IsReachable(new float2(150f, 0f), 1f), "the stub joins the main road");
        }

        [Test]
        public void ARoadNotJoined_IsNotReachable()
        {
            var net = Valley();
            net.Add(new[] { new float2(50f, 0f), new float2(50f, 100f) });
            Assert.IsFalse(net.IsReachable(new float2(50f, 50f), 5f));
            Assert.IsNull(net.Route(new float2(0f, 10f), new float2(50f, 50f)));
            Assert.AreEqual(0, net.MapEdgeNode >= 0 ? 0 : -1, "the map edge is the fixed road's first point");
            Assert.AreEqual(float2.zero, net.MapEdgePoint);
        }
    }
}
