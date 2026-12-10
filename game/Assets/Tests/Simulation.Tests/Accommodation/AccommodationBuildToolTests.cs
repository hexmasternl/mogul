using System;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Buildings.Lodging;
using Mogul.Simulation.Accommodation;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tools.Buildings;
using Mogul.UI.Build.Apartment;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.Tests.Accommodation
{
    /// <summary>
    /// The accommodation build tool for any design (apartment-build-tool preview, validity and placing;
    /// game-play-chalets-guesthouses-hostels task 4.2), driven through its public methods in edit mode.
    /// </summary>
    public sealed class AccommodationBuildToolTests
    {
        /// <summary>Flat valley west of x = 100, flat mountain from 100 to 160, a 20° slope east of 160.</summary>
        internal static readonly float2 Valley = new float2(50f, 120f);
        internal static readonly float2 Mountain = new float2(130f, 120f);
        internal static readonly float2 Steep = new float2(200f, 120f);

        private sealed class Regions : IMapRegions
        {
            public MapRegion Classify(float x, float z) => x < 100f ? MapRegion.Valley : MapRegion.Mountain;
        }

        private GameObject _go;

        internal static GameSession Session(params float2[] trees)
        {
            var t = math.tan(math.radians(20f));
            var field = ApartmentPlacementTests.Field((x, z) => 1500f + math.max(0f, x - 160f) * t, 241);
            var cover = new MapCover();
            foreach (var p in trees)
            {
                cover.Trees.Add(new TreePlacement { Position = p, Scale = 1f });
            }

            var session = GameSession.FromMap(field, cover);
            session.Regions = new Regions();
            session.InPlayArea = _ => true;
            return session;
        }

        private ApartmentBuildTool Tool(GameSession session)
        {
            _go = new GameObject("accommodation tool");
            var tool = _go.AddComponent<ApartmentBuildTool>();
            tool.PickerAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(AccommodationPickerTests.PickerPath);
            tool.StepBarAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Mogul/UI/Build/BuildStepBar.uxml");
            tool.Prefabs = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>("Assets/Mogul/Content/Prefabs/Buildings/Apartments/ApartmentPrefabSet.asset");
            tool.LodgingPrefabs = AssetDatabase.LoadAssetAtPath<LodgingPrefabSet>("Assets/Mogul/Content/Prefabs/Buildings/Lodging/LodgingPrefabSet.asset");
            tool.SessionOverride = session;
            return tool;
        }

        private ApartmentBuildTool Placing(GameSession session, string lodgingOrApartmentId, VisualElement layer = null)
        {
            var tool = Tool(session);
            tool.Begin(layer ?? new VisualElement());
            AccommodationDesign design = LodgingCatalogue.TryGet(lodgingOrApartmentId, out var l) ? l : ApartmentCatalogue.Get(lodgingOrApartmentId);
            tool.ChooseDesign(design);
            Assert.AreEqual(ApartmentToolState.Place, tool.State);
            return tool;
        }

        [TearDown]
        public void TearDown()
        {
            if (_go != null)
            {
                var tool = _go.GetComponent<ApartmentBuildTool>();
                if (tool != null && tool.IsActive)
                {
                    tool.End();
                }

                UnityEngine.Object.DestroyImmediate(_go);
            }
        }

        [Test]
        public void ChoosingTheSmallChalet_ShowsItsPreview_AndPlaceTheChalet()
        {
            var tool = Placing(Session(), "chalet.small");
            Assert.AreEqual("chalet.small", tool.Design.Id);
            Assert.AreEqual("Place the chalet", tool.StepBar.Title);
            StringAssert.StartsWith("Small chalet", tool.StepBar.Figures);
            Assert.IsNotNull(tool.Preview.LodgingView);
            Assert.IsNull(tool.Preview.View);
            Assert.AreEqual("chalet.small", tool.Preview.DesignId);
            Assert.IsTrue(tool.Preview.LodgingView.IsPreview);
            Assert.IsNotNull(tool.RotateLeftButton);
            Assert.IsNotNull(tool.RotateRightButton);
            Assert.IsNotNull(tool.StepBar.BackButton);
        }

        [TestCase("apartment.medium.regular", "apartment")]
        [TestCase("chalet.medium", "chalet")]
        [TestCase("guesthouse.small", "guesthouse")]
        [TestCase("hostel.small", "hostel")]
        public void ValidSpot_NamesTheType_AndEnablesPlace(string id, string noun)
        {
            var tool = Placing(Session(), id);
            tool.MoveTo(Valley, true);
            Assert.IsTrue(tool.Check.IsValid, tool.Check.Issue.ToString());
            Assert.AreEqual("Place the " + noun, tool.StepBar.Title);
            Assert.AreEqual($"Good spot for the {noun}.", tool.StepBar.Reason);
            Assert.IsTrue(tool.StepBar.IsValid);
            Assert.IsTrue(tool.StepBar.ConfirmButton.enabledSelf);
            Assert.IsFalse(tool.Preview.IsTinted);
        }

        [Test]
        public void PreviewMatchesTheLodgingCheck()
        {
            var session = Session();
            var tool = Placing(session, "chalet.large");
            tool.MoveTo(Mountain, true);
            var check = session.CheckLodging(LodgingCatalogue.Get("chalet.large"), Mountain, tool.YawDegrees);
            Assert.AreEqual(check.Issue, tool.Check.Issue);
            Assert.AreEqual(check.FloorAltitude, tool.Check.FloorAltitude, 1e-4f);
            Assert.AreEqual(Mountain.x, tool.Preview.Model.position.x, 1e-3f);
            Assert.AreEqual(Mountain.y, tool.Preview.Model.position.z, 1e-3f);
            Assert.AreEqual(tool.YawDegrees, tool.Preview.Model.eulerAngles.y, 1e-2f);
        }

        [Test]
        public void HostelOnTheMountain_IsOutsideTheValley()
        {
            var tool = Placing(Session(), "hostel.small");
            tool.MoveTo(Mountain, true);
            Assert.AreEqual(PlacementIssue.OutsideValley, tool.Check.Issue);
            Assert.AreEqual("Outside the valley.", tool.StepBar.Reason);
            Assert.IsFalse(tool.StepBar.IsValid);
            Assert.IsTrue(tool.Preview.IsTinted);
        }

        [Test]
        public void TooSteep_TintsThePreview_AndDisablesPlace()
        {
            var tool = Placing(Session(), "chalet.small");
            tool.MoveTo(Steep, true);
            Assert.AreEqual(PlacementIssue.TooSteep, tool.Check.Issue);
            Assert.AreEqual("Ground too steep here.", tool.StepBar.Reason);
            Assert.IsFalse(tool.StepBar.IsValid);
            Assert.IsTrue(tool.Preview.IsTinted);
            tool.Place();
            Assert.IsTrue(tool.IsActive, "an invalid spot builds nothing");
        }

        [Test]
        public void SpaceTaken_ByAnApartment_AndAChaletBlocksAnApartment()
        {
            var session = Session();
            Assert.IsTrue(new BuildApartmentCommand(ApartmentCatalogue.IdOf(ApartmentSize.Medium, ApartmentVariant.Regular), Valley, 0f).Execute(session).Built);
            var tool = Placing(session, "chalet.small");
            tool.MoveTo(Valley + new float2(2f, 0f), true);
            Assert.AreEqual("Space taken by another building.", tool.StepBar.Reason);
            Assert.IsFalse(tool.StepBar.IsValid);
            tool.End();

            var other = Session();
            Assert.IsTrue(new BuildLodgingCommand("chalet.small", Valley, 0f).Execute(other).Built);
            var apartmentTool = Placing(other, ApartmentCatalogue.IdOf(ApartmentSize.Small, ApartmentVariant.Regular));
            apartmentTool.MoveTo(Valley, true);
            Assert.AreEqual("Space taken by another building.", apartmentTool.StepBar.Reason);
        }

        [Test]
        public void RotateAndTreeMarks_FollowTheLodgingCheck()
        {
            var tool = Placing(Session(Valley, Valley + new float2(2f, 1f)), "guesthouse.small");
            tool.MoveTo(Valley, true);
            Assert.AreEqual(2, tool.Check.Trees.Length);
            Assert.AreEqual(2, tool.Preview.MarkedTrees);
            StringAssert.EndsWith("2 trees removed", tool.StepBar.Figures);
            var yaw = tool.YawDegrees;
            tool.RotateRight();
            Assert.AreEqual((yaw + ApartmentBuildTool.RotateStepDegrees) % 360f, tool.YawDegrees, 1e-3f);
            Assert.AreEqual(tool.YawDegrees, tool.Preview.YawDegrees, 1e-3f);
            tool.RotateLeft();
            Assert.AreEqual(yaw, tool.YawDegrees, 1e-3f);
        }

        [Test]
        public void PlacingAGuesthouse_BuildsIt_ChargesThePrice_AndEndsTheTool()
        {
            var session = Session(Valley);
            var before = session.BalanceTaler;
            var ended = 0;
            var tool = Placing(session, "guesthouse.small");
            tool.Ended += () => ended++;
            tool.MoveTo(Valley, true);
            tool.Place();

            Assert.IsFalse(tool.IsActive);
            Assert.AreEqual(1, ended);
            Assert.IsNotNull(tool.BuiltLodging);
            Assert.IsNull(tool.Built);
            Assert.AreEqual("guesthouse.small", tool.BuiltLodging.DesignId);
            Assert.AreEqual(1, session.Lodging.Count);
            Assert.AreEqual(before - session.Prices.Rounding.Round(500_000 + session.Prices.PerTreeTaler), session.BalanceTaler);
            CollectionAssert.Contains(session.RemovedTrees, 0);
            Assert.IsTrue(tool.LastResult.HasValue && tool.LastResult.Value.Built);
        }

        [Test]
        public void PlacingAnApartment_StillBuildsAnApartment()
        {
            var session = Session();
            var tool = Placing(session, ApartmentCatalogue.IdOf(ApartmentSize.Medium, ApartmentVariant.Regular));
            Assert.AreEqual("Place the apartment", tool.StepBar.Title);
            Assert.IsNotNull(tool.Preview.View);
            tool.MoveTo(Valley, true);
            tool.Place();
            Assert.IsNotNull(tool.Built);
            Assert.AreEqual(1, session.Apartments.Count);
            Assert.AreEqual(0, session.Lodging.Count);
        }

        [Test]
        public void Back_ReturnsToTheChoice_CancelEndsTheTool()
        {
            var layer = new VisualElement();
            var tool = Placing(Session(), "hostel.medium", layer);
            tool.Back();
            Assert.AreEqual(ApartmentToolState.ChooseDesign, tool.State);
            Assert.IsNull(tool.Preview);
            Assert.AreEqual(17, tool.Picker.AllCards.Count);
            tool.CancelAction(); // Cancel in the choice (the button is clicked in the play-mode tests)
            Assert.IsFalse(tool.IsActive);
            Assert.AreEqual(0, layer.childCount, "nothing left on screen");
        }
    }
}
