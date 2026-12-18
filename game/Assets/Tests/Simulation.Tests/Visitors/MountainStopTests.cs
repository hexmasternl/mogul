using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// The mountain lunch stop and the slopeside parties on the fake loop (game-play-food-drink-catalogue-expansion tasks
    /// 5.5, 6.1, 6.2): slope 1 runs from (1000, 908) down to (1000, 290); venues stand beside it.
    /// </summary>
    public sealed class MountainStopTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour, long day = -1) => VisitorSystem.At(day < 0 ? Day : day, hour);

        /// <summary>40 m east of the slope's centre line, half way down.</summary>
        private static readonly float2 Beside = new float2(1040f, 600f);

        private static (VisitorSystem, FixedVisitorWorld) World()
        {
            var (system, world) = VisitorSim.HotelWorld(400);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            return (system, world);
        }

        private static void Guests(VisitorSystem system, FixedVisitorWorld world, int groups)
        {
            for (var i = 0; i < groups; i++)
            {
                system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 4, 7, At(19.0, Day - 1));
            }
        }

        /// <summary>Entries into venue <paramref name="venueId"/> as (visitor, hour, stop kind), and whether anyone was inside at <paramref name="emptyFrom"/> or later.</summary>
        private static (List<(int Visitor, double Hour, byte Stop)> Entries, bool InsideLate) Watch(VisitorSystem system, IVisitorWorld world,
            int venueId, long from, long to, long emptyFrom)
        {
            var entries = new List<(int, double, byte)>();
            var inside = new HashSet<int>();
            var late = false;
            VisitorSim.Run(system, world, from, to, 10, t =>
            {
                foreach (var v in system.Registry.All)
                {
                    var now = v.State == VisitorState.InVenue && v.VenueId == venueId;
                    if (now && inside.Add(v.Id))
                    {
                        entries.Add((v.Id, VisitorSystem.HourOf(t), v.VenueStop));
                    }
                    else if (!now)
                    {
                        inside.Remove(v.Id);
                    }

                    late |= now && t >= emptyFrom;
                }
            });

            return (entries, late);
        }

        // --- 5.5 the lunch stop -------------------------------------------------------------------------------------

        [Test]
        public void Skiers_StopForLunchAtAnAlpineHutBesideABusySlope_AndPay()
        {
            var (system, world) = World();
            world.VenueList.Add(VenueVisitTests.Venue(1, "venue.restaurant.alpine-hut", Beside));
            Guests(system, world, 10);
            var (entries, _) = Watch(system, world, 1, At(19.0, Day - 1), At(16.0), At(16.0));
            Assert.Greater(entries.Count, 0, "some skiers stop for lunch");
            Assert.IsTrue(entries.All(e => e.Stop == VisitorSystem.StopLunch));
            Assert.Greater(system.Income.FoodAndDrinkToday, 0, "they pay");
            Assert.AreEqual(entries.Count * DefaultPrice("venue.restaurant.alpine-hut"), system.Income.FoodAndDrinkToday);
        }

        [Test]
        public void NobodyStopsTwiceADay_OrAt1500()
        {
            var (system, world) = World();
            system.Tuning.LunchChance = 1f;
            world.VenueList.Add(VenueVisitTests.Venue(1, "venue.restaurant.alpine-hut", Beside));
            Guests(system, world, 10);
            var (entries, _) = Watch(system, world, 1, At(19.0, Day - 1), At(16.0), At(16.0));
            Assert.Greater(entries.Count, 0);
            Assert.AreEqual(entries.Count, entries.Select(e => e.Visitor).Distinct().Count(), "one lunch a day each");
            Assert.IsTrue(entries.All(e => e.Hour >= VenueHours.LunchFrom && e.Hour < VenueHours.LunchTo + 1.0 / 360.0), "lunch only 11:30–14:00");
        }

        [Test]
        public void TheHomewardTime_IsUnchanged()
        {
            double LastHome(bool hut)
            {
                var (system, world) = World();
                if (hut)
                {
                    world.VenueList.Add(VenueVisitTests.Venue(1, "venue.restaurant.alpine-hut", Beside));
                }

                Guests(system, world, 10);
                var last = 0.0;
                VisitorSim.Run(system, world, At(19.0, Day - 1), At(15.0), 30);
                VisitorSim.Run(system, world, At(15.0), At(20.0), 10, t =>
                {
                    if (system.Registry.All.Any(v => v.State != VisitorState.InAccommodation && v.VenueId < 0))
                    {
                        last = VisitorSystem.HourOf(t);
                    }
                });
                return last;
            }

            Assert.AreEqual(LastHome(false), LastHome(true), 0.25, "everyone is home at about the same time");
        }

        // --- 6.1 parties --------------------------------------------------------------------------------------------

        [Test]
        public void Skiers_StopAtAConnectedPartyAlm_After1600_NotAt1530_AndNobodyIsLeftAt1900()
        {
            var (system, world) = World();
            system.Tuning.PartyChance = 1f;
            world.VenueList.Add(VenueVisitTests.Venue(2, VenueCatalogue.PartyAlmId, Beside + new float2(15f, 0f), true, new[] { 1 }));
            Guests(system, world, 10);
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(15.0), 30);
            var incomeBefore = system.Income.FoodAndDrinkToday;
            var (entries, late) = Watch(system, world, 2, At(15.0), At(20.0), At(19.0) + 20);
            var parties = entries.Where(e => e.Stop == VisitorSystem.StopParty).ToList();
            Assert.Greater(parties.Count, 0, "skiers stop for the party");
            Assert.IsTrue(parties.All(e => e.Hour >= VenueHours.PartyOpens && e.Hour < VenueHours.PartyLastStop + 1.0 / 360.0), "16:00–18:30 only");
            Assert.IsFalse(late, "nobody is left at 19:00");
            Assert.AreEqual(entries.Count * DefaultPrice(VenueCatalogue.PartyAlmId), system.Income.FoodAndDrinkToday - incomeBefore, "they pay on arrival");

            var partygoers = parties.Select(e => e.Visitor).ToHashSet();
            Assert.IsTrue(system.Registry.All.Where(v => partygoers.Contains(v.Id)).All(v => v.State == VisitorState.InAccommodation),
                "partygoers ski down and walk home");
        }

        [Test]
        public void ADayVisitorPartygoer_DrivesOffAfterComingDown()
        {
            var (system, world) = World();
            system.Tuning.PartyChance = 1f;
            world.VenueList.Add(VenueVisitTests.Venue(2, VenueCatalogue.PartyAlmId, Beside + new float2(15f, 0f), true, new[] { 1 }));
            var groups = new List<VisitorGroup>();
            for (var i = 0; i < 10; i++)
            {
                var g = system.Spawn(world, VisitorKind.DayVisitor, world.ParkingLotList[0], 3, 1, At(9.0));
                g.LeaveAt = At(17.5);
                groups.Add(g);
            }

            var partied = new HashSet<int>();
            VisitorSim.Run(system, world, At(9.0), At(20.5), 10, _ =>
            {
                foreach (var v in system.Registry.All)
                {
                    if (v.State == VisitorState.InVenue && v.VenueStop == VisitorSystem.StopParty && groups.Any(g => g.Id == v.GroupId))
                    {
                        partied.Add(v.GroupId); // our groups only: a generated group may stay overnight
                    }
                }
            });

            Assert.Greater(partied.Count, 0, "some day visitors party");
            Assert.IsTrue(partied.All(id => system.Registry.FindGroup(id) == null), "their cars have left");
        }

        // --- 6.2 the broken connection and saving ------------------------------------------------------------------

        [Test]
        public void AnUnconnectedAlm_HasNoParty_AndReconnectingRestoresIt()
        {
            var (system, world) = World();
            system.Tuning.PartyChance = 1f;
            world.VenueList.Add(VenueVisitTests.Venue(2, VenueCatalogue.PartyAlmId, Beside + new float2(15f, 0f), false));
            Guests(system, world, 10);
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(15.0), 30);
            var (entries, _) = Watch(system, world, 2, At(15.0), At(19.5), At(19.5));
            Assert.AreEqual(0, entries.Count(e => e.Stop == VisitorSystem.StopParty), "no party while unconnected");

            world.VenueList[0] = VenueVisitTests.Venue(2, VenueCatalogue.PartyAlmId, Beside + new float2(15f, 0f), true, new[] { 1 });
            VisitorSim.Run(system, world, At(19.5), At(15.0, Day + 1), 30);
            var (again, _) = Watch(system, world, 2, At(15.0, Day + 1), At(19.5, Day + 1), At(19.5, Day + 1));
            Assert.Greater(again.Count(e => e.Stop == VisitorSystem.StopParty), 0, "reconnected: the party is back");
        }

        [Test]
        public void APartygoerWhoseSlopeIsGone_WalksDownHome()
        {
            var (system, world) = World();
            var alm = VenueVisitTests.Venue(2, VenueCatalogue.PartyAlmId, Beside + new float2(15f, 0f), true, new[] { 1 });
            world.VenueList.Add(alm);
            Guests(system, world, 1);
            var v = system.Registry.All.First();
            v.State = VisitorState.InVenue;
            v.VenueId = 2;
            v.VenueStop = VisitorSystem.StopParty;
            v.StopSlopeId = 99; // no such slope any more
            v.Position = alm.Position;
            v.WaitUntil = At(18.0);
            VisitorSim.Run(system, world, At(17.9), At(18.05), 10);
            Assert.AreEqual(VisitorState.Walking, v.State, "walking down");
            Assert.AreEqual(VisitorSim.HotelAt, v.WalkTarget, "to their home");
        }

        [Test]
        public void ASaveAt1730_With30Partygoers_LoadsWithTheSamePartygoersAndLeavingTimes()
        {
            var (system, world) = World();
            var alm = VenueVisitTests.Venue(2, VenueCatalogue.PartyAlmId, Beside + new float2(15f, 0f), true, new[] { 1 });
            world.VenueList.Add(alm);
            Guests(system, world, 8);
            var party = system.Registry.All.Take(30).ToList();
            var i = 0;
            foreach (var v in party)
            {
                v.State = VisitorState.InVenue;
                v.VenueId = 2;
                v.VenueStop = VisitorSystem.StopParty;
                v.StopSlopeId = 1;
                v.Along = 300f;
                v.Position = alm.Position;
                v.WaitUntil = At(18.0 + 0.03 * i++);
            }

            var s = new SaveSnapshot();
            system.CaptureInto(s);
            var loaded = new VisitorSystem();
            loaded.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(s)));
            Assert.AreEqual(30, loaded.VenueGuests(2));
            foreach (var v in party)
            {
                var w = loaded.Registry.Find(v.Id);
                Assert.AreEqual(VisitorState.InVenue, w.State);
                Assert.AreEqual(VisitorSystem.StopParty, w.VenueStop);
                Assert.AreEqual(1, w.StopSlopeId);
                Assert.AreEqual(v.WaitUntil, w.WaitUntil, "the leaving time");
            }
        }

        [Test]
        public void PartyLeavingTimes_LieBetween1700AndTheClose()
        {
            var (system, world) = World();
            system.Tuning.PartyChance = 1f;
            world.VenueList.Add(VenueVisitTests.Venue(2, VenueCatalogue.PartyAlmId, Beside + new float2(15f, 0f), true, new[] { 1 }));
            Guests(system, world, 10);
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(15.0), 30);
            var leaving = new List<double>();
            VisitorSim.Run(system, world, At(15.0), At(18.5), 10, _ =>
            {
                foreach (var v in system.Registry.All)
                {
                    if (v.State == VisitorState.InVenue && v.VenueStop == VisitorSystem.StopParty)
                    {
                        leaving.Add(v.WaitUntil);
                    }
                }
            });

            Assert.Greater(leaving.Count, 0);
            Assert.IsTrue(leaving.All(t => t >= At(17.0) && t <= At(19.0)));
        }

        private static long DefaultPrice(string id) => Mogul.Simulation.Economy.DefaultPrices.List.VenueSpendPerVisit(id);
    }
}
