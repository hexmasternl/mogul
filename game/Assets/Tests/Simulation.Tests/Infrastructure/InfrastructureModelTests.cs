using System.Collections.Generic;
using Mogul.Editor.Import;
using Mogul.Presentation.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>
    /// The detailed infrastructure props (game-art-detail-infrastructure tasks 3.6, 3.7 and 4.1): every model is in the
    /// mesh set with both LODs, within its design D7 triangle budget, and its detail channels survived the import
    /// (UV0 palette, UV1 detail in metres, the AO colour, and the night channels on the lit models).
    /// </summary>
    public sealed class InfrastructureModelTests
    {
        private static InfrastructureMeshSet Set()
        {
            var set = AssetDatabase.LoadAssetAtPath<InfrastructureMeshSet>(InfrastructureMeshSetBuilder.AssetPath);
            Assert.IsNotNull(set, "the mesh set is built (Mogul ▸ Content ▸ Build Infrastructure Mesh Set)");
            return set;
        }

        private static IEnumerable<(string Name, InfrastructureMeshSet.Model Model, int Lod0, int Lod1, bool Lit)> Models(InfrastructureMeshSet set)
        {
            yield return ("edge post", set.EdgePost, 80, 24, false);
            yield return ("lamp post", set.LampPost, 500, 120, true);
            yield return ("pay machine", set.PayMachine, 400, 100, false);
            yield return ("entrance sign", set.EntranceSign, 300, 80, false);
            yield return ("timber stop", set.StopTimber, 3500, 900, true);
            yield return ("glass stop", set.StopGlass, 3500, 900, true);
        }

        private static int Triangles(Mesh mesh)
        {
            if (mesh == null)
            {
                return 0;
            }

            long n = 0;
            for (var i = 0; i < mesh.subMeshCount; i++)
            {
                n += mesh.GetIndexCount(i);
            }

            return (int)(n / 3);
        }

        [Test]
        public void EveryModel_HasBothLods_WithinItsBudget_SnowIncluded()
        {
            var set = Set();
            Assert.IsNotNull(set.Detail, "the shared palette detail material");
            foreach (var (name, model, lod0, lod1, _) in Models(set))
            {
                Assert.IsTrue(model.IsComplete, name + ": LOD0 and LOD1");
                Assert.LessOrEqual(Triangles(model.Lod0) + Triangles(model.SnowLod0), lod0, name + " LOD0 triangles");
                Assert.LessOrEqual(Triangles(model.Lod1) + Triangles(model.SnowLod1), lod1, name + " LOD1 triangles");
                Assert.Less(Triangles(model.Lod1), Triangles(model.Lod0), name + ": LOD1 is lighter");
            }

            Assert.IsNotNull(set.StopTimber.SnowLod0, "the shelters carry a Heavy roof cap");
            Assert.IsNotNull(set.StopGlass.SnowLod0);
        }

        [Test]
        public void DetailAndNightChannels_SurviveTheImport()
        {
            var set = Set();
            foreach (var (name, model, _, _, lit) in Models(set))
            {
                var mesh = model.Lod0;
                var uv0 = new List<Vector2>();
                var uv1 = new List<Vector2>();
                mesh.GetUVs(0, uv0);
                mesh.GetUVs(1, uv1);
                Assert.AreEqual(mesh.vertexCount, uv0.Count, name + ": UV0 palette");
                Assert.AreEqual(mesh.vertexCount, uv1.Count, name + ": UV1 detail");
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), name + ": the AO colour");
                var night = new List<Vector2>();
                mesh.GetUVs(2, night);
                Assert.AreEqual(mesh.vertexCount, night.Count, name + ": the NightLight channel");
                var litVertices = night.FindAll(n => n.x > 0f).Count;
                if (lit)
                {
                    Assert.Greater(litVertices, 0, name + ": a lit part (night kind 2) and its pool");
                }
                else
                {
                    Assert.AreEqual(0, litVertices, name + ": never lit");
                }
            }
        }


        [Test]
        public void LampsAndShelters_CarryPartsAndPools_ReflectorsMarkersAndSignsNeverGlow()
        {
            var set = Set();
            foreach (var mesh in new[] { set.LampPost.Lod0, set.StopTimber.Lod0, set.StopGlass.Lod0 })
            {
                var night = new List<Vector2>();
                mesh.GetUVs(2, night);
                var kinds = new HashSet<int>();
                foreach (var n in night)
                {
                    if (n.x > 0f)
                    {
                        kinds.Add(Mathf.FloorToInt(n.y + 0.31f));
                    }
                }

                CollectionAssert.AreEquivalent(new[] { 2, 3 }, kinds, mesh.name + ": a lit part (kind 2) and its pool (kind 3), no windows");
            }

            // The marker plates, poles and direction signs draw with the marker shader, which has no night term: they are
            // lit like the scene and darken at night (7.2). The edge post has no lit face (checked above).
            var marker = System.IO.File.ReadAllText(AssetDatabase.GetAssetPath(Shader.Find("Mogul/SlopeMarker")));
            Assert.That(marker, Does.Not.Contain("MogulNight"), "markers and signs never glow");
            Assert.That(marker, Does.Not.Contain("Emission"));
        }
        [Test]
        public void TheLineSignPlate_SitsOnTopOfThePost_AtTheRoadEnd()
        {
            var set = Set();
            Assert.AreEqual(3f, set.LineSignTop.y, 0.05f, "the 3 m post");
            Assert.Greater(Mathf.Abs(set.LineSignTop.x), 5f, "at the end of the 12 m platform");
            Assert.Less(set.LineSignTop.z, -1f, "on the road side");
        }
    }
}
