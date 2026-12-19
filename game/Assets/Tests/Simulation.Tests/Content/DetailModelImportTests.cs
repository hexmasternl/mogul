using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Mogul.Editor.Buildings;
using Mogul.Editor.Import;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The import rules for converted models (game-art-detail-foundation 3.4): every MogulDetail_&lt;kind&gt; remaps to
    /// the one detail material, MogulDetailRoof to the Moderate detail roof, models naming a detail material import
    /// without tangents, and the existing (unconverted) models import exactly as before: same materials and the same
    /// mesh channels after a reimport under the new rules.
    /// </summary>
    public sealed class DetailModelImportTests
    {
        /// <summary>
        /// One unconverted model of each family that is still unconverted: decor building (roof slot), hotel kit,
        /// cable car, detachable lift, gondola, visitor. Nature, amenities, services and vehicles are converted.
        /// </summary>
        private static readonly string[] Samples =
        {
            ModelImport.ModelsFolder + "Buildings/MountainHut.fbx",
            ModelImport.ModelsFolder + "Buildings/Hotels/Hotel_Luxurious_Section.fbx",
            ModelImport.ModelsFolder + "Lifts/CableCar/CableCar_100_Cabin.fbx",
            ModelImport.ModelsFolder + "Lifts/Detachable/Detachable_Eight_Bullwheel.fbx",
            ModelImport.ModelsFolder + "Lifts/Gondola/Gondola_Eight_Bullwheel.fbx",
            ModelImport.ModelsFolder + "Characters/Visitors/Visitor_female_ski_01.fbx",
        };

        private static IEnumerable<string> AllModels() =>
            AssetDatabase.FindAssets("t:Model", new[] { ModelImport.ModelsFolder.TrimEnd('/') })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".fbx"));

        /// <summary>Materials per renderer and, per mesh, vertex count, submeshes and every vertex channel's layout.</summary>
        public static string Signature(string path)
        {
            var text = new StringBuilder();
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(root, path);
            foreach (var r in root.GetComponentsInChildren<Renderer>(true).OrderBy(r => r.name))
            {
                text.Append(r.name).Append(": ").AppendLine(string.Join(", ", r.sharedMaterials.Select(m => m == null ? "null" : m.name)));
            }

            foreach (var mesh in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().OrderBy(m => m.name))
            {
                text.Append(mesh.name).Append(' ').Append(mesh.vertexCount).Append(" v, ").Append(mesh.subMeshCount).Append(" sub:");
                foreach (var a in mesh.GetVertexAttributes())
                {
                    text.Append(' ').Append(a.attribute).Append('/').Append(a.format).Append('x').Append(a.dimension);
                }

                text.AppendLine();
            }

            return text.ToString();
        }

        [Test]
        public void DetailRemaps_CoverEveryKind()
        {
            var names = ModelImport.DetailKindNames();
            foreach (var kind in new[] { "plain", "planks_h", "planks_v", "louvre", "plaster", "shingle", "logends", "metal", "glass", "snow", "fabric", "ice", "lit" })
            {
                Assert.Contains(kind, names, $"MogulDetail_{kind} remaps to the detail material");
            }

            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Material>(ModelImport.DetailMaterialPath));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Material>(BuildingContent.RoofDetailMaterialPath(Simulation.Snow.BuildingSnowLevel.Moderate)));
        }

        [Test]
        public void UnconvertedModels_KeepTheirMaterialsAndTangents()
        {
            var detailShaders = new[] { ModelImport.DetailShaderName, BuildingContent.RoofDetailShader };
            var checkedModels = 0;
            foreach (var path in AllModels())
            {
                if (ModelImport.UsesDetailMaterials(path))
                {
                    continue;
                }

                checkedModels++;
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(ModelImporterTangents.CalculateMikk, importer.importTangents, $"{path}: tangents as before");
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in r.sharedMaterials.Where(m => m != null))
                    {
                        CollectionAssert.DoesNotContain(detailShaders, m.shader.name, $"{path} {r.name}: an unconverted model never gets a detail material");
                    }
                }
            }

            Assert.That(checkedModels, Is.GreaterThan(100), "the existing catalogue is unconverted (110 after nature, amenities, services and vehicles converted)");
        }

        [TestCaseSource(nameof(Samples))]
        public void ExistingModel_ReimportsUnchanged(string path)
        {
            Assert.IsFalse(ModelImport.UsesDetailMaterials(path), $"{path} is not converted");
            var before = Signature(path);
            var metaBefore = File.ReadAllText(path + ".meta");
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            var after = Signature(path);
            Assert.AreEqual(before, after, $"{path}: same materials and mesh channels after a reimport under the detail rules");
            Assert.AreEqual(metaBefore, File.ReadAllText(path + ".meta"), $"{path}: import settings untouched (no detail remaps)");
            StringAssert.Contains(VertexAttribute.Tangent.ToString(), after, $"{path} keeps its tangents");
        }

        [Test]
        public void UsesDetailMaterials_ReadsTheMaterialNamesFromTheFbx()
        {
            var file = Path.Combine(Path.GetTempPath(), "mogul-detail-probe.fbx");
            File.WriteAllBytes(file, Encoding.ASCII.GetBytes("Kaydara FBX Binary  \0...Material::MogulDetail_planks_h\0..."));
            Assert.IsTrue(ModelImport.UsesDetailMaterials(file));
            File.WriteAllBytes(file, Encoding.ASCII.GetBytes("Kaydara FBX Binary  \0...Material::MogulDetailRoof\0..."));
            Assert.IsTrue(ModelImport.UsesDetailMaterials(file));
            File.WriteAllBytes(file, Encoding.ASCII.GetBytes("Kaydara FBX Binary  \0...Material::MogulPalette\0..."));
            Assert.IsFalse(ModelImport.UsesDetailMaterials(file));
            File.Delete(file);
        }
    }
}
