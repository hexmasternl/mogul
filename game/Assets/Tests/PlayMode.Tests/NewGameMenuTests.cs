using System.Collections;
using System.IO;
using System.Linq;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Saving;
using Mogul.UI.MainMenu;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// The New game screen on the main menu, in play mode (game-play-map-selection 4.1–4.3; spec map-selection): New
    /// game opens it, Back and Escape leave it, Start begins a game on the chosen map, and every card can be reached and
    /// started by touch alone or by the keyboard alone at 1280 × 720.
    /// </summary>
    public sealed class NewGameMenuTests : SaveFixture
    {
        private const string LowRange = "low-range";

        private static NewGamePanel Screen => Menu.NewGame;

        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        private static VisualElement Focused => (VisualElement)Menu.Root.focusController.focusedElement;

        private static void Send(EventBase evt, VisualElement target)
        {
            using (evt)
            {
                target.SendEvent(evt);
            }
        }

        private IEnumerator OpenTheScreen(bool touch = false)
        {
            yield return LoadMainMenu();
            yield return Frames(2);
            Click(Q("new-game"), touch);
            yield return Frames(3);
            Assert.IsTrue(Screen.IsOpen, "New game opens the New game screen");
        }

        // ---- 4.2 open, leave and start ----

        [UnityTest]
        public IEnumerator NewGame_OpensTheScreen_AndBackReturnsToTheMenu_WithNoGameStarted([Values(false, true)] bool touch)
        {
            Boot();
            var texture = UseScreenSize(1920, 1080);
            yield return OpenTheScreen(touch);

            Assert.AreEqual(SceneNavigator.MainMenuScene, SceneManager.GetActiveScene().name, "no game starts yet");
            Assert.IsTrue(IsShown(Screen.Panel), "the screen is shown");
            Assert.IsFalse(IsShown(Menu.Root.Q("main-menu")), "the menu steps aside");
            Assert.AreEqual(NewGamePanel.Title, Menu.Root.Q<Label>("new-game-title").text);

            Click(Screen.BackButton, touch);
            yield return Frames(5);

            Assert.IsFalse(Screen.IsOpen);
            Assert.IsTrue(IsShown(Menu.Root.Q("main-menu")), "Back returns to the menu");
            Assert.AreEqual(Q("new-game"), Focused, "focus goes back to New game");
            Assert.AreEqual(SceneNavigator.MainMenuScene, SceneManager.GetActiveScene().name, "no game started");
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator Escape_GoesBack()
        {
            Boot();
            var texture = UseScreenSize(1920, 1080);
            yield return OpenTheScreen();

            Send(NavigationCancelEvent.GetPooled(), Focused ?? Screen.Panel);
            yield return Frames(2);

            Assert.IsFalse(Screen.IsOpen, "Escape");
            Assert.IsTrue(IsShown(Menu.Root.Q("main-menu")));
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator StartOnTheLowRange_LoadsIt_WithOnlyItsStartAreaRevealed_AndItsFirstSaveNamesIt()
        {
            Boot();
            yield return LoadMainMenu();
            ClickNewGame(mapId: LowRange);
            yield return WaitForGameScene();

            var loader = Loader;
            var entry = loader.Catalogue.Find(LowRange);
            Assert.AreEqual(LowRange, loader.MapId);
            Assert.AreSame(entry.Map, loader.Map, "the low range's terrain");
            Assert.IsTrue(Game.Profile.SameAs(entry.Profile), "the session plays on the low range's profile");
            var start = entry.PlayAreas.ToDefinition().StartAreaId;
            CollectionAssert.AreEquivalent(new[] { start }, Game.PlayArea.Revealed.ToArray(), "only the start area is revealed");
            var view = Mogul.Presentation.Viewing.CameraRig.Current.TargetView;
            Assert.AreEqual(entry.StartView.Focus.x, view.Focus.x, 5f, "opens on the low range's start view");
            Assert.AreEqual(entry.StartView.Focus.y, view.Focus.y, 5f);
            Assert.IsNull(Mogul.Simulation.Terrain.MapChoice.Pending, "the choice is used once");

            yield return SaveAndWait();
            using (var stream = File.OpenRead(MainFile))
            {
                Assert.AreEqual(LowRange, SaveFormat.ReadHeader(stream).MapId, "the first save names the low range");
            }
        }

        // ---- 4.3 touch only, keyboard only, 44 px targets, scrolling at 1280 × 720 ----

        [UnityTest]
        public IEnumerator TouchOnly_At1280x720_EveryCardIsReachableAndSelectable_AndStartBeginsOnTheLast()
        {
            Boot();
            var texture = UseScreenSize(1280, 720);
            yield return OpenTheScreen(touch: true);
            Click(Screen.NextButton, touch: true); // Career is selected: the setup step
            yield return Frames(3);
            Assert.AreEqual(NewGameStep.Setup, Screen.Step);

            var screen = Menu.Root.panel.visualTree.worldBound;
            AssertInside(screen, Screen.Frame.worldBound, "the New game panel at 1280×720", 1f);
            foreach (var button in Buttons(Screen.Container))
            {
                Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, $"{button.name} width");
                Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, $"{button.name} height");
            }

            var viewport = Screen.Maps.List.contentViewport;
            foreach (var card in Screen.Maps.Cards)
            {
                Screen.Maps.List.ScrollTo(card.Root); // the touch drag or the scroll bar
                yield return Frames(2);
                AssertInside(viewport.worldBound, card.Root.worldBound, card.Map.Id + " scrolled into view", 1f);
                AssertInside(Screen.Frame.worldBound, card.Root.worldBound, card.Map.Id + " inside the panel", 1f);
                Click(card.Root, touch: true);
                Assert.AreEqual(card.Map.Id, Screen.Maps.SelectedId, "a tap selects " + card.Map.Id);
                Assert.IsTrue(IsShown(card.Altitudes) && IsShown(card.Climate) && IsShown(card.Difficulty), "the facts are text on the card");
            }

            AssertInside(Screen.Frame.worldBound, Screen.StartButton.worldBound, "Start", 1f);
            var last = Screen.Maps.Cards.Last().Map.Id;
            Click(Screen.StartButton, touch: true);
            yield return WaitForGameScene();
            Assert.AreEqual(last, Loader.MapId, "Start begins on the tapped map");
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator Layout_FitsTheScreen_AndEveryCardScrollsIntoView(
            [Values("1280x720", "3840x2160", "720x1280")] string size)
        {
            var parts = size.Split('x');
            var (width, height) = (int.Parse(parts[0]), int.Parse(parts[1]));
            Boot();
            var texture = UseScreenSize(width, height);
            yield return OpenTheScreen();
            Screen.Next();
            yield return Frames(3);

            var screen = Menu.Root.panel.visualTree.worldBound;
            AssertInside(screen, Screen.Frame.worldBound, $"the panel at {size}", 1f);
            AssertInside(Screen.Frame.worldBound, Screen.BackButton.worldBound, "Back", 1f);
            AssertInside(Screen.Frame.worldBound, Screen.StartButton.worldBound, "Start", 1f);
            var list = Screen.Maps.List;
            Assert.AreEqual(list.resolvedStyle.width < MapCardList.NarrowWidth, Screen.Maps.IsVertical,
                $"a vertical list only on a narrow panel (list {list.resolvedStyle.width:0} px)");
            foreach (var card in Screen.Maps.Cards)
            {
                Assert.GreaterOrEqual(card.Root.layout.width + 0.5f, 44f, card.Map.Id);
                Assert.GreaterOrEqual(card.Root.layout.height + 0.5f, 44f, card.Map.Id);
                list.ScrollTo(card.Root);
                yield return Frames(2);
                AssertInside(list.contentViewport.worldBound, card.Root.worldBound, $"{card.Map.Id} scrolled into view at {size}", 1f);
            }

            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator KeyboardOnly_RightThenEnter_StartsOnTheNextCard()
        {
            Boot();
            var texture = UseScreenSize(1280, 720);
            yield return LoadMainMenu();
            Q("new-game").Focus();
            yield return null;
            Send(NavigationSubmitEvent.GetPooled(), Focused);
            yield return Frames(3);
            Assert.IsTrue(Screen.IsOpen, "Enter on New game opens the screen");
            Assert.AreSame(Screen.Modes[0].Root, Focused, "the Career card has focus");
            Send(KeyDownEvent.GetPooled('\n', KeyCode.Return, EventModifiers.None), Focused);
            yield return Frames(3);
            Assert.AreEqual(NewGameStep.Setup, Screen.Step, "Enter is Next on the mode step");

            var ids = Screen.Maps.Cards.Select(c => c.Map.Id).ToList();
            var next = ids[ids.IndexOf(MapCatalogue.BaseId) + 1];
            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Right), Focused);
            yield return null;
            Assert.AreEqual(next, Screen.Maps.SelectedId, "Right selects the next card");
            Assert.AreSame(Screen.Maps.Selected.Root, Focused, "focus follows the selection");

            Send(KeyDownEvent.GetPooled('\n', KeyCode.Return, EventModifiers.None), Focused);
            yield return WaitForGameScene();
            Assert.AreEqual(next, Loader.MapId, "Enter starts a game on it");
            Object.Destroy(texture);
        }

        // ---- game-play-new-game-setup 3.3: Start uses the chosen setup ----

        [UnityTest]
        public IEnumerator HardCareer_RunsWithTheHardValues_AndTheChosenName()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            Screen.Next();
            Screen.SelectPreset(Mogul.Simulation.Setup.DifficultyPreset.Hard);
            Screen.SetName("Alpenrose");
            Assert.IsTrue(Screen.CanStart, Screen.NameIssueText);
            Screen.StartGame();
            yield return WaitForGameScene();

            Assert.AreEqual(Mogul.Simulation.Setup.GameMode.Career, Game.Setup.Mode, "setup reads Career");
            Assert.AreEqual(Mogul.Simulation.Setup.DifficultyPreset.Hard, Game.Setup.Difficulty.Preset, "setup reads Hard");
            var hard = Mogul.Simulation.Setup.DifficultyValues.FromPreset(Mogul.Simulation.Setup.DifficultyPreset.Hard);
            Assert.AreEqual(hard.ConstructionPrices, Game.Difficulty.ConstructionPrices, 1e-9);
            Assert.AreEqual(hard.BreakdownRate, Game.Difficulty.BreakdownRate, 1e-9);
            Assert.AreEqual("Alpenrose", Game.Resort.Name);
            Assert.AreEqual("alpenrose", Game.Resort.Slug, "its first save is alpenrose.mgl");
            Assert.IsNull(Mogul.Simulation.Setup.GameSetupChoice.Pending, "the setup is used once");
            Assert.IsNull(Mogul.Simulation.Setup.GameSetupChoice.PendingResortName, "the name is used once");
        }

        // ---- game-play-new-game-setup 3.4: keyboard extras, touch only, 44 px targets, scrolling at 1280 × 720 ----

        [UnityTest]
        public IEnumerator EscapeStepsBack_FromTheCareerSetup_ToTheModeStepWithCareerSelected()
        {
            Boot();
            var texture = UseScreenSize(1280, 720);
            yield return OpenTheScreen();
            Screen.Next();
            yield return Frames(3);
            Assert.AreEqual(NewGameStep.Setup, Screen.Step);

            Send(NavigationCancelEvent.GetPooled(), Focused ?? Screen.Panel);
            yield return Frames(2);
            Assert.IsTrue(Screen.IsOpen, "Escape steps back, it does not close");
            Assert.AreEqual(NewGameStep.Mode, Screen.Step);
            Assert.AreEqual(Mogul.Simulation.Setup.GameMode.Career, Screen.SelectedMode, "Career still selected");

            Send(KeyDownEvent.GetPooled('\0', KeyCode.Escape, EventModifiers.None), Focused ?? Screen.Panel);
            yield return Frames(2);
            Assert.IsFalse(Screen.IsOpen, "Escape on the mode step leaves the screen");
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator KeyboardOnly_ArrowsPickSandbox_AndEnterGoesOn()
        {
            Boot();
            var texture = UseScreenSize(1280, 720);
            yield return OpenTheScreen();
            yield return Frames(2);
            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Right), Focused);
            Send(NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Right), Focused);
            yield return null;
            Assert.AreEqual(Mogul.Simulation.Setup.GameMode.Sandbox, Screen.SelectedMode, "arrows move the mode selection");
            Assert.AreSame(Screen.Modes[2].Root, Focused, "focus follows the selection");
            Send(NavigationSubmitEvent.GetPooled(), Focused);
            yield return Frames(3);
            Assert.AreEqual(NewGameStep.Setup, Screen.Step);
            Assert.IsFalse(IsShown(Screen.DifficultySection), "Sandbox has no difficulty");
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator TouchOnly_At1280x720_ACustomCareer_EveryValueReachable_AndStarted()
        {
            Boot();
            var texture = UseScreenSize(1280, 720);
            yield return OpenTheScreen(touch: true);
            var screen = Menu.Root.panel.visualTree.worldBound;
            foreach (var card in Screen.Modes)
            {
                AssertInside(screen, card.Root.worldBound, card.Mode + " card on screen", 1f);
                Assert.IsTrue(IsShown(card.Description), "the description is visible text");
            }

            Click(Screen.Modes[0].Root, touch: true);
            Click(Screen.NextButton, touch: true);
            yield return Frames(3);
            Assert.AreEqual(NewGameStep.Setup, Screen.Step);

            yield return TapInBody(Screen.PresetButtons[Mogul.Simulation.Setup.DifficultyPreset.Custom]);
            Assert.AreEqual(Mogul.Simulation.Setup.DifficultyPreset.Custom, Screen.Preset);
            yield return Frames(2);
            var picks = new[]
            {
                Mogul.Simulation.Setup.DifficultyLevel.Easy, Mogul.Simulation.Setup.DifficultyLevel.Hard, Mogul.Simulation.Setup.DifficultyLevel.Easy,
                Mogul.Simulation.Setup.DifficultyLevel.Hard, Mogul.Simulation.Setup.DifficultyLevel.Easy,
            };
            foreach (var row in Screen.DifficultyRows)
            {
                yield return TapInBody(row.SegmentOf(picks[(int)row.Setting]));
                Assert.IsTrue(IsShown(row.Value), row.Setting + " value as text");
            }

            foreach (var button in Buttons(Screen.Container).Where(IsShown))
            {
                Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, $"{button.name} width");
                Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, $"{button.name} height");
            }

            AssertInside(screen, Screen.Frame.worldBound, "the panel at 1280×720", 1f);
            AssertInside(Screen.Frame.worldBound, Screen.StartButton.worldBound, "Start", 1f);
            Click(Screen.StartButton, touch: true);
            yield return WaitForGameScene();
            Assert.AreEqual(Mogul.Simulation.Setup.DifficultyPreset.Custom, Game.Setup.Difficulty.Preset);
            CollectionAssert.AreEqual(picks, Game.Setup.Difficulty.Levels.ToArray(), "every value as tapped");
            Object.Destroy(texture);
        }

        /// <summary>Scrolls the body to <paramref name="button"/> (the touch drag), checks it is in view and taps it.</summary>
        private IEnumerator TapInBody(Button button)
        {
            Screen.Body.ScrollTo(button);
            yield return Frames(2);
            AssertInside(Screen.Body.contentViewport.worldBound, button.worldBound, button.name + " scrolled into view", 1f);
            Click(button, touch: true);
            yield return null;
        }
    }
}
