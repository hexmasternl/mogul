using System.Linq;
using Mogul.Simulation.Grooming;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>groomer-visuals "Groomers drive their night run" (task 5.2): replay positions at given times.</summary>
    public sealed class GroomerReplayTests
    {
        [Test]
        public void Groomer_LeavesAt1900_DrivesItsSlope_AndIsParkedBy0800()
        {
            var session = NightRunStepTests.Resort(2, out var slopes);
            session.Grooming.Step(At(12, 3, 18, 59), At(12, 3, 19));
            var run = session.Grooming.CurrentRun;
            var route = run.Routes.First(r => r.Legs.Count > 0);
            var leg = route.Legs[0];
            var net = session.SlopeNetwork;

            Assert.That(leg.DepartSeconds, Is.EqualTo(At(12, 3, 19)).Within(1e-6), "leaves at 19:00, still at normal speed");
            Assert.That(GroomerReplay.PoseAt(route, At(12, 3, 18, 30), net, out var p0, out _), Is.False, "parked before the run");
            Assert.That(p0, Is.EqualTo(route.Groomer.Home));

            var mid = (leg.DepartSeconds + leg.ArriveSeconds) * 0.5;
            Assert.That(GroomerReplay.PoseAt(route, mid, net, out var driving, out var heading), Is.True);
            Assert.That(math.distance(driving, (leg.From + leg.Start) * 0.5f), Is.LessThan(0.5f), "halfway on the straight drive");
            var dir = math.normalize(leg.Start - leg.From);
            Assert.That(math.abs(math.degrees(math.atan2(dir.x, dir.y)) - heading), Is.LessThan(1f), "faces its travel");

            var slope = net.FindSlope(leg.SlopeId);
            var halfway = (leg.ArriveSeconds + leg.GroomEndSeconds) * 0.5;
            Assert.That(math.distance(GroomerReplay.PositionAt(route, halfway, net), slope.Profile.PointAt(slope.Length * 0.5f)), Is.LessThan(0.5f),
                "on the slope's centre line");
            Assert.That(GroomerReplay.PoseAt(route, (leg.ArriveSeconds + 1.0), net, out var _, out var _), Is.True);

            Assert.That(route.HomeAtSeconds, Is.LessThanOrEqualTo(At(12, 4, 8)));
            Assert.That(GroomerReplay.PoseAt(route, At(12, 4, 8), net, out var home, out _), Is.False, "parked at 08:00");
            Assert.That(home, Is.EqualTo(route.Groomer.Home));
        }

        [Test]
        public void SharedSlope_EachGroomerDrivesItsOwnLane()
        {
            // game-play-grooming-order task 4.3: a 60 m wide slope shared by 2 groomers.
            var session = NightRunStepTests.Resort(1, out var slopes);
            var slope = slopes[0];
            var net = session.SlopeNetwork;
            var centre = slope.Profile.PointAt(slope.Length * 0.5f);
            var run = SharedSlopeTests.SharedRun(slope.Id, slope.Profile.PointAt(0f), slope.Profile.PointAt(slope.Length));
            var a = run.Routes[0].Legs[0];
            var b = run.Routes[1].Legs[0];

            var pa = GroomerReplay.PositionAt(run.Routes[0], (a.ArriveSeconds + a.GroomEndSeconds) * 0.5, net);
            var pb = GroomerReplay.PositionAt(run.Routes[1], (b.ArriveSeconds + b.GroomEndSeconds) * 0.5, net);

            Assert.That(math.distance(pa, centre), Is.EqualTo(15f).Within(0.5f), "lane 0 is 15 m off the centre line");
            Assert.That(math.distance(pb, centre), Is.EqualTo(15f).Within(0.5f), "lane 1 is 15 m off the centre line");
            Assert.That(math.distance(pa, pb), Is.EqualTo(30f).Within(0.5f), "on either side, side by side");
            Assert.That(math.distance(GroomerReplay.PositionAt(run.Routes[0], a.ArriveSeconds - 0.001, net), GroomerReplay.AlongLane(a, 0f, net)),
                Is.LessThan(0.5f), "the drive ends at the lane's start");

            var aloneLeg = new GroomingLeg(slope.Id, 0, float2.zero, 0, 1, float2.zero, float2.zero);
            Assert.That(math.distance(GroomerReplay.AlongLane(aloneLeg, 0.5f, net), centre), Is.LessThan(0.01f), "alone: on the centre line");
        }

        [Test]
        public void IdleGroomer_StaysParkedAllNight()
        {
            var session = NightRunStepTests.Resort(1, out _);
            session.Grooming.Step(At(12, 3, 18, 59), At(12, 3, 19));
            var idle = session.Grooming.CurrentRun.Routes.Single(r => r.Legs.Count == 0);
            for (var h = 19; h < 32; h++)
            {
                Assert.That(GroomerReplay.PoseAt(idle, At(12, 3, 0) + h * 3600L, session.SlopeNetwork, out _, out _), Is.False);
            }
        }

        [Test]
        public void TheRun_DoesNotTouchVisitorsOrClosesSlopes()
        {
            // groomer-visuals "Groomers and visitors pass each other": groomers are drawn only; the visitor network
            // keeps the slope open while it is groomed.
            var session = NightRunStepTests.Resort(1, out var slopes);
            session.Grooming.Step(At(12, 3, 18, 59), At(12, 3, 19));
            var source = new Mogul.Simulation.Visitors.SlopeNetworkSource(session.SlopeNetwork, session.Grooming.CurrentColour);
            Assert.That(source.Slopes.Select(s => s.Id), Does.Contain(slopes[0].Id));
        }
    }
}
