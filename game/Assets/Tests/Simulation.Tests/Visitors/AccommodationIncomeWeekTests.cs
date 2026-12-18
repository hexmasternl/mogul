using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Saving;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// The automated stand-in for the play-through of game-economy-accommodation-income task 7.1: a new resort (the rich
    /// test world's T-bar with two slopes) builds a Small chalet and a Small guesthouse, opens, and runs the stay-guest
    /// arrivals of its first week at the start reputation. Stay guests must accept the default prices and their stays
    /// must be booked as accommodation income.
    /// </summary>
    public sealed class AccommodationIncomeWeekTests
    {
        private static StructureRef BuildLodging(GameSession session, LodgingType type, LodgingSize size, IEnumerable<float2> spots)
        {
            var design = LodgingCatalogue.Get(type, size);
            var issues = new System.Collections.Generic.HashSet<string>();
            foreach (var spot in spots)
            {
                if (!session.CheckLodging(design, spot, 0f).IsValid)
                {
                    session.Flatten(session.PlanFlatten(spot, 24f));
                }

                var check = session.CheckLodging(design, spot, 0f);
                issues.Add(check.Issue.ToString());
                if (check.IsValid)
                {
                    var built = new BuildLodgingCommand(design.Id, spot, 0f).Execute(session);
                    if (built.Built)
                    {
                        return new StructureRef(StructureKind.Lodging, built.Lodging.Id);
                    }
                }
            }

            Assert.Fail($"no spot for a {size} {type} in the test world: " + string.Join(", ", issues));
            return default;
        }

        private static IEnumerable<float2> Spots(float x0)
        {
            for (var z = 150f; z <= 450f; z += 50f)
            {
                for (var x = x0; x <= x0 + 400f; x += 50f)
                {
                    yield return new float2(x, z);
                }
            }
        }

        [Test]
        public void ANewResort_LetsItsChaletAndGuesthouse_AtDefaultPrices_InTheFirstWeek()
        {
            var session = SaveTestWorld.Rich(out _, out _);
            Mogul.Tests.Slopes.SlopeSaveTests.AddTwoSlopes(session);
            session.BalanceTaler = 50_000_000; // the rich world cannot pay for a chalet and a guesthouse; the week's start balance is set below
            var chalet = BuildLodging(session, LodgingType.Chalet, LodgingSize.Small, Spots(1300f));
            var guesthouse = BuildLodging(session, LodgingType.Guesthouse, LodgingSize.Small, Spots(1900f));
            VisitorSaveTests.BuildALot(session);

            var chaletPrice = session.NightlyPriceOf(chalet);
            var guesthousePrice = session.NightlyPriceOf(guesthouse);
            Assert.AreEqual(40, chaletPrice, "a bare Small chalet asks its default Tl 40");
            Assert.AreEqual(35, guesthousePrice, "a bare Small guesthouse asks its default Tl 35");
            Assert.IsFalse(session.Visitors.Prices.IsSet(chalet) || session.Visitors.Prices.IsSet(guesthouse), "the player never set a price");

            var reputation = session.ResortValue.Reputation.Value;
            Assert.Less(reputation, 35.0, "a new resort; under the old rule every group refused below reputation 35");

            var firstDay = VisitorSim.DayOf(2027, 1, 12);
            session.Calendar.Set(VisitorSystem.At(firstDay, 5.0));
            session.SetOpenToPublic(true);
            var incomeBefore = session.Finance.Season.Of(FinanceCategory.Accommodation);

            var booked = new HashSet<VisitorGroup>();

            for (var day = firstDay; day < firstDay + 7; day++)
            {
                session.Visitors.Step(session.VisitorWorld, VisitorSystem.At(day, 5.9), VisitorSystem.At(day, 6.1));
                foreach (var group in session.Visitors.Registry.Groups)
                {
                    if (group.Kind == VisitorKind.StayGuest && group.HomeKind == VisitorHomeKind.Lodging
                                                           && (group.HomeId == chalet.Id || group.HomeId == guesthouse.Id))
                    {
                        booked.Add(group);
                    }
                }
            }

            var refusals = session.Visitors.Refusals.CountOn(chalet, firstDay + 6, 7) + session.Visitors.Refusals.CountOn(guesthouse, firstDay + 6, 7);
            var income = session.Finance.Season.Of(FinanceCategory.Accommodation) - incomeBefore;
            Debug.Log($"First week at reputation {reputation:0.0}: {booked.Count} stay groups booked the chalet or guesthouse, {refusals} refused; " +
                      $"accommodation income Tl {income}");

            Assert.Greater(booked.Count, 0, "stay guests accept the default prices in the first week");
            foreach (var group in booked)
            {
                var expected = group.HomeId == chalet.Id ? chaletPrice : guesthousePrice;
                Assert.AreEqual(expected, group.NightlyPriceTaler, "booked at the default price");
            }

            Assert.Greater(income, 0L, "the stays are booked as accommodation income in the finance records");
        }
    }
}
