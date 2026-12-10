using System.Collections;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Tools.Buildings;
using Mogul.Tools.Lifts;
using Mogul.Tools.Services;
using Mogul.UI.Build;
using Mogul.UI.Build.TowLift;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// Choosing build cards with touch and keyboard, grid-order focus and Escape in every picker (game-ui-build-cards task
    /// 4.5; build-cards "Tap a card", "Keyboard choice").
    /// </summary>
    public sealed class BuildCardInputTests : MogulUiFixture
    {
        private InputTestFixture _input;
        private Keyboard _keyboard;

        [UnityTearDown]
        public IEnumerator LeaveTheGame()
        {
            _input?.TearDown();
            _input = null;
            yield return LeaveToEmptyScene();
        }

        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        private static TowLiftBuildTool Lifts => Object.FindAnyObjectByType<TowLiftBuildTool>();

        private static ApartmentBuildTool Accommodation => Object.FindAnyObjectByType<ApartmentBuildTool>();

        private static ServiceBuildTool Services => Object.FindAnyObjectByType<ServiceBuildTool>();

        private static void Send(EventBase evt, VisualElement target)
        {
            using (evt)
            {
                target.SendEvent(evt);
            }
        }

        private static VisualElement FocusedIn(VisualElement root) => root.focusController.focusedElement as VisualElement;

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded
                                       && Hud != null && Hud.BuildMenu != null && SimulationRunner.Current != null, "Game scene with the HUD");
            yield return null;
            yield return null;
        }

        private static IEnumerator Open(BuildCategory category)
        {
            var menu = Hud.BuildMenu;
            if (!menu.IsOpen)
            {
                Click(menu.BuildButton);
            }

            yield return null;
            Click(menu.TileOf(category));
            yield return null;
            yield return null; // the picker lays out
        }

        private IEnumerator Escape()
        {
            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            yield return null; // the UI sees the same Escape as a navigation cancel; let it pass
        }

        [UnityTest]
        public IEnumerator TapTheSmallChaletCard_StartsItsPlacement()
        {
            yield return NewGame();
            yield return Open(BuildCategory.Accommodation);
            var card = Accommodation.Picker.BuildCardOf("chalet-small");
            Assert.IsNotNull(card, "the accommodation choice offers the Small chalet");
            Click(card.Root, touch: true);
            yield return null;
            Assert.AreEqual(ApartmentToolState.Place, Accommodation.State, "the tap starts placement");
            Assert.AreEqual(LodgingCatalogue.IdOf(LodgingType.Chalet, LodgingSize.Small), Accommodation.Design.Id);
        }

        [UnityTest]
        public IEnumerator ArrowsToTheTBar_AndEnter_StartsStep1()
        {
            yield return NewGame();
            yield return Open(BuildCategory.Lifts);
            var picker = Lifts.Picker;
            var button = picker.BuildCardOf(TowLiftTypePicker.KeyOf(TowLiftCatalogue.Button)).Root;
            var tbar = picker.BuildCardOf(TowLiftTypePicker.KeyOf(TowLiftCatalogue.TBar)).Root;
            Assert.AreSame(button, FocusedIn(picker.Root), "the first card has focus when the choice opens");

            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Right), FocusedIn(picker.Root));
            yield return null;
            Assert.AreSame(tbar, FocusedIn(picker.Root), "Right moves to the T-bar");
            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Left), FocusedIn(picker.Root));
            yield return null;
            Assert.AreSame(button, FocusedIn(picker.Root), "Left moves back");
            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Right), FocusedIn(picker.Root));
            yield return null;

            Send(NavigationSubmitEvent.GetPooled(), FocusedIn(picker.Root));
            yield return null;
            Assert.AreEqual(TowLiftToolState.PlaceBase, Lifts.State, "Enter on the T-bar starts step 1");
            Assert.AreEqual(TowLiftCatalogue.TBarId, Lifts.Type.Id);
        }

        [UnityTest]
        public IEnumerator LiftChoice_FocusRunsThroughAllThirteenCards_InOrder()
        {
            // game-play-chairlift-build-and-lift-picker 2.3: the wrapped grid of 13 lift cards keeps keyboard order.
            yield return NewGame();
            yield return Open(BuildCategory.Lifts);
            var picker = Lifts.Picker;
            Assert.AreEqual(13, picker.Cards.Count);
            var tbar = picker.BuildCardOf("tbar").Root;
            tbar.Focus();
            yield return null;
            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Right), tbar);
            yield return null;
            Assert.AreSame(picker.BuildCardOf("chair-double").Root, FocusedIn(picker.Root), "Right from the T-bar reaches the Double chairlift");
            var last = picker.Cards[picker.Cards.Count - 1].Root;
            Assert.AreEqual("Cable car 150", picker.Cards[picker.Cards.Count - 1].Header.text);
            last.Focus();
            yield return null;
            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Down), last);
            yield return null;
            Assert.AreSame(picker.CancelButton, FocusedIn(picker.Root), "Down from the last row reaches Cancel");
        }

        [UnityTest]
        public IEnumerator FocusMovesInGridOrder_DownToCancel_AndBackUp()
        {
            yield return NewGame();
            yield return Open(BuildCategory.Accommodation);
            var picker = Accommodation.Picker;
            var cards = picker.AllCards;
            Assert.Greater(cards.Count, 4);
            var first = cards[0];
            var firstTop = first.worldBound.yMin;
            var rowLength = cards.TakeWhile(c => Mathf.Abs(c.worldBound.yMin - firstTop) < 4f).Count();
            Assert.Greater(rowLength, 1, "the cards wrap into rows of several cards");

            first.Focus();
            yield return null;
            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Down), first);
            yield return null;
            var below = FocusedIn(picker.Root);
            Assert.AreNotSame(first, below);
            Assert.Greater(below.worldBound.yMin, firstTop + 4f, "Down moves to the row below");
            Assert.Less(Mathf.Abs(below.worldBound.center.x - first.worldBound.center.x), first.worldBound.width,
                "into the same column");
            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Up), below);
            yield return null;
            Assert.AreSame(first, FocusedIn(picker.Root), "Up moves back");

            var last = cards[cards.Count - 1];
            last.Focus();
            yield return null;
            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Down), last);
            yield return null;
            Assert.AreSame(picker.CancelButton, FocusedIn(picker.Root), "Down from the last row reaches Cancel");
            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Up), picker.CancelButton);
            yield return null;
            Assert.IsTrue(cards.Contains(FocusedIn(picker.Root) as Button), "Up from Cancel returns to the cards");
        }

        [UnityTest]
        public IEnumerator Escape_ClosesEveryPicker()
        {
            _input = new InputTestFixture();
            _input.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return NewGame();

            yield return Open(BuildCategory.Lifts);
            Assert.IsNotNull(Lifts.Picker);
            yield return Escape();
            Assert.IsFalse(Lifts.IsActive, "Escape closes the lift type choice");

            yield return Open(BuildCategory.Accommodation);
            Assert.IsNotNull(Accommodation.Picker);
            yield return Escape();
            Assert.IsFalse(Accommodation.IsActive, "Escape closes the accommodation choice");

            yield return Open(BuildCategory.Services);
            Assert.IsNotNull(Services.Picker);
            yield return Escape();
            Assert.IsFalse(Services.IsActive, "Escape closes the Services picker");
        }
    }
}
