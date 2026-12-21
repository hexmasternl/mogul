using Mogul.Simulation.Rescue;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Rescue
{
    /// <summary>A session on the maintenance test map (flat valley up to z 300) with rescue stations, medical centres and injured visitors.</summary>
    public static class RescueTestWorld
    {
        public static readonly long Day = VisitorSystem.DayOf(VisitorSystem.At(400, 12.0));

        public static long At(double hour, long day = -1) => VisitorSystem.At(day < 0 ? Day : day, hour);

        public static GameSession Session()
        {
            var session = MaintenanceTestWorld.Session();
            session.Rescue.DayClock = new MechanicHiringTests.FakeDay { DayIndex = Day };
            return session;
        }

        public static BuiltServiceBuilding Build(GameSession session, string designId, float2 centre)
        {
            var result = new BuildServiceBuildingCommand(designId, centre, 0f).Execute(session);
            Assert.IsTrue(result.Built, designId + " is built: " + result.Placement.Issue);
            return result.Building;
        }

        public static BuiltServiceBuilding Station(GameSession session, float2 centre) => Build(session, ServiceBuildingCatalogue.RescueStationId, centre);

        public static BuiltServiceBuilding Clinic(GameSession session, float2 centre) => Build(session, ServiceBuildingCatalogue.MedicalCentreId, centre);

        /// <summary>A day visitor (group of <paramref name="size"/>) lying moderately injured at <paramref name="at"/>; the alarm is raised at <paramref name="now"/>.</summary>
        public static Visitor Injured(GameSession session, float2 at, long now, int size = 1, VisitorKind kind = VisitorKind.DayVisitor, int nights = 1)
        {
            var home = kind == VisitorKind.DayVisitor
                ? new VisitorHome(VisitorHomeKind.ParkingLot, 1, new float2(900f, 100f), 150, 0.0, "Lot 1")
                : new VisitorHome(VisitorHomeKind.Hotel, 1, new float2(900f, 100f), 40, 75.0, "Hotel 1");
            var g = session.Visitors.Spawn(session.VisitorWorld, kind, home, size, nights, now);
            var v = session.Visitors.Registry.Find(g.Members[0]);
            v.State = VisitorState.Injured;
            v.Injury = InjurySeverity.Moderate;
            v.Position = v.PreviousPosition = at;
            v.InjurySlopeId = 1;
            session.Rescue.Alarm(v, 1, now);
            return v;
        }

        /// <summary>Steps the rescue system <paramref name="step"/> s at a time from <paramref name="from"/> to <paramref name="to"/>.</summary>
        public static long Run(GameSession session, long from, long to, long step = 6)
        {
            for (var t = from; t < to; t += step)
            {
                session.Rescue.Step(t, System.Math.Min(to, t + step));
            }

            return to;
        }

        /// <summary>Steps until <paramref name="until"/> holds; returns the time it held.</summary>
        public static long RunUntil(GameSession session, long from, System.Func<bool> until, long limit, long step = 1, bool visitors = false)
        {
            var t = from;
            while (!until() && t < limit)
            {
                session.Rescue.Step(t, t + step);
                if (visitors)
                {
                    session.Visitors.Step(session.VisitorWorld, t, t + step);
                }

                t += step;
            }

            Assert.IsTrue(until(), "reached in time");
            return t;
        }
    }
}
