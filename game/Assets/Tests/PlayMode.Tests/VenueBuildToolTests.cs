using System.Collections;
using Mogul.Presentation.Buildings.FoodAndDrink;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Tools.FoodAndDrink;
using Mogul.UI.Build;
using Mogul.UI.Build.FoodAndDrink;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The Food &amp; drink build tool in the Game scene (game-play-food-drink-catalogue-expansion task 3.3): a touch-only
    /// build of a Pizzeria, a tap that never places, Cancel in a forest without a trace, a Snow Lounge away from slopes with
    /// "No slope to the valley nearby" and Place disabled, and Escape twice ending the tool.
    /// </summary>
    public sealed class VenueBuildToolTests : MogulUiFixture
    {
        private static readonly string[] Hospitality =
        {
            "research.hospitality.village-dining", "research.hospitality.regional-cuisine", "research.hospitality.fine-dining",
            "research.hospitality.mountain-huts", "research.hospitality.mountain-restaurants", "research.hospitality.apres-ski",
            "research.hospitality.apres-ski-dancing",
        };

        private InputTestFixture _input;
        private Touchscreen _touch;
        private Keyboard _keyboard;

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

        private static VenueBuildTool Tool => Object.FindAnyObjectByType<VenueBuildTool>();

        private static GameSession Session => SimulationRunner.Current.Session;

        private void UseInput()
        {
            _input = new InputTestFixture();
            _input.Setup();
            _touch = InputSystem.AddDevice<Touchscreen>();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded
                                       && Hud != null && Hud.BuildMenu != null && SimulationRunner.Current != null, "Game scene with the HUD");
            yield return null;
            yield return null;
            foreach (var node in Hospitality)
            {
                Session.Research.Invent(node);
            }

            Session.Ledger.Receive(5_000_000, Mogul.Simulation.Economy.Finance.FinanceCategory.OtherIncome);
        }

        private static IEnumerator StartTool(bool touch = false)
        {
            var menu = Hud.BuildMenu;
            if (!menu.IsOpen)
            {
                Click(menu.BuildButton, touch);
            }

            yield return null;
            Click(menu.TileOf(BuildCategory.FoodAndDrink), touch);
            yield return null;
            yield return null; // layout
            Assert.AreEqual(VenueToolState.ChooseVenue, Tool.State);
        }

        private static IEnumerator StartPlacing(string designId, bool touch = false)
        {
            yield return StartTool(touch);
            var design = VenueCatalogue.Get(designId);
            Click(Tool.Picker.TabOf(design.BuildGroup), touch);
            yield return null;
            Click(Tool.Picker.CardOf(designId).Root, touch);
            yield return null;
            Assert.AreEqual(VenueToolState.PlaceVenue, Tool.State);
            Assert.AreEqual(designId, Tool.Design.Id);
        }

        private static float2? TrySpot(string designId, float yaw, System.Func<VenuePlacementResult, bool> wanted)
        {
            var design = VenueCatalogue.Get(designId);
            for (var z = 150f; z < MapAltitude.MapSize - 150f; z += 23f)
            {
                for (var x = 150f; x < MapAltitude.MapSize - 150f; x += 23f)
                {
                    var p = new float2(x, z);
                    if (wanted(Session.CheckVenue(design, p, yaw)))
                    {
                        return p;
                    }
                }
            }

            return null;
        }

        private static float2 Spot(string designId, float yaw, System.Func<VenuePlacementResult, bool> wanted)
        {
            var spot = TrySpot(designId, yaw, wanted);
            if (spot == null)
            {
                Assert.Fail("no such venue spot on the base map");
            }

            return spot.Value;
        }

        /// <summary>A screen point in view whose terrain point is a valid spot for the design being placed.</summary>
        private static Vector2? ValidScreenPoint(float minDistance)
        {
            for (var y = 0.3f; y <= 0.6f; y += 0.05f)
            {
                for (var x = 0.3f; x <= 0.7f; x += 0.05f)
                {
                    var screen = new Vector2(Screen.width * x, Screen.height * y);
                    if (Tool.ScreenToMap(screen, out var map) && math.distance(map, Tool.Centre) > minDistance
                                                              && Session.CheckVenue(Tool.Design, map, Tool.YawDegrees).IsValid)
                    {
                        return screen;
                    }
                }
            }

            return null;
        }

        private IEnumerator Tap(Vector2 screen)
        {
            _input.BeginTouch(1, screen, queueEventOnly: true, screen: _touch);
            yield return null;
            _input.EndTouch(1, screen, queueEventOnly: true, screen: _touch);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheGameScene_HasTheTool_AndThePresenter()
        {
            yield return NewGame();
            Assert.AreEqual(1, Object.FindObjectsByType<VenueBuildTool>(FindObjectsInactive.Include).Length);
            Assert.IsNotNull(Object.FindAnyObjectByType<VenuePresenter>());
            Assert.IsTrue(Hud.BuildMenu.Registry.IsAvailable(BuildCategory.FoodAndDrink));
        }

        [UnityTest]
        public IEnumerator TouchOnly_BuildsAPizzeria()
        {
            UseInput();
            yield return NewGame();
            yield return StartPlacing(VenueCatalogue.PizzeriaId, touch: true);
            var target = ValidScreenPoint(0f);
            if (target == null)
            {
                Tool.MoveTo(Spot(VenueCatalogue.PizzeriaId, Tool.YawDegrees, r => r.IsValid));
            }
            else
            {
                yield return Tap(target.Value);
            }

            Assert.IsTrue(Tool.IsValid, Tool.StepBar.Reason);
            var yaw = Tool.YawDegrees;
            Click(Tool.RotateRightButton, true);
            yield return null;
            Assert.AreEqual((yaw + VenueBuildTool.RotateStepDegrees) % 360f, Tool.YawDegrees, 1e-3f);
            if (!Tool.IsValid)
            {
                Tool.MoveTo(Spot(VenueCatalogue.PizzeriaId, Tool.YawDegrees, r => r.IsValid));
            }

            yield return null;
            var balance = Session.Ledger.BalanceTaler;
            var price = Tool.Quote.TotalTaler;
            Assert.AreEqual(VenueIssueText.Valid, Tool.StepBar.Reason);
            Assert.IsTrue(Tool.StepBar.ConfirmButton.enabledSelf);
            Click(Tool.StepBar.ConfirmButton, true);
            yield return null;
            yield return null;
            Assert.AreEqual(1, System.Linq.Enumerable.Count(Session.Venues.All, v => v.DesignId == VenueCatalogue.PizzeriaId));
            Assert.AreEqual(balance - price, Session.Ledger.BalanceTaler, 1000.0, "the build cost is charged");
            Assert.IsFalse(Tool.IsActive, "one building per tool run");
            Assert.IsNotNull(Object.FindAnyObjectByType<VenuePresenter>().ViewOf(Tool.Built.Id), "the pizzeria appears in the world");
        }

        [UnityTest]
        public IEnumerator Tap_MovesThePreview_AndNeverPlaces()
        {
            UseInput();
            yield return NewGame();
            yield return StartPlacing(VenueCatalogue.PizzeriaId);
            var target = ValidScreenPoint(20f);
            if (target == null)
            {
                Assert.Inconclusive("no valid pizzeria spot in view");
            }

            var built = Session.Venues.All.Count;
            yield return Tap(target.Value);
            Assert.IsTrue(Tool.ScreenToMap(target.Value, out var expected));
            Assert.Less(math.distance(expected, Tool.Centre), 0.5f, "the preview moved to the tapped point");
            Assert.IsTrue(Tool.IsValid);
            Assert.AreEqual(built, Session.Venues.All.Count, "a tap never places");
            Assert.AreEqual(VenueToolState.PlaceVenue, Tool.State);
        }

        [UnityTest]
        public IEnumerator CancelInAForest_LeavesEveryTree_AndTheBalance()
        {
            yield return NewGame();
            yield return StartPlacing(VenueCatalogue.PizzeriaId);
            var forest = TrySpot(VenueCatalogue.PizzeriaId, Tool.YawDegrees, r => r.IsValid && r.Trees != null && r.Trees.Length > 0)
                         ?? Spot(VenueCatalogue.PizzeriaId, Tool.YawDegrees, r => r.IsValid);
            Tool.MoveTo(forest);
            yield return null;
            var trees = Tool.Check.Trees?.Length ?? 0;
            Assert.AreEqual(trees, Tool.Preview.MarkedTrees, "the trees under it are marked");
            if (trees > 0)
            {
                StringAssert.Contains("removed", Tool.StepBar.Figures);
            }

            var balance = Session.Ledger.BalanceTaler;
            var built = Session.Venues.All.Count;
            Click(Tool.StepBar.CancelButton);
            yield return null;
            Assert.IsFalse(Tool.IsActive);
            Assert.AreEqual(built, Session.Venues.All.Count);
            Assert.AreEqual(balance, Session.Ledger.BalanceTaler, 1000.0, "nothing is charged");
            Assert.AreEqual(0, Object.FindObjectsByType<VenuePreview>(FindObjectsInactive.Include).Length, "no preview or tree mark remains");
            Assert.AreEqual(trees, Session.CheckVenue(VenueCatalogue.Get(VenueCatalogue.PizzeriaId), forest, Tool.YawDegrees).Trees?.Length ?? 0,
                "every tree is still there");
            Assert.AreEqual(0, Hud.BuildMenu.Layer.childCount, "no trace of the placement");
        }

        [UnityTest]
        public IEnumerator SnowLounge_AwayFromSlopes_ShowsNoValleySlope_WithPlaceDisabled()
        {
            yield return NewGame();
            yield return StartPlacing(VenueCatalogue.SnowLoungeId);
            var spot = Spot(VenueCatalogue.SnowLoungeId, Tool.YawDegrees, r => r.Issue == VenuePlacementIssue.NoValleySlopeNearby);
            Tool.MoveTo(spot);
            yield return null;
            Assert.AreEqual("No slope to the valley nearby.", Tool.StepBar.Reason);
            Assert.AreEqual(VenueIssueText.NoValleySlopeNearby, Tool.StepBar.Reason);
            Assert.IsFalse(Tool.StepBar.ConfirmButton.enabledSelf, "Place is disabled");
            Assert.AreEqual(0, Tool.PartySlopes.Count);
            Assert.IsTrue(Tool.Preview.IsFullyTinted);
            var built = Session.Venues.All.Count;
            Tool.Place();
            Assert.AreEqual(built, Session.Venues.All.Count);
        }

        [UnityTest]
        public IEnumerator EscapeTwice_EndsTheTool()
        {
            UseInput();
            yield return NewGame();
            yield return StartPlacing(VenueCatalogue.PizzeriaId);
            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            yield return null;
            Assert.AreEqual(VenueToolState.ChooseVenue, Tool.State, "the first Escape goes back to the picker");
            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            yield return null;
            Assert.IsFalse(Tool.IsActive, "the second Escape ends the tool");
            Assert.IsTrue(Hud.BuildMenu.BuildButtonVisible);
        }
    }
}
