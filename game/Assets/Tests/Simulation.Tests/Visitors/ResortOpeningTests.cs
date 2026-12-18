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
    /// <summary>The player-controlled opening (game-play-open-to-public 1.1–1.4; first written for game-play-resort-opening).</summary>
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
        private static (VisitorSystem, FixedVisitorWorld) World(bool ready, int beds = 6, bool lot = false, int price = 50, bool open = false)
        {
            var world = new FixedVisitorWorld { Network = ready ? LoopNetwork() : NoSlopeNetwork() };
            world.AccommodationList.Add(new VisitorHome(VisitorHomeKind.Apartment, 1, ApartmentAt, beds, 75.0, "Alpenrose"));
            if (lot)
            {
                world.ParkingLotList.Add(new VisitorHome(VisitorHomeKind.ParkingLot, 1, LotAt, 150, 0.0, "Lot 1"));
            }

            var system = new VisitorSystem();
            system.Prices.SetPrice(new StructureRef(StructureKind.Apartment, 1), price);
            system.SetOpenToPublic(open);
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
            Assert.AreEqual(0.3f, SeasonDemand.On(new DateTime(2026, 11, 15)), 1e-6f, "no preparation phase (game-play-first-season-demand)");
            Assert.AreEqual(0.3f, SeasonDemand.On(new DateTime(2026, 11, 15), new DateTime(2026, 11, 3)), 1e-6f, "opened on 3 November");
            Assert.AreEqual(0f, SeasonDemand.On(new DateTime(2026, 11, 2), new DateTime(2026, 11, 3)), "before the opening day");
            Assert.AreEqual(0.3f, SeasonDemand.On(new DateTime(2026, 12, 5)), 1e-6f, "5 December");
            Assert.AreEqual(0.3f, SeasonDemand.On(new DateTime(2026, 12, 5), new DateTime(2026, 12, 5)), 1e-6f);
            Assert.AreEqual(1f, SeasonDemand.On(new DateTime(2026, 12, 24), new DateTime(2026, 11, 3)), 1e-6f, "later phases unchanged");
            Assert.AreEqual(0f, SeasonDemand.On(new DateTime(2027, 6, 1), new DateTime(2026, 11, 3)), "off-season");
            Assert.AreEqual(7, VisitorTuning.CreateDefault().GuaranteeDays);
        }

        [Test]
        public void TheOneDateOverload_CountsTheSeasonFrom1November()
        {
            for (var d = new DateTime(2026, 11, 1); d < new DateTime(2027, 5, 10); d = d.AddDays(1))
            {
                Assert.AreEqual(SeasonDemand.On(d, new DateTime(2026, 11, 1)), SeasonDemand.On(d), 1e-6f, d.ToString("yyyy-MM-dd"));
            }
        }

        // --- 1.2 when the resort opens ---------------------------------------------------------------------------

        [Test]
        public void OpeningOn3November_MakesItTheOpeningDay()
        {
            var (system, world) = World(ready: true);
            var day = Day(11, 3);
            Assert.IsFalse(system.OpenToPublic, "a new game is closed");
            system.SetOpenToPublic(true);
            system.Step(world, At(day, 11.0), At(day, 11.0) + 10);
            Assert.IsTrue(system.Opening.Open);
            Assert.AreEqual(day, system.Opening.OpeningDay);
            Assert.AreEqual(new DateTime(2026, 11, 3), system.OpeningDate);
            Assert.AreEqual(0.3f, system.PhaseOn(Day(11, 15)), 1e-6f);
        }

        [Test]
        public void AClosedReadyResort_GetsNobody_ThroughNovemberAndDecember()
        {
            var (system, world) = World(ready: true, lot: true);
            for (var d = Day(11, 1); d <= Day(12, 31); d++)
            {
                Morning(system, world, d);
                system.Step(world, At(d, 12.0), At(d, 12.0) + 10);
            }

            Assert.IsFalse(system.OpenToPublic, "only the player opens the resort");
            Assert.IsFalse(system.Opening.Open, "no automatic opening, not even on the first Saturday of December");
            Assert.AreEqual(0, system.Registry.GroupCount, "no visitors while closed");
        }

        [Test]
        public void Closing_StopsArrivals_ButTheBookedGroupStaysUntilItsDeparture()
        {
            var (system, world) = World(ready: true, beds: 6, open: true);
            var open = Day(11, 3);
            system.Step(world, At(open, 11.0), At(open, 11.0) + 10);
            var group = StayGroups(system).First();
            var leaves = group.StayStartDay + group.StayDays;
            var close = open + 1;
            system.SetOpenToPublic(false);
            for (var d = close; d <= leaves; d++)
            {
                system.Step(world, At(d, 5.5), At(d, 7.5)); // the 06:00 run and the 07:00 departures
                if (d < leaves)
                {
                    Assert.IsTrue(system.Registry.Groups.Contains(group), $"the group stays on day {d - open}");
                }
            }

            Assert.IsFalse(StayGroups(system).Any(g => g.StayStartDay >= close), "no new groups once closed");
            Assert.IsFalse(system.Registry.Groups.Contains(group), "it departs on the morning it was booked to");
        }

        [Test]
        public void RemovingTheSlope_KeepsTheResortOpen()
        {
            var (system, world) = World(ready: true, beds: 40, open: true);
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
        public void Reopening_KeepsTheSeasonsOpeningDay()
        {
            var (system, world) = World(ready: true, beds: 40, open: true);
            system.Step(world, At(Day(11, 3), 11.0), At(Day(11, 3), 11.0) + 10);
            system.SetOpenToPublic(false);
            system.Step(world, At(Day(11, 6), 11.0), At(Day(11, 6), 11.0) + 10);
            system.SetOpenToPublic(true);
            system.Step(world, At(Day(11, 10), 11.0), At(Day(11, 10), 11.0) + 10);
            Assert.AreEqual(Day(11, 3), system.Opening.OpeningDay, "3 November stays the opening day");
            Assert.AreEqual(new DateTime(2026, 11, 3), system.OpeningDate);
        }

        [Test]
        public void OpenOn30April_IsStillOpenOn1November_AndRecordsTheNewSeasonsOpeningThatDay()
        {
            var (system, world) = World(ready: true, open: true);
            system.Step(world, At(Day(11, 3), 11.0), At(Day(11, 3), 11.0) + 10);
            system.Step(world, At(Day(4, 30, 2027), 12.0), At(Day(4, 30, 2027), 12.0) + 10);
            system.Step(world, At(Day(8, 1, 2027), 12.0), At(Day(8, 1, 2027), 12.0) + 10);
            Assert.IsTrue(system.OpenToPublic, "the open state carries over the summer");

            system.Step(world, At(Day(11, 1, 2027), 0.5), At(Day(11, 1, 2027), 0.5) + 10);
            Assert.IsTrue(system.OpenToPublic);
            Assert.AreEqual(2027, system.Opening.SeasonYear);
            Assert.IsTrue(system.Opening.Open);
            Assert.AreEqual(Day(11, 1, 2027), system.Opening.OpeningDay, "the new season opens on 1 November");
            Assert.IsFalse(system.Opening.Announced, "with its own announcement");
        }

        [Test]
        public void ANewSeason_OfAClosedResort_StaysClosed()
        {
            var (system, world) = World(ready: true, open: true);
            system.Step(world, At(Day(11, 3), 11.0), At(Day(11, 3), 11.0) + 10);
            system.SetOpenToPublic(false);
            Morning(system, world, Day(11, 2, 2027));
            Assert.IsFalse(system.Opening.Open, "a new season record starts closed");
            Assert.AreEqual(2027, system.Opening.SeasonYear);
        }

        // --- 2.1 arrivals on the opening day ---------------------------------------------------------------------

        [Test]
        public void OpeningAt11_BringsAGroupBetween11And20_AndNoDayVisitors()
        {
            var (system, world) = World(ready: true, lot: true);
            var day = Day(11, 3);
            Morning(system, world, day);
            Assert.IsFalse(system.Opening.Open);

            system.SetOpenToPublic(true); // the player opens the resort at 11:00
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
            var (system, world) = World(ready: true, lot: true);
            var day = Day(11, 7); // a Saturday
            Morning(system, world, day);
            system.SetOpenToPublic(true);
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
            var (system, world) = World(ready: true, lot: true);
            var day = Day(11, 3);
            Morning(system, world, day);
            system.SetOpenToPublic(true);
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
                var (system, world) = World(ready: true, beds: 40, lot: true);
                var day = Day(11, 3);
                Morning(system, world, day);
                system.SetOpenToPublic(true);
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
            var (system, world) = World(ready: true, beds: 400, open: true);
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
            var (system, world) = World(ready: true, price: 300, open: true); // four times the nightly value of Tl 75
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
            var (system, world) = World(ready: true, beds: 4, open: true);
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
            var (system, world) = World(ready: true, beds: 40, open: true);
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
            var (system, world) = World(ready: true, beds: 0, lot: true);
            world.AccommodationList.Clear();
            var raised = new List<Notification>();
            system.Raised += raised.Add;
            var day = Day(11, 7);
            Morning(system, world, day);
            system.SetOpenToPublic(true);
            system.Step(world, At(day, 9.0), At(day, 9.0) + 10);
            var info = raised.Single(n => n.Severity == NotificationSeverity.Info);
            Assert.AreEqual(LotAt, info.WorldFocus);
        }

        // --- game-play-open-to-public 1.3: at most one run a day ----------------------------------------------------

        [Test]
        public void ClosingAt12_AndReopeningAt13_GivesNoSecondRun()
        {
            var (system, world) = World(ready: true, beds: 40);
            var day = Day(11, 3);
            Morning(system, world, day);
            system.SetOpenToPublic(true);
            system.Step(world, At(day, 11.0), At(day, 11.0) + 10);
            var afterOpening = system.Registry.GroupCount;
            Assert.Greater(afterOpening, 0, "the same-day run");
            Assert.AreEqual(day, system.LastGeneratedDay);

            system.SetOpenToPublic(false);
            system.Step(world, At(day, 12.0), At(day, 12.0) + 10);
            system.SetOpenToPublic(true);
            system.Step(world, At(day, 13.0), At(day, 13.0) + 10);
            Assert.AreEqual(afterOpening, system.Registry.GroupCount, "no further arrivals that day");
        }

        [Test]
        public void AnOpenResort_RunsOnceAt0600_AndNotAgainOnTheSameDay()
        {
            var (system, world) = World(ready: true, beds: 40, open: true);
            var day = Day(11, 3);
            Morning(system, world, day);
            Assert.AreEqual(day, system.LastGeneratedDay, "the 06:00 run");
            int Stays() => system.Registry.Groups.Count(g => g.Kind == VisitorKind.StayGuest); // day groups turned away leave the registry
            var count = Stays();
            system.SetOpenToPublic(false);
            system.SetOpenToPublic(true);
            system.Step(world, At(day, 10.0), At(day, 10.0) + 10);
            Assert.AreEqual(count, Stays(), "toggling gives no same-day run after the 06:00 run");
        }

        // --- game-play-open-to-public 1.4: the guarantee counts from the opening day -------------------------------

        [Test]
        public void DaysClosedInTheFirstWeek_GetNoGroup_AndDoNotExtendTheWeek()
        {
            var (system, world) = World(ready: true, beds: 400, open: true);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            var open = Day(11, 3);
            system.Step(world, At(open, 11.0), At(open, 11.0) + 10); // day 1
            Morning(system, world, open + 1); // day 2
            system.SetOpenToPublic(false);
            Morning(system, world, open + 2); // days 3 and 4 closed
            Morning(system, world, open + 3);
            system.SetOpenToPublic(true);
            for (var d = open + 4; d <= open + 9; d++)
            {
                Morning(system, world, d);
            }

            Assert.AreEqual(0, StayGroups(system).Count(g => g.StayStartDay == open + 2 || g.StayStartDay == open + 3), "closed days get no group");
            for (var d = open + 4; d <= open + 6; d++)
            {
                Assert.AreEqual(1, StayGroups(system).Count(g => g.StayStartDay == d), $"guarantee day {d - open + 1}");
            }

            Assert.AreEqual(0, StayGroups(system).Count(g => g.StayStartDay > open + 6), "the week is not extended");
        }

        [Test]
        public void Reopening_InTheSameSeason_RaisesNoSecondNotification()
        {
            var (system, world) = World(ready: true, beds: 40, open: true);
            var raised = new List<Notification>();
            system.Raised += raised.Add;
            system.Step(world, At(Day(11, 3), 11.0), At(Day(11, 3), 11.0) + 10);
            system.SetOpenToPublic(false);
            Morning(system, world, Day(11, 6));
            system.SetOpenToPublic(true);
            for (var d = Day(11, 10); d <= Day(11, 12); d++)
            {
                Morning(system, world, d);
            }

            Assert.AreEqual(1, raised.Count(n => n.Severity == NotificationSeverity.Info), "announced once");
        }
    }
}
