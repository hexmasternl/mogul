using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>The season opening (game-play-resort-opening 1.1, 1.2, 2.1–2.3).</summary>
    public sealed class ResortOpeningTests
    {
        private static readonly float2 ApartmentAt = new float2(1000f, 200f);
        private static readonly float2 LotAt = new float2(1100f, 200f);

        private static long Day(int month, int day, int year = 2026) => VisitorSim.DayOf(year, month, day);

        private static long At(long day, double hour) => VisitorSystem.At(day, hour);

        private static ResortNetwork LoopNetwork() => VisitorTestWorld.Loop(PisteColour.Blue,
            new NetworkPlace(NetworkPlaceKind.Apartment, 1, ApartmentAt, "Alpenrose"), VisitorTestWorld.Lot(1, LotAt.x, LotAt.y));

        /// <summary>A tow lift and the places, but no slope: no ski loop.</summary>
        private static ResortNetwork NoSlopeNetwork() => ResortNetworkBuilder.Build(new[] { VisitorTestWorld.Lift(1, 1000f, 300f, 900f) },
            new FakeSlopes(), new[] { new NetworkPlace(NetworkPlaceKind.Apartment, 1, ApartmentAt, "Alpenrose"), VisitorTestWorld.Lot(1, LotAt.x, LotAt.y) },
            VisitorTestWorld.InValley);

        /// <summary>An apartment (id 1, value Tl 75, priced Tl 50 so every group accepts) and optionally a parking lot.</summary>
        private static (VisitorSystem, FixedVisitorWorld) World(bool ready, int beds = 6, bool lot = false, int price = 50)
        {
            var world = new FixedVisitorWorld { Network = ready ? LoopNetwork() : NoSlopeNetwork() };
            world.AccommodationList.Add(new VisitorHome(VisitorHomeKind.Apartment, 1, ApartmentAt, beds, 75.0, "Alpenrose"));
            if (lot)
            {
                world.ParkingLotList.Add(new VisitorHome(VisitorHomeKind.ParkingLot, 1, LotAt, 150, 0.0, "Lot 1"));
            }

            var system = new VisitorSystem();
            system.Prices.SetPrice(new StructureRef(StructureKind.Apartment, 1), price);
            return (system, world);
        }

        /// <summary>Steps through the hour around 06:00 of <paramref name="day"/> (the daily generation).</summary>
        private static void Morning(VisitorSystem system, IVisitorWorld world, long day) => system.Step(world, At(day, 5.5), At(day, 6.5));

        private static List<VisitorGroup> StayGroups(VisitorSystem system) =>
            system.Registry.Groups.Where(g => g.Kind == VisitorKind.StayGuest).ToList();

        // --- 1.1 demand from the opening day ---------------------------------------------------------------------

        [Test]
        public void Demand_DependsOnTheOpeningDay()
        {
            Assert.AreEqual(0f, SeasonDemand.On(new DateTime(2026, 11, 15)), "no early opening: still preparation");
            Assert.AreEqual(0.3f, SeasonDemand.On(new DateTime(2026, 11, 15), new DateTime(2026, 11, 3)), 1e-6f, "opened on 3 November");
            Assert.AreEqual(0f, SeasonDemand.On(new DateTime(2026, 11, 2), new DateTime(2026, 11, 3)), "before the opening day");
            Assert.AreEqual(0.3f, SeasonDemand.On(new DateTime(2026, 12, 5)), 1e-6f, "5 December opens without readiness");
            Assert.AreEqual(0.3f, SeasonDemand.On(new DateTime(2026, 12, 5), new DateTime(2026, 12, 5)), 1e-6f);
            Assert.AreEqual(1f, SeasonDemand.On(new DateTime(2026, 12, 24), new DateTime(2026, 11, 3)), 1e-6f, "later phases unchanged");
            Assert.AreEqual(0f, SeasonDemand.On(new DateTime(2027, 6, 1), new DateTime(2026, 11, 3)), "off-season");
            Assert.AreEqual(7, VisitorTuning.CreateDefault().GuaranteeDays);
        }

        [Test]
        public void TheOldOverload_UsesTheFirstSaturdayOfDecember()
        {
            for (var d = new DateTime(2026, 11, 1); d < new DateTime(2027, 5, 10); d = d.AddDays(1))
            {
                Assert.AreEqual(SeasonDemand.On(d, SeasonDemand.OpeningDay(2026)), SeasonDemand.On(d), 1e-6f, d.ToString("yyyy-MM-dd"));
            }
        }

        // --- 1.2 when the resort opens ---------------------------------------------------------------------------

        [Test]
        public void ALoopAndAnApartment_On3November_OpenThatDay()
        {
            var (system, world) = World(ready: true);
            var day = Day(11, 3);
            system.Step(world, At(day, 11.0), At(day, 11.0) + 10);
            Assert.IsTrue(system.Opening.Open);
            Assert.AreEqual(day, system.Opening.OpeningDay);
            Assert.AreEqual(new DateTime(2026, 11, 3), system.OpeningDate);
            Assert.AreEqual(0.3f, system.PhaseOn(Day(11, 15)), 1e-6f);
        }

        [Test]
        public void ALiftAndAnApartmentWithoutASlope_StayClosedThroughNovember_ThenOpenOn5December()
        {
            var (system, world) = World(ready: false, lot: true);
            for (var d = Day(11, 1); d <= Day(11, 30); d++)
            {
                Morning(system, world, d);
                system.Step(world, At(d, 12.0), At(d, 12.0) + 10);
            }

            Assert.IsFalse(system.Opening.Open, "not ready in November");
            Assert.AreEqual(0, system.Registry.GroupCount, "no visitors in November");

            for (var d = Day(12, 1); d <= Day(12, 5); d++)
            {
                Morning(system, world, d);
            }

            Assert.IsTrue(system.Opening.Open, "the first Saturday of December opens without readiness");
            Assert.AreEqual(Day(12, 5), system.Opening.OpeningDay);
        }

        [Test]
        public void RemovingTheSlope_KeepsTheResortOpen()
        {
            var (system, world) = World(ready: true, beds: 40);
            var open = Day(11, 3);
            system.Step(world, At(open, 11.0), At(open, 11.0) + 10);
            Assert.IsTrue(system.Opening.Open);

            world.Network = NoSlopeNetwork(); // the only slope is removed on 10 November
            for (var d = Day(11, 10); d <= Day(11, 13); d++)
            {
                Morning(system, world, d);
            }

            Assert.IsTrue(system.Opening.Open, "stays open");
            Assert.AreEqual(open, system.Opening.OpeningDay);
            Assert.IsTrue(StayGroups(system).Any(g => g.StayStartDay >= Day(11, 10)), "the generator keeps creating arrivals");
        }

        [Test]
        public void ANewSeason_StartsClosed()
        {
            var (system, world) = World(ready: true);
            system.Step(world, At(Day(11, 3), 11.0), At(Day(11, 3), 11.0) + 10);
            Assert.IsTrue(system.Opening.Open);

            world.Network = NoSlopeNetwork();
            Morning(system, world, Day(11, 2, 2027));
            Assert.IsFalse(system.Opening.Open, "a new season starts in preparation");
            Assert.AreEqual(2027, system.Opening.SeasonYear);
        }

        [Test]
        public void AFreshSystemPastTheFallbackDay_OpensWithoutAnnouncementOrGuarantee()
        {
            var (system, world) = World(ready: true, beds: 40);
            var raised = new List<Notification>();
            system.Raised += raised.Add;
            Morning(system, world, Day(1, 12, 2027));
            Assert.IsTrue(system.Opening.Open);
            Assert.AreEqual(Day(12, 5), system.Opening.OpeningDay, "opened on the first Saturday of December");
            Assert.AreEqual(0, system.Opening.GuaranteeDaysLeft);
            Assert.IsFalse(raised.Any(n => n.Severity == NotificationSeverity.Info), "no announcement");
        }

        // --- 2.1 arrivals on the opening day ---------------------------------------------------------------------

        [Test]
        public void OpeningAt11_BringsAGroupBetween11And20_AndNoDayVisitors()
        {
            var (system, world) = World(ready: false, lot: true);
            var day = Day(11, 3);
            Morning(system, world, day);
            Assert.IsFalse(system.Opening.Open);

            world.Network = LoopNetwork(); // the slope is finished at 11:00
            system.Step(world, At(day, 11.0), At(day, 11.0) + 10);
            Assert.IsTrue(system.Opening.Open);
            var stays = StayGroups(system);
            Assert.GreaterOrEqual(stays.Count, 1, "at least one group arrives the same day");
            foreach (var g in stays)
            {
                Assert.AreEqual(day, g.StayStartDay);
                Assert.GreaterOrEqual(g.ArriveAt, At(day, 11.0));
                Assert.Less(g.ArriveAt, At(day, 20.0));
            }

            Assert.IsFalse(system.Registry.Groups.Any(g => g.Kind == VisitorKind.DayVisitor), "no day visitors after 10:00");
        }

        [Test]
        public void OpeningAt9_WithALot_BringsDayVisitorsBefore10()
        {
            var (system, world) = World(ready: false, lot: true);
            var day = Day(11, 7); // a Saturday
            Morning(system, world, day);
            world.Network = LoopNetwork();
            system.Step(world, At(day, 9.0), At(day, 9.0) + 10);
            var dayGroups = system.Registry.Groups.Where(g => g.Kind == VisitorKind.DayVisitor).ToList();
            Assert.Greater(dayGroups.Count, 0);
            foreach (var g in dayGroups)
            {
                Assert.GreaterOrEqual(g.ArriveAt, At(day, 9.0));
                Assert.Less(g.ArriveAt, At(day, 10.0));
            }
        }

        [Test]
        public void OpeningAt21_GeneratesNothingUntilTheNextMorning()
        {
            var (system, world) = World(ready: false, lot: true);
            var day = Day(11, 3);
            Morning(system, world, day);
            world.Network = LoopNetwork();
            system.Step(world, At(day, 21.0), At(day, 21.0) + 10);
            Assert.IsTrue(system.Opening.Open);
            Assert.AreEqual(0, system.Registry.GroupCount, "nothing at 21:00");

            Morning(system, world, day + 1);
            Assert.GreaterOrEqual(StayGroups(system).Count, 1, "the next morning's generation brings the first arrivals");
            Assert.IsTrue(StayGroups(system).All(g => g.StayStartDay == day + 1));
        }

        [Test]
        public void TheSameActions_GiveTheSameVisitors()
        {
            string Run()
            {
                var (system, world) = World(ready: false, beds: 40, lot: true);
                var day = Day(11, 3);
                Morning(system, world, day);
                world.Network = LoopNetwork();
                system.Step(world, At(day, 8.5), At(day, 8.5) + 10);
                Morning(system, world, day + 1);
                return string.Join(";", system.Registry.Groups.Select(g => $"{g.Id}:{g.Kind}:{g.Members.Count}:{g.StayDays}:{g.ArriveAt}:{g.LeaveAt}"))
                       + "|" + string.Join(";", system.Registry.All.Select(v => $"{v.Id}:{v.Skill}:{v.Sport}:{v.AppearanceSeed}"));
            }

            var first = Run();
            Assert.IsNotEmpty(first);
            Assert.AreEqual(first, Run());
        }

        // --- 2.2 the first-week guarantee ------------------------------------------------------------------------

        [Test]
        public void AQuietFirstWeek_GetsOneGroupADay_ThenNoExtra()
        {
            var (system, world) = World(ready: true, beds: 400);
            system.Tuning.ArrivalShare = 0f; // the normal arrivals create nothing
            system.Tuning.Catchment = 0f;
            var open = Day(11, 3);
            system.Step(world, At(open, 11.0), At(open, 11.0) + 10);
            for (var d = open + 1; d <= open + 9; d++)
            {
                Morning(system, world, d);
            }

            for (var d = open; d <= open + 6; d++)
            {
                Assert.AreEqual(1, StayGroups(system).Count(g => g.StayStartDay == d), $"guarantee day {d - open + 1}");
            }

            Assert.AreEqual(0, StayGroups(system).Count(g => g.StayStartDay > open + 6), "day 8 and later add nothing");
            Assert.AreEqual(0, system.Opening.GuaranteeDaysLeft);
        }

        [Test]
        public void AnOverpricedApartment_GetsNoGuaranteedGroup_AndTheRefusalCounts()
        {
            var (system, world) = World(ready: true, price: 300); // four times the nightly value of Tl 75
            system.Tuning.ArrivalShare = 0f;
            var day = Day(11, 3);
            system.Step(world, At(day, 11.0), At(day, 11.0) + 10);
            Assert.IsTrue(system.Opening.Open);
            Assert.AreEqual(0, system.Registry.GroupCount, "the guests refuse");
            var ring = system.Refusals.Rings[new StructureRef(StructureKind.Apartment, 1)];
            Assert.AreEqual(1, ring.Days.Count, "the refusal counts towards the price Warning");
        }

        [Test]
        public void TheGuarantee_PicksTheAccommodationWithTheMostFreeBeds()
        {
            var (system, world) = World(ready: true, beds: 4);
            world.AccommodationList.Add(new VisitorHome(VisitorHomeKind.Hotel, 2, new float2(1050f, 200f), 30, 75.0, "Hotel 2"));
            system.Prices.SetPrice(new StructureRef(StructureKind.Hotel, 2), 50);
            system.Tuning.ArrivalShare = 0f;
            var day = Day(11, 3);
            system.Step(world, At(day, 11.0), At(day, 11.0) + 10);
            var group = StayGroups(system).Single();
            Assert.AreEqual((VisitorHomeKind.Hotel, 2), (group.HomeKind, group.HomeId));
        }

        // --- 2.3 the opening notification ------------------------------------------------------------------------

        [Test]
        public void TheOpening_IsAnnouncedOnce_AtTheFirstGroupsAccommodation()
        {
            var (system, world) = World(ready: true, beds: 40);
            var raised = new List<Notification>();
            system.Raised += raised.Add;
            var day = Day(11, 3);
            system.Step(world, At(day, 11.0), At(day, 11.0) + 10);
            for (var d = day + 1; d <= day + 3; d++)
            {
                Morning(system, world, d);
            }

            var info = raised.Where(n => n.Severity == NotificationSeverity.Info).ToList();
            Assert.AreEqual(1, info.Count, "exactly one opening notification");
            Assert.AreEqual(VisitorSystem.OpeningTitle("Alpenrose"), info[0].Title);
            StringAssert.Contains("first guests are on their way", info[0].Message);
            Assert.AreEqual(ApartmentAt, info[0].WorldFocus, "Show me centres the apartment");
            Assert.IsTrue(system.Opening.Announced);
        }

        [Test]
        public void OnlyDayVisitors_AnnounceAtTheParkingLot()
        {
            var (system, world) = World(ready: false, beds: 0, lot: true);
            world.AccommodationList.Clear();
            var raised = new List<Notification>();
            system.Raised += raised.Add;
            var day = Day(11, 7);
            Morning(system, world, day);
            world.Network = LoopNetwork();
            system.Step(world, At(day, 9.0), At(day, 9.0) + 10);
            var info = raised.Single(n => n.Severity == NotificationSeverity.Info);
            Assert.AreEqual(LotAt, info.WorldFocus);
        }
    }
}
