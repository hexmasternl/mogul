using System.Linq;
using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Visitors;
using Mogul.UI.Build.Services;
using Mogul.UI.Details;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Tests.Services.Amenities
{
    /// <summary>
    /// The amenity cards, placeholder models, coverage view and details panels (game-play-guest-amenities tasks 3.1, 3.2,
    /// 7.2, 8.1).
    /// </summary>
    public sealed class AmenityPresentationTests
    {
        private GameObject _parent;

        [SetUp]
        public void SetUp() => _parent = new GameObject("Amenity tests");

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_parent);
            AmenityCoverageLink.Request(null);
            AmenityCoverageLink.Show = null;
        }

        [Test]
        public void TheCards_ComeInCatalogueOrder_WithKeysFootprintAndCapacity()
        {
            var cards = AmenityCatalogue.All.Select(d => AmenityIssueText.Card(d, 1000)).ToList();
            CollectionAssert.AreEqual(new[] { "amenity-pass-office", "amenity-lockers", "amenity-toilets" }, AmenityCatalogue.All.Select(d => AmenityIssueText.KeyOf(d)));
            Assert.AreEqual(3, cards.Count);
            StringAssert.Contains("10", AmenityIssueText.FootprintText(AmenityCatalogue.Get(AmenityCatalogue.PassOfficeId)));
            StringAssert.Contains("80", AmenityIssueText.CapacityText(AmenityCatalogue.Get(AmenityCatalogue.LockersId)));
            StringAssert.Contains("6", AmenityIssueText.CapacityText(AmenityCatalogue.Get(AmenityCatalogue.ToiletsId)));
        }

        [Test]
        public void EveryModel_FitsItsFootprint_StaysUnderBudget_AndSharesMaterials()
        {
            foreach (var design in AmenityCatalogue.All)
            {
                var view = AmenityView.Create(_parent.transform, design.Id);
                view.PlaceAt(Mogul.Simulation.Terrain.MapProfile.Base, float2.zero, 0f, 0f, 0f);
                Assert.LessOrEqual(view.Triangles, AmenityView.TriangleBudget, design.Name);
                var bounds = view.Renderers.Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                Assert.LessOrEqual(bounds.size.x, design.FootprintM.x + 1.01f, design.Name + " width");
                Assert.LessOrEqual(bounds.size.z, design.FootprintM.y + 1.01f, design.Name + " depth");
                Assert.IsNotNull(view.Lods, "an LOD group");
                var other = AmenityView.Create(_parent.transform, design.Id);
                CollectionAssert.IsSubsetOf(other.Renderers.Select(r => r.sharedMaterial).Distinct().ToList(),
                    view.Renderers.Select(r => r.sharedMaterial).Distinct().ToList(), "the palette is shared");
            }
        }

        [Test]
        public void TheModels_ShowFourSnowLevels()
        {
            var view = AmenityView.Create(_parent.transform, AmenityCatalogue.ToiletsId);
            foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
            {
                view.SetSnowLevel(level);
                Assert.AreEqual(level, view.SnowLevel);
            }

            Assert.GreaterOrEqual(System.Enum.GetValues(typeof(BuildingSnowLevel)).Length, 4);
        }

        [Test]
        public void MovingThePreviewNearAnUncoveredBase_RemovesItsMarker_AndHideRemovesTheView()
        {
            var world = new FixedVisitorWorld { Network = VisitorTestWorld.Loop() };
            var view = new AmenityCoverageView(_parent.transform);
            view.Show(world, null, Mogul.Simulation.Terrain.MapProfile.Base, AmenityKind.Toilets, new float2(3000f, 3000f));
            Assert.IsTrue(view.Uncovered.Any(p => p.IsLiftBase), "the lift base is uncovered far away");
            Assert.AreEqual(1, view.Rings, "the preview's ring");
            view.Show(world, null, Mogul.Simulation.Terrain.MapProfile.Base, AmenityKind.Toilets, new float2(1000f, 100f));
            Assert.IsFalse(view.Uncovered.Any(p => p.IsLiftBase), "within 300 m of the base");
            view.Hide();
            Assert.IsFalse(view.IsShown);
            Assert.AreEqual(0, _parent.transform.childCount, "nothing left after Place or Cancel");
        }

        [Test]
        public void AToiletBlock_CoversTheBase_AndDrawsNoLockerRing()
        {
            var world = new FixedVisitorWorld { Network = VisitorTestWorld.Loop() };
            world.AmenityList.Add(new VisitorAmenity(1, AmenityKind.Toilets, new float2(1000f, 290f), new float2(0f, 1f), 6, "T"));
            var view = new AmenityCoverageView(_parent.transform);
            view.Show(world, null, Mogul.Simulation.Terrain.MapProfile.Base, AmenityKind.Toilets);
            Assert.AreEqual(1, view.Rings);
            Assert.IsFalse(view.Uncovered.Any(p => p.IsLiftBase));
            view.Show(world, null, Mogul.Simulation.Terrain.MapProfile.Base, AmenityKind.Lockers);
            Assert.AreEqual(0, view.Rings, "locker rooms only");
        }

        private static BuiltAmenity Add(Mogul.Simulation.Session.GameSession session, string id, float2 at) =>
            session.Amenities.Add(id, at, 0f, new ServiceBuildingPlacementResult(ServicePlacementIssue.None, 1200f, 1200f, null, null));

        [Test]
        public void ALockerRoom_ShowsInUse_AndThePricePlusSetsTheOnePrice()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            var room = Add(session, AmenityCatalogue.LockersId, new float2(50f, 50f));
            var content = new AmenityDetailsContent(() => session, room.Id);
            content.Refresh();
            Assert.AreEqual("0 / 80", content.InUseLabel.text);
            Assert.AreEqual(5, content.Price);
            content.SetPrice(content.Price + 1);
            content.SetPrice(content.Price + 1);
            Assert.AreEqual(7, session.Visitors.LockerPricing.Price);
            content.SetPrice(500);
            Assert.AreEqual(99, content.Price, "capped at Tl 99");
            Assert.AreEqual("Locker room", content.Title);
            session.Visitors.Income.Lockers(new StructureRef(StructureKind.Amenity, room.Id), 35);
            content.Refresh();
            StringAssert.Contains("35", content.IncomeLabel.text);
        }

        [Test]
        public void APassOffice_ShowsItsLineAndSales_AndAToiletBlockItsVisits()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            var office = Add(session, AmenityCatalogue.PassOfficeId, new float2(50f, 50f));
            var toilets = Add(session, AmenityCatalogue.ToiletsId, new float2(150f, 150f));
            var a = new AmenityDetailsContent(() => session, office.Id);
            a.Refresh();
            Assert.AreEqual("0", a.LineLabel.text);
            Assert.AreEqual("0", a.SoldLabel.text);
            Assert.IsNull(a.PricePlus);
            var b = new AmenityDetailsContent(() => session, toilets.Id);
            b.Refresh();
            Assert.AreEqual("0 / 6", b.InUseLabel.text);
            Assert.AreEqual("0", b.VisitsLabel.text);
        }

        [Test]
        public void TheAmenitiesOverlay_HasThreeTokenBands_AndDrawsEveryKindWhileOn()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            Add(session, AmenityCatalogue.ToiletsId, new float2(150f, 150f));
            Add(session, AmenityCatalogue.LockersId, new float2(50f, 50f));
            var overlay = new Mogul.Presentation.Overlays.AmenitiesOverlay(() => session, _parent.transform);
            Assert.AreEqual(3, overlay.Legend.Count);
            CollectionAssert.AreEqual(new[] { "brand", "valid", "sky" }, overlay.Legend.Select(b => b.ColourToken));
            CollectionAssert.AllItemsAreUnique(overlay.Legend.Select(b => b.IconClass));
            var service = new MapOverlayService();
            service.Register(overlay);
            service.SetActive(overlay.Id);
            Assert.IsTrue(overlay.IsActive);
            Assert.AreEqual(1, overlay.ViewOf(AmenityKind.Toilets).Rings);
            Assert.AreEqual(1, overlay.ViewOf(AmenityKind.Lockers).Rings);
            Assert.AreEqual(0, overlay.ViewOf(AmenityKind.PassOffice).Rings);
            service.SetActive(overlay.Id);
            Assert.IsFalse(overlay.IsActive);
            Assert.IsFalse(overlay.ViewOf(AmenityKind.Toilets).IsShown);
        }

        [Test]
        public void TheCoverageToggle_GoesThroughTheLink_AndTurnsOff()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            var toilets = Add(session, AmenityCatalogue.ToiletsId, new float2(150f, 150f));
            AmenityKind? asked = null;
            var calls = 0;
            AmenityCoverageLink.Show = k => { asked = k; calls++; };
            var content = new AmenityDetailsContent(() => session, toilets.Id);
            content.ToggleCoverage();
            Assert.AreEqual(AmenityKind.Toilets, asked);
            Assert.AreEqual(AmenityDetailsContent.HideCoverageText, content.CoverageButton.text);
            content.SetCoverage(false);
            Assert.IsNull(asked);
            Assert.AreEqual(2, calls);
        }
    }
}
