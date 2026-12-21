using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Tools.Services;
using Mogul.UI.Build;
using Mogul.UI.Build.Services;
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
    /// The Services build tool in the Game scene (game-play-build-service-buildings task 5.3): build menu, the service
    /// picker, step bar, rotate, place, back and cancel, driven through the tool's public methods on the base map.
    /// </summary>
    public sealed partial class ServiceBuildToolTests : MogulUiFixture
    {
        public const string PickerPath = "Assets/Mogul/UI/Build/Services/ServicePicker.uxml";
        public const string StepBarPath = "Assets/Mogul/UI/Build/BuildStepBar.uxml";

        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        private static ServiceBuildTool Tool => Object.FindAnyObjectByType<ServiceBuildTool>();

        private static GameSession Session => SimulationRunner.Current.Session;

        private static ServiceBuildingDesign Garage => ServiceBuildingCatalogue.Get(ServiceBuildingKind.MaintenanceGarage);

        private static ServiceBuildingDesign Rescue => ServiceBuildingCatalogue.Get(ServiceBuildingKind.RescueStation);

        private static ServiceBuildingDesign Medical => ServiceBuildingCatalogue.Get(ServiceBuildingKind.MedicalCentre);

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded
                                       && Hud != null && Hud.BuildMenu != null && SimulationRunner.Current != null, "Game scene with the HUD");
            yield return null;
            yield return null; // first layout pass, and the tool registers
        }

        private static ServiceBuildingPresenter Presenter => Object.FindAnyObjectByType<ServiceBuildingPresenter>();

        [UnityTest]
        public IEnumerator TheGameScene_HasTheServiceToolAndPresenter_Wired()
        {
            yield return NewGame();
            var tool = Tool;
            Assert.IsNotNull(tool, "the Game scene has the Services build tool");
            Assert.AreEqual("Service buildings", tool.gameObject.name);
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(PickerPath), tool.PickerAsset);
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(StepBarPath), tool.StepBarAsset);
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<ServiceBuildingPrefabSet>(ServiceBuildingPresenterTests.PrefabSetPath), tool.Prefabs);
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<TowLiftPrefabSet>(ServiceBuildingPresenterTests.TowPrefabSetPath).Marker, tool.Marker);
            Assert.AreSame(SimulationRunner.Current, tool.Runner);
            Assert.AreEqual(1, Object.FindObjectsByType<ServiceBuildingPresenter>(FindObjectsInactive.Include).Length,
                "the Game scene shows built service buildings, once");
            Assert.AreSame(tool.Prefabs, Presenter.Prefabs);
            Assert.AreSame(SimulationRunner.Current, Presenter.Runner);
            Assert.IsTrue(Hud.BuildMenu.TileOf(BuildCategory.Services).enabledSelf, "a new game shows Services in the build row, available");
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
            Click(menu.TileOf(BuildCategory.Services));
            yield return null;
        }

        private static IEnumerator StartPlacing(ServiceBuildingDesign design)
        {
            yield return StartTool();
            Click(Tool.Picker.CardOf(design));
            yield return null;
        }

        private static float2 Spot(ServiceBuildingDesign design, float yaw, System.Func<ServiceBuildingPlacementResult, bool> wanted, float2? avoid = null) =>
            ServiceBuildingPresenterTests.FindSpot(Session, design, yaw, wanted, avoid);

        private static int StandingTreeInstances() => Loader.Terrains.Sum(t => t.terrainData.treeInstanceCount);

        [UnityTest]
        public IEnumerator Services_ComesAfterAccommodation_AndStartsTheTool()
        {
            yield return NewGame();
            var menu = Hud.BuildMenu;
            CollectionAssert.AreEqual(new[] { BuildCategory.Slopes, BuildCategory.Lifts, BuildCategory.Accommodation, BuildCategory.Services, BuildCategory.FoodAndDrink },
                BuildMenuController.Order);
            Assert.IsTrue(menu.Registry.IsAvailable(BuildCategory.Services), "the services tool registered");
            Assert.AreSame(Tool, menu.Registry.ToolFor(BuildCategory.Services));
            Assert.AreEqual(1, Object.FindObjectsByType<ServiceBuildTool>(FindObjectsInactive.Include).Length, "exactly one Services tool");
            Assert.AreEqual("Services", menu.TileOf(BuildCategory.Services).Q<Label>(className: "build-tile__label").text);

            yield return StartTool();

            Assert.IsTrue(Tool.IsActive);
            Assert.AreEqual(ServiceToolState.ChooseService, Tool.State);
            Assert.IsFalse(menu.IsOpen, "the build menu closes");
            Assert.IsFalse(menu.BuildButtonVisible, "the Build button hides while the tool runs");
        }

        [UnityTest]
        public IEnumerator Picker_ShowsTheThreeBuildings_InCatalogueOrder_ThenTheSkiSchoolItems()
        {
            yield return NewGame();
            yield return StartTool();
            var cards = Tool.Picker.Cards.Children().ToList();
            Assert.AreEqual(17, cards.Count, "three buildings, the two parking lots (game-play-parking-lot-upgrade), the ski garden and ski school (assets-ski-school), "
                                             + "the four retail buildings (game-play-ski-rental-and-shop), the three amenities (game-play-guest-amenities), "
                                             + "then road, bus stop and shuttle line (game-play-parking-roads-shuttle)");
            Assert.AreSame(Tool.Picker.CardOf(InfrastructureBuildMode.RoadKey), cards[14]);
            Assert.AreSame(Tool.Picker.CardOf(ServiceBuildTool.ParkingLotCard.Key), cards[3]);
            Assert.AreSame(Tool.Picker.CardOf(ServiceBuildTool.LargeParkingLotCard.Key), cards[4]);
            Assert.AreSame(Tool.Picker.CardOf("ski-garden"), cards[5]);
            Assert.AreSame(Tool.Picker.CardOf("ski-school"), cards[6]);
            Assert.AreSame(Tool.Picker.CardOf(Garage), cards[0]);
            Assert.AreSame(Tool.Picker.CardOf(Rescue), cards[1]);
            Assert.AreSame(Tool.Picker.CardOf(Medical), cards[2]);

            var rescue = cards[1].Query<Label>().ToList().Select(l => l.text).ToList();
            CollectionAssert.IsSupersetOf(rescue, new[] { "Rescue station", "12 × 16 m", "1 snowmobile, 1 snowmobile with rescue sled", "Anywhere on the map" });
            var medical = cards[2].Query<Label>().ToList().Select(l => l.text).ToList();
            CollectionAssert.IsSupersetOf(medical, new[] { "Medical centre", "No vehicles", "Valley only" });
            var garage = cards[0].Query<Label>().ToList().Select(l => l.text).ToList();
            CollectionAssert.IsSupersetOf(garage, new[] { "Maintenance garage", "16 × 26 m", "2 piste groomers" });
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
            Assert.AreEqual(0, Session.ServiceBuildings.Count);
        }

        [UnityTest]
        public IEnumerator Preview_OnUnevenGround_MatchesTheCheck_WithTwoGroomers()
        {
            yield return NewGame();
            yield return StartPlacing(Garage);
            Assert.AreEqual(ServiceToolState.PlaceBuilding, Tool.State);
            Assert.AreEqual(ServiceBuildTool.StepTitle, Tool.StepBar.Title);
            StringAssert.StartsWith("Maintenance garage", Tool.StepBar.Figures);
            Assert.AreEqual("Place", Tool.StepBar.ConfirmButton.text);
            Assert.AreEqual(0f, Tool.YawDegrees % 15f, 1e-3f, "the first yaw is rounded to the rotate step");

            var spot = Spot(Garage, Tool.YawDegrees, r => r.IsValid && r.FloorAltitude - r.MinGroundAltitude > 0.4f);
            Tool.MoveTo(spot);
            yield return null;
            var check = Session.CheckServiceBuilding(Garage, spot, Tool.YawDegrees);
            Assert.IsTrue(Tool.Check.IsValid);
            Assert.AreEqual(check.FloorAltitude, Tool.Check.FloorAltitude, 1e-4f);
            var view = Tool.Preview.View;
            Assert.AreEqual(Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(check.FloorAltitude), view.transform.position.y, 1e-3f, "floor at the checked floor height");
            Assert.AreEqual(spot.x, view.transform.position.x, 1e-3f);
            Assert.AreEqual(Tool.YawDegrees, view.transform.eulerAngles.y, 1e-2f);
            Assert.IsNotNull(view.Plinth.sharedMesh, "with its plinth");
            Assert.AreEqual(2, view.Vehicles.Count(v => v.Kind == ServiceVehicleKind.PisteGroomer), "two groomers on the forecourt");
            Assert.AreEqual(BuildStepBar.ValidIcon, Tool.StepBar.Icon);
            Assert.AreEqual(ServiceIssueText.Valid, Tool.StepBar.Reason);
            Assert.IsTrue(Tool.StepBar.ConfirmButton.enabledSelf);
            Assert.AreEqual(0, Session.ServiceBuildings.Count, "the preview is not built");
        }

        [UnityTest]
        public IEnumerator FirstPreview_FacesItsForecourtDownhill()
        {
            yield return NewGame();
            yield return StartPlacing(Rescue);
            var downhill = Tool.DownhillYaw(Tool.Centre);
            var expected = (math.round(downhill / 15f) * 15f) % 360f;
            Assert.AreEqual(expected, Tool.YawDegrees, 1e-3f);
        }

        [UnityTest]
        public IEnumerator SmallMoves_AreNotCheckedAgain()
        {
            yield return NewGame();
            yield return StartPlacing(Rescue);
            var spot = Spot(Rescue, Tool.YawDegrees, r => r.IsValid);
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
            yield return StartPlacing(Garage);
            var spot = Spot(Garage, 0f, r => r.IsValid);
            Tool.MoveTo(spot);
            var yaw = Tool.YawDegrees;
            var checks = Tool.Checks;
            Click(Tool.RotateRightButton);
            Click(Tool.RotateRightButton);
            yield return null;
            Assert.AreEqual((yaw + 30f) % 360f, Tool.YawDegrees, 1e-3f);
            Assert.AreEqual(checks + 2, Tool.Checks, "checked again after each turn");
            Assert.AreEqual(Session.CheckServiceBuilding(Garage, spot, Tool.YawDegrees).Issue, Tool.Check.Issue);
            Assert.AreEqual(Tool.YawDegrees, Tool.Preview.YawDegrees, 1e-3f);
            Click(Tool.RotateLeftButton);
            Assert.AreEqual((yaw + 15f) % 360f, Tool.YawDegrees, 1e-3f, "Rotate left turns back");
        }

        [UnityTest]
        public IEnumerator MedicalCentreOnTheMountain_IsOutsideTheValley_TintedAndCannotBePlaced()
        {
            yield return NewGame();
            yield return StartPlacing(Medical);
            var mountain = Spot(Medical, Tool.YawDegrees, r => r.Issue == ServicePlacementIssue.OutsideValley);
            Tool.MoveTo(mountain);
            yield return null;
            Assert.IsFalse(Tool.Check.IsValid);
            Assert.AreEqual(ServicePlacementIssue.OutsideValley, Tool.Check.Issue);
            Assert.AreEqual(ServiceIssueText.OutsideValley, Tool.StepBar.Reason);
            Assert.AreEqual(BuildStepBar.InvalidIcon, Tool.StepBar.Icon);
            Assert.IsFalse(Tool.StepBar.IsValid);
            Assert.IsTrue(Tool.Preview.IsTinted, "the preview is tinted");
            Assert.IsFalse(Tool.StepBar.ConfirmButton.enabledSelf, "Place is disabled");

            Tool.Place();
            Tool.Submit();
            Assert.AreEqual(ServiceToolState.PlaceBuilding, Tool.State, "an invalid spot cannot be placed");
            Assert.AreEqual(0, Session.ServiceBuildings.Count);
        }

        [UnityTest]
        public IEnumerator SteepBank_ShowsTooSteep()
        {
            yield return NewGame();
            yield return StartPlacing(Rescue);
            Tool.MoveTo(Spot(Rescue, Tool.YawDegrees, r => r.Issue == ServicePlacementIssue.TooSteep));
            yield return null;
            Assert.AreEqual(ServiceIssueText.TooSteep, Tool.StepBar.Reason);
            Assert.IsFalse(Tool.StepBar.ConfirmButton.enabledSelf);
        }

        [UnityTest]
        public IEnumerator TreesInTheFootprint_AreMarked_AndNoOthers()
        {
            yield return NewGame();
            yield return StartPlacing(Garage);
            Session.InPlayArea = _ => true; // the regenerated map has no forest on a valid spot inside the start area
            var forest = Spot(Garage, Tool.YawDegrees, r => r.IsValid && r.Trees.Length >= 2);
            Tool.MoveTo(forest);
            yield return null;
            var check = Session.CheckServiceBuilding(Garage, forest, Tool.YawDegrees);
            Assert.AreEqual(check.Trees.Length, Tool.Preview.MarkedTrees, "exactly the trees inside the footprint are marked");
            Assert.AreEqual(check.Trees.Length, Tool.Preview.GetComponentsInChildren<MeshRenderer>().Count(r => r.name == "Removed tree"));
            StringAssert.Contains($"{check.Trees.Length} trees removed", Tool.StepBar.Figures);
        }

        private static readonly (ServiceBuildingKind Kind, ServiceVehicleKind[] Vehicles)[] Buildings =
        {
            (ServiceBuildingKind.MaintenanceGarage, new[] { ServiceVehicleKind.PisteGroomer, ServiceVehicleKind.PisteGroomer }),
            (ServiceBuildingKind.RescueStation, new[] { ServiceVehicleKind.Snowmobile, ServiceVehicleKind.SnowmobileWithRescueSled }),
            (ServiceBuildingKind.MedicalCentre, new ServiceVehicleKind[0]),
        };

        [UnityTest]
        public IEnumerator Place_BuildsEachBuildingWithItsVehicles_EndsTheTool_AndBlocksTheSameSpot()
        {
            yield return NewGame();
            var trees = StandingTreeInstances();
            var removed = 0;
            var built = new List<float2>();
            foreach (var (kind, vehicles) in Buildings)
            {
                var design = ServiceBuildingCatalogue.Get(kind);
                yield return StartPlacing(design);
                float2? avoid = built.Count > 0 ? built[built.Count - 1] : (float2?)null;
                var spot = Spot(design, Tool.YawDegrees, r => r.IsValid, avoid);
                Tool.MoveTo(spot);
                removed += Tool.Check.Trees.Length;
                Click(Tool.StepBar.ConfirmButton);
                yield return null;

                Assert.IsFalse(Tool.IsActive, design.Name);
                Assert.IsTrue(Hud.BuildMenu.BuildButtonVisible, "the Build button is back");
                Assert.AreEqual(built.Count + 1, Session.ServiceBuildings.Count);
                var building = Tool.Built;
                Assert.AreEqual(design.Id, building.DesignId);
                Assert.AreEqual(spot, building.Centre);
                CollectionAssert.AreEqual(vehicles, building.Vehicles.Select(v => v.Kind).ToArray(), design.Name + " vehicles in the session");

                var view = Presenter.ViewOf(building.Id);
                Assert.IsNotNull(view, design.Name + " stands in the world");
                Assert.AreEqual(Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(building.FloorAltitude), view.transform.position.y, 1e-3f);
                CollectionAssert.AreEqual(vehicles, view.Vehicles.Select(v => v.Kind).ToArray(), design.Name + " vehicles parked in the world");
                Assert.IsFalse(view.IsPreview);
                built.Add(spot);
            }

            Assert.AreEqual(removed, Session.RemovedTrees.Count());
            Assert.AreEqual(trees - removed, StandingTreeInstances(), "the trees under the buildings are gone from the world");

            yield return StartPlacing(Garage);
            var first = Session.ServiceBuildings.All[0];
            Tool.Rotate(first.YawDegrees - Tool.YawDegrees);
            Tool.MoveTo(first.Centre, true);
            Assert.AreEqual(ServicePlacementIssue.SpaceTaken, Tool.Check.Issue);
            Assert.AreEqual(ServiceIssueText.SpaceTaken, Tool.StepBar.Reason);
            Assert.IsFalse(Tool.StepBar.ConfirmButton.enabledSelf);
        }

        [UnityTest]
        public IEnumerator Back_ReturnsToThePicker()
        {
            yield return NewGame();
            yield return StartPlacing(Rescue);
            var preview = Tool.Preview;
            Click(Tool.StepBar.BackButton);
            yield return null;
            Assert.AreEqual(ServiceToolState.ChooseService, Tool.State);
            Assert.IsNotNull(Tool.Picker);
            Assert.IsNull(Tool.StepBar);
            Assert.IsTrue(preview == null, "the preview is removed");
            Assert.AreEqual(1, Hud.BuildMenu.Layer.childCount, "only the picker is showing");
            Assert.AreEqual(0, Session.ServiceBuildings.Count);
        }

        [UnityTest]
        public IEnumerator CancelInAForest_LeavesEveryTree_AndNoPreview()
        {
            yield return NewGame();
            var trees = StandingTreeInstances();
            var views = ServiceBuildingView.All.Count;
            yield return StartPlacing(Garage);
            Tool.Rotate(-Tool.YawDegrees);
            Session.InPlayArea = _ => true; // the regenerated map has no forest on a valid spot inside the start area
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
            Assert.AreEqual(0, Session.ServiceBuildings.Count);
            Assert.AreEqual(views, ServiceBuildingView.All.Count);
            Assert.AreEqual(0, Object.FindObjectsByType<ServiceBuildingPreview>(FindObjectsInactive.Include).Length, "no preview remains");
            Assert.IsTrue(Hud.BuildMenu.BuildButtonVisible);
        }

        [UnityTest]
        public IEnumerator RescueStation_OnAMountainShelf_IsValid()
        {
            yield return NewGame();
            yield return StartPlacing(Rescue);
            Session.InPlayArea = _ => true; // the regenerated map has no forest or shelf on a valid spot inside the start area
            var shelf = Spot(Rescue, Tool.YawDegrees,
                r => r.IsValid && r.Outline.All(p => Session.Regions.Classify(p.x, p.y) == Mogul.Simulation.Terrain.Generation.MapRegion.Mountain));
            Tool.MoveTo(shelf);
            yield return null;
            Assert.IsTrue(Tool.Check.IsValid, "a rescue station may stand on the mountain");
            Assert.AreEqual(ServiceIssueText.Valid, Tool.StepBar.Reason);
            Assert.IsTrue(Tool.StepBar.ConfirmButton.enabledSelf);
            Click(Tool.StepBar.ConfirmButton);
            yield return null;
            Assert.AreEqual(1, Session.ServiceBuildings.Count);
        }

        [UnityTest]
        public IEnumerator OverAnApartment_ShowsSpaceTaken()
        {
            yield return NewGame();
            var medium = Mogul.Simulation.Accommodation.Apartments.ApartmentCatalogue.Get(
                Mogul.Simulation.Accommodation.Apartments.ApartmentSize.Medium, Mogul.Simulation.Accommodation.Apartments.ApartmentVariant.Regular);
            float2? apartment = null;
            for (var z = 150f; z < MapAltitude.MapSize - 150f && apartment == null; z += 23f)
            {
                for (var x = 150f; x < MapAltitude.MapSize - 150f; x += 23f)
                {
                    var p = new float2(x, z);
                    if (Session.CheckServiceBuilding(Garage, p, 0f).IsValid
                        && new Mogul.Simulation.Accommodation.Apartments.BuildApartmentCommand(medium.Id, p, 0f).Execute(Session).Built)
                    {
                        apartment = p;
                        break;
                    }
                }
            }

            Assert.IsNotNull(apartment, "an apartment on ground a garage could stand on");
            yield return StartPlacing(Garage);
            Tool.Rotate(-Tool.YawDegrees);
            Tool.MoveTo(apartment.Value, true);
            yield return null;
            Assert.AreEqual(ServicePlacementIssue.SpaceTaken, Tool.Check.Issue);
            Assert.AreEqual(ServiceIssueText.SpaceTaken, Tool.StepBar.Reason);
            Assert.IsTrue(Tool.Preview.IsTinted);
            Assert.IsFalse(Tool.StepBar.ConfirmButton.enabledSelf);
        }

        [UnityTest]
        public IEnumerator AtTheMapEdge_ShowsOutsideTheMap()
        {
            yield return NewGame();
            yield return StartPlacing(Garage);
            Tool.MoveTo(new float2(4f, 4f));
            yield return null;
            Assert.AreEqual(ServicePlacementIssue.OutsideMap, Tool.Check.Issue);
            Assert.AreEqual(ServiceIssueText.OutsideMap, Tool.StepBar.Reason);
            Assert.AreEqual(BuildStepBar.InvalidIcon, Tool.StepBar.Icon);
            Assert.IsFalse(Tool.StepBar.ConfirmButton.enabledSelf);
            Tool.Place();
            Assert.AreEqual(0, Session.ServiceBuildings.Count);
        }

        /// <summary>A placement mode as the ski school change would add one.</summary>
        private sealed class FakeMode : IServicePlacementMode
        {
            public int Begins;
            public int Ends;
            public string Key;
            public ServiceBuildTool Tool;

            public IEnumerable<ServiceCard> Cards => new[]
            {
                new ServiceCard("fake-garden", "Fake garden", new ServiceCardLine("footprint", "30 × 20 m")),
                new ServiceCard("fake-school", "Fake school", new ServiceCardLine("footprint", "12 × 10 m")),
            };

            public void BeginPlacement(ServiceBuildTool tool, string cardKey, VisualElement layer)
            {
                Begins++;
                Key = cardKey;
                Tool = tool;
            }

            public void EndPlacement() => Ends++;
        }

        [UnityTest]
        public IEnumerator AnAddedMode_ShowsItsCardsAfterTheBuildings_AndPlacesThroughTheSameTool()
        {
            yield return NewGame();
            var mode = new FakeMode();
            Tool.AddMode(mode);
            Tool.AddMode(mode);
            Assert.AreEqual(5, Tool.Modes.Count, "a mode is added once, after the ski school, retail, amenity and infrastructure modes of the Game scene");
            try
            {
                yield return StartTool();
                var names = Tool.Picker.Cards.Children().Select(c => c.Q<Label>("service-card-name").text).ToArray();
                CollectionAssert.AreEqual(new[]
                {
                    "Maintenance garage", "Rescue station", "Medical centre", "Parking lot", "Large parking lot", "Ski garden", "Ski school",
                    "Ski rental", "Slope-side rental", "Sports shop", "Slope-side shop", "Lift pass office", "Locker room", "Toilet block",
                    "Road", "Bus stop", "Shuttle line", "Fake garden", "Fake school",
                }, names);

                Assert.IsTrue(Tool.Choose("fake-school"), "the card belongs to the mode");
                yield return null;
                Assert.AreEqual(ServiceToolState.PlaceOther, Tool.State);
                Assert.AreSame(mode, Tool.ActiveMode);
                Assert.AreEqual("fake-school", mode.Key);
                Assert.AreSame(Tool, mode.Tool);
                Assert.IsNull(Tool.Picker, "the picker is hidden while the mode places");

                Tool.ReturnToPicker();
                Assert.AreEqual(1, mode.Ends, "Back ends the mode's placement");
                Assert.AreEqual(ServiceToolState.ChooseService, Tool.State);
                Assert.IsFalse(Tool.RemoveMode(new FakeMode()));

                Assert.IsNotNull(Tool.Picker.CardOf("fake-garden"));
                Assert.IsTrue(Tool.Choose("fake-garden"));
                Assert.IsFalse(Tool.Choose("fake-garden"), "only from the picker");
                yield return null;
                Tool.End();
                Assert.AreEqual(2, mode.Begins);
                Assert.AreEqual(2, mode.Ends, "ending the tool ends the mode's placement");
                Assert.IsFalse(Tool.IsActive);
                yield return null;
                Assert.IsTrue(Hud.BuildMenu.BuildButtonVisible);
            }
            finally
            {
                Tool.RemoveMode(mode);
            }
        }
    }
}
