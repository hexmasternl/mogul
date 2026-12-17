using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// The game-play-slope-merging end-to-end scenario (task 4.1): two lifts' slopes merged into one bottom slope that
    /// ends at a third lift's queue. Over a day, visitors ski both merged slopes on into the bottom slope and reach the
    /// third lift; at night all three slopes are groomed as separate slopes.
    /// </summary>
    public sealed class MergedSlopeScenarioTests
    {
        private const int LeftLift = 1;
        private const int RightLift = 2;
        private const int BottomLift = 3;

        /// <summary>A second hotel by the left lift's base.</summary>
        private static readonly float2 WestHotel = new float2(250f, 200f);

        /// <summary>
        /// On the valley-and-slope map (flat below z 300, 12° above): lift 3 at x 600 from z 300 to 1300 with the bottom
        /// slope from its top down to its own queue; lifts 1 and 2 at x 300 and 900 up to z 1200, each with a slope
        /// from its top merged into the bottom slope, 300 m and 400 m along its run.
        /// </summary>
        private static GameSession Resort(out Slope bottom, out Slope left, out Slope right, out NetworkLift[] lifts)
        {
            var session = MaintenanceTestWorld.Session();
            session.Calendar.Set(At(11, 28, 10));
            var field = session.Field;
            var network = session.SlopeNetwork;
            lifts = new[]
            {
                VisitorTestWorld.Lift(LeftLift, 300f, 300f, 1200f),
                VisitorTestWorld.Lift(RightLift, 900f, 300f, 1200f),
                VisitorTestWorld.Lift(BottomLift, 600f, 300f, 1300f),
            };

            var top = network.AddZone(new float2(600f, 1308f), 60f);
            var queue = network.AddZone(new float2(600f, 290f), 60f);
            bottom = new Slope(network.NextSlopeId, top.Id, queue.Id, new[] { top.Centre, queue.Centre }, 30f, field);
            network.AddSlope(bottom);
            left = Merge(network, field, bottom, new float2(300f, 1208f), 300f);
            right = Merge(network, field, bottom, new float2(900f, 1208f), 400f);
            foreach (var s in new[] { bottom, left, right })
            {
                s.RecordBuiltOn(Day(11, 28));
            }

            return session;
        }

        private static Slope Merge(SlopeNetwork network, Mogul.Simulation.Terrain.HeightField field, Slope host, float2 from, float runDistance)
        {
            var start = network.AddZone(from, 60f);
            var junction = network.AddJunctionZone(host, runDistance);
            var slope = new Slope(network.NextSlopeId, start.Id, junction.Id, new[] { start.Centre, junction.Centre }, 30f, field);
            network.AddSlope(slope);
            return slope;
        }

        [Test]
        public void ADay_VisitorsSkiBothMergedSlopesAndReachTheThirdLift_AndANight_AllThreeAreGroomedSeparately()
        {
            var session = Resort(out var bottom, out var left, out var right, out var lifts);
            Assert.That(session.SlopeNetwork.SlopesMergedInto(bottom.Id).Select(s => s.Id), Is.EquivalentTo(new[] { left.Id, right.Id }));
            Assert.That(left.Colour, Is.GreaterThanOrEqualTo(bottom.Colour), "a merged slope skis at least as hard as its way on");

            // --- The day ---------------------------------------------------------------------------------------------
            var places = new[] { VisitorTestWorld.Hotel(1, VisitorSim.HotelAt.x, VisitorSim.HotelAt.y), VisitorTestWorld.Hotel(2, WestHotel.x, WestHotel.y), VisitorTestWorld.Lot(1, VisitorSim.LotAt.x, VisitorSim.LotAt.y) };
            var net = ResortNetworkBuilder.Build(lifts, new SlopeNetworkSource(session.SlopeNetwork), places, VisitorTestWorld.InValley);
            Assert.That(net.Edges.Count(e => e.Kind == NetworkEdgeKind.Slope && e.RefId == bottom.Id && e.StartAlong >= 0f), Is.EqualTo(2),
                "a hand-over from each junction");
            foreach (var slope in new[] { left, right })
            {
                Assert.That(net.Edges.Count(e => e.Kind == NetworkEdgeKind.Slope && e.RefId == slope.Id), Is.EqualTo(1), "slope " + slope.Id + " is in the network");
            }

            // A hotel at each end of the valley, so guests start at the left lift as well as the right one.
            var (system, world) = VisitorSim.HotelWorld(60, net);
            world.AccommodationList.Add(new VisitorHome(VisitorHomeKind.Hotel, 2, WestHotel, 60, 75.0, "Hotel 2"));
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            var day = VisitorSim.DayOf(2027, 1, 12);
            for (var i = 0; i < 8; i++)
            {
                system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[i % 2], 4, 7, VisitorSystem.At(day, 7.0));
            }

            foreach (var v in system.Registry.All)
            {
                v.Skill = VisitorSkill.Advanced;
            }

            var cameFrom = new Dictionary<int, int>(); // visitor → the merged slope they last skied
            var reachedFrom = new HashSet<int>(); // merged slopes whose skiers reached the third lift
            var skied = new HashSet<int>();
            var ridden = new HashSet<int>();
            VisitorSim.Run(system, world, VisitorSystem.At(day, 8.0), VisitorSystem.At(day, 15.0), 1, _ =>
            {
                foreach (var v in system.Registry.All)
                {
                    Assert.That(v.State, Is.Not.EqualTo(VisitorState.Stuck), "nobody gets stuck");
                    var edge = v.State == VisitorState.Skiing ? net.Edge(v.Edge) : null;
                    if (edge != null && edge.Kind == NetworkEdgeKind.Slope && (edge.RefId == left.Id || edge.RefId == right.Id))
                    {
                        cameFrom[v.Id] = edge.RefId;
                        skied.Add(edge.RefId);
                    }

                    if (v.State == VisitorState.Riding)
                    {
                        ridden.Add(v.LiftId);
                    }

                    if (v.State == VisitorState.Riding && cameFrom.TryGetValue(v.Id, out var from)) // the lift is known once riding
                    {
                        if (v.LiftId == BottomLift)
                        {
                            reachedFrom.Add(from);
                        }

                        cameFrom.Remove(v.Id);
                    }
                }
            });

            Assert.That(skied, Is.EquivalentTo(new[] { left.Id, right.Id }), "visitors skied both merged slopes; lifts ridden: " + string.Join(", ", ridden));
            Assert.That(reachedFrom, Is.EquivalentTo(new[] { left.Id, right.Id }), "and from each one skied on to the third lift");

            // --- The night -------------------------------------------------------------------------------------------
            var garage = MaintenanceTestWorld.Garage(session, new float2(1200f, 150f));
            for (var i = 0; i < 2; i++)
            {
                new HireMechanicCommand(garage.Id).Execute(session);
            }

            session.Calendar.Set(At(12, 3, 18));
            var candidates = session.Grooming.Candidates();
            Assert.That(candidates.Select(c => c.SlopeId), Is.EquivalentTo(new[] { bottom.Id, left.Id, right.Id }), "three separate candidates");
            Grooming.GroomerDriverTests.Step(session, At(12, 4, 8));

            var legs = session.Grooming.CurrentRun?.Routes.SelectMany(r => r.Legs).Select(l => l.SlopeId).ToList() ?? new List<int>();
            foreach (var s in new[] { bottom, left, right })
            {
                Assert.That(session.Grooming.Of(s.Id).EverGroomed, Is.True, "slope " + s.Id + " is groomed");
                Assert.That(legs.Count(id => id == s.Id), Is.LessThanOrEqualTo(1), "slope " + s.Id + " is groomed once, on its own");
            }
        }
    }
}
