using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Infrastructure;
using Mogul.Simulation.Infrastructure;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The imported cars, roof loads and shuttle bus (game-art-detail-cars-buses 4.4, 6.1, 6.2): every level in
    /// <see cref="CarMeshSet"/>, one submesh each, the Detail UV set, the AO colour with the paint mask (B) on the body
    /// and never on lamps or roof loads, the light lenses per level, the triangle budgets, and the sizes, origin and
    /// facing the game relies on.
    /// </summary>
    public sealed class RoadVehicleModelTests
    {
        private static CarMeshSet Set()
        {
            var set = CarMeshSet.Load();
            Assert.IsNotNull(set, "the car mesh set under Resources");
            Assert.IsTrue(set.IsComplete, "every model and level, and the detail material");
            return set;
        }

        private static IEnumerable<CarModel> Models => new[] { CarModel.Hatchback, CarModel.Estate, CarModel.Van };

        private static int Triangles(Mesh mesh) => mesh == null ? 0 : (int)(mesh.GetIndexCount(0) / 3);

        private static void AssertFinished(Mesh mesh, string what, bool painted)
        {
            Assert.IsNotNull(mesh, what);
            Assert.AreEqual(1, mesh.subMeshCount, what + ": one submesh (one draw per list)");
            Assert.IsTrue(mesh.HasVertexAttribute(VertexAttribute.TexCoord1), what + ": the Detail UV set");
            Assert.IsTrue(mesh.HasVertexAttribute(VertexAttribute.Color), what + ": the AO colour");
            var colours = mesh.colors;
            var masked = colours.Count(c => c.b > 0.5f);
            if (painted)
            {
                Assert.Greater(masked, colours.Length / 10, what + ": paint mask on the body panels");
                Assert.Less(masked, colours.Length, what + ": glass, tyres and trim keep their own colour");
            }
            else
            {
                Assert.AreEqual(0, masked, what + ": no paint mask");
            }
        }

        [Test]
        public void EveryLevel_IsImported_WithDetailUv_AoColour_AndThePaintMaskOnlyOnTheBody()
        {
            var set = Set();
            foreach (var model in Models)
            {
                for (var lod = 0; lod < CarMeshes.Levels; lod++)
                {
                    AssertFinished(set.Car(model).Of(lod), $"{model} LOD{lod}", true);
                    AssertFinished(set.Car(model).LampsOf(lod), $"{model} lamps LOD{lod}", false);
                }
            }

            for (var lod = 0; lod < CarMeshes.Levels; lod++)
            {
                AssertFinished(set.Bus.Of(lod), $"bus LOD{lod}", true);
                AssertFinished(set.Bus.LampsOf(lod), $"bus lamps LOD{lod}", false);
            }

            foreach (var load in new[] { RoofLoad.Box, RoofLoad.Rack })
            {
                Assert.AreEqual(2, set.Load(load).Levels, load + ": LOD0 and LOD1 only");
                Assert.IsNull(set.Load(load).LampsOf(0), load + ": no lamps");
                AssertFinished(set.Load(load).Of(0), load + " LOD0", false);
                AssertFinished(set.Load(load).Of(1), load + " LOD1", false);
            }

            Assert.AreEqual(Mogul.Editor.Import.ModelImport.DetailMaterialName, set.Detail.name, "the one shared detail material");
            Assert.IsTrue(set.Detail.enableInstancing);
        }

        [Test]
        public void EachModel_StaysWithinItsTriangleBudget_PerLevel_WithItsHeaviestRoofLoad()
        {
            var set = Set();
            var load0 = Mathf.Max(Triangles(set.RoofBox.Of(0)), Triangles(set.SkiRack.Of(0)));
            var load1 = Mathf.Max(Triangles(set.RoofBox.Of(1)), Triangles(set.SkiRack.Of(1)));
            foreach (var model in Models)
            {
                var m = set.Car(model);
                Assert.LessOrEqual(Triangles(m.Of(0)) + Triangles(m.LampsOf(0)) + load0, 2500, model + " LOD0 with a roof load");
                Assert.LessOrEqual(Triangles(m.Of(1)) + Triangles(m.LampsOf(1)) + load1, 750, model + " LOD1 with a roof load");
                Assert.LessOrEqual(Triangles(m.Of(2)) + Triangles(m.LampsOf(2)), 120, model + " LOD2");
            }

            Assert.LessOrEqual(Triangles(set.Bus.Of(0)) + Triangles(set.Bus.LampsOf(0)), 4000, "bus LOD0");
            Assert.LessOrEqual(Triangles(set.Bus.Of(1)) + Triangles(set.Bus.LampsOf(1)), 1200, "bus LOD1");
            Assert.LessOrEqual(Triangles(set.Bus.Of(2)) + Triangles(set.Bus.LampsOf(2)), 150, "bus LOD2");
        }

        [TestCaseSource(nameof(Models))]
        public void EachCar_KeepsItsSize_StandsOnItsFootprintCentre_AndFacesPlusZ(CarModel model)
        {
            var mesh = Set().Car(model).Of(0);
            var size = CarMeshes.SizeOf(model);
            var b = mesh.bounds;
            Assert.AreEqual(size.z, b.size.z, 0.03f, model + " length");
            Assert.AreEqual(size.y, b.max.y, 0.03f, model + " roof height");
            Assert.AreEqual(0f, b.min.y, 0.005f, model + " stands on the ground");
            Assert.AreEqual(0f, b.center.z, 0.03f, model + " centred along its length");
            Assert.AreEqual(0f, b.center.x, 0.03f, model + " centred across");
            Assert.LessOrEqual(b.size.x, size.x + 0.25f, model + " body width plus mirrors");
            Assert.Less(b.size.x, 2.5f, model + " fits a 2.5 m bay");
            // The nose is lower than the tail on every type: the front (+Z) end is the bonnet.
            var v = mesh.vertices;
            var nose = v.Where(p => p.z > b.max.z - 0.3f).Max(p => p.y);
            var tail = v.Where(p => p.z < b.min.z + 0.3f).Max(p => p.y);
            Assert.Less(nose, tail, model + " faces +Z (bonnet at the front)");
        }

        [Test]
        public void TheBus_Is12By2Point5By3Point2_OnTheGround_WithItsDestinationBoardAtTheFront()
        {
            var set = Set();
            var b = set.Bus.Of(0).bounds;
            Assert.AreEqual(12f, b.size.z, 0.03f, "length");
            Assert.AreEqual(3.2f, b.max.y, 0.03f, "roof with the AC hood");
            Assert.AreEqual(0f, b.min.y, 0.005f, "on the road, no box offset");
            Assert.AreEqual(0f, b.center.z, 0.03f);
            var board = set.Bus.LampsOf(0).vertices.Where(p => p.y > 2.5f).ToArray();
            Assert.IsNotEmpty(board, "the destination board is in the lamp mesh");
            Assert.That(board.Select(p => p.z), Is.All.GreaterThan(5f), "over the windscreen at the front (+Z)");
        }
    }
}
