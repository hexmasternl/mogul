using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Tools.Buildings;
using Mogul.UI.Build;
using Mogul.UI.Build.Apartment;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The apartment build tool in the Game scene (game-play-build-appartments task 5.1): build menu, design choice,
    /// step bar, rotate, place, back and cancel, driven through the tool's public methods on the base map.
    /// </summary>
    public sealed partial class ApartmentBuildToolTests : MogulUiFixture
    {
        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        private static ApartmentBuildTool Tool => Object.FindAnyObjectByType<ApartmentBuildTool>();

        private static GameSession Session => SimulationRunner.Current.Session;

        private static ApartmentDesign Medium => ApartmentCatalogue.Get(ApartmentSize.Medium, ApartmentVariant.Regular);

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded
                                       && Hud != null && Hud.BuildMenu != null && SimulationRunner.Current != null, "Game scene with the HUD");
            EnsureToolInScene();
            yield return null;
            yield return null; // first layout pass, and the tool registers
        }

        /// <summary>Adds the tool and presenter when the scene does not have them yet (the scene wiring is task 5.3).</summary>
        private static void EnsureToolInScene()
        {
            if (Object.FindAnyObjectByType<ApartmentBuildTool>() == null)
            {
                var tool = new GameObject("Apartment build tool").AddComponent<ApartmentBuildTool>();
                tool.PickerAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Mogul/UI/Build/Apartment/ApartmentDesignPicker.uxml");
                tool.StepBarAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Mogul/UI/Build/BuildStepBar.uxml");
                tool.Prefabs = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(ApartmentPresenterTests.PrefabSetPath);
                tool.Marker = AssetDatabase.LoadAssetAtPath<TowLiftPrefabSet>(ApartmentPresenterTests.TowPrefabSetPath).Marker;
                tool.Runner = SimulationRunner.Current;
            }

            if (Object.FindAnyObjectByType<ApartmentPresenter>() == null)
            {
                var presenter = new GameObject("Apartments").AddComponent<ApartmentPresenter>();
                presenter.Prefabs = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(ApartmentPresenterTests.PrefabSetPath);
                presenter.Runner = SimulationRunner.Current;
            }
        }

        private static IEnumerator StartTool()
        {
            var menu = Hud.BuildMenu;
            if (!menu.IsOpen)
            {
                Click(menu.BuildButton);
            }

            yield return null;
            Assert.IsTrue(menu.IsOpen, "the build menu is open");
            Click(menu.TileOf(BuildCategory.Accommodation));
            yield return null;
        }

        private static IEnumerator StartPlacing(ApartmentDesign design)
        {
            yield return StartTool();
            Click(Tool.Picker.CardOf(design));
            yield return null;
        }

        private static float2 Spot(ApartmentDesign design, float yaw, System.Func<ApartmentPlacementResult, bool> wanted) =>
            ApartmentPresenterTests.FindSpot(Session, design, yaw, wanted);

        private static int StandingTreeInstances() => Loader.Terrains.Sum(t => t.terrainData.treeInstanceCount);

        [UnityTest]
        public IEnumerator Accommodation_ComesAfterLifts_AndStartsTheTool()
        {
            yield return NewGame();
            var menu = Hud.BuildMenu;
            var order = BuildMenuController.Order.ToList();
            Assert.Less(order.IndexOf(BuildCategory.Lifts), order.IndexOf(BuildCategory.Accommodation));
            Assert.IsTrue(menu.Registry.IsAvailable(BuildCategory.Accommodation), "the apartment tool registered");
            Assert.AreSame(Tool, menu.Registry.ToolFor(BuildCategory.Accommodation));

            yield return StartTool();

            Assert.IsTrue(Tool.IsActive);
            Assert.AreEqual(ApartmentToolState.ChooseDesign, Tool.State);
            Assert.IsFalse(menu.IsOpen, "the build menu closes");
            Assert.IsFalse(menu.BuildButtonVisible, "the Build button hides while the tool runs");
        }

        [UnityTest]
        public IEnumerator Picker_ShowsAllEightDesigns_InCatalogueOrder()
        {
            yield return NewGame();
            yield return StartTool();
            var cards = Tool.Picker.Cards.Children().ToList();
            Assert.AreEqual(8, cards.Count);
            for (var i = 0; i < 8; i++)
            {
                var design = ApartmentCatalogue.All[i];
                Assert.AreSame(Tool.Picker.CardOf(design), cards[i]);
                CollectionAssert.Contains(cards[i].Query<Label>().ToList().Select(l => l.text).ToList(), ApartmentDesignPicker.NameOf(design));
            }
        }

        [UnityTest]
        public IEnumerator CancelInThePicker_EndsTheTool_AndBringsBackTheBuildButton()
        {
            yield return NewGame();
            yield return StartTool();
            Click(Tool.Picker.CancelButton);
            yield return null;
            Assert.IsFalse(Tool.IsActive);
            Assert.IsTrue(Hud.BuildMenu.BuildButtonVisible);
            Assert.AreEqual(0, Hud.BuildMenu.Layer.childCount);
            Assert.AreEqual(0, Session.Apartments.Count);
        }

        [UnityTest]
        public IEnumerator Preview_MatchesThePlacementCheck_AndTheStepBarNamesTheDesign()
        {
            yield return NewGame();
            yield return StartPlacing(Medium);
            Assert.AreEqual(ApartmentToolState.Place, Tool.State);
            Assert.AreEqual(ApartmentBuildTool.StepTitle, Tool.StepBar.Title);
            StringAssert.StartsWith("Regular Medium", Tool.StepBar.Figures);
            Assert.AreEqual("Place", Tool.StepBar.ConfirmButton.text);
            Assert.AreEqual(0f, Tool.YawDegrees % 15f, 1e-3f, "the first yaw is rounded to the rotate step");

            var spot = Spot(Medium, Tool.YawDegrees, r => r.IsValid);
            Tool.MoveTo(spot);
            yield return null;
            var check = Session.CheckApartment(Medium, spot, Tool.YawDegrees);
            Assert.IsTrue(Tool.Check.IsValid);
            Assert.AreEqual(check.FloorAltitude, Tool.Check.FloorAltitude, 1e-4f);
            var view = Tool.Preview.View.transform;
            Assert.AreEqual(MapAltitude.ToWorldY(check.FloorAltitude), view.position.y, 1e-3f);
            Assert.AreEqual(spot.x, view.position.x, 1e-3f);
            Assert.AreEqual(Tool.YawDegrees, view.eulerAngles.y, 1e-2f);
            Assert.AreEqual(BuildStepBar.ValidIcon, Tool.StepBar.Icon);
            Assert.AreEqual(ApartmentIssueText.Valid, Tool.StepBar.Reason);
            Assert.IsTrue(Tool.StepBar.ConfirmButton.enabledSelf);
        }

        [UnityTest]
        public IEnumerator SmallMoves_AreNotCheckedAgain()
        {
            yield return NewGame();
            yield return StartPlacing(Medium);
            var spot = Spot(Medium, Tool.YawDegrees, r => r.IsValid);
            Tool.MoveTo(spot);
            var checks = Tool.Checks;
            Tool.MoveTo(spot + new float2(0.1f, 0.1f));
            Assert.AreEqual(checks, Tool.Checks, "under 0.25 m");
            Tool.MoveTo(spot + new float2(0.3f, 0f));
            Assert.AreEqual(checks + 1, Tool.Checks);
        }

        [UnityTest]
        public IEnumerator RotateRightTwice_Turns30Degrees_AndChecksAgain()
        {
            yield return NewGame();
            yield return StartPlacing(Medium);
            var spot = Spot(Medium, 0f, r => r.IsValid);
            Tool.MoveTo(spot);
            var yaw = Tool.YawDegrees;
            Click(Tool.RotateRightButton);
            Click(Tool.RotateRightButton);
            yield return null;
            Assert.AreEqual((yaw + 30f) % 360f, Tool.YawDegrees, 1e-3f);
            Assert.AreEqual(Session.CheckApartment(Medium, spot, Tool.YawDegrees).Issue, Tool.Check.Issue);
            Assert.AreEqual(Tool.YawDegrees, Tool.Preview.YawDegrees, 1e-3f);
            Click(Tool.RotateLeftButton);
            Assert.AreEqual((yaw + 15f) % 360f, Tool.YawDegrees, 1e-3f, "Rotate left turns back");
        }

        [UnityTest]
        public IEnumerator InvalidSpot_DisablesPlace_AndShowsTheReason()
        {
            yield return NewGame();
            yield return StartPlacing(Medium);
            var steep = Spot(Medium, Tool.YawDegrees, r => r.Issue == PlacementIssue.TooSteep);
            Tool.MoveTo(steep);
            yield return null;
            Assert.IsFalse(Tool.Check.IsValid);
            Assert.IsFalse(Tool.StepBar.ConfirmButton.enabledSelf, "Place is disabled");
            Assert.AreEqual(BuildStepBar.InvalidIcon, Tool.StepBar.Icon);
            Assert.AreEqual(ApartmentIssueText.TooSteep, Tool.StepBar.Reason);
            Assert.IsTrue(Tool.Preview.IsTinted);

            Tool.Place();
            Tool.Submit();
            Assert.AreEqual(ApartmentToolState.Place, Tool.State, "an invalid spot cannot be placed");
            Assert.AreEqual(0, Session.Apartments.Count);
        }

        [UnityTest]
        public IEnumerator Place_BuildsTheApartment_EndsTheTool_AndBlocksTheSameSpot()
        {
            yield return NewGame();
            var trees = StandingTreeInstances();
            yield return StartPlacing(Medium);
            var spot = Spot(Medium, Tool.YawDegrees, r => r.IsValid && r.Trees.Length > 0);
            Tool.MoveTo(spot);
            var marked = Tool.Check.Trees;
            StringAssert.Contains($"{marked.Length} tree", Tool.StepBar.Figures);
            Click(Tool.StepBar.ConfirmButton);
            yield return null;

            Assert.IsFalse(Tool.IsActive);
            Assert.IsTrue(Hud.BuildMenu.BuildButtonVisible, "the Build button is back");
            Assert.AreEqual(1, Session.Apartments.Count);
            Assert.AreEqual(Medium.Id, Tool.Built.DesignId);
            Assert.AreEqual(spot, Tool.Built.Centre);
            CollectionAssert.AreEquivalent(marked, Session.RemovedTrees.ToArray());
            Assert.AreEqual(trees - marked.Length, StandingTreeInstances(), "the marked trees are gone from the world");
            var presenter = Object.FindAnyObjectByType<ApartmentPresenter>();
            Assert.AreEqual(1, presenter.Views.Count(v => v.DesignId == Medium.Id));

            yield return StartPlacing(Medium);
            Tool.Rotate(Session.Apartments.All[0].YawDegrees - Tool.YawDegrees);
            Tool.MoveTo(spot, true);
            Assert.AreEqual(PlacementIssue.SpaceTaken, Tool.Check.Issue);
            Assert.AreEqual(ApartmentIssueText.SpaceTaken, Tool.StepBar.Reason);
            Assert.IsFalse(Tool.StepBar.ConfirmButton.enabledSelf);
        }

        [UnityTest]
        public IEnumerator Back_ReturnsToTheDesignChoice()
        {
            yield return NewGame();
            yield return StartPlacing(Medium);
            var preview = Tool.Preview;
            Click(Tool.StepBar.BackButton);
            yield return null;
            Assert.AreEqual(ApartmentToolState.ChooseDesign, Tool.State);
            Assert.IsNotNull(Tool.Picker);
            Assert.IsNull(Tool.StepBar);
            Assert.IsTrue(preview == null, "the preview is removed");
            Assert.AreEqual(1, Hud.BuildMenu.Layer.childCount, "only the picker is showing");
        }

        [UnityTest]
        public IEnumerator CancelInAForest_LeavesEveryTree()
        {
            yield return NewGame();
            var trees = StandingTreeInstances();
            var views = ApartmentView.All.Count;
            yield return StartPlacing(Medium);
            Tool.Rotate(-Tool.YawDegrees);
            var forest = Spot(Tool.Design, Tool.YawDegrees, r => r.IsValid && r.Trees.Length >= 2);
            for (var i = 0; i < 10; i++)
            {
                Tool.MoveTo(forest + new float2((9 - i) * 2f, 0f)); // ends on the forest spot
                yield return null;
            }

            Assert.Greater(Tool.Preview.MarkedTrees, 0, "trees are marked while the preview stands in the forest");
            Click(Tool.StepBar.CancelButton);
            yield return null;

            Assert.IsFalse(Tool.IsActive);
            Assert.IsEmpty(Session.RemovedTrees);
            Assert.AreEqual(trees, StandingTreeInstances());
            Assert.AreEqual(0, Session.Apartments.Count);
            Assert.AreEqual(views, ApartmentView.All.Count);
            Assert.IsTrue(Hud.BuildMenu.BuildButtonVisible);
        }
    }
}
