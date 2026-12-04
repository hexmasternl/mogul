using System.Linq;
using Mogul.Simulation.Services;
using Mogul.UI.Build.Services;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace Mogul.Tests.Services
{
    /// <summary>The service building cards, the placement texts and the open picker (game-play-build-service-buildings task 5.2).</summary>
    public sealed class ServicePickerTextTests
    {
        public const string PickerPath = "Assets/Mogul/UI/Build/Services/ServicePicker.uxml";

        private static ServiceBuildingDesign Garage => ServiceBuildingCatalogue.Get(ServiceBuildingCatalogue.MaintenanceGarageId);

        private static ServiceBuildingDesign Rescue => ServiceBuildingCatalogue.Get(ServiceBuildingCatalogue.RescueStationId);

        private static ServiceBuildingDesign Medical => ServiceBuildingCatalogue.Get(ServiceBuildingCatalogue.MedicalCentreId);

        [Test]
        public void RescueStationCard_ReadsItsFigures()
        {
            var card = ServicePicker.CardFor(Rescue);
            Assert.AreEqual("rescue-station", card.Key);
            Assert.AreEqual("Rescue station", card.Name);
            Assert.AreEqual("12 × 16 m", ServicePicker.FootprintText(Rescue));
            Assert.AreEqual("1 snowmobile, 1 snowmobile with rescue sled", ServicePicker.VehiclesText(Rescue));
            Assert.AreEqual("Anywhere on the map", ServicePicker.RegionText(Rescue));
            CollectionAssert.AreEqual(new[] { "12 × 16 m", "1 snowmobile, 1 snowmobile with rescue sled", "Anywhere on the map" },
                card.Lines.Select(l => l.Text).ToArray());
        }

        [Test]
        public void MedicalCentreCard_HasNoVehicles_AndIsValleyOnly()
        {
            Assert.AreEqual("Medical centre", ServicePicker.CardFor(Medical).Name);
            Assert.AreEqual("20 × 16 m", ServicePicker.FootprintText(Medical));
            Assert.AreEqual("No vehicles", ServicePicker.VehiclesText(Medical));
            Assert.AreEqual("Valley only", ServicePicker.RegionText(Medical));
        }

        [Test]
        public void MaintenanceGarageCard_CountsItsGroomers()
        {
            Assert.AreEqual("16 × 26 m", ServicePicker.FootprintText(Garage));
            Assert.AreEqual("2 piste groomers", ServicePicker.VehiclesText(Garage));
            Assert.AreEqual("Anywhere on the map", ServicePicker.RegionText(Garage));
        }

        [Test]
        public void ReasonTexts_NameTheFiveReasons()
        {
            Assert.AreEqual("Good spot for the building.", ServiceIssueText.Format(ServicePlacementIssue.None));
            Assert.AreEqual("Outside the map.", ServiceIssueText.Format(ServicePlacementIssue.OutsideMap));
            Assert.AreEqual("Outside the valley.", ServiceIssueText.Format(ServicePlacementIssue.OutsideValley));
            Assert.AreEqual("Ground too steep here.", ServiceIssueText.Format(ServicePlacementIssue.TooSteep));
            Assert.AreEqual("Ground too uneven here.", ServiceIssueText.Format(ServicePlacementIssue.TooUneven));
            Assert.AreEqual("Space taken by another building.", ServiceIssueText.Format(ServicePlacementIssue.SpaceTaken));

            // The spec's wording ("outside the map", "outside the valley", "too steep", "too uneven", "space taken").
            foreach (var (issue, words) in new[]
                     {
                         (ServicePlacementIssue.OutsideMap, "outside the map"), (ServicePlacementIssue.OutsideValley, "outside the valley"),
                         (ServicePlacementIssue.TooSteep, "too steep"), (ServicePlacementIssue.TooUneven, "too uneven"),
                         (ServicePlacementIssue.SpaceTaken, "space taken"),
                     })
            {
                StringAssert.Contains(words, ServiceIssueText.Format(issue).ToLowerInvariant());
            }
        }

        [Test]
        public void Figures_NameTheBuilding_AndCountTheTrees()
        {
            Assert.AreEqual("Rescue station", ServiceIssueText.Figures(Rescue, 0));
            Assert.AreEqual("Rescue station · 1 tree removed", ServiceIssueText.Figures(Rescue, 1));
            Assert.AreEqual("Rescue station · 3 trees removed", ServiceIssueText.Figures(Rescue, 3));
        }

        [Test]
        public void Picker_ShowsTheBuildingsInCatalogueOrder_ThenAnyOtherServiceCard_AndCancel()
        {
            var asset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(PickerPath);
            Assert.IsNotNull(asset, PickerPath);
            var picker = new ServicePicker(asset, ServicePicker.CardsFor(ServiceBuildingCatalogue.All));

            // Another service item (as the ski school change adds its cards) goes after the buildings.
            picker.AddCard(new ServiceCard("ski-school", "Ski school", new ServiceCardLine("footprint", "10 × 10 m")));

            var cards = picker.Cards.Children().ToList();
            Assert.AreEqual(4, cards.Count);
            Assert.AreSame(picker.CardOf(Garage), cards[0]);
            Assert.AreSame(picker.CardOf(Rescue), cards[1]);
            Assert.AreSame(picker.CardOf(Medical), cards[2]);
            Assert.AreSame(picker.CardOf("ski-school"), cards[3]);
            Assert.AreEqual("Ski school", cards[3].Q<Label>("service-card-name").text, "other service cards still show");

            var rescue = picker.CardOf(Rescue);
            Assert.AreEqual("Rescue station", rescue.Q<Label>("service-card-name").text);
            Assert.AreEqual("1 snowmobile, 1 snowmobile with rescue sled", rescue.Q<Label>("service-card-vehicles").text);
            Assert.AreEqual("Valley only", picker.CardOf(Medical).Q<Label>("service-card-region").text);
            Assert.IsNotNull(picker.CancelButton);
            Assert.AreEqual("Cancel", picker.CancelButton.text);
            Assert.Throws<System.ArgumentException>(() => picker.AddCard(ServicePicker.CardFor(Rescue)), "one card per item");
        }
    }
}
