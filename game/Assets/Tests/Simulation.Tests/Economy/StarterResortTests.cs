using System.Linq;
using Mogul.Editor.Balance;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Research;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Economy
{
    /// <summary>
    /// The reference starter resort (starter-resort-economy "Reference starter resort" and "Built through the normal
    /// rules"; game-economy-early-game-balance 1.1, 1.2): its contents, its price and its placement on the shipped map.
    /// </summary>
    public sealed class StarterResortTests
    {
        /// <summary>A T-bar top station spot on the lower slopes whose line is too steep for a tow lift (over 30°).</summary>
        public static readonly float2 TooSteepTop = new float2(1600f, 860f);

        [Test]
        public void Contents_ListsTheLiftsSlopesBuildingsAndOneMechanic()
        {
            var resort = StarterResort.Reference;
            var buttons = resort.OfKind(StarterPartKind.ButtonLift).ToList();
            Assert.AreEqual(2, buttons.Count, "two Button lifts");
            Assert.IsTrue(buttons.All(b => b.LengthM == 400f), "of 400 m");
            var tbars = resort.OfKind(StarterPartKind.TBar).ToList();
            Assert.AreEqual(1, tbars.Count, "one T-bar");
            Assert.AreEqual(640f, tbars[0].LengthM, "of 640 m");
            var slopes = resort.OfKind(StarterPartKind.Slope).ToList();
            Assert.AreEqual(4, slopes.Count, "four slopes");
            Assert.IsTrue(slopes.All(s => s.LengthM == 600f), "of 600 m");
            Assert.AreEqual(1, resort.OfKind(StarterPartKind.ParkingLot).Count(), "one default Parking lot");
            Assert.AreEqual(1, resort.OfKind(StarterPartKind.Road).Count(), "with its road to the main road");
            Assert.AreEqual(1, resort.OfKind(StarterPartKind.PassOffice).Count(), "one Lift pass office");
            Assert.AreEqual(1, resort.OfKind(StarterPartKind.Apartment).Count(), "one Small Regular apartment");
            Assert.AreEqual(1, resort.Mechanics, "one mechanic");
            Assert.AreEqual(1, resort.OfKind(StarterPartKind.Garage).Count(), "the garage the mechanic is hired at");
            Assert.AreEqual(ResearchBudget.None, resort.Research);
            Assert.AreEqual(12, resort.Parts.Count, "nothing else");
        }

        [Test]
        public void Affordable_AtMost80PercentOfTheStart_AsPlayersPayIt()
        {
            var session = StarterResortBuilder.NewGame();
            var start = session.Ledger.BalanceTaler;
            var build = StarterResortBuilder.Build(session, StarterResort.Reference);
            TestContext.WriteLine($"starter resort Tl {build.TotalTaler:N0} of Tl {start:N0} ({100.0 * build.TotalTaler / start:0.0} %): "
                                  + string.Join(", ", build.PaidTaler.Select(p => p.Key + " " + p.Value)));
            Assert.AreEqual(session.Balance.Start.BalanceTaler, start, "a new game starts with the shipped balance");
            Assert.LessOrEqual(build.TotalTaler * 100, start * 80, "at most 80 % of the start");
            Assert.AreEqual(build.TotalTaler, session.Finance.Today.Of(FinanceCategory.Construction), "every price was charged as construction");
        }

        [Test]
        public void ValidPlacements_EveryPartIsAcceptedAndCharged()
        {
            var session = StarterResortBuilder.NewGame();
            var start = session.Ledger.BalanceTaler;
            var resort = StarterResort.Reference;
            var build = StarterResortBuilder.Build(session, resort);

            Assert.AreEqual(3, session.Lifts.TowLifts.Count, "three tow lifts");
            Assert.AreEqual(4, session.SlopeNetwork.Slopes.Count, "four slopes");
            Assert.AreEqual(1, session.ParkingLots.All.Count, "one parking lot");
            Assert.IsTrue(session.IsLotConnected(session.ParkingLots.All[0]), "connected to the main road");
            Assert.AreEqual(1, session.Amenities.All.Count, "the Lift pass office");
            Assert.AreEqual(1, session.Apartments.All.Count, "the apartment");
            Assert.AreEqual(1, session.Mechanics.Count, "the mechanic");
            Assert.IsTrue(session.VisitorWorld.Network.HasSkiLoop, "the lifts and slopes make a ski loop");
            Assert.AreEqual(1, session.VisitorWorld.ParkingLots.Count, "day visitors can park");

            foreach (var part in resort.Parts.Where(p => p.Kind != StarterPartKind.Garage))
            {
                Assert.Greater(build.PaidTaler[part.Name], 0L, part.Name + " was charged");
            }

            foreach (var part in resort.Parts.Where(p => p.IsLift))
            {
                Assert.AreEqual(part.LengthM, build.LengthM[part.Name], part.LengthM * 0.05f, part.Name + " is about its nominal length");
            }

            foreach (var part in resort.OfKind(StarterPartKind.Slope))
            {
                Assert.AreEqual(part.LengthM, build.LengthM[part.Name], part.LengthM * 0.15f, part.Name + " is about its nominal length");
            }

            Assert.AreEqual(start - build.TotalTaler - session.Mechanics.WagePerDayTaler, session.Ledger.BalanceTaler,
                "the balance paid every part and the mechanic's first day");
        }

        [Test]
        public void MapChanged_ATooSteepTBarTop_FailsNamingTheTBarAndTheReason()
        {
            var resort = StarterResort.Reference;
            var tbar = resort.Part(StarterResort.TBarName);
            var moved = resort.With(tbar.At(tbar.Points[0], TooSteepTop));
            var e = Assert.Throws<StarterResortBuildException>(() => StarterResortBuilder.Build(StarterResortBuilder.NewGame(), moved));
            StringAssert.Contains("T-bar", e.Message);
            StringAssert.Contains("too steep", e.Message);
            Assert.AreEqual(StarterResort.TBarName, e.Part.Name);
        }
    }
}
