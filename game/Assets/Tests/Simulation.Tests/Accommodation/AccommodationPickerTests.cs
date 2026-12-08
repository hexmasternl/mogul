using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Mogul.Simulation.Accommodation;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Lodging;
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
            CollectionAssert.AreEqual(new[] { 8, 3, 3, 3 }, sections.Select(s => s.Q(className: "apartment-picker__cards").childCount));

            var expected = ApartmentCatalogue.All.Select(d => (AccommodationDesign)d).Concat(LodgingCatalogue.All.Select(d => (AccommodationDesign)d)).ToList();
            for (var i = 0; i < expected.Count; i++)
            {
                Assert.AreSame(picker.CardOf(expected[i]), picker.AllCards[i], expected[i].Id);
            }

            Assert.AreSame(picker.SectionOf(AccommodationType.Chalet), sections[1]);
            Assert.IsNotNull(picker.CardOf(LodgingCatalogue.Get("chalet.small")).GetFirstAncestorOfType<ScrollView>(), "the choice scrolls");
        }

        [Test]
        public void CardContent_LuxuriousLargeApartment()
        {
            var card = Picker().CardOf(ApartmentCatalogue.Get(ApartmentSize.Large, ApartmentVariant.Luxurious));
            CollectionAssert.AreEqual(new[]
            {
                "Luxurious Large", "18 guests", "4 levels", "15 × 11 m", "Sauna, extra bathroom, breakfast, whirlpool, private indoor pool, butler",
            }, Texts(card));
        }

        [Test]
        public void LodgingCardContent_HostelMedium()
        {
            var card = Picker().CardOf(LodgingCatalogue.Get("hostel.medium"));
            CollectionAssert.AreEqual(new[] { "Medium hostel", "48 guests", "3 levels", "18 × 12 m", "Shared kitchen, common room", "Valley only" },
                Texts(card));
        }

        [Test]
        public void LodgingCardContent_ChaletAndGuesthouse()
        {
            var picker = Picker();
            CollectionAssert.AreEqual(new[] { "Large chalet", "12 guests", "3 levels", "14 × 11 m", "Private kitchen, fireplace", "Valley and mountain" },
                Texts(picker.CardOf(LodgingCatalogue.Get("chalet.large"))));
            CollectionAssert.AreEqual(new[] { "Small guesthouse", "12 guests", "2 levels", "12 × 10 m", "Breakfast", "Valley only" },
                Texts(picker.CardOf(LodgingCatalogue.Get("guesthouse.small"))));
        }

        [Test]
        public void EveryCardAndButton_IsAtLeast44ReferencePixels()
        {
            var picker = Picker();
            foreach (var button in picker.Root.Query<Button>().ToList())
            {
                Assert.IsTrue(button.ClassListContains("apartment-picker__card") || button.ClassListContains("apartment-picker__cancel"), button.name);
            }

            var uss = File.ReadAllText("Assets/Mogul/UI/Build/Build.uss");
            var tokens = File.ReadAllText("Assets/Mogul/UI/Tokens/mogul-tokens.uss");
            var card = Regex.Match(uss, @"\.apartment-picker__card\s*\{([^}]*)\}").Groups[1].Value;
            Assert.GreaterOrEqual(int.Parse(Regex.Match(card, @"width:\s*(\d+)px").Groups[1].Value), 44, "card width");
            StringAssert.Contains("min-height: var(--size-build-tile)", card);
            Assert.GreaterOrEqual(int.Parse(Regex.Match(tokens, @"--size-build-tile:\s*(\d+)px").Groups[1].Value), 44, "card height");
            var cancel = Regex.Match(uss, @"\.apartment-picker__cancel\s*\{([^}]*)\}").Groups[1].Value;
            StringAssert.Contains("min-height: var(--size-hit-target)", cancel);
            Assert.GreaterOrEqual(int.Parse(Regex.Match(cancel, @"min-width:\s*(\d+)px").Groups[1].Value), 44, "cancel width");
            StringAssert.Contains("--size-hit-target: 44px", tokens);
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
