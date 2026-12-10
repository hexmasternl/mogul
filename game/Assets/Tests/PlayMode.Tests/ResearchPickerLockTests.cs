using System.Collections;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Tools.Lifts;
using Mogul.UI.Build;
using Mogul.UI.Build.TowLift;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// Locked cards in the tow lift type choice (game-play-research-panel task 2.2, game-play-tbar-start-lift task 3.2;
    /// specs research-locks and tow-lift-build-tool "New game lift line-up"): the Button lift and the T-bar are start
    /// lifts, every gondola and cable car needs research.
    /// </summary>
    public sealed class ResearchPickerLockTests : HudFixture
    {
        private static TowLiftBuildTool Tool => Object.FindAnyObjectByType<TowLiftBuildTool>();

        private static Mogul.Simulation.Session.GameSession Session => GameUi.Game;

        private static CableCarType CableCar80 => CableCarCatalogue.Get(CableCarCatalogue.CableCar80Id);

        private static IEnumerator OpenPicker(bool touch)
        {
            var menu = GameUi.BuildMenu;
            Click(menu.BuildButton, touch);
            yield return null;
            Click(menu.TileOf(BuildCategory.Lifts), touch);
            yield return Frames(2);
            Assert.IsNotNull(Tool.Picker, "the type choice is open");
        }

        [UnityTest]
        public IEnumerator NewGame_LineUp_TowLiftsFree_GondolasAndCableCarsLocked()
        {
            // tow-lift-build-tool "New game line-up".
            yield return NewGame();
            yield return OpenPicker(false);
            var picker = Tool.Picker;
            foreach (var tow in TowLiftCatalogue.All)
            {
                Assert.IsFalse(picker.IsLocked(tow), tow.Id + " is a start lift");
                Assert.IsNull(picker.CardOf(tow).Q("tow-card-lock"), tow.Id);
            }

            foreach (var gondola in GondolaLiftCatalogue.All)
            {
                Assert.IsTrue(picker.IsLocked(gondola), gondola.Id);
                Assert.IsNotNull(picker.CardOf(gondola).Q("tow-card-lock"), gondola.Id + " lock icon");
                Assert.IsNotNull(picker.CardOf(gondola).Q<Label>("tow-card-requires"), gondola.Id + " caption");
            }

            foreach (var car in CableCarCatalogue.All)
            {
                Assert.IsTrue(picker.IsLocked(car), car.Id);
                Assert.IsNotNull(picker.CardOf(car).Q("tow-card-lock"), car.Id + " lock icon");
                Assert.AreEqual("Requires research: Cable car", picker.CardOf(car).Q<Label>("tow-card-requires").text, car.Id);
            }
        }

        [UnityTest]
        public IEnumerator NewGame_TBarCard_StartsStepOne([Values(false, true)] bool touch)
        {
            // research-locks "T-bar in a new game", tow-lift-build-tool "T-bar not invented".
            yield return NewGame();
            yield return OpenPicker(touch);
            Click(Tool.Picker.CardOf(TowLiftCatalogue.TBar), touch);
            yield return Frames(2);
            Assert.AreEqual(TowLiftToolState.PlaceBase, Tool.State);
            Assert.AreEqual(TowLiftCatalogue.TBarId, Tool.Type.Id);
            Tool.End();
        }

        [UnityTest]
        public IEnumerator NewGame_CableCarCardIsLocked([Values(false, true)] bool touch)
        {
            // research-locks "Locked card" and "Choosing a locked card" (tow-lift-build-tool "Locked cable car").
            yield return NewGame();
            yield return OpenPicker(touch);
            var picker = Tool.Picker;
            var card = picker.CardOf(CableCar80);
            Assert.IsNotNull(card.Q("tow-card-lock"), "a lock icon");
            Assert.AreEqual("Requires research: Cable car", card.Q<Label>("tow-card-requires").text);
            var open = card.Q<Button>("tow-card-open-research");
            Assert.AreEqual("Open Research", open.text);
            Assert.GreaterOrEqual(open.worldBound.width, 44f);
            Assert.GreaterOrEqual(open.worldBound.height, 44f);

            Click(card.Q<Label>("tow-card-name"), touch); // the card body
            yield return Frames(2);
            Assert.AreEqual(TowLiftToolState.ChooseType, Tool.State, "choosing the locked card starts no tool");
            Assert.IsNotNull(Tool.Picker, "the picker stays open");
        }

        [UnityTest]
        public IEnumerator NewGame_GondolaCardIsLocked()
        {
            // tow-lift-build-tool "Locked gondola".
            yield return NewGame();
            yield return OpenPicker(false);
            var gondola = GondolaLiftCatalogue.Get(GondolaLiftCatalogue.Gondola8Id);
            var card = Tool.Picker.CardOf(gondola);
            Assert.IsNotNull(card.Q("tow-card-lock"));
            Assert.IsNotNull(card.Q<Button>("tow-card-open-research"));
            Click(card.Q<Label>("tow-card-name"));
            yield return Frames(2);
            Assert.AreEqual(TowLiftToolState.ChooseType, Tool.State);
            Assert.IsNotNull(Tool.Picker);
        }

        [UnityTest]
        public IEnumerator GondolaInventedWhileOpen_TheCardsUnlockInPlace()
        {
            // tow-lift-build-tool "Gondola unlocked while the choice is open".
            yield return NewGame();
            yield return OpenPicker(false);
            var picker = Tool.Picker;
            Session.DebugInvent(GondolaLiftCatalogue.ResearchId);
            yield return Frames(2);
            Assert.AreSame(picker, Tool.Picker, "the same picker, not reopened");
            foreach (var gondola in GondolaLiftCatalogue.All)
            {
                Assert.IsFalse(picker.IsLocked(gondola), gondola.Id);
                Assert.IsNull(picker.CardOf(gondola).Q("tow-card-open-research"), gondola.Id);
            }

            Assert.IsTrue(picker.IsLocked(CableCar80), "the cable car keeps its own lock");
        }

        [UnityTest]
        public IEnumerator CableCarInventedWhileOpen_TheCardsUnlockInPlace()
        {
            // research-locks "Invented while open".
            yield return NewGame();
            yield return OpenPicker(false);
            var picker = Tool.Picker;
            Session.DebugInvent(CableCarCatalogue.ResearchId);
            yield return Frames(2);
            Assert.AreSame(picker, Tool.Picker);
            foreach (var car in CableCarCatalogue.All)
            {
                Assert.IsFalse(picker.IsLocked(car), car.Id);
                Assert.IsNull(picker.CardOf(car).Q("tow-card-open-research"), car.Id);
            }
        }

        [UnityTest]
        public IEnumerator OpenResearch_ClosesThePicker_AndOpensResearch([Values(false, true)] bool touch)
        {
            yield return NewGame();
            yield return OpenPicker(touch);
            var opened = 0;
            var previous = ResearchLinks.OpenResearch;
            ResearchLinks.OpenResearch = () => opened++;
            try
            {
                var card = Tool.Picker.CardOf(CableCar80);
                Tool.Picker.Root.Q<ScrollView>("tow-picker-scroll").ScrollTo(card); // 13 cards: the cable cars may sit below the fold
                yield return Frames(2);
                Click(card.Q<Button>("tow-card-open-research"), touch);
                yield return Frames(2);
                Assert.IsFalse(Tool.IsActive, "the tool ended like Cancel");
                Assert.AreEqual(1, opened, "Open Research ran once");
            }
            finally
            {
                ResearchLinks.OpenResearch = previous;
            }
        }

        [UnityTest]
        public IEnumerator Keyboard_FocusReachesOpenResearch_AndSubmitRunsIt()
        {
            yield return NewGame();
            yield return OpenPicker(false);
            var open = Tool.Picker.CardOf(CableCar80).Q<Button>("tow-card-open-research");
            Assert.IsTrue(open.focusable && open.canGrabFocus, "Open Research takes focus");
            var opened = 0;
            var previous = ResearchLinks.OpenResearch;
            ResearchLinks.OpenResearch = () => opened++;
            try
            {
                open.Focus();
                yield return null;
                Assert.AreSame(open, open.focusController.focusedElement);
                using (var submit = NavigationSubmitEvent.GetPooled())
                {
                    open.SendEvent(submit);
                }

                yield return Frames(2);
                Assert.AreEqual(1, opened);
                Assert.IsFalse(Tool.IsActive);
            }
            finally
            {
                ResearchLinks.OpenResearch = previous;
            }
        }

        [UnityTest]
        public IEnumerator NewGame_FullLineUp_ThreeChoosable_TenLockedWithNotAvailable()
        {
            // tow-lift-build-tool "New game lift line-up" (game-play-chairlift-build-and-lift-picker 2.3).
            yield return NewGame();
            yield return OpenPicker(false);
            var picker = Tool.Picker;
            CollectionAssert.AreEqual(new[]
                {
                    "Button lift", "T-bar", "Double chairlift", "Triple chairlift", "Quad chairlift", "Detachable Quad", "Detachable Six",
                    "Detachable Eight", "Gondola 8", "Gondola 10", "Cable car 80", "Cable car 100", "Cable car 150",
                },
                System.Linq.Enumerable.Select(picker.Cards, c => c.Header.text));
            var free = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Where(picker.Cards, c => !c.IsLocked));
            CollectionAssert.AreEqual(new[] { "button", "tbar", "chair-double" }, System.Linq.Enumerable.Select(free, c => c.Data.Key));
            foreach (var card in picker.Cards)
            {
                if (card.IsLocked)
                {
                    Assert.AreEqual(BuildCard.NotAvailableText, card.PriceLabel.text, card.Data.Key);
                    StringAssert.StartsWith("Requires research: ", card.Root.Q<Label>("tow-card-requires").text, card.Data.Key);
                }
            }

            Assert.AreEqual("Requires research: Triple chairlift",
                picker.CardOf(Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.Triple).Q<Label>("tow-card-requires").text);
        }

        [UnityTest]
        public IEnumerator TripleInventedWhileOpen_TheCardUnlocksInPlace()
        {
            // research-locks "Pickers update on invention".
            yield return NewGame();
            yield return OpenPicker(false);
            var picker = Tool.Picker;
            var triple = Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.Triple;
            Assert.IsTrue(picker.IsLocked(triple));
            Session.DebugInvent("research.lifts.triple-chair");
            yield return Frames(2);
            Assert.AreSame(picker, Tool.Picker, "the same picker, not reopened");
            Assert.IsFalse(picker.IsLocked(triple));
            Assert.IsNull(picker.CardOf(triple).Q("tow-card-open-research"));
            StringAssert.StartsWith("from Tl ", picker.BuildCardOf("chair-triple").PriceLabel.text);
            Assert.IsTrue(picker.IsLocked(Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.Quad), "the Quad keeps its lock");
            Tool.End();
        }

        [UnityTest]
        public IEnumerator LockedOverlay_IsCentredOnTheCard()
        {
            // build-cards "Locked overlay centred" (game-play-chairlift-build-and-lift-picker 1.2).
            yield return NewGame();
            yield return OpenPicker(false);
            yield return Frames(3);
            var card = Tool.Picker.CardOf(CableCar80);
            var centre = card.worldBound.center.x;
            var line = card.Q(className: "build-card__state-line");
            var open = card.Q<Button>("tow-card-open-research");
            Assert.AreEqual(centre, line.worldBound.center.x, 1.5f, "the lock and caption line is centred");
            Assert.AreEqual(centre, open.worldBound.center.x, 3f, "the Open Research button is centred (within rounding of its scaled width)");
            Assert.GreaterOrEqual(open.resolvedStyle.width, 44f);
            Assert.GreaterOrEqual(open.resolvedStyle.height, 44f);        }
    }
}
