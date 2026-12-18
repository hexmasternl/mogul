using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Editor.Import;
using Mogul.Presentation.Staff;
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

        // The 20 visitors and the six staff figures (game-art-detail-staff-uniforms 2.1).
        private static IEnumerable<VisitorCharacter> Characters => VisitorCharacterCatalogue.All.Concat(StaffCharacters.All);

        private static IEnumerable<string> Ids => Characters.Select(c => c.Id);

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
            Assert.AreEqual(44, clips.Length, "22 clips for each proportion");
        }

        [Test]
        public void VisitorFiles_AreStoredInLfs()
        {
            var attributes = File.ReadAllText(Path.Combine(ProjectPaths.Repository, ".gitattributes"));
            StringAssert.Contains("*.fbx   filter=lfs", attributes);
            StringAssert.Contains("*.blend filter=lfs", attributes);
            Assert.IsTrue(File.Exists(Path.Combine(ProjectPaths.Repository, "art", "blender", "characters", "visitors", "visitors.blend")));
        }
    
        /// <summary>Triangle budgets with the largest gear set the character's sport shows (game-art-detail-visitors).</summary>
        private static readonly int[] Budget = { 3000, 900, 250 };

        private static readonly string[][] SkiGear = { new[] { "Skis_OnFeet", "Poles_InHands" }, new[] { "Skis_Carried" } };
        private static readonly string[][] BoardGear = { new[] { "Board_OnFeet" }, new[] { "Board_Carried" } };

        // Staff workers carry no gear: they only play the resting clips (game-art-detail-staff-uniforms design §5).
        private static readonly string[][] NoGear = { System.Array.Empty<string>() };

        [TestCaseSource(nameof(Ids))]
        public void EveryCharacter_StaysWithinTheBudgets_WithItsGear(string id)
        {
            var character = Characters.Single(c => c.Id == id);
            var renderers = AssetDatabase.LoadAssetAtPath<GameObject>(ModelImport.VisitorModelPath(id)).GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var gear = AssetDatabase.LoadAssetAtPath<GameObject>(ModelImport.VisitorGearPath).GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (var lod = 0; lod < 3; lod++)
            {
                var body = Triangles(renderers.Single(r => r.name.EndsWith($"_LOD{lod}")).sharedMesh);
                var sets = id.StartsWith("staff.worker") ? NoGear : character.Sport == VisitorSport.Snowboard ? BoardGear : SkiGear;
                var level = lod;
                var withGear = body + sets.Max(set => set.Sum(g => Triangles(gear.Single(r => r.name == $"{g}_LOD{level}").sharedMesh)));
                Assert.LessOrEqual(withGear, Budget[lod], $"{id} LOD{lod}");
            }
        }

        [Test]
        public void Gloss_IsInVertexColourBlue_GlossyGearAndHelmets_MatteFabric()
        {
            // female.ski.01 wears a helmet with goggles: shell and lens glossy (B = 1), jacket and trousers matte.
            var mesh = AssetDatabase.LoadAssetAtPath<GameObject>(ModelImport.VisitorModelPath("visitor.female.ski.01"))
                .GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name.EndsWith("_LOD0")).sharedMesh;
            var colours = mesh.colors;
            Assert.IsTrue(colours.Any(c => Mathf.RoundToInt(c.r * 255f) == 2 && c.b > 0.99f), "helmet shell glossy");
            Assert.IsTrue(colours.Any(c => Mathf.RoundToInt(c.r * 255f) == 7 && c.b > 0.99f), "goggle lens glossy");
            Assert.IsTrue(colours.Where(c => Mathf.RoundToInt(c.r * 255f) <= 1).All(c => c.b < 0.01f), "jacket and trousers matte");
            var skis = AssetDatabase.LoadAssetAtPath<GameObject>(ModelImport.VisitorGearPath).GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Single(r => r.name == "Skis_OnFeet_LOD0").sharedMesh;
            Assert.IsTrue(skis.colors.Any(c => Mathf.RoundToInt(c.r * 255f) == 4 && c.b > 0.99f), "ski tops glossy");
        }

        private static int Triangles(Mesh mesh)
        {
            var n = 0;
            for (var s = 0; s < mesh.subMeshCount; s++)
            {
                n += (int)mesh.GetIndexCount(s) / 3;
            }

            return n;
        }
}
}
