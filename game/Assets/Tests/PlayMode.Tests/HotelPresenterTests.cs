using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Buildings.Hotels;
using Mogul.Simulation.Saving;
using Mogul.UI.Saving;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Structures;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// Built hotels in the world (game-play-hotel-build-tool task 3.1): the presenter draws a built Angled hotel with its
    /// layout and rotation, with night lights and snow, keeps it through save and load, and removes it on demolition.
    /// </summary>
    public sealed class HotelPresenterTests : SaveFixture
    {
        public const string HotelsResearch = "research.hospitality.hotels";
        public const string LuxuryHotelsResearch = "research.hospitality.luxury-hotels";

        private static HotelPresenter Presenter => Object.FindAnyObjectByType<HotelPresenter>();

        /// <summary>Leaves the Game scene, so its sun and lights don't carry into the next test class.</summary>
        [UnityTearDown]
        public IEnumerator LeaveTheGame()
        {
            yield return LeaveToEmptyScene();
        }

        private IEnumerator NewGameWithTheSaveFolder()
        {
            Boot(catalog: new FileSaveCatalog());
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitForGameScene();
        }

        /// <summary>The valid spot for <paramref name="layout"/> at <paramref name="yaw"/> nearest the camera focus (rings of 20 m).</summary>
        public static float2? FindHotelSpot(in HotelLayout layout, float yaw)
        {
            var focus = CameraRig.Current.View.Focus;
            for (var ring = 0; ring < 60; ring++)
            {
                var steps = ring == 0 ? 1 : 6 * ring;
                for (var i = 0; i < steps; i++)
                {
                    var a = 2f * math.PI * i / steps;
                    var p = focus + ring * 20f * new float2(math.cos(a), math.sin(a));
                    if (Game.CheckHotel(layout, p, yaw).IsValid)
                    {
                        return p;
                    }
                }
            }

            return null;
        }

        [UnityTest]
        public IEnumerator BuiltAngledHotel_IsDrawn_KeptThroughSaveAndLoad_AndRemovedOnDemolition()
        {
            yield return NewGameWithTheSaveFolder();
            Game.Research.Invent(HotelsResearch);
            Game.BalanceTaler = 1_000_000_000L;
            var layout = new HotelLayout(HotelCatalogue.Get(HotelSize.Small, HotelVariant.Regular), HotelShape.Angled, 1, 2);
            const float yaw = 30f;
            var spot = FindHotelSpot(layout, yaw);
            if (spot == null)
            {
                Assert.Inconclusive("no valley spot for the hotel near the camera");
            }

            var built = new BuildHotelCommand(layout, spot.Value, yaw).Execute(Game);
            Assert.IsTrue(built.Built, built.Placement.Issue.ToString());
            yield return null;

            var view = Presenter.ViewOf(built.Hotel.Id);
            Assert.IsNotNull(view, "the presenter spawned a view");
            Assert.AreEqual(layout, view.Layout);
            Assert.AreEqual(yaw, view.transform.eulerAngles.y, 0.01f);
            Assert.AreEqual(spot.Value.x, view.transform.position.x, 0.01f);
            Assert.AreEqual(spot.Value.y, view.transform.position.z, 0.01f);
            Assert.IsTrue(view.Placement.HasValue && view.Placement.Value.IsValid, "placed with the hotel-placement floor and plinth");
            Assert.AreNotEqual(0u, view.NightLights, "built hotels get night lights");
            if (BuildingSnowPresenter.Current != null)
            {
                Assert.AreEqual(BuildingSnowPresenter.Current.Level, view.SnowLevel, "snow follows the building snow presenter");
            }

            // Save (leaving to the main menu saves) and Continue.
            yield return ClickMainMenu();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null, "the main menu", 1200);
            yield return null;
            Click(Q("continue"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene, "the Game scene", 1200);
            yield return WaitForGameScene();

            var hotel = Game.Hotels.All.Single();
            Assert.AreEqual(layout, hotel.Layout);
            Assert.AreEqual(yaw, hotel.YawDegrees);
            yield return null;
            var loaded = Presenter.ViewOf(hotel.Id);
            Assert.IsNotNull(loaded, "the hotel is drawn after loading");
            Assert.AreEqual(layout, loaded.Layout);
            Assert.AreEqual(yaw, loaded.transform.eulerAngles.y, 0.01f);
            Assert.AreEqual(spot.Value.x, loaded.transform.position.x, 0.01f);
            Assert.AreEqual(spot.Value.y, loaded.transform.position.z, 0.01f);

            Assert.AreEqual(Mogul.Simulation.Demolition.DemolitionOutcome.Removed, Game.Demolish(new StructureRef(StructureKind.Hotel, hotel.Id)));
            yield return null;
            Assert.IsNull(Presenter.ViewOf(hotel.Id), "the view is gone after demolition");
            Assert.AreEqual(0, Object.FindObjectsByType<HotelView>(FindObjectsSortMode.None).Count(v => v != null && v.NightLights != 0u));
        }
    }
}
