using System.Linq;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.UI.Build.TowLift;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace Mogul.Tests.Lifts
{
    /// <summary>The lift unlock query and the locked gondola cards (gondola task 1.2).</summary>
    public sealed class LiftUnlocksTests
    {
        private const string PickerPath = "Assets/Mogul/UI/Build/TowLift/TowLiftTypePicker.uxml";

        private sealed class LocksGondola10 : ILiftUnlocks
        {
            public bool IsUnlocked(string liftTypeId) => liftTypeId != GondolaLiftCatalogue.Gondola10Id;
        }

        private static TowLiftTypePicker NewPicker() =>
            new TowLiftTypePicker(AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(PickerPath), TowLiftCatalogue.All, GondolaLiftCatalogue.All);

        [Test]
        public void NewGame_HasBothGondolaTypesLocked_UntilTheGondolaIsInvented()
        {
            // gondola-catalogue "Research node unlocks the type" (game-play-tbar-start-lift).
            var session = new GameSession(SyntheticTowTerrain.Slope(10f), new System.Collections.Generic.HashSet<int>());
            Assert.IsInstanceOf<AllLiftsUnlocked>(session.LiftUnlocks);
            foreach (var type in GondolaLiftCatalogue.All)
            {
                Assert.IsFalse(session.IsLiftUnlocked(type.Id), type.Id);
                Assert.IsFalse(new SessionLiftUnlocks(session).IsUnlocked(type.Id), type.Id);
            }

            Assert.IsTrue(session.DebugInvent(GondolaLiftCatalogue.ResearchId));
            foreach (var type in GondolaLiftCatalogue.All)
            {
                Assert.IsTrue(session.IsLiftUnlocked(type.Id), type.Id);
                Assert.IsTrue(new SessionLiftUnlocks(session).IsUnlocked(type.Id), type.Id);
            }
        }

        [Test]
        public void Picker_ShowsFourTypes_WithRidersCapacityAndLength()
        {
            var picker = NewPicker();
            Assert.AreEqual(4, picker.Root.Q("tow-picker-cards").childCount);
            foreach (var g in GondolaLiftCatalogue.All)
            {
                var texts = picker.CardOf(g).Query<Label>().ToList().Select(l => l.text).ToList();
                CollectionAssert.Contains(texts, g.DisplayName);
                CollectionAssert.Contains(texts, TowLiftTypePicker.RidersText(g));
                CollectionAssert.Contains(texts, TowLiftTypePicker.CapacityText(g));
                CollectionAssert.Contains(texts, TowLiftTypePicker.LengthText(g));
            }

            Assert.AreEqual("2,400 skiers per hour", TowLiftTypePicker.CapacityText(GondolaLiftCatalogue.Gondola8));
            Assert.AreEqual("1,000–5,000 m long", TowLiftTypePicker.LengthText(GondolaLiftCatalogue.Gondola10));
        }

        [Test]
        public void LockedGondola10_ShowsNeedsResearch_AndChoosingItDoesNothing()
        {
            var picker = NewPicker();
            picker.ApplyUnlocks(new LocksGondola10());
            var chosen = 0;
            picker.GondolaChosen += _ => chosen++;

            Assert.IsTrue(picker.IsLocked(GondolaLiftCatalogue.Gondola10));
            Assert.IsFalse(picker.IsLocked(GondolaLiftCatalogue.Gondola8));
            var card = picker.CardOf(GondolaLiftCatalogue.Gondola10);
            Assert.IsTrue(card.ClassListContains("tow-picker__card--disabled"));
            CollectionAssert.Contains(card.Query<Label>().ToList().Select(l => l.text).ToList(), TowLiftTypePicker.NeedsResearchText);
            Assert.AreEqual("Needs research", TowLiftTypePicker.NeedsResearchText);

            picker.ChooseGondola(GondolaLiftCatalogue.Gondola10);
            Assert.AreEqual(0, chosen, "a locked type does nothing");
            picker.ChooseGondola(GondolaLiftCatalogue.Gondola8);
            Assert.AreEqual(1, chosen);

            picker.ApplyUnlocks(AllLiftsUnlocked.Instance);
            Assert.IsFalse(picker.IsLocked(GondolaLiftCatalogue.Gondola10));
            Assert.IsNull(card.Q("tow-card-lock-row"));
        }
    }
}
