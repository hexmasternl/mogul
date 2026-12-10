using System.IO;
using System.Linq;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Accommodation.Options;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Saving
{
    /// <summary>
    /// lodging-guests "Lodging is saved" and visitor-arrivals "Stay groups have a budget" (older save), format 21
    /// (game-play-chalets-guesthouses-hostels task 7.1).
    /// </summary>
    public sealed class LodgingSaveTests
    {
        private static GameSession Fresh() => GameSession.FromMap(SaveTestWorld.BaseField().Clone(), SaveTestWorld.Cover());

        /// <summary>
        /// A Small guesthouse at the first valid spot of the save world (play-area check lifted for the build only), with
        /// a sauna, a price of Tl 42 and a group of 4 staying 5 nights. Returns the guesthouse.
        /// </summary>
        public static StructureRef AddGuesthouse(GameSession session)
        {
            var design = LodgingCatalogue.Get(LodgingType.Guesthouse, LodgingSize.Small);
            var inPlayArea = session.InPlayArea;
            session.InPlayArea = _ => true;
            try
            {
                for (var z = 200f; z <= 1500f; z += 30f)
                {
                    for (var x = 600f; x <= 2400f; x += 30f)
                    {
                        var at = new float2(x, z);
                        if (!session.CheckLodging(design, at, 20f).IsValid)
                        {
                            continue;
                        }

                        session.BalanceTaler = System.Math.Max(session.BalanceTaler, 1_000_000); // the guesthouse and its sauna
                        var result = new BuildLodgingCommand(design.Id, at, 20f).Execute(session);
                        Assert.IsTrue(result.Built, result.Affordability.ToString());
                        var guesthouse = new StructureRef(StructureKind.Lodging, result.Lodging.Id);
                        Assert.AreEqual(OptionChangeKind.Enabled, new EnableOptionCommand(guesthouse, AccommodationOption.Sauna).Execute(session).Kind);
                        session.SetNightlyPrice(guesthouse, 42);
                        var world = session.VisitorWorld;
                        var home = world.Accommodations.First(h => h.Kind == VisitorHomeKind.Lodging && h.Id == guesthouse.Id);
                        session.Visitors.Spawn(world, VisitorKind.StayGuest, home, 4, 5, session.Calendar.GameSeconds);
                        return guesthouse;
                    }
                }
            }
            finally
            {
                session.InPlayArea = inPlayArea;
            }

            Assert.Fail("no spot for a guesthouse on the save world");
            return default;
        }

        [Test]
        public void RoundTrip_KeepsTheGuesthouse_ItsSauna_PriceAndGuests()
        {
            var session = Fresh();
            var guesthouse = AddGuesthouse(session);
            var built = session.Lodging.Find(guesthouse.Id);
            var group = session.Visitors.Registry.Groups.First(g => g.HomeKind == VisitorHomeKind.Lodging);
            var day = VisitorSystem.DayOf(session.Calendar.GameSeconds);

            var restored = Fresh();
            restored.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())));

            Assert.AreEqual(1, restored.Lodging.Count);
            var back = restored.Lodging.Find(guesthouse.Id);
            Assert.IsNotNull(back);
            Assert.AreEqual(built.DesignId, back.DesignId);
            Assert.AreEqual(built.Centre, back.Centre);
            Assert.AreEqual(built.YawDegrees, back.YawDegrees);
            Assert.AreEqual(built.FloorAltitude, back.FloorAltitude);
            Assert.AreEqual(built.Poles.Length, back.Poles.Length);
            for (var i = 0; i < built.Poles.Length; i++)
            {
                Assert.AreEqual(built.Poles[i].WorldPosition, back.Poles[i].WorldPosition);
                Assert.AreEqual(built.Poles[i].Length, back.Poles[i].Length);
            }

            Assert.IsTrue(restored.AccommodationOptions.Of(guesthouse).IsEnabled(AccommodationOption.Sauna), "sauna enabled");
            Assert.AreEqual(42, restored.NightlyPriceOf(guesthouse));
            Assert.AreEqual(4, restored.Visitors.GuestsOn(VisitorHomeKind.Lodging, guesthouse.Id, day), "the same 4 guests");
            Assert.AreEqual(session.StarsOf(guesthouse).Stars, restored.StarsOf(guesthouse).Stars);
            Assert.AreEqual(session.NightlyValueOf(guesthouse), restored.NightlyValueOf(guesthouse), 1e-9);
            Assert.AreEqual(session.RunningCostPerHourTaler(guesthouse), restored.RunningCostPerHourTaler(guesthouse), 1e-9);
            Assert.AreEqual(session.BuildDates.Of(guesthouse), restored.BuildDates.Of(guesthouse));
            var groupBack = restored.Visitors.Registry.Groups.First(g => g.Id == group.Id);
            Assert.IsTrue(group.Budget.HasValue);
            Assert.AreEqual(group.Budget, groupBack.Budget, "the budget is saved");
            Assert.AreEqual(guesthouse.Id + 1, NextIdAfterBuilding(restored), "ids continue after the highest");
        }

        private static int NextIdAfterBuilding(GameSession session)
        {
            session.InPlayArea = _ => true;
            var design = LodgingCatalogue.Get(LodgingType.Chalet, LodgingSize.Small);
            for (var z = 200f; z <= 1500f; z += 30f)
            {
                for (var x = 600f; x <= 2400f; x += 30f)
                {
                    var result = new BuildLodgingCommand(design.Id, new float2(x, z), 0f).Execute(session);
                    if (result.Built)
                    {
                        return result.Lodging.Id;
                    }
                }
            }

            Assert.Fail("no spot for a chalet");
            return 0;
        }

        [Test]
        public void AnOlderSave_GivesAStayGroupInALuxuriousHotel_TheSameBudgetEveryLoad()
        {
            var session = Fresh();
            var hotel = session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Luxurious), 18, new float2(1000f, 200f));
            var world = session.VisitorWorld;
            var home = world.Accommodations.First(h => h.Kind == VisitorHomeKind.Hotel && h.Id == hotel.Id);
            var group = session.Visitors.Spawn(world, VisitorKind.StayGuest, home, 2, 7, session.Calendar.GameSeconds);

            // The body as format 20 wrote it: no lodging list, no group budgets.
            var body = JObject.Parse(SaveFormat.ToJson(session.Capture()));
            body.Remove("Lodging");
            foreach (var g in (JArray)body["Visitors"]["Groups"])
            {
                ((JObject)g).Remove("Budget");
            }

            var older = Migrations.Run(body, 20).ToString();
            var first = Fresh();
            first.RestoreFrom(SaveFormat.FromJson(older));
            var second = Fresh();
            second.RestoreFrom(SaveFormat.FromJson(older));

            var a = first.Visitors.Registry.Groups.First(g => g.Id == group.Id).Budget;
            var b = second.Visitors.Registry.Groups.First(g => g.Id == group.Id).Budget;
            Assert.IsTrue(a.HasValue);
            Assert.AreEqual(a, b, "the same budget both times");
            Assert.IsTrue(a == VisitorBudget.Premium || a == VisitorBudget.Luxury, a.ToString());
            Assert.AreEqual(0, first.Lodging.Count);
        }

        [Test]
        public void TheVersion20Fixture_LoadsWithNoLodging_AndStayGroupsGetBudgets()
        {
            var (_, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v20.mgl")));
            Assert.IsEmpty(snapshot.Lodging);
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.AreEqual(0, session.Lodging.Count);
            var stay = session.Visitors.Registry.Groups.Where(g => g.Kind == VisitorKind.StayGuest).ToList();
            Assert.IsNotEmpty(stay);
            foreach (var g in stay)
            {
                Assert.IsTrue(g.Budget.HasValue, "group " + g.Id);
            }

            Assert.IsTrue(session.Visitors.Registry.Groups.Where(g => g.Kind == VisitorKind.DayVisitor).All(g => g.Budget == Mogul.Simulation.Economy.ResortValue.VisitorBudget.Standard));
        }
    }
}
