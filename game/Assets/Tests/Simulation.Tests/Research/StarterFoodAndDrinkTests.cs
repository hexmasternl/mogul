using System.Linq;
using Mogul.Simulation.Progression;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Lifts;
using Mogul.Tests.Maintenance;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Research
{
    /// <summary>
    /// Two restaurants and two bars in the start set (game-play-starter-food-and-drink task 2.1, research-tree
    /// "Start set" and "Shipped tree content").
    /// </summary>
    public sealed class StarterFoodAndDrinkTests
    {
        private const string VillageDining = "research.hospitality.village-dining";
        private const string ApresSki = "research.hospitality.apres-ski";
        private const string Gasthof = "venue.restaurant.regular";
        private const string BurgerShack = "venue.restaurant.burger-shack";
        private const string SchnappsHuette = "venue.bar.schnapps-huette";

        private static readonly string[] StartVenues = { Gasthof, BurgerShack, VenueCatalogue.VillagePubId, SchnappsHuette };
        private static readonly string[] MovedVenues = { BurgerShack, VenueCatalogue.VillagePubId, SchnappsHuette };

        private static GameSession NewSession()
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            return new GameSession(terrain, terrain.RemovedTrees);
        }

        [Test]
        public void NewGame_HasTheFourStartVenues_AndEveryOtherVenueLocked()
        {
            // research-tree "Food and drink at the start".
            var session = NewSession();
            foreach (var d in VenueCatalogue.Buildable)
            {
                var expected = StartVenues.Contains(d.Id);
                Assert.AreEqual(expected, session.IsUnlocked(d.Id), d.Id + (expected ? " is in the start set" : " is locked"));
                Assert.AreEqual(expected, session.Research.LockingProject(d.Id) == null, d.Id);
            }
        }

        [Test]
        public void NewGame_HasTheBarFeature()
        {
            var features = NewSession().Features;
            Assert.IsTrue(features.IsAvailable(Features.Bar));
            Assert.IsTrue(features.IsAvailable(Features.Restaurant));
        }

        [Test]
        public void InventingVillageDining_UnlocksItsFourDesigns()
        {
            // research-tree "Village dining after the start venues moved".
            var session = NewSession();
            var designs = new[] { "venue.restaurant.schnitzel-paradise", "venue.bar.lounge", VenueCatalogue.PizzeriaId, "venue.restaurant.creperie" };
            Assert.IsTrue(designs.All(id => !session.IsUnlocked(id)));
            Assert.IsTrue(session.Research.Invent(VillageDining));
            foreach (var id in designs)
            {
                Assert.IsTrue(session.IsUnlocked(id), id);
            }

            Assert.AreEqual("Schnitzel Paradise, Lounge Bar, Pizzeria and Crêperie", session.Research.Find(VillageDining).UnlocksText);
        }

        [Test]
        public void InventingApresSki_UnlocksItsFourDesigns()
        {
            // research-tree "Après-ski after the start venues moved".
            var session = NewSession();
            var designs = new[] { "venue.bar.apres-ski", "venue.dancing.disco", "venue.bar.karaoke", VenueCatalogue.IglooBarId };
            Assert.IsTrue(session.Research.Invent(VillageDining));
            Assert.IsTrue(designs.All(id => !session.IsUnlocked(id)));
            Assert.IsTrue(session.Research.Invent(ApresSki));
            foreach (var id in designs)
            {
                Assert.IsTrue(session.IsUnlocked(id), id);
            }

            Assert.AreEqual("Après-ski Bar, Disco, Karaoke Bar and Igloo Bar", session.Research.Find(ApresSki).UnlocksText);
        }

        [Test]
        public void SavedGame_WithNeitherNodeInvented_LoadsWithTheThreeDesignsBuildable_AndThePizzeriaLocked()
        {
            // research-tree "Start venues in an older save": the start set is not saved, so it comes from the data.
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var session = GameSession.FromMap(field.Clone(), new MapCover());
            session.InPlayArea = _ => true;
            session.AddVenue(Gasthof, new float2(600f, 150f));
            Assert.AreEqual(0, session.Research.Invented.Count);

            var loaded = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), field, new MapCover());
            AssertStartVenuesBuildable(loaded);
        }

        [Test]
        public void PreResearchSave_WithAVillagePub_LoadsWithTheThreeDesignsBuildable_AndThePizzeriaLocked()
        {
            // A format-14 save (no research data) with a Village Pub built: the pub no longer implies Village dining
            // (design "Save edge case"); it stays built and the other start venues are buildable.
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var session = GameSession.FromMap(field.Clone(), new MapCover());
            session.InPlayArea = _ => true;
            session.AddVenue(VenueCatalogue.VillagePubId, new float2(600f, 150f));

            var body = JObject.Parse(SaveFormat.ToJson(session.Capture()));
            body.Remove("Research");
            body = Migrations.Run(body, 14);
            var snapshot = body.ToObject<SaveSnapshot>(JsonSerializer.Create(SaveFormat.Settings));
            var loaded = GameSession.Restore(snapshot, field, new MapCover());

            Assert.AreEqual(1, loaded.Venues.Count, "the pub stays built");
            AssertStartVenuesBuildable(loaded);
        }

        private static void AssertStartVenuesBuildable(GameSession loaded)
        {
            Assert.IsFalse(loaded.Research.IsInvented(VillageDining));
            Assert.IsFalse(loaded.Research.IsInvented(ApresSki));
            foreach (var id in MovedVenues)
            {
                Assert.IsTrue(loaded.IsUnlocked(id), id);
            }

            Assert.IsFalse(loaded.IsUnlocked(VenueCatalogue.PizzeriaId));
            Assert.AreEqual(VillageDining, loaded.Research.LockingProject(VenueCatalogue.PizzeriaId).Id);
        }
    }
}
