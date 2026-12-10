using System.Collections;
using System.Linq;
using Mogul.Presentation.Terrain;
using Mogul.Tools.Buildings;
using Mogul.UI.Build;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The accommodation choice laid out at 1280 × 720 (game-ui-build-cards task 4.2; apartment-build-tool "Choose one of
    /// all apartment designs": the choice scrolls when it does not fit).
    /// </summary>
    public sealed class AccommodationPickerLayoutTests : MogulUiFixture
    {
        private RenderTexture _texture;

        private static ApartmentBuildTool Tool => Object.FindAnyObjectByType<ApartmentBuildTool>();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        [UnityTearDown]
        public IEnumerator LeaveTheGame()
        {
            if (_texture != null)
            {
                if (App != null && App.Ui != null && App.Ui.Panel != null)
                {
                    App.Ui.Panel.targetTexture = null;
                }

                Object.Destroy(_texture);
                _texture = null;
            }

            yield return LeaveToEmptyScene();
        }

        [UnityTest]
        public IEnumerator At1280x720_TheChoiceScrolls_AndEveryCardHasTheSameSize()
        {
            Boot();
            _texture = UseScreenSize(1280, 720);
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true }
                                       && Hud != null && Hud.BuildMenu != null && Tool != null, "Game scene with the HUD");
            yield return Frames(2);

            Click(Hud.BuildMenu.BuildButton);
            yield return null;
            Click(Hud.BuildMenu.TileOf(BuildCategory.Accommodation));
            yield return Frames(3);

            var picker = Tool.Picker;
            Assert.IsNotNull(picker, "the accommodation choice is open");
            var scroll = picker.Root.Q<ScrollView>("apartment-picker-scroll");
            Assert.Greater(scroll.contentContainer.layout.height, scroll.contentViewport.layout.height + 1f, "17 cards don't fit 720 px, so the choice scrolls");
            var screen = picker.Root.panel.visualTree.worldBound;
            Assert.LessOrEqual(picker.Root.Q("apartment-picker").worldBound.yMax, screen.yMax + 0.5f, "the panel stays on screen");
            Assert.LessOrEqual(picker.CancelButton.worldBound.yMax, screen.yMax + 0.5f, "Cancel stays reachable");

            foreach (var card in picker.BuildCards)
            {
                var size = card.Root.layout.size;
                Assert.AreEqual(BuildCard.Width, size.x, 1.5f, card.Data.Key + " width (layout snaps to whole screen pixels)");
                Assert.AreEqual(BuildCard.Height, size.y, 1.5f, card.Data.Key + " height");
            }

            var firstRow = picker.BuildCards.Take(4).Select(c => c.Root.worldBound.y).Distinct().Count();
            Assert.AreEqual(1, firstRow, "the apartment cards wrap into rows of at least four");

            Click(picker.CancelButton);
            yield return null;
            Assert.IsFalse(Tool.IsActive);
        }
    }
}
