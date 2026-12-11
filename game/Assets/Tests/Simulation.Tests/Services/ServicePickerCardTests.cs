using System.Linq;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Tools.Services;
using Mogul.UI.Build;
using Mogul.UI.Build.Services;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace Mogul.Tests.Services
{
    /// <summary>
    /// The Services picker on build cards (game-ui-build-cards task 4.3): every service item is a build card with its
    /// picture key, facts and build price (build-cards "Service facts", "Building price", "Disabled ski school").
    /// </summary>
    public sealed class ServicePickerCardTests
    {
        private static ServiceBuildingDesign Rescue => ServiceBuildingCatalogue.Get(ServiceBuildingCatalogue.RescueStationId);

        private static RetailDesign SkiRental => RetailCatalogue.All.First(d => d.Id == RetailCatalogue.SkiRentalId);

        private static ServicePicker NewPicker(params ServiceCard[] cards)
        {
            var asset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ServicePickerTextTests.PickerPath);
            Assert.IsNotNull(asset, ServicePickerTextTests.PickerPath);
            return new ServicePicker(asset, cards);
        }

        [Test]
        public void EveryServiceItem_IsABuildCard_InAWrappingRow()
        {
            var picker = NewPicker(ServicePicker.CardsFor(ServiceBuildingCatalogue.All)
                .Append(ServiceBuildTool.ParkingLotCard)
                .Append(ServiceBuildTool.LargeParkingLotCard)
                .Append(SkiSchoolIssueText.GardenCard())
                .Append(SkiSchoolIssueText.SchoolCard(false))
                .Concat(RetailCatalogue.All.Select(d => RetailIssueText.Card(d, DefaultPrices.List.Building(d.Id).BuildTaler)))
                .Concat(AmenityCatalogue.All.Select(d => AmenityIssueText.Card(d, 1000)))
                .ToArray());

            Assert.IsTrue(picker.Cards.ClassListContains("build-card-row"));
            Assert.AreEqual(picker.Items.Count, picker.BuildCards.Count);
            foreach (var card in picker.BuildCards)
            {
                Assert.IsTrue(card.Root.ClassListContains("build-card"), card.Root.name);
                Assert.AreSame(card.Root, picker.Cards[picker.BuildCards.ToList().IndexOf(card)], "cards in the order added");
                Assert.AreEqual(BuildCardCategory.Service, card.Data.Category);
                Assert.IsFalse(string.IsNullOrEmpty(card.Data.ThumbnailId), card.Root.name + " has a picture key");
                Assert.LessOrEqual(card.Data.Facts.Count, BuildCardData.MaxFacts);
                Assert.AreEqual(new[] { card.Header, card.Picture, card.PriceLabel.parent },
                    card.Root.Children().ToArray(), "header, picture, price row");
            }
        }

        [Test]
        public void RescueStationCard_ShowsFootprint_Snowmobiles_AndAnywhere()
        {
            // build-cards "Service facts".
            var picker = NewPicker(ServicePicker.CardFor(Rescue));
            var card = picker.BuildCardOf("rescue-station");
            Assert.AreEqual(ServiceBuildingCatalogue.RescueStationId, card.Data.ThumbnailId);
            var facts = card.Overlay.Query<Label>().ToList().Select(l => l.text).ToArray();
            CollectionAssert.AreEqual(new[] { "12 × 16 m", "1 snowmobile, 1 snowmobile with rescue sled", "Anywhere on the map" }, facts);
            Assert.AreEqual("Rescue station", card.Header.text);
        }
        [Test]
        public void AmenityCards_CarryTheirThumbnailId_AndShowTheModelPicture()
        {
            // amenity-placement "Amenity card picture" (assets-amenity-models task 4.4).
            BuildThumbnails.Use(null);
            var picker = NewPicker(AmenityCatalogue.All.Select(d => AmenityIssueText.Card(d, 1000)).ToArray());
            foreach (var design in AmenityCatalogue.All)
            {
                var card = picker.BuildCardOf(AmenityIssueText.KeyOf(design));
                Assert.AreEqual(design.Id, card.Data.ThumbnailId, design.Name);
                var texture = BuildThumbnails.Get(design.Id, BuildCardCategory.Service);
                Assert.IsNotNull(texture, design.Name);
                Assert.IsFalse(BuildThumbnails.IsPlaceholder(texture), design.Name + " has its own picture");
            }
        }


        [Test]
        public void SkiRentalCard_ReadsItsBuildCostFromThePriceList()
        {
            // build-cards "Building price".
            var price = new CostCalculator(DefaultPrices.List).QuoteBuilding(RetailCatalogue.SkiRentalId, 0).TotalTaler;
            var picker = NewPicker(RetailIssueText.Card(SkiRental, price));
            var card = picker.BuildCardOf(RetailIssueText.KeyOf(SkiRental));
            Assert.AreEqual("Tl 250,000", card.PriceLabel.text);
            Assert.AreEqual("service-card-price", card.PriceLabel.name);
            Assert.AreEqual(RetailCatalogue.SkiRentalId, card.Data.ThumbnailId);
            Assert.AreEqual(3, card.Data.Facts.Count, "footprint, region and what it does; the price is in the price row");
        }

        [Test]
        public void ServiceBuildingPrice_FollowsThePriceList_AndIsEmptyWithoutAnEntry()
        {
            var lifts = DefaultPrices.List.Lifts.ToDictionary(p => p.Key, p => p.Value);
            var buildings = DefaultPrices.List.Buildings.ToDictionary(p => p.Key, p => p.Value);
            buildings[ServiceBuildingCatalogue.RescueStationId] = new BuildingPrice(321_000, 10);
            var list = new PriceList(lifts, buildings, DefaultPrices.List.PerTreeTaler, DefaultPrices.List.PerRockTaler,
                DefaultPrices.List.PerCubicMetreTaler, DefaultPrices.List.PerSquareMetreTaler);

            var priced = ServicePicker.CardFor(Rescue, new BuildCardPrices(list));
            Assert.AreEqual(new CardPrice(321_000, false), priced.Price);
            Assert.AreEqual("Tl 321,000", NewPicker(priced).BuildCardOf("rescue-station").PriceLabel.text);

            var unpriced = ServicePicker.CardFor(Rescue);
            Assert.AreEqual(DefaultPrices.List.TryGetBuilding(ServiceBuildingCatalogue.RescueStationId, out _), unpriced.Price.HasValue);
        }

        [Test]
        public void ParkingLotCard_ShowsItsPrice()
        {
            var card = NewPicker(ServiceBuildTool.ParkingLotCard).BuildCardOf(ServiceBuildTool.ParkingLotCard.Key);
            Assert.AreEqual(Mogul.UI.Hud.HudFormat.Taler(DefaultPrices.List.Rounding.Round(60 * DefaultPrices.List.Parking.Type("parking-lot").PerSpaceTaler)), card.PriceLabel.text, "60 spaces at the price per space");
            var large = NewPicker(ServiceBuildTool.LargeParkingLotCard).BuildCardOf(ServiceBuildTool.LargeParkingLotCard.Key);
            Assert.AreEqual(Mogul.UI.Hud.HudFormat.Taler(216_000), large.PriceLabel.text, "Tl 60,000 + 240 spaces at Tl 650");
        }

        [Test]
        public void SchoolWithoutGarden_IsDimmed_ShowsItsCaption_AndChoosingDoesNothing()
        {
            // build-cards "Disabled ski school".
            var picker = NewPicker(SkiSchoolIssueText.GardenCard(), SkiSchoolIssueText.SchoolCard(false));
            string chosen = null;
            picker.Chosen += key => chosen = key;

            var school = picker.BuildCardOf(SkiSchoolIssueText.SchoolKey);
            Assert.IsTrue(picker.IsLocked(SkiSchoolIssueText.SchoolKey));
            Assert.IsTrue(school.Root.ClassListContains("build-card--disabled"));
            Assert.AreEqual(SkiSchoolIssueText.NeedsGarden, picker.LockedCaptionOf(SkiSchoolIssueText.SchoolKey));
            Assert.IsNull(school.OpenResearchButton, "not a research lock");
            school.Choose();
            Assert.IsNull(chosen, "choosing the disabled card does nothing");

            picker.BuildCardOf(SkiSchoolIssueText.GardenKey).Choose();
            Assert.AreEqual(SkiSchoolIssueText.GardenKey, chosen);

            picker.SetLocked(SkiSchoolIssueText.SchoolKey, null);
            Assert.IsFalse(picker.IsLocked(SkiSchoolIssueText.SchoolKey));
            Assert.IsNull(picker.LockedCaptionOf(SkiSchoolIssueText.SchoolKey));
            school.Choose();
            Assert.AreEqual(SkiSchoolIssueText.SchoolKey, chosen);
        }

        [Test]
        public void Balance_MarksTheCardsThePlayerCannotAfford()
        {
            var picker = NewPicker(RetailIssueText.Card(SkiRental, 250_000), ServicePicker.CardFor(Rescue));
            picker.ApplyBalance(100_000);
            var rental = picker.BuildCardOf(RetailIssueText.KeyOf(SkiRental));
            Assert.IsFalse(rental.IsAffordable);
            Assert.AreEqual(DisplayStyle.Flex, rental.PriceCaption.style.display.value);
            picker.ApplyBalance(300_000);
            Assert.IsTrue(rental.IsAffordable);
        }
    }
}
