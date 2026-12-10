using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Mogul.Simulation.Accommodation;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Economy;
using Mogul.UI.Build;
using Mogul.UI.Build.Apartment;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace Mogul.Tests.Accommodation
{
    /// <summary>
    /// The grouped, scrolling accommodation choice (apartment-build-tool "Choose one of all apartment designs";
    /// game-play-chalets-guesthouses-hostels task 4.1).
    /// </summary>
    public sealed class AccommodationPickerTests
    {
        public const string PickerPath = "Assets/Mogul/UI/Build/Apartment/ApartmentDesignPicker.uxml";

        private static ApartmentDesignPicker Picker() =>
            new ApartmentDesignPicker(AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(PickerPath), AccommodationDesign.All);

        private static string[] Texts(VisualElement card) => card.Query<Label>().ToList().Select(l => l.text).ToArray();

        [Test]
        public void AllDesignsOffered_SeventeenCards_InFourSections()
        {
            var picker = Picker();
            Assert.AreEqual(17, picker.AllCards.Count);
            var sections = picker.Cards.Children().ToList();
            CollectionAssert.AreEqual(new[] { "Apartments", "Chalets", "Guesthouses", "Hostels" },
                sections.Select(s => s.Q<Label>(className: "apartment-picker__heading").text));
            CollectionAssert.AreEqual(new[] { 8, 3, 3, 3 }, sections.Select(s => s.Q(className: "build-card-row").childCount));

            var expected = ApartmentCatalogue.All.Select(d => (AccommodationDesign)d).Concat(LodgingCatalogue.All.Select(d => (AccommodationDesign)d)).ToList();
            for (var i = 0; i < expected.Count; i++)
            {
                Assert.AreSame(picker.CardOf(expected[i]), picker.AllCards[i], expected[i].Id);
            }

            Assert.AreSame(picker.SectionOf(AccommodationType.Chalet), sections[1]);
            Assert.IsNotNull(picker.CardOf(LodgingCatalogue.Get("chalet.small")).GetFirstAncestorOfType<ScrollView>(), "the choice scrolls");
        }


        private static string Fact(BuildCard card, string name) => card.FactLabel(name).text;

        [Test]
        public void CardContent_LuxuriousLargeApartment()
        {
            var design = (AccommodationDesign)ApartmentCatalogue.Get(ApartmentSize.Large, ApartmentVariant.Luxurious);
            var card = Picker().BuildCardOf(design);
            Assert.AreEqual("Luxurious Large", card.Header.text);
            Assert.AreEqual("18 guests", Fact(card, "guests"));
            Assert.AreEqual("4 levels · 15 × 11 m", Fact(card, "size"));
            CollectionAssert.AreEqual(new[] { "sauna", "extra bathroom", "breakfast", "whirlpool", "private indoor pool", "butler" },
                ApartmentDesignPicker.ServiceItems(design));
            var services = Fact(card, "services");
            Assert.AreEqual(FactLineFitter.Fit(ApartmentDesignPicker.ServiceItems(design), BuildCard.OverlayTextWidth, FactLineFitter.EstimateWidth), services);
            StringAssert.StartsWith("Sauna, ", services, "in catalogue order, as far as they fit");
            StringAssert.IsMatch(@"\+\d+ more$", services, "the services that don't fit end with +N more");
            Assert.AreEqual(BuildCardText.Price(new BuildCardPrices(DefaultPrices.List).Building(design.Id)), card.PriceLabel.text);
            Assert.AreEqual(BuildCardCategory.Accommodation, card.Data.Category);
            Assert.AreEqual(design.Id, card.Data.ThumbnailId);
        }

        [Test]
        public void LodgingCardContent_HostelMedium()
        {
            var card = Picker().BuildCardOf(LodgingCatalogue.Get("hostel.medium"));
            Assert.AreEqual("Medium hostel", card.Header.text);
            Assert.AreEqual("48 guests", Fact(card, "guests"));
            Assert.AreEqual("3 levels · 18 × 12 m · Valley only", Fact(card, "size"));
            Assert.AreEqual("Shared kitchen, common room", Fact(card, "services"));
            StringAssert.StartsWith("Tl ", card.PriceLabel.text);
        }

        [Test]
        public void LodgingCardContent_ChaletAndGuesthouse()
        {
            var picker = Picker();
            var chalet = picker.BuildCardOf(LodgingCatalogue.Get("chalet.large"));
            Assert.AreEqual(new[] { "Large chalet", "12 guests", "3 levels · 14 × 11 m · Valley and mountain", "Private kitchen, fireplace" },
                new[] { chalet.Header.text, Fact(chalet, "guests"), Fact(chalet, "size"), Fact(chalet, "services") });
            var guesthouse = picker.BuildCardOf(LodgingCatalogue.Get("guesthouse.small"));
            Assert.AreEqual(new[] { "Small guesthouse", "12 guests", "2 levels · 12 × 10 m · Valley only", "Breakfast" },
                new[] { guesthouse.Header.text, Fact(guesthouse, "guests"), Fact(guesthouse, "size"), Fact(guesthouse, "services") });
        }

        [Test]
        public void EveryCardAndButton_IsAtLeast44ReferencePixels()
        {
            var picker = Picker();
            foreach (var button in picker.Root.Query<Button>().ToList())
            {
                Assert.IsTrue(button.ClassListContains("build-card") || button.ClassListContains("apartment-picker__cancel"), button.name);
            }

            Assert.GreaterOrEqual(BuildCard.Width, 44f, "card width");
            Assert.GreaterOrEqual(BuildCard.Height, 44f, "card height");
            var uss = File.ReadAllText("Assets/Mogul/UI/Build/Build.uss");
            var tokens = File.ReadAllText("Assets/Mogul/UI/Tokens/mogul-tokens.uss");
            var cancel = Regex.Match(uss, @"\.apartment-picker__cancel\s*\{([^}]*)\}").Groups[1].Value;
            StringAssert.Contains("min-height: var(--size-hit-target)", cancel);
            Assert.GreaterOrEqual(int.Parse(Regex.Match(cancel, @"min-width:\s*(\d+)px").Groups[1].Value), 44, "cancel width");
            StringAssert.Contains("--size-hit-target: 44px", tokens);
        }

        [Test]
        public void ApplyBalance_MarksTheDesignsThePlayerCannotAfford()
        {
            var picker = Picker();
            picker.ApplyBalance(0);
            Assert.IsTrue(picker.BuildCards.All(c => !c.IsAffordable));
            picker.ApplyBalance(long.MaxValue / 2);
            Assert.IsTrue(picker.BuildCards.All(c => c.IsAffordable));
        }

        [Test]
        public void LockedCard_KeepsItsElementNames_AndDoesNotChoose()
        {
            var picker = Picker();
            var design = (AccommodationDesign)ApartmentCatalogue.Get(ApartmentSize.Large, ApartmentVariant.Luxurious);
            var chosen = 0;
            picker.Chosen += _ => chosen++;
            picker.SetLocked(design, "Luxury apartments");
            Assert.IsTrue(picker.IsLocked(design));
            Assert.IsNotNull(picker.CardOf(design).Q<Button>("apartment-card-open-research"));
            Assert.IsNotNull(picker.CardOf(design).Q<Label>("apartment-card-requires"));
            picker.BuildCardOf(design).Choose();
            Assert.AreEqual(0, chosen);
        }

        [Test]
        public void ApartmentsOnly_StillOneSection()
        {
            var picker = new ApartmentDesignPicker(AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(PickerPath), ApartmentCatalogue.All);
            Assert.AreEqual(8, picker.AllCards.Count);
            Assert.AreEqual(1, picker.Cards.childCount);
        }
    }
}
