using Mogul.Editor.Import;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// Snow on the detailed nature models (game-art-detail-nature task 6.4, design D6), through the shared object
    /// formula the nature and rock materials use (Mogul/SnowLitDetail, no standing snow): branch tops fill at 5 cm of new
    /// snow and are bare again at 0 cm; logs and rocks collect snow on top; shrubs sink with new snow and are gone at
    /// 30 cm.
    /// </summary>
    public sealed class NatureSnowTests
    {
        private const string ShaderPath = "Assets/Mogul/Presentation/Shaders/MogulSnowLitDetail.shader";

        private static Mesh Lod0(string name, out Transform transform)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelImport.NaturePrefabFolder + name + ".prefab");
            Assert.IsNotNull(prefab, name);
            var renderer = prefab.GetComponent<LODGroup>().GetLODs()[0].renderers[0];
            transform = renderer.transform;
            return renderer.GetComponent<MeshFilter>().sharedMesh;
        }

        /// <summary>Upward faces (normal y at least 0.75) of the model's LOD0; each must fill at 5 cm and be bare at 0 cm.</summary>
        private static int UpwardFacesFillAt5Cm(string name)
        {
            var mesh = Lod0(name, out var transform);
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            var upward = 0;
            for (var t = 0; t < triangles.Length; t += 3)
            {
                var a = vertices[triangles[t]];
                var n = transform.TransformDirection(Vector3.Cross(vertices[triangles[t + 1]] - a, vertices[triangles[t + 2]] - a).normalized);
                if (n.y < 0.75f)
                {
                    continue;
                }

                upward++;
                for (var noise = 0.05f; noise < 1f; noise += 0.3f)
                {
                    Assert.AreEqual(1f, SnowCoverage.Object(n.y, 0f, noise, 5f), 1e-4f, $"{name}: an upward face fills at 5 cm");
                    Assert.AreEqual(0f, SnowCoverage.Object(n.y, 0f, noise, 0f), 1e-4f, $"{name}: and is back to the modelled snow at reset");
                }
            }

            return upward;
        }

        [TestCase("Spruce_A")]
        [TestCase("Pine_B")]
        [TestCase("Larch_A")]
        public void TreeBranchTops_FillWithNewSnow(string tree)
        {
            Assert.That(UpwardFacesFillAt5Cm(tree), Is.GreaterThan(50), "branch cards and strips face up");
        }

        [TestCase("Log_A")]
        [TestCase("Log_B")]
        [TestCase("Boulder_A")]
        [TestCase("Outcrop_B")]
        public void LogsAndRocks_CollectSnowOnTop(string model)
        {
            Assert.That(UpwardFacesFillAt5Cm(model), Is.GreaterThan(0));
        }

        [TestCase("Shrub_Pine")]
        [TestCase("Shrub_Juniper")]
        [TestCase("Shrub_Rose")]
        public void Shrubs_PokeThroughThinSnow_AndAreGoneAt30Cm(string shrub)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.NatureMaterialPath);
            var sinkAtFull = material.GetFloat("_ShrubSinkHeight");
            var mesh = Lod0(shrub, out _);
            var height = mesh.bounds.max.y * 1.2f; // the largest generated scale
            Assert.That(sinkAtFull, Is.GreaterThanOrEqualTo(height), "at 30 cm the whole shrub has sunk");
            Assert.That(sinkAtFull * 5f / 30f, Is.LessThan(mesh.bounds.max.y * 0.75f), "at 5 cm most of it still shows");
            StringAssert.Contains("#define MOGUL_SHRUB_GONE_CM 30.0", System.IO.File.ReadAllText(ShaderPath), "gone at 30 cm in the shader");
        }
    }
}
