using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Editor.Import;
using Mogul.Simulation.Visitors.Appearance;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The visitor character exports (assets-visitor-characters task 4.1): one model per catalogue character with
    /// three skinned LODs on the shared rig, the gear and the clips, all FBX stored in LFS.
    /// </summary>
    public sealed class VisitorModelImportTests
    {
        private const int RigBones = 28;

        private static IEnumerable<string> Ids => VisitorCharacterCatalogue.All.Select(c => c.Id);

        [TestCaseSource(nameof(Ids))]
        public void EveryCatalogueCharacter_HasAModelWithThreeLods(string id)
        {
            var path = ModelImport.VisitorModelPath(id);
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            Assert.IsNotNull(importer, path);
            Assert.AreEqual(1f, importer.globalScale);
            Assert.AreEqual(ModelImporterAnimationType.Generic, importer.animationType);

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (var lod = 0; lod < 3; lod++)
            {
                var suffix = $"_LOD{lod}";
                var renderer = renderers.SingleOrDefault(r => r.name.EndsWith(suffix));
                Assert.IsNotNull(renderer, $"{path} {suffix}");
                Assert.IsNotNull(renderer.sharedMesh, $"{path} {suffix} mesh");
                Assert.AreEqual(RigBones, renderer.bones.Length, $"{path} {suffix} bones");
            }

            Assert.AreEqual(3, renderers.Length, "only the three LOD meshes");
            // Skin the LOD0 mesh on an instance (rest pose) and measure it in world space: Y up, 1 unit = 1 m.
            var instance = Object.Instantiate(model);
            var baked = new Mesh();
            try
            {
                var skinned = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name.EndsWith("_LOD0"));
                skinned.BakeMesh(baked, true);
                var ys = baked.vertices.Select(p => skinned.transform.TransformPoint(p).y).ToArray();
                Assert.That(ys.Max() - ys.Min(), Is.InRange(1.55f, 1.95f), "standing height in metres, Y up");
                Assert.AreEqual(0f, ys.Min(), 0.05f, "pivot between the feet on the ground");
            }
            finally
            {
                Object.DestroyImmediate(baked);
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void GearAndClips_AreExported()
        {
            var gear = AssetDatabase.LoadAssetAtPath<GameObject>(ModelImport.VisitorGearPath);
            Assert.IsNotNull(gear, ModelImport.VisitorGearPath);
            var names = gear.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(r => r.name).ToArray();
            foreach (var g in new[] { "Skis_OnFeet", "Skis_Carried", "Poles_InHands", "Board_OnFeet", "Board_Carried" })
            {
                CollectionAssert.Contains(names, g + "_LOD0");
            }

            var clips = AssetDatabase.LoadAllAssetsAtPath(ModelImport.VisitorClipsPath)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"))
                .ToArray();
            Assert.AreEqual(40, clips.Length, "20 clips for each proportion");
        }

        [Test]
        public void VisitorFiles_AreStoredInLfs()
        {
            var attributes = File.ReadAllText(Path.Combine(ProjectPaths.Repository, ".gitattributes"));
            StringAssert.Contains("*.fbx   filter=lfs", attributes);
            StringAssert.Contains("*.blend filter=lfs", attributes);
            Assert.IsTrue(File.Exists(Path.Combine(ProjectPaths.Repository, "art", "blender", "characters", "visitors", "visitors.blend")));
        }
    }
}
