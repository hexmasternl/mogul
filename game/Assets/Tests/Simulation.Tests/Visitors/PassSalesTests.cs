using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>Sales points, pass lines, giving up and the queue warning (game-play-guest-amenities tasks 4.1–4.3).</summary>
    public sealed class PassSalesTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour, long day = -1) => VisitorSystem.At(day < 0 ? Day : day, hour);

        private static readonly StructureRef Window = new StructureRef(StructureKind.Lift, 1);

        public static VisitorAmenity Office(int id, float2 at, int rate = 120) =>
            new VisitorAmenity(id, AmenityKind.PassOffice, at, new float2(0f, -1f), rate, "Office " + id);

        /// <param name="beds">Hotel beds; 1 keeps the daily generator from adding stay guests next to the test's own.</param>
        public static (VisitorSystem, FixedVisitorWorld) World(int beds = 80)
        {
            var (system, world) = VisitorSim.HotelWorld(beds);
            world.SellsPassesAtSalesPoints = true;
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            return (system, world);
        }

        private static VisitorGroup DayVisitors(VisitorSystem system, FixedVisitorWorld world, int size, long at)
        {
            var g = system.Spawn(world, VisitorKind.DayVisitor, world.ParkingLotList[0], size, 1, at);
            foreach (var id in g.Members)
            {
                system.Registry.Find(id).Skill = VisitorSkill.Intermediate;
            }

            return g;
        }

        private static List<Visitor> Members(VisitorSystem system, VisitorGroup g) => g.Members.Select(system.Registry.Find).ToList();

        // 4.1 sales points

        [Test]
        public void OneLift_GivesOneWindow_AnOfficeAddsASecondPoint_RemovingTheLiftRemovesItsWindow()
        {
            var (system, world) = World();
            var points = system.SalesPoints(world);
            Assert.AreEqual(1, points.Count);
            Assert.IsTrue(points[0].IsWindow);
            Assert.AreEqual(Window, points[0].Id);
            Assert.AreEqual(30, points[0].RatePerHour);

            world.AmenityList.Add(Office(1, VisitorSim.LotAt));
            points = system.SalesPoints(world);
            Assert.AreEqual(2, points.Count);
            Assert.AreEqual(new StructureRef(StructureKind.Amenity, 1), points[0].Id);
            Assert.AreEqual(120, points[0].RatePerHour);

            world.Network = ResortNetwork.Empty;
            points = system.SalesPoints(world);
            Assert.AreEqual(1, points.Count);
            Assert.IsFalse(points[0].IsWindow);
        }

        // 4.2 buying

        [Test]
        public void ADayVisitor_BuysAtTheCloserSalesPoint_AndPaysTl45_NotOnArrival()
        {
            var (system, world) = World();
            world.AmenityList.Add(Office(1, VisitorSim.LotAt + new float2(10f, 0f)));
            var sold = new List<StructureRef>();
            system.PassSold += (p, _, __) => sold.Add(p);
            DayVisitors(system, world, 1, At(9.0));
            Assert.AreEqual(0, world.Received, "nothing is paid on arrival");
            VisitorSim.Run(system, world, At(9.0), At(12.0));
            CollectionAssert.AreEqual(new[] { new StructureRef(StructureKind.Amenity, 1) }, sold);
            Assert.AreEqual(45, world.Received);
            Assert.AreEqual(45, system.Income.LiftPassToday);
        }

        [Test]
        public void ABusyOffice_IsAvoided_ForAnEmptyWindow()
        {
            var (system, world) = World();
            // 8 sales an hour: 7.5 game minutes of wait per buyer ahead, against the longer walk to the window (walking costs
            // DayRate game seconds per real second, so the office's rate scales with the 15x clock to keep the same choice).
            world.AmenityList.Add(Office(1, VisitorSim.LotAt + new float2(10f, 0f), 8));
            var first = DayVisitors(system, world, 4, At(9.0));
            // 15 game seconds: one motion second, before the office (30 game seconds a sale) has served anyone.
            VisitorSim.Run(system, world, At(9.0), At(9.0) + 15);
            Assert.IsTrue(Members(system, first).All(v => v.SalesPoint.Kind == StructureKind.Amenity), "the first four take the near office");
            var late = DayVisitors(system, world, 1, At(9.0) + 15);
            VisitorSim.Run(system, world, At(9.0) + 15, At(9.0) + 30);
            Assert.AreEqual(Window, Members(system, late)[0].SalesPoint, "four buyers ahead at the office lose to the walk to the window");
        }

        [Test]
        public void SixtyAtAWindow_AreServedAtThirtyAnHour_LateOnesGiveUpWithoutPaying()
        {
            var (system, world) = World();
            var times = new List<long>();
            var clock = 0L;
            var gaveUp = 0;
            system.PassSold += (_, __, ___) => times.Add(clock);
            system.PassGivenUp += (_, __) => gaveUp++;
            for (var i = 0; i < 15; i++)
            {
                DayVisitors(system, world, 4, At(9.0));
            }

            VisitorSim.Run(system, world, At(9.0), At(15.0), 10, t => clock = t);
            Assert.AreEqual(60, times.Count + gaveUp, "everyone is served or gives up");
            Assert.Greater(gaveUp, 10);
            Assert.Greater(times.Count, 15);
            foreach (var start in times)
            {
                Assert.LessOrEqual(times.Count(x => x >= start && x < start + 3600), 31, "about 30 per game hour");
            }

            Assert.AreEqual(times.Count * 45L, world.Received, "only the served pay");
            Assert.AreEqual(gaveUp, system.PassFigures[Window].GaveUpToday);
            Assert.AreEqual(times.Count, system.PassFigures[Window].ServedToday);
            Assert.Greater(system.PassFigures[Window].AverageWaitMinutes, 0.0);
        }

        [Test]
        public void AStayGuestWhoGaveUp_SkipsTheDay_AndTriesAgainTheNextMorning()
        {
            var (system, world) = World(1);
            world.AmenityList.Add(Office(1, VisitorSim.HotelAt + new float2(5f, 0f), 0)); // never sells
            var g = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 5, At(19.0, Day - 1));
            var v = system.Registry.Find(g.Members[0]);
            var rode = false;
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(15.0), 10,
                _ => rode |= v.State is VisitorState.Riding or VisitorState.Queueing or VisitorState.Skiing);
            Assert.AreEqual(Day, v.WentWithoutPassDay);
            Assert.AreEqual(Day, v.WentWithoutPassDay);
            Assert.IsFalse(rode, "no skiing without a pass");
            Assert.IsTrue(v.Thoughts.Items.Any(x => x.Kind == ThoughtKind.PassQueueGaveUp), "Gave up queueing for a lift pass.");
            Assert.AreEqual("Gave up queueing for a lift pass.", ThoughtKinds.Sentence(ThoughtKind.PassQueueGaveUp, 0, ""));
            Assert.AreEqual(0, system.Income.LiftPassToday);

            var triedAgain = false;
            VisitorSim.Run(system, world, At(15.0), At(12.0, Day + 1), 10, _ => triedAgain |= v.SalesPhase != 0);
            Assert.IsTrue(triedAgain);
        }

        [Test]
        public void AFiveDayGuest_ServedOnDayTwo_PaysTl165()
        {
            var (system, world) = World();
            var g = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 5, At(19.0, Day - 1));
            var v = system.Registry.Find(g.Members[0]);
            Assert.AreEqual(0, v.PassesPaidTaler, "no pass on arrival");
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(13.0));
            Assert.AreEqual(165, v.PassesPaidTaler, "4 ski days left: 3-day + 1-day");
            Assert.AreEqual(Day + 3, v.PassUntilDay);

            var again = false;
            VisitorSim.Run(system, world, At(13.0), At(13.0, Day + 1), 20, _ => again |= v.SalesPhase != 0);
            Assert.IsFalse(again, "the passes cover the next day");
        }

        [Test]
        public void APriceRaisedWhileInLine_IsThePricePaid()
        {
            var (system, world) = World();
            var g = DayVisitors(system, world, 1, At(9.0));
            var v = system.Registry.Find(g.Members[0]);
            var raised = false;
            VisitorSim.Run(system, world, At(9.0), At(13.0), 10, _ =>
            {
                if (!raised && v.SalesPhase == 2)
                {
                    raised = true;
                    world.PassPrices = new[] { 60, 150, 220, 280 };
                }
            });
            Assert.IsTrue(raised);
            Assert.AreEqual(60, v.PassesPaidTaler);
        }

        // 4.3 figures and the warning

        [Test]
        public void TotalsPerSalesPoint_AddUpToLiftPassIncome_AndOneWarningPerPointPerDay()
        {
            var (system, world) = World();
            world.AmenityList.Add(Office(1, VisitorSim.LotAt + new float2(10f, 0f)));
            var warnings = new List<Mogul.Simulation.Views.Notification>();
            system.Raised += n => { if (n.Title == VisitorSystem.PassQueueTitle) warnings.Add(n); };
            for (var i = 0; i < 15; i++)
            {
                DayVisitors(system, world, 4, At(9.0));
            }

            VisitorSim.Run(system, world, At(9.0), At(11.0));
            for (var i = 0; i < 15; i++)
            {
                DayVisitors(system, world, 4, At(11.0));
            }

            VisitorSim.Run(system, world, At(11.0), At(14.0));
            Assert.Greater(system.Income.LiftPassToday, 0);
            Assert.AreEqual(system.Income.LiftPassToday, system.Income.BySalesPointToday.Values.Sum());
            Assert.AreEqual(warnings.Count, warnings.Select(w => w.Message).Distinct().Count(), "never twice for one point");
            Assert.LessOrEqual(warnings.Count, 2, "at most one per sales point today");
        }

        [Test]
        public void AWindowLineOfFifteen_RaisesOneWarning_WithTheOfficeHint()
        {
            var (system, world) = World();
            var warnings = new List<Mogul.Simulation.Views.Notification>();
            system.Raised += n => { if (n.Title == VisitorSystem.PassQueueTitle) warnings.Add(n); };
            var maxLine = 0;
            for (var i = 0; i < 15; i++)
            {
                DayVisitors(system, world, 4, At(9.0));
            }

            VisitorSim.Run(system, world, At(9.0), At(15.0), 10, _ =>
                maxLine = System.Math.Max(maxLine, system.PassLines.TryGetValue(Window, out var l) ? l.Visitors.Count : 0));
            Assert.GreaterOrEqual(maxLine, 15);
            Assert.AreEqual(1, warnings.Count);
            StringAssert.Contains("Build a lift pass office nearby.", warnings[0].Message);
            Assert.IsTrue(warnings[0].WorldFocus.HasValue, "Show me");

            for (var i = 0; i < 15; i++)
            {
                DayVisitors(system, world, 4, At(15.0));
            }

            VisitorSim.Run(system, world, At(15.0), At(15.9));
            Assert.AreEqual(1, warnings.Count, "not again the same day");
        }
    }
}
