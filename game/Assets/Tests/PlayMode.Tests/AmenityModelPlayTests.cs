using System.Collections;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Session;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Mogul.Tools.Services;
using Mogul.UI.Build;
using Mogul.UI.Build.Services;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The amenity models in the Game scene (assets-amenity-models task 3.3): the placement preview and a placed amenity
    /// show the Blender model, not the code-built placeholder, and the placed model follows the building snow level.
    /// </summary>
    public sealed class AmenityModelPlayTests : MogulUiFixture
    {
        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        private static ServiceBuildTool Tool => Object.FindAnyObjectByType<ServiceBuildTool>();

        private static AmenityBuildMode Mode => Object.FindAnyObjectByType<AmenityBuildMode>();

        private static GameSession Session => SimulationRunner.Current.Session;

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

        private static IEnumerator StartPlacing(string designId)
        {
            var menu = Hud.BuildMenu;
            if (!menu.IsOpen)
            {
                Click(menu.BuildButton);
            }

            yield return null;
            Click(menu.TileOf(BuildCategory.Services));
            yield return null;
            yield return null; // layout
            var key = AmenityIssueText.KeyOf(AmenityCatalogue.Get(designId));
            yield return SkiSchoolBuildModeTests.ShowCard(key);
            Click(Tool.Picker.CardOf(key));
            yield return null;
            Assert.IsTrue(Mode.IsPlacing);
            Assert.AreEqual(designId, Mode.Design.Id);
        }

        private static float2 Spot(string designId, float yaw)
        {
            var design = AmenityCatalogue.Get(designId);
            for (var z = 150f; z < MapAltitude.MapSize - 150f; z += 23f)
            {
                for (var x = 150f; x < MapAltitude.MapSize - 150f; x += 23f)
                {
                    var p = new float2(x, z);
                    if (Session.CheckAmenity(design, p, yaw).IsValid)
                    {
                        return p;
                    }
                }
            }

            Assert.Fail("no amenity spot on the base map");
            return default;
        }

        [UnityTest]
        public IEnumerator ThePreviewAndAPlacedPassOffice_ShowTheModel_WhichFollowsTheSnowLevel()
        {
            yield return NewGame();
            Assert.IsNotNull(Object.FindAnyObjectByType<AmenityPresenter>().Prefabs, "the Game scene has the amenity prefab set");
            yield return StartPlacing(AmenityCatalogue.PassOfficeId);
            Assert.IsNotNull(Mode.Preview.View.Model, "the preview shows the model");
            Assert.AreEqual(AmenityCatalogue.PassOfficeId, Mode.Preview.View.Model.DesignId);
            Assert.IsTrue(Mode.Preview.View.Model.IsPreview, "the preview model stays out of the snow views");

            Mode.MoveTo(Spot(AmenityCatalogue.PassOfficeId, Mode.YawDegrees));
            yield return null;
            Click(Mode.StepBar.ConfirmButton);
            yield return null;
            yield return null;
            Assert.AreEqual(1, Session.Amenities.Count, "placed");
            var view = Object.FindAnyObjectByType<AmenityPresenter>().ViewOf(Session.Amenities.All[0].Id);
            Assert.IsNotNull(view, "the pass office appears in the world");
            Assert.IsNotNull(view.Model, "the placed amenity shows the model, not the placeholder");
            Assert.Greater(view.Model.PlinthDepth, 0f, "the plinth is drawn");

            // The snow debug override goes to every building snow view; the model follows it.
            var snow = BuildingSnowPresenter.Current;
            Assert.IsNotNull(snow);
            for (var i = 0; i < 6 && view.Model.SnowLevel != BuildingSnowLevel.Heavy; i++)
            {
                snow.CycleOverride();
                yield return null;
            }

            Assert.AreEqual(BuildingSnowLevel.Heavy, view.Model.SnowLevel);
            Assert.IsTrue(view.Model.HeavyCap.activeSelf, "Heavy shows the snow cap");
            for (var i = 0; i < 6 && view.Model.SnowLevel != BuildingSnowLevel.None; i++)
            {
                snow.CycleOverride();
                yield return null;
            }

            Assert.AreEqual(BuildingSnowLevel.None, view.Model.SnowLevel);
            Assert.IsFalse(view.Model.HeavyCap.activeSelf);
            Assert.AreSame(view.Model.RoofMaterial(BuildingSnowLevel.None), view.Model.RoofRenderers[0].sharedMaterials[view.Model.RoofSlot]);
        }
    }
}
