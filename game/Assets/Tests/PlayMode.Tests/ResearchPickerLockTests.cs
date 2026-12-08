using System.Collections;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Research;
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
    /// The locked T-bar card in the tow lift type choice (game-play-research-panel task 2.2; specs research-locks and
    /// tow-lift-build-tool "T-bar not invented").
    /// </summary>
    public sealed class ResearchPickerLockTests : HudFixture
    {
        private static TowLiftBuildTool Tool => Object.FindAnyObjectByType<TowLiftBuildTool>();

        private static Mogul.Simulation.Session.GameSession Session => GameUi.Game;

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
        public IEnumerator NewGame_TBarCardIsLocked_ButtonLiftIsNot([Values(false, true)] bool touch)
        {
            yield return NewGame();
            yield return OpenPicker(touch);
            var picker = Tool.Picker;
            var tbar = picker.CardOf(TowLiftCatalogue.TBar);
            Assert.IsTrue(picker.IsLocked(TowLiftCatalogue.TBar));
            Assert.IsFalse(picker.IsLocked(TowLiftCatalogue.Button), "the Button lift needs no research");
            Assert.IsNull(picker.CardOf(TowLiftCatalogue.Button).Q("tow-card-lock"));
            Assert.IsNotNull(tbar.Q("tow-card-lock"), "a lock icon");
            Assert.AreEqual("Requires research: T-bar lift", tbar.Q<Label>("tow-card-requires").text);
            var open = tbar.Q<Button>("tow-card-open-research");
            Assert.AreEqual("Open Research", open.text);
            Assert.GreaterOrEqual(open.worldBound.width, 44f);
            Assert.GreaterOrEqual(open.worldBound.height, 44f);

            Click(tbar.Q<Label>("tow-card-name"), touch); // the card body
            yield return Frames(2);
            Assert.AreEqual(TowLiftToolState.ChooseType, Tool.State, "choosing the locked card does not start step 1");
            Assert.IsNotNull(Tool.Picker, "the picker stays open");
        }

        [UnityTest]
        public IEnumerator InventedWhileOpen_TheCardUnlocksInPlace_AndCanBeChosen()
        {
            yield return NewGame();
            yield return OpenPicker(false);
            var picker = Tool.Picker;
            Session.DebugInvent(ResearchCatalogue.TBarLiftId);
            yield return Frames(2);
            Assert.AreSame(picker, Tool.Picker, "the same picker, not reopened");
            Assert.IsFalse(picker.IsLocked(TowLiftCatalogue.TBar));
            Assert.IsNull(picker.CardOf(TowLiftCatalogue.TBar).Q("tow-card-open-research"));
            Click(picker.CardOf(TowLiftCatalogue.TBar));
            yield return Frames(2);
            Assert.AreEqual(TowLiftToolState.PlaceBase, Tool.State);
            Assert.AreEqual(TowLiftCatalogue.TBarId, Tool.Type.Id);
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
                Click(Tool.Picker.CardOf(TowLiftCatalogue.TBar).Q<Button>("tow-card-open-research"), touch);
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
            var open = Tool.Picker.CardOf(TowLiftCatalogue.TBar).Q<Button>("tow-card-open-research");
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
    }
}
