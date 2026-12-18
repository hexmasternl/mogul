using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Accommodation;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Services.Retail;
using Mogul.Tools.Services;
using Mogul.UI.Build;
using Mogul.UI.Build.Apartment;
using Mogul.UI.Build.Services;
using Mogul.UI.Build.TowLift;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tests.Hud
{
    /// <summary>
    /// Every element a build picker offers has a rendered thumbnail (game-ui-build-cards task 2.3, design §6, spec
    /// build-thumbnails): the pickers are built from their real catalogues and each card's picture id is looked up in
    /// the shipped thumbnail set; a missing one fails with its id, like the price list check.
    /// </summary>
    public sealed class BuildThumbnailCoverageTests
    {
        public const string TowPickerPath = "Assets/Mogul/UI/Build/TowLift/TowLiftTypePicker.uxml";
        public const string AccommodationPickerPath = "Assets/Mogul/UI/Build/Apartment/ApartmentDesignPicker.uxml";
        public const string ServicePickerPath = "Assets/Mogul/UI/Build/Services/ServicePicker.uxml";
        public const string SetPath = "Assets/Mogul/UI/Resources/UI/BuildThumbnails.asset";
        public const string VenuePickerPath = "Assets/Mogul/UI/Build/FoodAndDrink/VenuePicker.uxml";

        [TearDown]
        public void Restore() => BuildThumbnails.Use(null);

        private static VisualTreeAsset Load(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }

        /// <summary>The picture ids of every card the three pickers show, built from the catalogues they are built from.</summary>
        public static List<(string Picker, string Name, string Id)> OfferedCards()
        {
            var cards = new List<(string, string, string)>();
            var lifts = new TowLiftTypePicker(Load(TowPickerPath), TowLiftCatalogue.All, GondolaLiftCatalogue.All, CableCarCatalogue.All, null,
                Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.All, Mogul.Simulation.Lifts.Detachable.DetachableLiftCatalogue.All);
            cards.AddRange(lifts.Cards.Select(c => (BuildPickerElements.Lifts, c.Data.Name, c.Data.ThumbnailId)));

            var accommodation = new ApartmentDesignPicker(Load(AccommodationPickerPath), AccommodationDesign.All);
            cards.AddRange(accommodation.BuildCards.Select(c => (BuildPickerElements.Accommodation, c.Data.Name, c.Data.ThumbnailId)));

            // The Services picker's cards in the tool's order: buildings, parking lot, then the ski school and retail modes.
            var serviceCards = ServicePicker.CardsFor(ServiceBuildingCatalogue.All)
                .Append(ServiceBuildTool.ParkingLotCard)
                .Append(ServiceBuildTool.LargeParkingLotCard)
                .Append(SkiSchoolIssueText.GardenCard())
                .Append(SkiSchoolIssueText.SchoolCard(true))
                .Concat(RetailCatalogue.All.Select(d => RetailIssueText.Card(d, DefaultPrices.List.Building(d.Id).BuildTaler)))
                .Concat(AmenityCatalogue.All.Select(d => AmenityIssueText.Card(d, 0)));
            var services = new ServicePicker(Load(ServicePickerPath), serviceCards);
            cards.AddRange(services.BuildCards.Select(c => (BuildPickerElements.Services, c.Data.Name, c.Data.ThumbnailId)));

            // The Food & drink picker holds the cards of all three tabs (game-play-food-drink-catalogue-expansion 7.4).
            var venues = new Mogul.UI.Build.FoodAndDrink.VenuePicker(Load(VenuePickerPath));
            foreach (var group in new[] { Mogul.Simulation.Services.FoodAndDrink.VenueBuildGroup.Restaurants,
                         Mogul.Simulation.Services.FoodAndDrink.VenueBuildGroup.BarsAndClubs, Mogul.Simulation.Services.FoodAndDrink.VenueBuildGroup.Mountain })
            {
                venues.ShowGroup(group);
                cards.AddRange(venues.BuildCards.Select(c => (BuildPickerElements.FoodAndDrink, c.Data.Name, c.Data.ThumbnailId)));
            }
            return cards;
        }

        /// <summary>The offered cards <paramref name="set"/> has no picture for, as "Picker: Name (id)".</summary>
        public static List<string> Missing(BuildThumbnailSet set) =>
            OfferedCards().Where(c => set == null || set.Find(c.Id) == null).Select(c => $"{c.Picker}: {c.Name} ({c.Id})").ToList();

        [Test]
        public void EveryCardOfEveryPicker_HasARenderedThumbnail()
        {
            var set = AssetDatabase.LoadAssetAtPath<BuildThumbnailSet>(SetPath);
            Assert.IsNotNull(set, SetPath + " (run Mogul > Render build thumbnails)");
            Assert.AreSame(set, Resources.Load<BuildThumbnailSet>(BuildThumbnails.SetResource), "the game loads this set");
            var missing = Missing(set);
            Assert.IsEmpty(missing, "No thumbnail for: " + string.Join("; ", missing) + ". Run Mogul > Render build thumbnails.");
        }

        [Test]
        public void TheElementList_IsWhatThePickersOffer()
        {
            // The baker renders BuildPickerElements; it must name exactly the cards the pickers build.
            var offered = OfferedCards().Select(c => c.Id).ToList();
            var listed = BuildPickerElements.All().Select(e => e.Id).ToList();
            CollectionAssert.AllItemsAreUnique(offered);
            CollectionAssert.AreEquivalent(offered, listed);
        }

        [Test]
        public void ARemovedEntry_IsNamedByTheCheck()
        {
            var shipped = AssetDatabase.LoadAssetAtPath<BuildThumbnailSet>(SetPath);
            Assert.IsNotNull(shipped, SetPath);
            var copy = Object.Instantiate(shipped);
            try
            {
                copy.Remove(TowLiftCatalogue.TBarId);
                var missing = Missing(copy);
                Assert.AreEqual(1, missing.Count, string.Join("; ", missing));
                StringAssert.Contains(TowLiftCatalogue.TBarId, missing[0]);
                StringAssert.Contains("T-bar", missing[0]);

                BuildThumbnails.Use(copy);
                var tbar = BuildThumbnails.Get(TowLiftCatalogue.TBarId, BuildCardCategory.Lift);
                Assert.IsTrue(BuildThumbnails.IsPlaceholder(tbar), "the card falls back to the lift placeholder");
            }
            finally
            {
                Object.DestroyImmediate(copy);
            }
        }

        [Test]
        public void ShippedThumbnails_Are512Square_WithoutMipmaps()
        {
            var set = AssetDatabase.LoadAssetAtPath<BuildThumbnailSet>(SetPath);
            Assert.IsNotNull(set, SetPath);
            foreach (var entry in set.Entries)
            {
                Assert.IsNotNull(entry.Texture, entry.Id);
                Assert.AreEqual(512, entry.Texture.width, entry.Id);
                Assert.AreEqual(512, entry.Texture.height, entry.Id);
                Assert.AreEqual(1, entry.Texture.mipmapCount, entry.Id + " has no mipmaps");
            }
        }
    }
}
