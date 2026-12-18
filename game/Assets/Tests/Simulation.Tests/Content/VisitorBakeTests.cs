using System.Collections.Generic;
using System.Linq;
using Mogul.Editor.Import;
using Mogul.Presentation.Visitors;
using Mogul.Presentation.Staff;
using Mogul.Simulation.Visitors.Appearance;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The baked visitor clips and character set (assets-visitor-characters task 4.2): every clip for both proportions in
    /// the bone texture, the texture under 1 MB, and every catalogue id mapped to its meshes.
    /// </summary>
    public sealed class VisitorBakeTests
    {
        private const int RigBones = 28;

        private static VisitorBones Bones => AssetDatabase.LoadAssetAtPath<VisitorBones>(VisitorBaker.BonesPath);

        private static VisitorCharacterSet Set => AssetDatabase.LoadAssetAtPath<VisitorCharacterSet>(VisitorBaker.CharacterSetPath);

        // The 20 visitors and the six staff figures (game-art-detail-staff-uniforms 2.1).
        private static IEnumerable<VisitorCharacter> Characters => VisitorCharacterCatalogue.All.Concat(StaffCharacters.All);

        private static IEnumerable<string> Ids => Characters.Select(c => c.Id);

        [Test]
        public void AllClips_AreInTheTable_ForBothProportions()
        {
            var bones = Bones;
            Assert.IsNotNull(bones, VisitorBaker.BonesPath);
            Assert.AreEqual(22, VisitorBaker.Clips.Length, "20 + the two terrace party clips (game-play-food-drink-catalogue-expansion 6.3)");
            Assert.AreEqual(44, bones.Clips.Length, "22 clips x 2 proportions");
            var nextRow = 0;
            foreach (var sex in new[] { VisitorSex.Female, VisitorSex.Male })
            {
                foreach (var (name, frames, loop, gear) in VisitorBaker.Clips)
                {
                    var index = bones.IndexOf(name, sex);
                    Assert.GreaterOrEqual(index, 0, $"{sex} {name}");
                    var clip = bones.Clips[index];
                    Assert.AreEqual(frames, clip.FrameCount, $"{sex} {name} frames");
                    Assert.AreEqual(loop, clip.Loop, $"{sex} {name} loop");
                    CollectionAssert.AreEqual(gear, clip.Gear, $"{sex} {name} gear");
                    Assert.AreEqual(nextRow, clip.StartRow, $"{sex} {name} rows are contiguous");
                    nextRow += frames;
                }
            }

            Assert.AreEqual(nextRow, bones.Texture.height, "one row per frame");
            Assert.IsEmpty(bones.Clips.Single(c => c.Name == "Rest_Sit" && c.Proportion == VisitorSex.Male).Gear, "rest clips draw no gear");
        }

        [Test]
        public void BoneTexture_IsUnderItsBudget()
        {
            var texture = Bones.Texture;
            Assert.AreEqual(TextureFormat.RGBAHalf, texture.format);
            Assert.AreEqual(RigBones, Bones.BoneCount);
            Assert.AreEqual(RigBones * VisitorBones.TexelsPerBone, texture.width);
            Assert.AreEqual(FilterMode.Point, texture.filterMode);
            // 1 MiB for the 20 snow clips; the two party clips (game-play-food-drink-catalogue-expansion 6.3) take it to 1.08 MiB.
            Assert.Less(texture.GetRawTextureData<byte>().Length, 1152 * 1024);
            Assert.Less(Bones.MaxEncodingError, 0.005f, "half-precision skin transforms within 5 mm at 2 m from the origin");
        }

        [TestCaseSource(nameof(Ids))]
        public void EveryCatalogueId_MapsToItsMeshes(string id)
        {
            var set = Set;
            Assert.AreSame(Bones, set.Bones);
            var index = set.IndexOf(id);
            Assert.GreaterOrEqual(index, 0, id);
            var entry = set.Characters[index];
            var character = Characters.Single(c => c.Id == id);
            Assert.AreEqual(character.Sex, entry.Sex);
            Assert.AreEqual(character.Sport, entry.Sport);
            Assert.AreEqual(VisitorCharacterSet.LodCount, entry.Lods.Length);
            var renderers = AssetDatabase.LoadAssetAtPath<GameObject>(ModelImport.VisitorModelPath(id)).GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (var lod = 0; lod < VisitorCharacterSet.LodCount; lod++)
            {
                var renderer = renderers.Single(r => r.name.EndsWith($"_LOD{lod}"));
                Assert.IsNotNull(entry.Lods[lod], $"{id} LOD{lod}");
                CollectionAssert.AreEqual(Bones.BoneNames, renderer.bones.Select(b => b.name).ToArray(), "bone order matches the texture");
                Assert.AreEqual(renderer.sharedMesh, entry.Lods[lod]);
            }
        }

        [Test]
        public void GearMeshes_AreInTheSet_AndBodiesAreNotWeightedToGearBones()
        {
            var set = Set;
            foreach (var name in VisitorBaker.GearNames)
            {
                var index = set.GearIndexOf(name);
                Assert.GreaterOrEqual(index, 0, name);
                Assert.That(set.Gear[index].Lods, Has.Length.EqualTo(3).And.All.Not.Null);
            }

            var gearBones = Bones.BoneNames.Select((n, i) => (n, i)).Where(b => b.n.StartsWith("Gear_")).Select(b => b.i).ToHashSet();
            Assert.AreEqual(4, gearBones.Count);
            foreach (var character in set.Characters)
            {
                var weights = character.Lods[0].boneWeights;
                Assert.IsFalse(weights.Any(w => (w.weight0 > 0 && gearBones.Contains(w.boneIndex0)) || (w.weight1 > 0 && gearBones.Contains(w.boneIndex1))
                                                || (w.weight2 > 0 && gearBones.Contains(w.boneIndex2)) || (w.weight3 > 0 && gearBones.Contains(w.boneIndex3))), character.Id);
            }
        }

        [TestCase(VisitorSex.Female)]
        [TestCase(VisitorSex.Male)]
        public void BakedPoses_StandOnTheGround_AndSitLower(VisitorSex sex)
        {
            var set = Set;
            var mesh = set.Characters.First(c => c.Sex == sex).Lods[0];
            var (standMin, standMax) = Heights(mesh, Bones.Clips[Bones.IndexOf("Rest_Stand", sex)].StartRow);
            Assert.AreEqual(0f, standMin, 0.06f, "feet on the ground");
            Assert.That(standMax - standMin, Is.InRange(1.45f, 1.95f), "standing height");
            var (_, sitMax) = Heights(mesh, Bones.Clips[Bones.IndexOf("Rest_Sit", sex)].StartRow);
            Assert.Less(sitMax, standMax - 0.2f, "sitting is lower");

            var ski = Bones.Clips[Bones.IndexOf("Run_Straight_Ski", sex)];
            var (_, runA) = Heights(mesh, ski.StartRow);
            var (_, runB) = Heights(mesh, ski.StartRow + ski.FrameCount / 2);
            Assert.AreNotEqual(runA, runB, "the clip moves");
        }

        private static (float Min, float Max) Heights(Mesh mesh, int row)
        {
            var matrices = new Matrix4x4[Bones.BoneCount];
            Bones.ReadSkinMatrices(row, matrices);
            var vertices = mesh.vertices;
            var weights = mesh.boneWeights;
            float min = float.MaxValue, max = float.MinValue;
            for (var v = 0; v < vertices.Length; v++)
            {
                var w = weights[v];
                var p = matrices[w.boneIndex0].MultiplyPoint3x4(vertices[v]) * w.weight0
                        + matrices[w.boneIndex1].MultiplyPoint3x4(vertices[v]) * w.weight1
                        + matrices[w.boneIndex2].MultiplyPoint3x4(vertices[v]) * w.weight2
                        + matrices[w.boneIndex3].MultiplyPoint3x4(vertices[v]) * w.weight3;
                min = Mathf.Min(min, p.y);
                max = Mathf.Max(max, p.y);
            }

            return (min, max);
        }
    }
}
