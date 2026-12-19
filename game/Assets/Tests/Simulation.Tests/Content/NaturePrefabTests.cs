using System.Collections.Generic;
using Mogul.Editor.Import;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The tree prefabs (design §13): one LODGroup per tree with LOD0, LOD1 and a crossed-quad impostor, within
    /// the triangle budgets, the palette on the models and the impostor atlas on LOD2.
    /// </summary>
    public sealed class NaturePrefabTests
    {
        private static readonly string[] Trees =
        {
            "Spruce_A", "Spruce_B", "Spruce_C", "Pine_A", "Pine_B", "Pine_C", "Larch_A", "Larch_B",
        };

        private static readonly Dictionary<string, (int Lod0, int Lod1)> Budgets = new Dictionary<string, (int, int)>
        {
            ["Spruce"] = (2500, 750),
            ["Pine"] = (2500, 750),
            ["Larch"] = (2000, 600),
        };

        [Test]
        public void ImpostorAtlas_HasEightSlots()
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelImport.ImpostorTexturePath);
            Assert.IsNotNull(texture);
            Assert.AreEqual(8 * 256, texture.width);
            Assert.AreEqual(512, texture.height);
            Assert.IsTrue(((TextureImporter)AssetImporter.GetAtPath(ModelImport.ImpostorTexturePath)).alphaIsTransparency);
        }

        [TestCaseSource(nameof(Trees))]
        public void TreePrefab_HasThreeLods_WithinBudget(string tree)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelImport.NaturePrefabFolder + tree + ".prefab");
            Assert.IsNotNull(prefab, tree);
            Assert.IsTrue(prefab.TryGetComponent<LODGroup>(out var group), "has a LODGroup");

            var lods = group.GetLODs();
            Assert.AreEqual(3, lods.Length, "LOD0, LOD1 and the impostor");
            for (var i = 0; i < lods.Length; i++)
            {
                Assert.AreEqual(ModelImport.NatureLodHeights[i], lods[i].screenRelativeTransitionHeight, 1e-4f, $"LOD{i} hand-over");
                Assert.AreEqual(1, lods[i].renderers.Length, $"LOD{i} has one renderer");
            }

            var budget = Budgets[tree.Split('_')[0]];
            Assert.LessOrEqual(Triangles(lods[0]), budget.Lod0, "LOD0 triangles");
            Assert.LessOrEqual(Triangles(lods[1]), budget.Lod1, "LOD1 triangles");
            Assert.Less(Triangles(lods[1]), Triangles(lods[0]), "LOD1 is simpler than LOD0");
            Assert.AreEqual(4, Triangles(lods[2]), "the impostor is two crossed quads");

            var nature = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.NatureMaterialPath);
            var impostor = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.ImpostorMaterialPath);
            for (var l = 0; l < 2; l++)
            {
                var renderer = lods[l].renderers[0];
                foreach (var material in renderer.sharedMaterials)
                {
                    Assert.AreSame(nature, material, $"LOD{l} uses only the shared nature material (game-art-detail-nature D2)");
                }

                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual(1, mesh.subMeshCount, $"LOD{l} is one submesh: one instanced draw");
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1), $"LOD{l} has the Detail UV");
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), $"LOD{l} has the AO colour");
            }

            Assert.AreSame(impostor, lods[2].renderers[0].sharedMaterial, "LOD2 uses the impostor atlas");

            // Real size, standing on its pivot (Y up).
            var bounds = lods[0].renderers[0].bounds;
            Assert.That(bounds.size.y, Is.InRange(5f, 25f), "tree height in metres");
            Assert.AreEqual(prefab.transform.position.y, bounds.min.y, 0.3f, "the trunk starts at the pivot");
        }

        private static readonly string[] Rocks =
        {
            "Boulder_A", "Boulder_B", "Boulder_C", "Boulder_D", "Outcrop_A", "Outcrop_B",
        };

        [TestCaseSource(nameof(Rocks))]
        public void RockPrefab_HasTwoLods_WithinBudget(string rock)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelImport.NaturePrefabFolder + rock + ".prefab");
            Assert.IsNotNull(prefab, rock);
            Assert.IsTrue(prefab.TryGetComponent<LODGroup>(out var group), "has a LODGroup");

            var lods = group.GetLODs();
            Assert.AreEqual(2, lods.Length, "LOD0 and LOD1, no impostor");
            for (var i = 0; i < lods.Length; i++)
            {
                Assert.AreEqual(ModelImport.RockLodHeights[i], lods[i].screenRelativeTransitionHeight, 1e-4f, $"LOD{i} hand-over");
                Assert.AreEqual(1, lods[i].renderers.Length, $"LOD{i} has one renderer");
            }

            var boulder = rock.StartsWith("Boulder");
            Assert.LessOrEqual(Triangles(lods[0]), boulder ? 800 : 2500, "LOD0 triangles (game-art-detail-nature D4)");
            Assert.LessOrEqual(Triangles(lods[1]), boulder ? 240 : 750, "LOD1 triangles");
            Assert.Less(Triangles(lods[1]), Triangles(lods[0]), "LOD1 is simpler than LOD0");

            // One rock detail material (no standing snow) on one submesh per LOD (game-art-detail-nature task 2.3).
            var rockMaterial = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.RockDetailMaterialPath);
            for (var i = 0; i < lods.Length; i++)
            {
                Assert.AreEqual(1, lods[i].renderers[0].GetComponent<MeshFilter>().sharedMesh.subMeshCount, $"LOD{i} one submesh");
                Assert.AreSame(rockMaterial, lods[i].renderers[0].sharedMaterial, $"LOD{i} uses MogulRockDetail");
            }

            // Real size, sunk into the ground so it sits on slopes (outcrops up to 38°) without a gap.
            var bounds = lods[0].renderers[0].bounds;
            Assert.That(bounds.size.y, boulder ? Is.InRange(0.8f, 3f) : Is.InRange(3f, 9f), "height in metres");
            Assert.That(bounds.min.y - prefab.transform.position.y, boulder ? Is.InRange(-1f, -0.1f) : Is.InRange(-3f, -0.3f),
                "sunk below the pivot");
        }

        /// <summary>
        /// Per face, through the shared object formula with no standing snow (game-snow-cover-steep-ground task 2.1):
        /// bare at 0 cm, upward faces fully covered at 5 cm, steep sides never covered.
        /// </summary>
        [TestCaseSource(nameof(Rocks))]
        public void RockFaces_CollectSnowLikeRoofs(string rock)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelImport.NaturePrefabFolder + rock + ".prefab");
            var lods = prefab.GetComponent<LODGroup>().GetLODs();
            var renderer = lods[0].renderers[0];
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            int upward = 0, steep = 0;
            for (var t = 0; t < triangles.Length; t += 3)
            {
                var a = vertices[triangles[t]];
                var n = renderer.transform.TransformDirection(Vector3.Cross(vertices[triangles[t + 1]] - a, vertices[triangles[t + 2]] - a).normalized);
                for (var noise = 0.05f; noise < 1f; noise += 0.1f)
                {
                    Assert.That(Mogul.Simulation.Snow.SnowCoverage.Object(n.y, 0f, noise, 0f), Is.Zero, "no standing snow");
                    var at5 = Mogul.Simulation.Snow.SnowCoverage.Object(n.y, 0f, noise, 5f);
                    if (n.y >= 0.75f)
                    {
                        Assert.That(at5, Is.EqualTo(1f).Within(1e-4f), "an upward face is fully covered at 5 cm");
                    }
                    else if (n.y <= 0.55f)
                    {
                        Assert.That(at5, Is.Zero, "a steep side is not covered");
                    }
                }

                upward += n.y >= 0.75f ? 1 : 0;
                steep += n.y <= 0.55f ? 1 : 0;
            }

            Assert.That(upward, Is.GreaterThan(0), "the rock has upward faces");
            Assert.That(steep, Is.GreaterThan(0), "the rock has steep sides");
        }

        private static readonly string[] SmallCover = { "Shrub_Pine", "Shrub_Juniper", "Shrub_Rose", "Log_A", "Log_B" };

        /// <summary>Small cover (game-art-detail-nature 5.1, 5.2, 6.1): two LODs on the nature material, culled at 0.01.</summary>
        [TestCaseSource(nameof(SmallCover))]
        public void SmallCoverPrefab_HasTwoLods_WithinBudget(string item)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelImport.NaturePrefabFolder + item + ".prefab");
            Assert.IsNotNull(prefab, item);
            var lods = prefab.GetComponent<LODGroup>().GetLODs();
            Assert.AreEqual(2, lods.Length, "LOD0 and LOD1, no impostor");
            for (var i = 0; i < lods.Length; i++)
            {
                Assert.AreEqual(ModelImport.SmallCoverLodHeights[i], lods[i].screenRelativeTransitionHeight, 1e-4f, $"LOD{i} hand-over");
            }

            Assert.AreEqual(0.01f, lods[1].screenRelativeTransitionHeight, 1e-4f, "culled at a screen height of 0.01");
            var shrub = item.StartsWith("Shrub");
            Assert.LessOrEqual(Triangles(lods[0]), shrub ? 300 : 400, "LOD0 triangles");
            Assert.LessOrEqual(Triangles(lods[1]), shrub ? 90 : 120, "LOD1 triangles");
            var nature = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.NatureMaterialPath);
            foreach (var lod in lods)
            {
                var mesh = lod.renderers[0].GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual(1, mesh.subMeshCount, "one submesh");
                Assert.AreSame(nature, lod.renderers[0].sharedMaterial, "the shared nature material");
                var colours = mesh.colors;
                Assert.That(colours.Length, Is.EqualTo(mesh.vertexCount), "AO colour");
                foreach (var c in colours)
                {
                    Assert.AreEqual(shrub ? 1f : 0f, c.b, 0.01f, shrub ? "shrub vertices sink with new snow (B = 1)" : "logs never sink");
                }
            }

            var bounds = lods[0].renderers[0].bounds;
            Assert.That(bounds.size.y, Is.InRange(0.2f, 2f), "low cover");
        }


        private static int Triangles(LOD lod)
        {
            var mesh = lod.renderers[0].GetComponent<MeshFilter>().sharedMesh;
            long indices = 0;
            for (var i = 0; i < mesh.subMeshCount; i++)
            {
                indices += mesh.GetIndexCount(i);
            }

            return (int)(indices / 3);
        }
    }
}
