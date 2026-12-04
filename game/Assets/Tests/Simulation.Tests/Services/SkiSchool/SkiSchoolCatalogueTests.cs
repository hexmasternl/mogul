using System.Linq;
using Mogul.Simulation.Services.SkiSchool;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services
{
    /// <summary>The ski-school-catalogue spec (assets-ski-school task 1.1).</summary>
    public sealed class SkiSchoolCatalogueTests
    {
        [Test]
        public void TheCatalogue_HasTwoItems_WithUniqueIds()
        {
            Assert.AreEqual(2, SkiSchoolCatalogue.All.Count);
            CollectionAssert.AreEqual(new[] { "Ski garden", "Ski school" }, SkiSchoolCatalogue.All.Select(i => i.Name).ToArray());
            CollectionAssert.AreEqual(new[] { SkiSchoolCatalogue.SkiGardenId, SkiSchoolCatalogue.SkiSchoolId }, SkiSchoolCatalogue.All.Select(i => i.Id).ToArray());
            CollectionAssert.AllItemsAreUnique(SkiSchoolCatalogue.All.Select(i => i.Id).ToArray());
            Assert.AreEqual("service.ski-garden", SkiSchoolCatalogue.SkiGardenId);
            Assert.AreEqual("service.ski-school", SkiSchoolCatalogue.SkiSchoolId);
            Assert.AreEqual(SkiSchoolCatalogue.GardenItem, SkiSchoolCatalogue.Get(SkiSchoolCatalogue.SkiGardenId));
            Assert.IsFalse(SkiSchoolCatalogue.TryGet("service.unknown", out _));
        }

        [Test]
        public void TheGarden_Is40By20_WithA30mConveyor_AtLeast3Boards_AndAMaxGradientOf30Percent()
        {
            var garden = SkiSchoolCatalogue.GardenItem;
            Assert.AreEqual(SkiSchoolItemKind.SkiGarden, garden.Kind);
            Assert.AreEqual(20f, garden.FootprintM.x, "width along X");
            Assert.AreEqual(40f, garden.FootprintM.y, "length along Z (uphill)");
            Assert.AreEqual(30f, SkiSchoolCatalogue.ConveyorLengthM);
            Assert.GreaterOrEqual(SkiSchoolCatalogue.GardenBoards, 3);
            Assert.AreEqual(0.30f, SkiSchoolCatalogue.GardenMaxGradient, 1e-6f);
        }

        [Test]
        public void TheConveyor_LiesInsideTheGarden_AlongTheMinusXSide()
        {
            var half = SkiSchoolCatalogue.GardenItem.FootprintM * 0.5f;
            var bottom = SkiSchoolCatalogue.ConveyorBottomLocal;
            var top = SkiSchoolCatalogue.ConveyorTopLocal;
            Assert.AreEqual(30f, math.distance(bottom, top), 1e-4f);
            Assert.Less(bottom.x, 0f);
            Assert.Greater(bottom.x - SkiSchoolCatalogue.ConveyorWidthM * 0.5f, -half.x, "inside the netting");
            Assert.AreEqual(-half.y + 5f, bottom.y, 1e-4f, "starts 5 m from the bottom edge");
            Assert.LessOrEqual(top.y, half.y);
        }

        [Test]
        public void TheSchool_Is16By10_With2Storeys_AndInstructors3To10()
        {
            var school = SkiSchoolCatalogue.SchoolItem;
            Assert.AreEqual(SkiSchoolItemKind.SkiSchool, school.Kind);
            Assert.AreEqual(new float2(16f, 10f), school.FootprintM);
            Assert.AreEqual(2, school.Storeys);
            Assert.AreEqual(3, SkiSchoolCatalogue.InstructorsAtStart);
            Assert.AreEqual(3, SkiSchoolCatalogue.MinInstructors);
            Assert.AreEqual(10, SkiSchoolCatalogue.MaxInstructors);
        }
    }
}
