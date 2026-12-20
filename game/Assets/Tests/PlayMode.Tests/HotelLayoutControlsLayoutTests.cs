using System.Collections;
using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Session;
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
    /// The hotel layout row of the step bar at 1280 × 720, 1440 × 900 and 1920 × 1080 (game-play-hotel-build-tool task 4.4,
    /// design risks "step bar crowding"): Shape, − / + per wing, rotate, Back, Place and Cancel are all on screen, none
    /// overlaps another, and every button is at least 44 × 44.
    /// </summary>
    public sealed class HotelLayoutControlsLayoutTests : MogulUiFixture
    {
        private RenderTexture _texture;

        private static ApartmentBuildTool Tool => Object.FindAnyObjectByType<ApartmentBuildTool>();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        private static GameSession Game => SimulationRunner.Current.Session;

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
        public IEnumerator HotelStepBar_ShowsEveryControl_WithoutOverlap_AtLeast44([Values(1280, 1440, 1920)] int width)
        {
            var height = width == 1280 ? 720 : width == 1440 ? 900 : 1080;
            Boot();
            _texture = UseScreenSize(width, height);
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true }
                                       && Hud != null && Hud.BuildMenu != null && Tool != null && SimulationRunner.Current != null, "Game scene with the HUD");
            Game.Research.Invent(HotelPresenterTests.HotelsResearch);
            Game.Research.Invent(HotelPresenterTests.LuxuryHotelsResearch);
            yield return Frames(2);

            Click(Hud.BuildMenu.BuildButton);
            yield return null;
            Click(Hud.BuildMenu.TileOf(BuildCategory.Accommodation));
            yield return Frames(2);
            Tool.ChooseDesign(HotelCatalogue.Get(HotelSize.Large, HotelVariant.Luxurious));
            Tool.ChangeSections(HotelSide.Left, 1);
            yield return Frames(3);

            Assert.IsNotNull(Tool.LayoutRow, "the hotel layout row is shown");
            var screen = Tool.StepBar.Root.panel.visualTree.worldBound;
            var bar = Tool.StepBar.Root.worldBound;
            var buttons = new List<Button>
            {
                Tool.StraightButton, Tool.AngledButton, Tool.LeftRemoveButton, Tool.LeftAddButton, Tool.RightRemoveButton, Tool.RightAddButton,
                Tool.RotateLeftButton, Tool.RotateRightButton,
            };
            foreach (var b in Tool.StepBar.Root.Q("step-bar-buttons").Query<Button>().ToList())
            {
                if (!buttons.Contains(b))
                {
                    buttons.Add(b);
                }
            }
            var targets = new List<VisualElement>(buttons) { Tool.LeftCountLabel, Tool.RightCountLabel };

            foreach (var target in targets)
            {
                var r = target.worldBound;
                Assert.AreEqual(DisplayStyle.Flex, target.resolvedStyle.display, target.name);
                Assert.IsTrue(r.xMin >= screen.xMin - 0.5f && r.xMax <= screen.xMax + 0.5f && r.yMin >= screen.yMin - 0.5f && r.yMax <= screen.yMax + 0.5f,
                    $"{target.name} {r} is on screen {screen}");
                Assert.IsTrue(r.xMin >= bar.xMin - 0.5f && r.xMax <= bar.xMax + 0.5f, $"{target.name} {r} inside the step bar {bar}");
            }

            foreach (var button in buttons)
            {
                Assert.GreaterOrEqual(button.worldBound.width, 43.5f, button.name + " width");
                Assert.GreaterOrEqual(button.worldBound.height, 43.5f, button.name + " height");
            }

            for (var i = 0; i < targets.Count; i++)
            {
                for (var j = i + 1; j < targets.Count; j++)
                {
                    var a = targets[i].worldBound;
                    var b = targets[j].worldBound;
                    var overlap = a.xMin < b.xMax - 0.5f && b.xMin < a.xMax - 0.5f && a.yMin < b.yMax - 0.5f && b.yMin < a.yMax - 0.5f;
                    Assert.IsFalse(overlap, $"{targets[i].name} {a} overlaps {targets[j].name} {b}");
                }
            }

            Assert.LessOrEqual(Tool.LayoutRow.worldBound.yMax, Tool.StepBar.Root.Q("step-bar-buttons").worldBound.yMin + 0.5f,
                "the layout row is a row of its own above the buttons");

            Tool.End();
            yield return null;
        }
    }
}
