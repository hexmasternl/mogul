using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Tools.Services;
using Mogul.UI.Build;
using Mogul.UI.Build.Services;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The four retail cards of the one Services picker and their placement mode in the Game scene
    /// (game-play-ski-rental-and-shop task 3.1): card order and texts, the preview with its price line, touch taps that
    /// never place, Place, Back and Cancel without a trace, and 44 px buttons.
    /// </summary>
    public sealed class RetailBuildModeTests : MogulUiFixture
    {
        private InputTestFixture _input;
        private Touchscreen _touch;

        [TearDown]
        public void ResetInput()
        {
            _input?.TearDown();
            _input = null;
        }

        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        private static ServiceBuildTool Tool => Object.FindAnyObjectByType<ServiceBuildTool>();

        private static RetailBuildMode Mode => Object.FindAnyObjectByType<RetailBuildMode>();

        private static GameSession Session => SimulationRunner.Current.Session;

        private static string Key(string designId) => RetailIssueText.KeyOf(RetailCatalogue.Get(designId));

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

        private static IEnumerator StartTool()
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
        }

        private static IEnumerator StartPlacing(string designId)
        {
            yield return StartTool();
            var key = Key(designId);
            yield return SkiSchoolBuildModeTests.ShowCard(key);
            Click(Tool.Picker.CardOf(key));
            yield return null;
            Assert.AreEqual(ServiceToolState.PlaceOther, Tool.State);
            Assert.IsTrue(Mode.IsPlacing);
            Assert.AreEqual(designId, Mode.Design.Id);
        }

        /// <summary>The first spot on a coarse grid of the base map where a check gives what is wanted.</summary>
        private static float2 Spot(GameSession session, string designId, float yaw, System.Func<ServiceBuildingPlacementResult, bool> wanted)
        {
            var spot = TrySpot(session, designId, yaw, wanted);
            if (spot == null)
            {
                Assert.Fail("no such retail spot on the base map");
            }

            return spot.Value;
        }

        private static float2? TrySpot(GameSession session, string designId, float yaw, System.Func<ServiceBuildingPlacementResult, bool> wanted)
        {
            var design = RetailCatalogue.Get(designId);
            for (var z = 150f; z < MapAltitude.MapSize - 150f; z += 23f)
            {
                for (var x = 150f; x < MapAltitude.MapSize - 150f; x += 23f)
                {
                    var p = new float2(x, z);
                    if (wanted(session.CheckRetail(design, p, yaw)))
                    {
                        return p;
                    }
                }
            }

            return null;
        }

        [UnityTest]
        public IEnumerator TheGameScene_HasTheRetailMode_AfterTheSkiSchoolMode()
        {
            yield return NewGame();
            Assert.AreEqual(1, Object.FindObjectsByType<RetailBuildMode>(FindObjectsInactive.Include).Length);
            Assert.AreSame(Tool, Mode.Tool);
            var modes = Tool.Modes.ToList();
            Assert.Greater(modes.IndexOf(Mode), modes.IndexOf(Object.FindAnyObjectByType<SkiSchoolBuildMode>()), "retail cards follow the ski school's");
            Assert.IsNotNull(Object.FindAnyObjectByType<RetailPresenter>());
        }

        [UnityTest]
        public IEnumerator Picker_ShowsTheFourRetailCards_InOrder_AfterTheSkiSchoolItems_AtLeast44Px()
        {
            yield return NewGame();
            yield return StartTool();
            var keys = Tool.AllCards().Select(c => c.Key).ToList();
            var expected = RetailCatalogue.All.Select(d => RetailIssueText.KeyOf(d)).ToList();
            // game-play-guest-amenities: the three amenity cards follow the retail cards;
            // game-play-parking-roads-shuttle: the road, bus stop and shuttle line cards come last.
            CollectionAssert.AreEqual(expected, keys.Skip(keys.Count - 10).Take(4).ToList(), "the four retail cards, in catalogue order, before the amenities");
            CollectionAssert.AreEqual(Mogul.Simulation.Services.Amenities.AmenityCatalogue.All.Select(d => Mogul.UI.Build.Services.AmenityIssueText.KeyOf(d)).ToList(),
                keys.Skip(keys.Count - 6).Take(3).ToList(), "the three amenity cards follow the retail cards");
            CollectionAssert.AreEqual(new[] { InfrastructureBuildMode.RoadKey, InfrastructureBuildMode.BusStopKey, InfrastructureBuildMode.ShuttleLineKey },
                keys.Skip(keys.Count - 3).ToList(), "the three infrastructure cards come last");
            Assert.Greater(keys.IndexOf(expected[0]), keys.IndexOf(SkiSchoolIssueText.SchoolKey));

            var rental = Tool.Picker.CardOf(Key(RetailCatalogue.SkiRentalId));
            CollectionAssert.IsSupersetOf(rental.Query<Label>().ToList().Select(l => l.text).ToList(),
                new[] { "Ski rental", "16 × 12 m", "Valley only", "Rents gear, serves 90 per hour", "Tl 250,000" });
            var shop = Tool.Picker.CardOf(Key(RetailCatalogue.SlopeSideShopId));
            CollectionAssert.IsSupersetOf(shop.Query<Label>().ToList().Select(l => l.text).ToList(),
                new[] { "Slope-side shop", "8 × 6 m", "Anywhere on the map", "Sells accessories, holds 8 shoppers" });

            foreach (var design in RetailCatalogue.All)
            {
                var key = Key(design.Id);
                yield return SkiSchoolBuildModeTests.ShowCard(key);
                var card = Tool.Picker.CardOf(key);
                Assert.IsFalse(Tool.Picker.IsLocked(key), key);
                Assert.GreaterOrEqual(card.layout.width + 0.5f, 44f, key);
                Assert.GreaterOrEqual(card.layout.height + 0.5f, 44f, key);
            }
        }

        [UnityTest]
        public IEnumerator Placing_ShowsThePreview_PriceLine_And44PxButtons()
        {
            yield return NewGame();
            yield return StartPlacing(RetailCatalogue.SlopeSideShopId);
            Assert.AreEqual("Place the slope-side shop", Mode.StepBar.Title);
            Assert.AreEqual("Place", Mode.StepBar.ConfirmButton.text);
            Assert.IsNotNull(Mode.Preview);
            Assert.AreEqual(0, Session.Retail.Count, "the preview is not built");

            var spot = Spot(Session, RetailCatalogue.SlopeSideShopId, Mode.YawDegrees, r => r.IsValid);
            Mode.MoveTo(spot);
            yield return null;
            yield return null; // layout
            Assert.IsTrue(Mode.IsValid);
            Assert.IsNotNull(Mode.Quote);
            StringAssert.StartsWith("Price: ", Mode.StepBar.PriceText);
            Assert.AreEqual(ServiceIssueText.Valid, Mode.StepBar.Reason);
            Assert.IsTrue(Mode.StepBar.ConfirmButton.enabledSelf);
            Assert.AreEqual(spot.x, Mode.Preview.View.transform.position.x, 1e-2f);
            Assert.AreEqual(Mode.YawDegrees, Mode.Preview.View.transform.eulerAngles.y, 1e-2f);

            foreach (var button in new[] { Mode.StepBar.ConfirmButton, Mode.StepBar.BackButton, Mode.StepBar.CancelButton, Mode.RotateLeftButton, Mode.RotateRightButton })
            {
                Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, button.name);
                Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, button.name);
            }

            var yaw = Mode.YawDegrees;
            Click(Mode.RotateRightButton);
            yield return null;
            Assert.AreEqual((yaw + 15f) % 360f, Mode.YawDegrees, 1e-3f);

            var steep = Spot(Session, RetailCatalogue.SlopeSideShopId, Mode.YawDegrees, r => r.Issue == ServicePlacementIssue.TooSteep);
            Mode.MoveTo(steep);
            Assert.IsFalse(Mode.StepBar.ConfirmButton.enabledSelf);
            Assert.AreEqual(ServiceIssueText.TooSteep, Mode.StepBar.Reason);
            Assert.IsTrue(Mode.Preview.IsFullyTinted);
            Mode.Place();
            Assert.AreEqual(0, Session.Retail.Count);
        }

        [UnityTest]
        public IEnumerator TouchTap_MovesThePreview_WithoutPlacing()
        {
            _input = new InputTestFixture();
            _input.Setup();
            _touch = InputSystem.AddDevice<Touchscreen>();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            yield return NewGame();
            yield return StartPlacing(RetailCatalogue.SlopeSideShopId);
            var before = Mode.Centre;
            Vector2? target = null;
            for (var x = 0.3f; x <= 0.7f && target == null; x += 0.05f)
            {
                var screen = new Vector2(Screen.width * x, Screen.height * 0.4f);
                if (Tool.ScreenToMap(screen, out var map) && math.distance(map, before) > 20f
                                                          && Session.CheckRetail(Mode.Design, map, Mode.YawDegrees).IsValid)
                {
                    target = screen;
                }
            }

            if (target == null)
            {
                Assert.Inconclusive("no valid shop spot in view");
            }

            _input.BeginTouch(1, target.Value, queueEventOnly: true, screen: _touch);
            yield return null;
            _input.EndTouch(1, target.Value, queueEventOnly: true, screen: _touch);
            yield return null;
            yield return null;
            Assert.IsTrue(Tool.ScreenToMap(target.Value, out var expected));
            Assert.Less(math.distance(expected, Mode.Centre), 0.5f, "the preview moved to the tapped point");
            Assert.AreEqual(0, Session.Retail.Count, "a tap never places");
            Assert.IsTrue(Mode.IsPlacing);
        }

        [UnityTest]
        public IEnumerator PlaceASkiRental_ChargesIt_ShowsIt_AndEndsTheTool()
        {
            yield return NewGame();
            yield return StartPlacing(RetailCatalogue.SkiRentalId);
            var spot = Spot(Session, RetailCatalogue.SkiRentalId, Mode.YawDegrees, r => r.IsValid);
            Mode.MoveTo(spot);
            yield return null;
            var balance = Session.Ledger.BalanceTaler;
            var price = Mode.Quote.TotalTaler;
            Click(Mode.StepBar.ConfirmButton);
            yield return null;
            yield return null;
            Assert.AreEqual(1, Session.Retail.Count);
            Assert.AreEqual(RetailCatalogue.SkiRentalId, Session.Retail.All[0].DesignId);
            // Running costs may tick between the frames: allow a little.
            Assert.AreEqual(balance - price, Session.Ledger.BalanceTaler, 1000.0, "the build cost is charged");
            Assert.IsFalse(Tool.IsActive, "one building per tool run");
            Assert.IsTrue(Hud.BuildMenu.BuildButtonVisible, "the Build button is back");
            Assert.IsNotNull(Object.FindAnyObjectByType<RetailPresenter>().ViewOf(Session.Retail.All[0].Id), "the rental appears in the world");
        }

        [UnityTest]
        public IEnumerator CancelInAForest_LeavesNoPreview_NoTreeMark_AndChargesNothing()
        {
            yield return NewGame();
            yield return StartPlacing(RetailCatalogue.SportsShopId);
            // The forest spot needs the base map's trees; without them (as ServiceBuildToolTests' forest tests) any valid spot.
            var forest = TrySpot(Session, RetailCatalogue.SportsShopId, Mode.YawDegrees, r => r.IsValid && r.Trees != null && r.Trees.Length > 0)
                         ?? Spot(Session, RetailCatalogue.SportsShopId, Mode.YawDegrees, r => r.IsValid);
            Mode.MoveTo(forest);
            yield return null;
            var trees = Mode.Check.Trees?.Length ?? 0;
            Assert.AreEqual(trees, Mode.Preview.MarkedTrees, "the trees under it are marked");
            if (trees > 0)
            {
                StringAssert.Contains("removed", Mode.StepBar.Figures);
            }
            var balance = Session.Ledger.BalanceTaler;

            Click(Mode.StepBar.BackButton);
            yield return null;
            Assert.AreEqual(ServiceToolState.ChooseService, Tool.State, "Back returns to the picker");
            Assert.IsFalse(Mode.IsPlacing);

            yield return SkiSchoolBuildModeTests.ShowCard(Key(RetailCatalogue.SportsShopId));
            Click(Tool.Picker.CardOf(Key(RetailCatalogue.SportsShopId)));
            yield return null;
            Mode.MoveTo(forest, true);
            Click(Mode.StepBar.CancelButton);
            yield return null;
            Assert.IsFalse(Tool.IsActive);
            Assert.AreEqual(0, Session.Retail.Count);
            Assert.AreEqual(balance, Session.Ledger.BalanceTaler, 1000.0, "nothing is charged");
            Assert.AreEqual(0, Object.FindObjectsByType<RetailPreview>(FindObjectsInactive.Include).Length, "no preview or tree mark remains");
            Assert.AreEqual(trees, Session.CheckRetail(RetailCatalogue.Get(RetailCatalogue.SportsShopId), forest, Mode.YawDegrees).Trees?.Length ?? 0,
                "every tree is still there");
            Assert.AreEqual(0, Hud.BuildMenu.Layer.childCount, "no trace of the placement");
        }
    }
}
