using System.Linq;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Accommodation.Options;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using Mogul.UI.Details;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Mogul.Tests.Accommodation
{
    /// <summary>
    /// structure-details "Accommodation facts" (modified) and accommodation-options "Chalet panel"
    /// (game-play-chalets-guesthouses-hostels task 5.4), on the content built without the Game scene.
    /// </summary>
    public sealed class LodgingDetailsContentTests
    {
        private static ConfirmDialog Dialog()
        {
            var root = new VisualElement();
            root.Add(new Label { name = "details-confirm-message" });
            root.Add(new Button { name = "details-confirm-ok" });
            root.Add(new Button { name = "details-confirm-cancel" });
            return new ConfirmDialog(root);
        }

        private static AccommodationDetailsContent Open(GameSession session, StructureRef building)
        {
            var content = new AccommodationDetailsContent(() => session, building, Dialog());
            content.Refresh();
            return content;
        }

        private static string[] Included(AccommodationDetailsContent content) =>
            content.IncludedList.Query<Label>().ToList().Select(l => l.text).ToArray();

        [Test]
        public void ChaletPanel_ListsIncludedServices_AndFourOptionsWithPricesAndRunningCosts()
        {
            var session = OptionTestWorld.Session();
            var chalet = OptionTestWorld.Lodging(session, LodgingType.Chalet, LodgingSize.Medium);
            var content = Open(session, chalet);

            Assert.IsTrue(content.IsValid);
            Assert.AreEqual("Medium chalet " + chalet.Id, content.Title);
            Assert.AreEqual("Medium chalet", content.Facts.TypeLabel.text);
            CollectionAssert.AreEqual(new[] { "Private kitchen", "Fireplace" }, Included(content));
            Assert.AreEqual(4, content.OptionCount);
            foreach (var option in new[] { AccommodationOption.Sauna, AccommodationOption.HotTub, AccommodationOption.PrivateChef, AccommodationOption.GroceryDelivery })
            {
                Assert.IsNotNull(content.SwitchOf(option), option.ToString());
                Assert.AreEqual("Off", content.SwitchOf(option).text);
            }

            Assert.AreEqual("Tl 40,000 · Tl 4 / h", content.Root.Q<Label>("option-cost-HotTub").text, "Tl 90 a day is Tl 3.75 an hour");
            Assert.AreEqual("8 guests", content.CapacityLabel.text);
            Assert.AreEqual("0 · " + AccommodationDetailsContent.NoGuestsYet, content.OccupationLabel.text);
            Assert.AreEqual("2 stars", content.StarsLabel.text);
            Assert.AreEqual("Tl 55 per guest", content.NightlyValueLabel.text);
            Assert.AreEqual("premium, luxury", content.SuitsLabel.text);
            Assert.AreEqual(55, content.Price);
        }

        [Test]
        public void HostelPanel_ShowsTypeCapacityOccupationStarsOptionsAndSuits()
        {
            var session = OptionTestWorld.Session();
            var hostel = OptionTestWorld.Lodging(session, LodgingType.Hostel, LodgingSize.Medium);
            VisitorHome home = default;
            foreach (var h in session.VisitorWorld.Accommodations)
            {
                if (h.Kind == VisitorHomeKind.Lodging && h.Id == hostel.Id)
                {
                    home = h;
                }
            }

            for (var g = 0; g < 3; g++)
            {
                session.Visitors.Spawn(session.VisitorWorld, VisitorKind.StayGuest, home, 4, 3, session.Calendar.GameSeconds);
            }

            var content = Open(session, hostel);
            StringAssert.Contains("hostel", content.Facts.TypeLabel.text);
            Assert.AreEqual("48 guests", content.CapacityLabel.text);
            Assert.AreEqual("12 of 48 guests", content.OccupationLabel.text);
            Assert.AreEqual("1 star", content.StarsLabel.text);
            Assert.AreEqual(4, content.OptionCount);
            Assert.AreEqual("economy", content.SuitsLabel.text);
            CollectionAssert.AreEqual(new[] { "Shared kitchen", "Common room" }, Included(content));
        }

        [Test]
        public void HotelPanel_SuitsEconomyAndStandard()
        {
            var session = OptionTestWorld.Session();
            var hotel = OptionTestWorld.Hotel(session, HotelSize.Small, HotelVariant.Regular, 18);
            var content = Open(session, hotel);
            Assert.AreEqual("36 guests", content.CapacityLabel.text);
            Assert.AreEqual("0 · " + AccommodationDetailsContent.NoGuestsYet, content.OccupationLabel.text);
            Assert.AreEqual(4, content.OptionCount);
            Assert.AreEqual("economy, standard", content.SuitsLabel.text);
        }

        [Test]
        public void ApartmentAndGuesthouse_Suits()
        {
            var session = OptionTestWorld.Session();
            var apartment = OptionTestWorld.Apartment(session, Mogul.Simulation.Accommodation.Apartments.ApartmentVariant.Luxurious);
            Assert.AreEqual("premium, luxury", Open(session, apartment).SuitsLabel.text);
            var guesthouse = OptionTestWorld.Lodging(session, LodgingType.Guesthouse, LodgingSize.Small, 25f);
            var content = Open(session, guesthouse);
            Assert.AreEqual("economy, standard", content.SuitsLabel.text);
            CollectionAssert.AreEqual(new[] { "Breakfast" }, Included(content));
        }

        [Test]
        public void ConfirmingASwitch_EnablesTheLodgingOption()
        {
            var session = OptionTestWorld.Session();
            var hostel = OptionTestWorld.Lodging(session, LodgingType.Hostel, LodgingSize.Small);
            var confirm = Dialog();
            var content = new AccommodationDetailsContent(() => session, hostel, confirm);
            var balance = session.BalanceTaler;
            content.AskToggle(AccommodationOption.ApreSkiBar);
            Assert.IsTrue(confirm.IsOpen, "asks first");
            StringAssert.Contains("Après-ski bar", confirm.Message.text);
            Assert.AreEqual(balance, session.BalanceTaler, "nothing happens before Confirm");
            confirm.Confirm(); // what the Confirm button's click does

            Assert.AreEqual(balance - 120_000, session.BalanceTaler);
            Assert.AreEqual("On", content.SwitchOf(AccommodationOption.ApreSkiBar).text);
        }

        [Test]
        public void BudgetsText_ListsTheSharedBudgets()
        {
            Assert.AreEqual("economy", AccommodationDetailsContent.BudgetsText(LodgingCatalogue.HostelBudgets));
            Assert.AreEqual("economy, standard", AccommodationDetailsContent.BudgetsText(LodgingCatalogue.GuesthouseBudgets));
            Assert.AreEqual("premium, luxury", AccommodationDetailsContent.BudgetsText(LodgingCatalogue.ChaletBudgets));
            Assert.AreEqual("Highest for this building", AccommodationDetailsContent.NextStarText(StarRating.For(LodgingType.Hostel, 4, 4)));
        }

        // game-economy-accommodation-income 4.2: accommodation-pricing "Per guest and full house".
        [Test]
        public void SmallChaletAt40_ShowsTl240ForAFullNight_PerGuestLabelled()
        {
            var session = OptionTestWorld.Session();
            var chalet = OptionTestWorld.Lodging(session, LodgingType.Chalet, LodgingSize.Small);
            var content = Open(session, chalet);

            Assert.AreEqual("6 guests", content.CapacityLabel.text);
            Assert.AreEqual(40, content.Price);
            Assert.AreEqual("Tl 240", content.FullHouseLabel.text);
            Assert.IsTrue(content.Root.Query<Label>().ToList().Any(l => l.text == "Nightly price per guest"), "the price row says per guest");
            Assert.IsTrue(content.Root.Query<Label>().ToList().Any(l => l.text == "Full house per night"));
            Assert.AreEqual("Tl 40 per guest", content.NightlyValueLabel.text);

            content.SetPrice(41);
            Assert.AreEqual("Tl 246", content.FullHouseLabel.text, "follows the price at once");
            Assert.GreaterOrEqual(content.PricePlus.style.minWidth.value.value, 44f);
            Assert.GreaterOrEqual(content.PricePlus.style.minHeight.value.value, 44f);
        }
    }
}
