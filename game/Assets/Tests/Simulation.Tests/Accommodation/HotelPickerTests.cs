using System.Linq;
using Mogul.Simulation.Accommodation;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Session;
using Mogul.Tools.Buildings;
using Mogul.UI.Build;
using Mogul.UI.Build.Apartment;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tests.Accommodation
{
    /// <summary>The Hotels group of the accommodation choice and its research locks (game-play-hotel-build-tool task 4.2).</summary>
    public sealed class HotelPickerTests
    {
        private GameObject _go;

        private static AccommodationDesign Hotel(HotelSize size, HotelVariant variant) => HotelCatalogue.Get(size, variant);

        private static ApartmentDesignPicker Picker() =>
            new ApartmentDesignPicker(AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(AccommodationPickerTests.PickerPath), AccommodationDesign.All);

        private ApartmentBuildTool Tool(GameSession session)
        {
            _go = new GameObject("accommodation tool");
            var tool = _go.AddComponent<ApartmentBuildTool>();
            tool.PickerAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(AccommodationPickerTests.PickerPath);
            tool.StepBarAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Mogul/UI/Build/BuildStepBar.uxml");
            tool.SessionOverride = session;
            tool.Begin(new VisualElement());
            return tool;
        }

        /// <summary>Runs a button's click handlers (no panel in edit mode to dispatch a pointer or submit event).</summary>
        internal static void Press(Button button)
        {
            var field = typeof(Clickable).GetField("clicked", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Clickable keeps its clicked handlers in a field");
            ((System.Action)field.GetValue(button.clickable))?.Invoke();
        }

        [TearDown]
        public void TearDown()
        {
            Mogul.UI.Hud.ResearchLinks.OpenResearch = null;
            if (_go != null)
            {
                var tool = _go.GetComponent<ApartmentBuildTool>();
                if (tool != null && tool.IsActive)
                {
                    tool.End();
                }

                Object.DestroyImmediate(_go);
            }
        }

        [Test]
        public void TwentyThreeCards_HotelsLast()
        {
            var picker = Picker();
            Assert.AreEqual(23, picker.AllCards.Count);
            var sections = picker.Cards.Children().ToList();
            CollectionAssert.AreEqual(new[] { "Apartments", "Chalets", "Guesthouses", "Hostels", "Hotels" },
                sections.Select(s => s.Q<Label>(className: "apartment-picker__heading").text));
            CollectionAssert.AreEqual(new[] { 8, 3, 3, 3, 6 }, sections.Select(s => s.Q(className: "build-card-row").childCount));
            var hotels = HotelCatalogue.All.Select(h => picker.CardOf(h)).ToArray();
            CollectionAssert.AreEqual(hotels, picker.AllCards.Skip(17).ToArray(), "Small, Medium, Large, each Regular then Luxurious");
            CollectionAssert.AreEqual(
                new[] { "Small Regular hotel", "Small Luxurious hotel", "Medium Regular hotel", "Medium Luxurious hotel", "Large Regular hotel", "Large Luxurious hotel" },
                HotelCatalogue.All.Select(h => picker.BuildCardOf(h).Header.text).ToArray());
        }

        [Test]
        public void SmallRegularCard_ReadsStories_FromGuests_Footprint_FromPrice_ValleyOnly()
        {
            var design = Hotel(HotelSize.Small, HotelVariant.Regular);
            var card = Picker().BuildCardOf(design);
            Assert.AreEqual("from 36 guests", card.FactLabel("guests").text);
            Assert.AreEqual("4 stories · 28 × 16 m · Valley only", card.FactLabel("size").text);
            var price = new BuildCardPrices(DefaultPrices.List).Building(design.Id).Taler;
            Assert.AreEqual(BuildCardText.Price(new CardPrice(price, true)), card.PriceLabel.text);
            StringAssert.StartsWith("from Tl ", card.PriceLabel.text);
            Assert.AreEqual(design.Id, card.Data.ThumbnailId);
            Assert.AreEqual(ApartmentDesignPicker.HotelAddOnsText, card.FactLabel("services").text);
        }

        [Test]
        public void NewGame_LocksEveryHotel_AndALockedCardStartsNoPlacement()
        {
            var tool = Tool(HotelTestWorld.Session(false));
            foreach (var h in HotelCatalogue.All)
            {
                var card = tool.Picker.BuildCardOf(h);
                Assert.IsTrue(card.IsLocked, h.Id);
                var requires = h.Variant == HotelVariant.Regular ? "Requires research: Hotels" : "Requires research: Luxury hotels";
                Assert.IsTrue(card.Root.Query<Label>().ToList().Any(l => l.text == requires), $"{h.Id} reads {requires}");
            }

            var medium = Hotel(HotelSize.Medium, HotelVariant.Regular);
            tool.Picker.BuildCardOf(medium).Choose();
            Assert.AreEqual(ApartmentToolState.ChooseDesign, tool.State);
            tool.ChooseDesign(medium);
            Assert.AreEqual(ApartmentToolState.ChooseDesign, tool.State, "the choice stays open");
        }

        [Test]
        public void OpenResearch_EndsTheTool_AndOpensTheResearchPanel()
        {
            var opened = 0;
            Mogul.UI.Hud.ResearchLinks.OpenResearch = () => opened++;
            var tool = Tool(HotelTestWorld.Session(false));
            var card = tool.Picker.BuildCardOf(Hotel(HotelSize.Large, HotelVariant.Luxurious));
            Press(card.OpenResearchButton);
            Assert.AreEqual(1, opened);
            Assert.IsFalse(tool.IsActive);
        }

        [Test]
        public void InventingHotelsWhileOpen_UnlocksOnlyTheRegularCards()
        {
            var session = HotelTestWorld.Session(false);
            var tool = Tool(session);
            session.Research.Invent(HotelTestWorld.HotelsResearch);
            foreach (var h in HotelCatalogue.All)
            {
                Assert.AreEqual(h.Variant == HotelVariant.Luxurious, tool.Picker.IsLocked(h), h.Id);
            }
        }
    }
}
