using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// Venue visits on the fake world (game-play-food-drink-catalogue-expansion tasks 4.2, 5.1–5.4): closing times, paid
    /// visits and income, the venue choice, evenings that grow with bars in reach, and the day visitors' stop.
    /// </summary>
    public sealed class VenueVisitTests
    {
        private const byte ToVenue = 2;
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour, long day = -1) => VisitorSystem.At(day < 0 ? Day : day, hour);

        internal static VisitorVenue Venue(int id, string designId, float2 at, bool connected = true, IReadOnlyList<int> partySlopes = null) =>
            new VisitorVenue(id, at, VenueCatalogue.Get(designId).Name, VenueCatalogue.Get(designId),
                DefaultPrices.List.VenueSpendPerVisit(designId), connected, partySlopes);

        private static (VisitorSystem, FixedVisitorWorld) World(int capacity = 400)
        {
            var (system, world) = VisitorSim.HotelWorld(capacity);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            return (system, world);
        }

        private static List<VisitorGroup> Guests(VisitorSystem system, FixedVisitorWorld world, int groups, int size = 4)
        {
            var list = new List<VisitorGroup>();
            for (var i = 0; i < groups; i++)
            {
                list.Add(system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], size, 7, At(19.0, Day - 1)));
            }

            return list;
        }

        /// <summary>Puts <paramref name="v"/> inside venue <paramref name="venue"/> for <paramref name="stop"/> until far in the future.</summary>
        private static void Seat(Visitor v, in VisitorVenue venue, byte stop = VisitorSystem.StopEvening)
        {
            v.State = VisitorState.InVenue;
            v.VenueId = venue.Id;
            v.VenueStop = stop;
            v.Position = venue.Position;
            v.WaitUntil = double.MaxValue;
        }

        /// <summary>Puts <paramref name="v"/> one step from arriving at <paramref name="venue"/>.</summary>
        private static void Arriving(Visitor v, in VisitorVenue venue, byte stop = VisitorSystem.StopEvening)
        {
            v.State = VisitorState.Walking;
            v.WalkPurpose = ToVenue;
            v.VenueId = venue.Id;
            v.VenueStop = stop;
            v.Position = venue.Position;
            v.WalkTarget = venue.Position;
            v.Node = v.Edge = -1;
        }

        // --- 4.2 closing times ------------------------------------------------------------------------------------

        [Test]
        public void ThreeGuestsInADisco_At2059_LeaveAt2100()
        {
            var (system, world) = World();
            var disco = Venue(1, "venue.dancing.disco", VisitorSim.HotelAt + new float2(80f, 0f));
            world.VenueList.Add(disco);
            Guests(system, world, 1, 3);
            foreach (var v in system.Registry.All)
            {
                Seat(v, disco);
            }

            VisitorSim.Run(system, world, At(20.0 + 59.0 / 60.0), At(20.0 + 59.5 / 60.0), 10);
            Assert.AreEqual(3, system.VenueGuests(1), "still inside before 21:00");
            VisitorSim.Run(system, world, At(20.0 + 59.5 / 60.0), At(21.0 + 0.5 / 60.0), 10);
            Assert.AreEqual(0, system.VenueGuests(1), "the Disco is empty at 21:00");
            Assert.IsTrue(system.Registry.All.All(v => v.State != VisitorState.InVenue));
        }

        [Test]
        public void MountainVenues_AreEmptyAfter1600_AndSlopesideVenuesAfter1900()
        {
            var (system, world) = World();
            var hut = Venue(1, "venue.restaurant.alpine-hut", VisitorSim.HotelAt + new float2(0f, 300f));
            var alm = Venue(2, VenueCatalogue.PartyAlmId, VisitorSim.HotelAt + new float2(100f, 300f), true, new[] { 1 });
            world.VenueList.Add(hut);
            world.VenueList.Add(alm);
            Guests(system, world, 2, 3);
            var all = system.Registry.All.ToList();
            for (var i = 0; i < 3; i++)
            {
                Seat(all[i], hut, VisitorSystem.StopLunch);
            }

            VisitorSim.Run(system, world, At(15.9), At(16.02), 10);
            Assert.AreEqual(0, system.VenueGuests(1), "the alpine hut is empty after 16:00");

            for (var i = 3; i < 6; i++)
            {
                Seat(all[i], alm, VisitorSystem.StopParty);
            }

            VisitorSim.Run(system, world, At(18.9), At(18.95), 10);
            Assert.AreEqual(3, system.VenueGuests(2), "partygoers are still there before 19:00");
            VisitorSim.Run(system, world, At(18.95), At(19.02), 10);
            Assert.AreEqual(0, system.VenueGuests(2), "the Party Alm is empty after 19:00");
        }

        // --- 5.1 paid visits and income -----------------------------------------------------------------------------

        [Test]
        public void APizzeriaVisit_RaisesTheBalanceAndItsRevenueTodayBy18()
        {
            var (system, world) = World();
            var pizzeria = Venue(7, VenueCatalogue.PizzeriaId, VisitorSim.HotelAt + new float2(60f, 0f));
            world.VenueList.Add(pizzeria);
            Guests(system, world, 1, 1);
            var v = system.Registry.All.Single();
            var before = world.Received;
            Arriving(v, pizzeria);
            VisitorSim.Run(system, world, At(17.0), At(17.0) + 10, 10);
            Assert.AreEqual(VisitorState.InVenue, v.State);
            Assert.AreEqual(18, world.Received - before, "Tl 18 booked");
            var structure = new StructureRef(StructureKind.Venue, 7);
            var revenue = new CompositeRevenue(new VenueRevenue(system.Income));
            Assert.AreEqual(18, revenue.RevenueTodayTaler(structure));
            Assert.AreEqual(18, revenue.RevenueSeasonTaler(structure));
            Assert.AreEqual(18, new IncomeCategories(system.Income).Get(IncomeCategories.FoodAndDrink).Today);
        }

        [Test]
        public void AVisitorWithoutBudget_PaysNothing_AndDoesNotEnter()
        {
            var (system, world) = World();
            var pizzeria = Venue(7, VenueCatalogue.PizzeriaId, VisitorSim.HotelAt + new float2(60f, 0f));
            world.VenueList.Add(pizzeria);
            var group = Guests(system, world, 1, 1)[0];
            group.Budget = null;
            var v = system.Registry.All.Single();
            var before = world.Received;
            Arriving(v, pizzeria);
            VisitorSim.Run(system, world, At(17.0), At(17.0) + 10, 10);
            Assert.AreNotEqual(VisitorState.InVenue, v.State);
            Assert.AreEqual(before, world.Received);
            Assert.AreEqual(0, system.Income.FoodAndDrinkToday);
        }

        [Test]
        public void The41stVisitor_AtA40SeatPub_IsTurnedAway()
        {
            var (system, world) = World();
            var pub = Venue(3, VenueCatalogue.VillagePubId, VisitorSim.HotelAt + new float2(60f, 0f));
            world.VenueList.Add(pub);
            Assert.AreEqual(40, pub.Seats);
            Guests(system, world, 11, 4);
            var all = system.Registry.All.ToList();
            for (var i = 0; i < 40; i++)
            {
                Seat(all[i], pub);
            }

            Arriving(all[40], pub);
            VisitorSim.Run(system, world, At(17.0), At(17.0) + 10, 10);
            Assert.AreEqual(40, system.VenueGuests(3));
            Assert.AreNotEqual(VisitorState.InVenue, all[40].State, "turned away");
        }

        [Test]
        public void VenueFigures_SurviveSaveAndLoad()
        {
            var (system, world) = World();
            var pizzeria = Venue(7, VenueCatalogue.PizzeriaId, VisitorSim.HotelAt + new float2(60f, 0f));
            world.VenueList.Add(pizzeria);
            Guests(system, world, 1, 2);
            foreach (var v in system.Registry.All)
            {
                Arriving(v, pizzeria);
            }

            VisitorSim.Run(system, world, At(17.0), At(17.0) + 10, 10);
            var s = new SaveSnapshot();
            system.CaptureInto(s);
            var loaded = new VisitorSystem();
            loaded.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(s)));
            var structure = new StructureRef(StructureKind.Venue, 7);
            Assert.AreEqual(36, loaded.Income.FoodAndDrinkToday);
            Assert.AreEqual(36, loaded.Income.FoodAndDrinkSeason);
            Assert.AreEqual(36, loaded.Income.ByVenueToday[structure]);
            Assert.AreEqual(2, loaded.VenueGuests(7), "occupancy follows the saved visitors");
            Assert.IsTrue(loaded.Registry.All.Where(v => v.State == VisitorState.InVenue).All(v => v.VenueVisitsToday == 1));
        }

        [Test]
        public void TwoRunsOfOneDay_FromOneSave_GiveTheSameIncome()
        {
            var (system, world) = World();
            world.VenueList.Add(Venue(1, VenueCatalogue.PizzeriaId, VisitorSim.HotelAt + new float2(60f, 0f)));
            world.VenueList.Add(Venue(2, VenueCatalogue.VillagePubId, VisitorSim.HotelAt + new float2(0f, 90f)));
            Guests(system, world, 6, 4);
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(12.0), 60);
            var s = new SaveSnapshot();
            system.CaptureInto(s);
            var json = SaveFormat.ToJson(s);
            long Evening()
            {
                var run = new VisitorSystem();
                run.RestoreFrom(SaveFormat.FromJson(json));
                VisitorSim.Run(run, world, At(12.0), At(21.5), 30);
                return run.Income.FoodAndDrinkSeason;
            }

            var first = Evening();
            Assert.Greater(first, 0, "guests went out");
            Assert.AreEqual(first, Evening());
        }

        // --- 5.2 the venue choice -----------------------------------------------------------------------------------

        [Test]
        public void ABar12KmAway_IsNeverChosen()
        {
            var (system, world) = World();
            world.VenueList.Add(Venue(1, VenueCatalogue.VillagePubId, VisitorSim.HotelAt + new float2(1200f, 0f)));
            Guests(system, world, 6, 4);
            VisitorSim.Run(system, world, At(15.0), At(21.0), 30, _ =>
            {
                foreach (var v in system.Registry.All)
                {
                    Assert.AreNotEqual(1, v.VenueId, "the far bar is never a target");
                }
            });
        }

        [Test]
        public void NobodyIsInAValleyVenue_Before1630()
        {
            var (system, world) = World();
            world.VenueList.Add(Venue(1, VenueCatalogue.VillagePubId, VisitorSim.HotelAt + new float2(60f, 0f)));
            Guests(system, world, 6, 4);
            var inside = 0;
            VisitorSim.Run(system, world, At(15.0), At(16.5), 10, _ => inside += system.VenueGuests(1));
            Assert.AreEqual(0, inside);
            VisitorSim.Run(system, world, At(16.5), At(18.5), 10, _ => inside += system.VenueGuests(1));
            Assert.Greater(inside, 0, "guests go after 16:30");
        }

        [Test]
        public void TheFirstEveningStop_IsARestaurant_WhenOneIsInReach()
        {
            var (system, world) = World();
            world.VenueList.Add(Venue(1, VenueCatalogue.VillagePubId, VisitorSim.HotelAt + new float2(30f, 0f)));
            world.VenueList.Add(Venue(2, VenueCatalogue.PizzeriaId, VisitorSim.HotelAt + new float2(250f, 0f)));
            Guests(system, world, 8, 4);
            var first = new Dictionary<int, int>();
            VisitorSim.Run(system, world, At(15.0), At(21.0), 10, _ =>
            {
                foreach (var v in system.Registry.All)
                {
                    if (v.State == VisitorState.InVenue && !first.ContainsKey(v.Id))
                    {
                        first[v.Id] = v.VenueId;
                    }
                }
            });

            Assert.Greater(first.Count, 0);
            Assert.IsTrue(first.Values.All(id => id == 2), "dinner first: every first stop is the pizzeria");
        }

        // --- 5.3 evenings that grow with bars in reach ----------------------------------------------------------

        private static (int Visits, long Income, List<double> Starts, bool AllOutBy21) Evening(int bars)
        {
            var (system, world) = World();
            for (var i = 0; i < bars; i++)
            {
                world.VenueList.Add(Venue(i + 1, VenueCatalogue.VillagePubId, VisitorSim.HotelAt + new float2(40f + 30f * i, 50f)));
            }

            Guests(system, world, 12, 4);
            var visits = 0;
            var starts = new List<double>();
            var inside = new HashSet<int>();
            var outBy21 = true;
            VisitorSim.Run(system, world, At(15.0), At(21.0) + 30, 10, t =>
            {
                foreach (var v in system.Registry.All)
                {
                    var now = v.State == VisitorState.InVenue;
                    if (now && inside.Add(v.Id * 1000 + v.VenueVisitsToday))
                    {
                        visits++;
                        starts.Add(VisitorSystem.HourOf(t));
                    }

                    if (now && t >= At(21.0))
                    {
                        outBy21 = false;
                    }
                }
            });

            return (visits, system.Income.FoodAndDrinkToday, starts, outBy21);
        }

        [Test]
        public void SixBarsNearTheHotel_GiveMoreVisitsAndIncome_ThanOneBar()
        {
            var one = Evening(1);
            var six = Evening(6);
            Assert.Greater(six.Visits, one.Visits, "more visits per guest");
            Assert.Greater(six.Income, one.Income, "more Food & drink income");
        }

        [Test]
        public void NoVisitStartsAfter2030_AndEveryGuestHasLeftBy2100()
        {
            var six = Evening(6);
            Assert.Greater(six.Starts.Count, 0);
            Assert.IsTrue(six.Starts.All(h => h <= VenueHours.ValleyLastAdmission + 1.0 / 360.0), "no admission after 20:30");
            Assert.IsTrue(six.AllOutBy21, "everyone has left their venue by 21:00");
        }

        // --- 5.4 the day visitors' stop -------------------------------------------------------------------------

        private static (int Visitors, List<double> LeftAt, bool AllOutBy21) DayGroups(bool pizzeria)
        {
            var (system, world) = World();
            if (pizzeria)
            {
                world.VenueList.Add(Venue(1, VenueCatalogue.PizzeriaId, VisitorSim.LotAt + new float2(0f, 150f)));
            }

            var groups = new List<VisitorGroup>();
            for (var i = 0; i < 12; i++)
            {
                var g = system.Spawn(world, VisitorKind.DayVisitor, world.ParkingLotList[0], 3, 1, At(9.0));
                g.LeaveAt = At(16.6);
                groups.Add(g);
            }

            var visitors = new HashSet<int>();
            var leftAt = new List<double>();
            var present = new HashSet<int>(groups.Select(g => g.Id));
            var outBy21 = true;
            VisitorSim.Run(system, world, At(9.0), At(21.0) + 30, 10, t =>
            {
                foreach (var v in system.Registry.All)
                {
                    if (v.State == VisitorState.InVenue && v.VenueId == 1)
                    {
                        visitors.Add(v.GroupId);
                        if (t >= At(21.0))
                        {
                            outBy21 = false;
                        }
                    }
                }

                foreach (var id in present.ToList())
                {
                    if (system.Registry.FindGroup(id) == null)
                    {
                        present.Remove(id);
                        leftAt.Add(VisitorSystem.HourOf(t));
                    }
                }
            });

            return (visitors.Count, leftAt, outBy21);
        }

        [Test]
        public void APizzeriaByTheLot_GetsSomeDayGroups_WhoLeaveLater()
        {
            var with = DayGroups(true);
            var without = DayGroups(false);
            Assert.Greater(with.Visitors, 0, "some groups visit the pizzeria");
            Assert.Greater(with.LeftAt.Max(), without.LeftAt.Max(), "those groups leave later");
            Assert.IsTrue(with.AllOutBy21, "every day group has left its venue by 21:00");
        }

        [Test]
        public void WithoutVenues_TheLeavingWindowIsUnchanged()
        {
            var without = DayGroups(false);
            Assert.AreEqual(12, without.LeftAt.Count);
            Assert.IsTrue(without.LeftAt.All(h => h < 19.0), "day groups leave in the late afternoon as before");
        }
    }
}
