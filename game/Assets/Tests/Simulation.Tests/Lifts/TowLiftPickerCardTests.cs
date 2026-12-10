using System.Linq;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.UI.Build;
using Mogul.UI.Build.TowLift;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace Mogul.Tests.Lifts
{
    /// <summary>The lift type choice with build cards (game-ui-build-cards task 4.1, tow-lift-build-tool "Pick a type").</summary>
    public sealed class TowLiftPickerCardTests
    {
        private const string PickerPath = "Assets/Mogul/UI/Build/TowLift/TowLiftTypePicker.uxml";

        private static TowLiftTypePicker Picker() =>
            new TowLiftTypePicker(AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(PickerPath), TowLiftCatalogue.All, GondolaLiftCatalogue.All, CableCarCatalogue.All);

        [Test]
        public void PickAType_SevenBuildCards_WithFactsAndFromPrices()
        {
            var picker = Picker();
            var prices = new BuildCardPrices(DefaultPrices.List);
            Assert.AreEqual(7, picker.Cards.Count);
            CollectionAssert.AreEqual(new[] { "Button lift", "T-bar", "Gondola 8", "Gondola 10", "Cable car 80", "Cable car 100", "Cable car 150" },
                picker.Cards.Select(c => c.Header.text));
            foreach (var card in picker.Cards)
            {
                Assert.IsTrue(card.Root.ClassListContains("build-card"), card.Data.Key);
                Assert.AreEqual(BuildCardCategory.Lift, card.Data.Category);
                Assert.AreEqual(3, card.Overlay.Query<Label>(className: "build-card__fact").ToList().Count, card.Data.Key);
                StringAssert.StartsWith("from Tl ", card.PriceLabel.text, card.Data.Key);
            }

            var tbar = picker.BuildCardOf("tbar");
            Assert.AreEqual(TowLiftTypePicker.RidersText(TowLiftCatalogue.TBar), tbar.FactLabel("riders").text);
            Assert.AreEqual(TowLiftTypePicker.CapacityText(TowLiftCatalogue.TBar), tbar.FactLabel("capacity").text);
            Assert.AreEqual(TowLiftTypePicker.LengthText(TowLiftCatalogue.TBar), tbar.FactLabel("length").text);
            Assert.AreEqual(BuildCardText.Price(prices.Lift(TowLiftCatalogue.TBarId, TowLiftCatalogue.TBar.MinLength)), tbar.PriceLabel.text);
            StringAssert.EndsWith("at 2 km", picker.BuildCardOf("cablecar-100").FactLabel("capacity").text, "cable cars keep their 2 km capacity");
            Assert.AreEqual(BuildCardText.Price(prices.Lift(GondolaLiftCatalogue.Gondola8Id, GondolaLiftCatalogue.MinLength)),
                picker.BuildCardOf("gondola-8").PriceLabel.text);
        }

        private static TowLiftTypePicker FullPicker() =>
            new TowLiftTypePicker(AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(PickerPath), TowLiftCatalogue.All, GondolaLiftCatalogue.All,
                CableCarCatalogue.All, null, ChairLiftCatalogue.All, DetachableLiftCatalogue.All);

        [Test]
        public void FullLineUp_ThirteenCards_SmallToLarge()
        {
            // tow-lift-build-tool "Start from the build menu" (game-play-chairlift-build-and-lift-picker 2.1).
            var picker = FullPicker();
            CollectionAssert.AreEqual(new[]
                {
                    "Button lift", "T-bar", "Double chairlift", "Triple chairlift", "Quad chairlift", "Detachable Quad", "Detachable Six",
                    "Detachable Eight", "Gondola 8", "Gondola 10", "Cable car 80", "Cable car 100", "Cable car 150",
                },
                picker.Cards.Select(c => c.Header.text));
            var prices = new BuildCardPrices(DefaultPrices.List);
            var triple = picker.BuildCardOf("chair-triple");
            Assert.AreEqual("3 riders per chair", triple.FactLabel("riders").text);
            Assert.AreEqual(TowLiftTypePicker.CapacityText(ChairLiftCatalogue.Triple), triple.FactLabel("capacity").text);
            Assert.AreEqual("300–2,000 m long", triple.FactLabel("length").text);
            Assert.AreEqual(BuildCardText.Price(prices.Lift(ChairLiftCatalogue.TripleId, 300f)), triple.PriceLabel.text);
            var six = picker.BuildCardOf("detachable-six");
            Assert.AreEqual("6 riders per chair", six.FactLabel("riders").text);
            Assert.AreEqual("800–3,000 m long", six.FactLabel("length").text);
            StringAssert.StartsWith("from Tl ", six.PriceLabel.text);
            Assert.IsNotNull(picker.BuildCardOf("chair-double"));
            Assert.IsNotNull(picker.BuildCardOf("chair-quad"));
            Assert.IsNotNull(picker.BuildCardOf("detachable-quad"));
            Assert.IsNotNull(picker.BuildCardOf("detachable-eight"));
        }

        [Test]
        public void ChairCards_RaiseTheirEvents_UnlessLocked()
        {
            var picker = FullPicker();
            ChairLiftType? chair = null;
            DetachableLiftType? detachable = null;
            picker.ChairChosen += t => chair = t;
            picker.DetachableChosen += t => detachable = t;
            picker.BuildCardOf("chair-double").Choose();
            picker.BuildCardOf("detachable-quad").Choose();
            Assert.AreEqual(ChairLiftCatalogue.DoubleId, chair?.Id);
            Assert.AreEqual(DetachableLiftCatalogue.QuadId, detachable?.Id);

            chair = null;
            detachable = null;
            picker.SetLocked(ChairLiftCatalogue.Triple, "Triple chairlift");
            picker.SetLocked(DetachableLiftCatalogue.Six, "Detachable Six");
            picker.ChooseChair(ChairLiftCatalogue.Triple);
            picker.ChooseDetachable(DetachableLiftCatalogue.Six);
            Assert.IsNull(chair, "a locked chairlift does nothing");
            Assert.IsNull(detachable, "a locked detachable does nothing");
        }

        [Test]
        public void ApplyBalance_MarksTheCardsThePlayerCannotAfford()
        {
            var picker = Picker();
            picker.ApplyBalance(1_000_000);
            Assert.IsTrue(picker.BuildCardOf("button").IsAffordable);
            Assert.IsFalse(picker.BuildCardOf("cablecar-150").IsAffordable);
            picker.ApplyBalance(1_000_000_000);
            Assert.IsTrue(picker.Cards.All(c => c.IsAffordable));
        }

        [Test]
        public void CardsKeepTheirElementNames()
        {
            var picker = Picker();
            Assert.AreSame(picker.CardOf(TowLiftCatalogue.TBar), picker.Root.Q<Button>("tow-card-tbar"));
            Assert.AreEqual("T-bar", picker.CardOf(TowLiftCatalogue.TBar).Q<Label>("tow-card-name").text);
            Assert.IsNotNull(picker.CardOf(CableCarCatalogue.CableCar100).Q<Label>("tow-card-price"));
        }
    }
}
