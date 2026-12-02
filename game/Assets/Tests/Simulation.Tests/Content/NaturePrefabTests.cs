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
            ["Spruce"] = (1500, 500),
            ["Pine"] = (1500, 500),
            ["Larch"] = (1200, 400),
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

            var palette = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.PaletteMaterialPath);
            var impostor = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.ImpostorMaterialPath);
            Assert.AreSame(palette, lods[0].renderers[0].sharedMaterial, "LOD0 uses the shared palette");
            Assert.AreSame(palette, lods[1].renderers[0].sharedMaterial, "LOD1 uses the shared palette");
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
            Assert.LessOrEqual(Triangles(lods[0]), boulder ? 400 : 1500, "LOD0 triangles");
            Assert.LessOrEqual(Triangles(lods[1]), boulder ? 120 : 400, "LOD1 triangles");
            Assert.Less(Triangles(lods[1]), Triangles(lods[0]), "LOD1 is simpler than LOD0");

            var palette = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.PaletteMaterialPath);
            Assert.AreSame(palette, lods[0].renderers[0].sharedMaterial);
            Assert.AreSame(palette, lods[1].renderers[0].sharedMaterial);

            // Real size, sunk into the ground so it sits on slopes (outcrops up to 38°) without a gap.
            var bounds = lods[0].renderers[0].bounds;
            Assert.That(bounds.size.y, boulder ? Is.InRange(0.8f, 3f) : Is.InRange(3f, 9f), "height in metres");
            Assert.That(bounds.min.y - prefab.transform.position.y, boulder ? Is.InRange(-1f, -0.1f) : Is.InRange(-3f, -0.3f),
                "sunk below the pivot");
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
