using System.IO;
using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The 8 apartment FBX exports (apartment task 4.5; game-art-detail-apartments 3.4): metres at scale 1, pivot at the
    /// floor, front +Z, LFS; the detail channels (UV0 swatch, UV1 Detail metres, UV2 window seed, colour AO) survive.
    /// </summary>
    public sealed class ApartmentModelImportTests
    {
        public const string Folder = "Assets/Mogul/Content/Models/Buildings/Apartments/";

        public static string ModelPath(ApartmentDesign d) => $"{Folder}Apartment_{d.Size}_{d.Variant}.fbx";

        private static System.Collections.Generic.IEnumerable<string> Ids => ApartmentCatalogue.All.Select(d => d.Id);

        [TestCaseSource(nameof(Ids))]
        public void Model_ImportsAtScaleOne_WithBodyAndCapLods(string id)
        {
            var design = ApartmentCatalogue.Get(id);
            var path = ModelPath(design);
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            Assert.IsNotNull(importer, path);
            Assert.AreEqual(1f, importer.globalScale);
            Assert.IsTrue(importer.useFileScale);

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.AreEqual(Quaternion.identity, model.transform.localRotation);
            Assert.AreEqual(Vector3.one, model.transform.localScale);
            var name = $"Apartment_{design.Size}_{design.Variant}";
            foreach (var child in new[] { "_LOD0", "_LOD1", "_SnowCap_LOD0", "_SnowCap_LOD1" })
            {
                var t = model.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == name + child);
                Assert.IsNotNull(t, name + child);
                Assert.Less(Vector3.Distance(Vector3.zero, t.position), 1e-3f, "children sit on the pivot");
            }

            var body = model.GetComponentsInChildren<MeshFilter>().First(f => f.name == name + "_LOD0").sharedMesh;
            Assert.AreEqual(0f, body.bounds.min.y, 0.01f, "pivot at the bottom of the lowest level");
            Assert.AreEqual(0f, body.bounds.center.x, 1.5f, "pivot near the footprint centre (X)");
            var renderer = model.GetComponentsInChildren<MeshRenderer>().First(r => r.name == name + "_LOD0");
            var materials = renderer.sharedMaterials.Select(m => m.name).ToArray();
            CollectionAssert.AreEquivalent(new[] { "MogulPaletteDetail", $"BuildingRoofDetail_{BuildingSnowLevel.Moderate}" }, materials);
        }

        /// <summary>The palette cell of the "glass" swatch (index 20).</summary>
        private static readonly Vector2 Glass = new Vector2(4.5f / 8f, 2.5f / 8f);

        [TestCaseSource(nameof(Ids))]
        public void Model_KeepsTheDetailChannels(string id)
        {
            var design = ApartmentCatalogue.Get(id);
            var name = $"Apartment_{design.Size}_{design.Variant}";
            foreach (var filter in AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(design)).GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                var uv0 = new System.Collections.Generic.List<Vector2>();
                var detail = new System.Collections.Generic.List<Vector2>();
                var night = new System.Collections.Generic.List<Vector2>();
                mesh.GetUVs(0, uv0);
                mesh.GetUVs(1, detail);
                mesh.GetUVs(2, night);
                var colours = mesh.colors;
                Assert.AreEqual(mesh.vertexCount, detail.Count, $"{filter.name}: UV1 Detail");
                Assert.AreEqual(mesh.vertexCount, night.Count, $"{filter.name}: UV2 night seed");
                Assert.AreEqual(mesh.vertexCount, colours.Length, $"{filter.name}: AO colour");
                Assert.That(detail.Max(d => Mathf.Abs(d.x) + Mathf.Abs(d.y)), Is.GreaterThan(1f), $"{filter.name}: Detail in metres");
                Assert.That(colours.Min(c => c.r), Is.GreaterThanOrEqualTo(0.2f), $"{filter.name}: AO within the remap");
                Assert.That(colours.Max(c => c.g), Is.LessThanOrEqualTo(16f / 255f), $"{filter.name}: kind index in G");
                var glass = 0;
                for (var i = 0; i < uv0.Count; i++)
                {
                    if ((uv0[i] - Glass).sqrMagnitude < 1e-5f)
                    {
                        Assert.That(night[i].x, Is.GreaterThan(0f).And.LessThanOrEqualTo(1f), $"{filter.name}: glazing seed");
                        glass++;
                    }
                    else
                    {
                        // Off the glazing only the lantern glass (kind 2) and its light pool (kind 3) carry a seed
                        // (game-art-detail-night-look 4.1).
                        var kind = Mogul.Simulation.Lighting.NightLightRules.Decode(night[i].x, night[i].y, out _);
                        Assert.That(kind != Mogul.Simulation.Lighting.NightPartKind.Window && kind != Mogul.Simulation.Lighting.NightPartKind.Neon,
                            $"{filter.name}: no window seed off the glazing ({kind})");
                    }
                }

                if (filter.name == name + "_LOD0")
                {
                    Assert.Greater(glass, 0, "LOD0 has glazing");
                }
            }
        }

        [Test]
        public void Large_FrontFacesPlusZ_ChimneyAtTheBack()
        {
            var design = ApartmentCatalogue.Get(ApartmentSize.Large, ApartmentVariant.Regular);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(design));
            var mesh = model.GetComponentsInChildren<MeshFilter>().First(f => f.name == "Apartment_Large_Regular_LOD0").sharedMesh;
            var path = ModelPath(design);
            var readable = mesh.isReadable ? mesh : null;
            if (readable == null)
            {
                // Models import non-readable; read the vertices through a temporary readable copy.
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.isReadable = true;
                importer.SaveAndReimport();
                try
                {
                    model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    readable = model.GetComponentsInChildren<MeshFilter>().First(f => f.name == "Apartment_Large_Regular_LOD0").sharedMesh;
                    AssertChimneyAtBack(readable);
                }
                finally
                {
                    importer.isReadable = false;
                    importer.SaveAndReimport();
                }

                return;
            }

            AssertChimneyAtBack(readable);
        }

        private static void AssertChimneyAtBack(Mesh mesh)
        {
            var top = mesh.vertices.OrderByDescending(v => v.y).First();
            Assert.Less(top.z, 0f, "the chimney (highest point) is on the back half, so the front faces +Z");
            // The cross-gable over the entrance reaches out to the front: some roof vertices beyond +D/2.
            Assert.Greater(mesh.vertices.Max(v => v.z), 5.5f + 0.5f);
        }

        [Test]
        public void FbxAndBlendFiles_AreStoredInLfs()
        {
            var attributes = File.ReadAllText(Path.Combine(ProjectPaths.Repository, ".gitattributes"));
            StringAssert.Contains("*.fbx   filter=lfs", attributes);
            StringAssert.Contains("*.blend filter=lfs", attributes);
            Assert.IsTrue(File.Exists(Path.Combine(ProjectPaths.Repository, "art", "blender", "buildings", "apartments", "apartments.blend")));
        }
    }
}
