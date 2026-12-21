using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Presentation.Buildings.Hotels;
using Mogul.Simulation.Accommodation.Hotels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The hotel kit exports and <see cref="HotelKitSet"/> (hotel task 5.5): every variant × module × piece × LOD
    /// exists, readable; pivots at the front-left joint corner with the front at +Z; story heights; joint vertices
    /// of neighbouring modules match within 1 mm; only palette and roof materials; FBX and .blend in LFS.
    /// </summary>
    public sealed class HotelKitTests
    {
        private const float Mm = 1e-3f;

        private static HotelKitSet Set => AssetDatabase.LoadAssetAtPath<HotelKitSet>(HotelContent.KitSetPath);

        private static readonly HotelVariant[] Variants = { HotelVariant.Regular, HotelVariant.Luxurious };

        /// <summary>A module's two joint faces in its piece frame: front corner and back direction (X, Z).</summary>
        private static (Vector2 o, Vector2 b) Joint(HotelKitModule module, bool right)
        {
            var width = module == HotelKitModule.EntranceStraight || module == HotelKitModule.EntranceAngled ? 12f : 8f;
            var o = right ? new Vector2(width, 0f) : Vector2.zero;
            if (module != HotelKitModule.EntranceAngled)
            {
                return (o, new Vector2(0f, -1f));
            }

            var s = Mathf.Sin(HotelGeometry.AngledWingTurnDegrees * Mathf.Deg2Rad);
            var c = Mathf.Cos(HotelGeometry.AngledWingTurnDegrees * Mathf.Deg2Rad);
            return (o, new Vector2(right ? s : -s, -c));
        }

        /// <summary>(distance along the joint face, height) of every vertex on the joint plane.</summary>
        private static List<Vector2> OnJoint(Mesh mesh, (Vector2 o, Vector2 b) joint)
        {
            var n = new Vector2(-joint.b.y, joint.b.x);
            var result = new List<Vector2>();
            foreach (var v in mesh.vertices)
            {
                var p = new Vector2(v.x, v.z) - joint.o;
                if (Mathf.Abs(Vector2.Dot(p, n)) < Mm)
                {
                    result.Add(new Vector2(Vector2.Dot(p, joint.b), v.y));
                }
            }

            return result;
        }

        [Test]
        public void KitSet_HasEveryReadableMesh_AndTheMaterials()
        {
            var set = Set;
            Assert.IsNotNull(set, HotelContent.KitSetPath);
            Assert.AreEqual(2 * 5 * (7 + 5), set.Entries.Length, "7 pieces at LOD0, 5 at LOD1 (one Guest variant)");
            foreach (var variant in Variants)
            {
                foreach (HotelKitModule module in System.Enum.GetValues(typeof(HotelKitModule)))
                {
                    foreach (HotelPiece piece in System.Enum.GetValues(typeof(HotelPiece)))
                    {
                        for (var lod = 0; lod < HotelKitSet.Lods; lod++)
                        {
                            Assert.IsTrue(set.TryGet(variant, module, piece, lod, out var e), $"{variant} {module} {piece} {lod}");
                            Assert.IsTrue(e.Mesh.isReadable, "the assembler merges the pieces at run time");
                            Assert.AreEqual(e.Mesh.subMeshCount, e.RoofSubmeshes.Length);
                        }
                    }
                }
            }

            Assert.IsNotNull(set.Palette);
            Assert.AreEqual(4, set.RoofMaterials.Length);
            Assert.AreEqual("MogulPaletteDetail", set.Palette.name);
            Assert.IsTrue(set.RoofMaterials.All(m => m != null && m.name.StartsWith("BuildingRoofDetail_")));
        }

        [Test]
        public void Models_UseOnlyPaletteAndRoofMaterials_AtScaleOne()
        {
            foreach (var variant in Variants)
            {
                foreach (HotelKitModule module in System.Enum.GetValues(typeof(HotelKitModule)))
                {
                    var path = HotelContent.ModelPath(variant, module);
                    var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                    Assert.AreEqual(1f, importer.globalScale, path);
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    Assert.IsNull(model.GetComponent<LODGroup>(), "no LODGroup: the assembler merges the pieces");
                    foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
                    {
                        Assert.Less(r.transform.position.magnitude, Mm, $"{r.name} sits on the pivot");
                        foreach (var m in r.sharedMaterials)
                        {
                            Assert.IsTrue(m.name == "MogulPaletteDetail" || m.name == "BuildingRoofDetail_Moderate", $"{r.name}: {m.name}");
                        }
                    }
                }
            }
        }

        [Test]
        public void Section_PivotAtTheFrontLeftJointCorner_FrontAtPlusZ()
        {
            var mesh = Set.Get(HotelVariant.Regular, HotelKitModule.Section, HotelPiece.Guest, 0).Mesh;
            var walls = mesh.vertices.Where(v => v.z <= 0.001f).ToArray();
            Assert.AreEqual(0f, walls.Min(v => v.x), 0.01f);
            Assert.AreEqual(HotelGeometry.SectionWidth, walls.Max(v => v.x), 0.01f);
            Assert.AreEqual(-HotelGeometry.Depth - 0.07f, mesh.bounds.min.z, 0.02f, "the back wall (and its band and sills) at -16 m");
            Assert.Greater(mesh.bounds.max.z, 1f, "the balconies stand out to the front, at +Z");
        }

        [Test]
        public void StoryHeights_GroundAndGuest()
        {
            foreach (var variant in Variants)
            {
                foreach (HotelKitModule module in System.Enum.GetValues(typeof(HotelKitModule)))
                {
                    var guest = Set.Get(variant, module, HotelPiece.Guest, 0).Mesh;
                    Assert.AreEqual(3.2f, guest.bounds.max.y, Mm, $"{variant} {module} guest");
                    var ground = Set.Get(variant, module, HotelPiece.Ground, 0).Mesh;
                    var side = module == HotelKitModule.EndCapLeft;
                    var onJoint = OnJoint(ground, Joint(module, !side));
                    Assert.AreEqual(4.5f, onJoint.Max(p => p.y), Mm, $"{variant} {module} ground at its joint");
                    Assert.AreEqual(0f, ground.bounds.min.y, Mm);
                }
            }
        }

        private static readonly (HotelKitModule Left, HotelKitModule Right)[] Pairs =
        {
            (HotelKitModule.Section, HotelKitModule.Section), (HotelKitModule.EndCapLeft, HotelKitModule.Section),
            (HotelKitModule.Section, HotelKitModule.EndCapRight), (HotelKitModule.EndCapLeft, HotelKitModule.EntranceStraight),
            (HotelKitModule.EntranceStraight, HotelKitModule.Section), (HotelKitModule.EntranceStraight, HotelKitModule.EndCapRight),
            (HotelKitModule.Section, HotelKitModule.EntranceAngled), (HotelKitModule.EntranceAngled, HotelKitModule.Section),
            (HotelKitModule.EndCapLeft, HotelKitModule.EntranceAngled), (HotelKitModule.EntranceAngled, HotelKitModule.EndCapRight),
        };

        [Test]
        public void JointVertices_OfNeighbouringModules_MatchWithin1mm()
        {
            var checkedPoints = 0;
            foreach (var variant in Variants)
            {
                foreach (HotelPiece piece in System.Enum.GetValues(typeof(HotelPiece)))
                {
                    for (var lod = 0; lod < HotelKitSet.Lods; lod++)
                    {
                        foreach (var (left, right) in Pairs)
                        {
                            var a = OnJoint(Set.Get(variant, left, piece, lod).Mesh, Joint(left, true));
                            var b = OnJoint(Set.Get(variant, right, piece, lod).Mesh, Joint(right, false));
                            var label = $"{variant} {piece} LOD{lod} {left}|{right}";
                            Assert.Greater(a.Count, 0, label);
                            foreach (var p in a)
                            {
                                Assert.IsTrue(b.Any(q => (q - p).magnitude < Mm), $"{label}: {p} only on the left");
                            }

                            foreach (var q in b)
                            {
                                Assert.IsTrue(a.Any(p => (q - p).magnitude < Mm), $"{label}: {q} only on the right");
                            }

                            checkedPoints += a.Count;
                        }
                    }
                }
            }

            TestContext.WriteLine($"{checkedPoints} joint vertices compared");
        }

        /// <summary>
        /// game-art-detail-hotels 1.8, D6: every hotel mesh carries the palette UV (0), the Detail UV in metres (1),
        /// the NightLight data (2) and the baked AO colour (R the occlusion, G the detail kind); the Ground and Guest
        /// pieces have lit glazing seeds, the entrance Ground its entrance lights.
        /// </summary>
        [Test]
        public void Pieces_CarryBothUvSets_TheAoColour_AndNightSeeds()
        {
            var set = Set;
            foreach (var e in set.Entries)
            {
                var mesh = e.Mesh;
                var label = $"{e.Variant} {e.Module} {e.Piece} LOD{e.Lod}";
                var count = mesh.vertexCount;
                var detail = new List<Vector2>();
                var night = new List<Vector2>();
                mesh.GetUVs(1, detail);
                mesh.GetUVs(2, night);
                Assert.AreEqual(count, mesh.uv.Length, label + " palette UV");
                Assert.AreEqual(count, detail.Count, label + " Detail UV");
                Assert.AreEqual(count, night.Count, label + " NightLight UV");
                var colours = mesh.colors;
                Assert.AreEqual(count, colours.Length, label + " AO colour");
                Assert.IsTrue(colours.All(c => c.r >= 0.2f && c.r <= 1.001f), label + " baked AO in [0.3, 1] after the remap");
                Assert.IsTrue(colours.Any(c => c.r < 0.999f) || e.Lod > 0 || e.Piece == HotelPiece.SnowCap, label + " AO is baked");
                Assert.Greater(detail.Max(d => Mathf.Abs(d.x) + Mathf.Abs(d.y)), 0.5f, label + " Detail UV in metres");
                if (e.Piece == HotelPiece.Ground || e.Piece == HotelPiece.Guest || e.Piece == HotelPiece.GuestB || e.Piece == HotelPiece.GuestC)
                {
                    Assert.IsTrue(night.Any(n => n.x > 0f), label + " has lit glazing seeds");
                }

                if (e.Piece == HotelPiece.Ground && e.Lod == 0 && (e.Module == HotelKitModule.EntranceStraight || e.Module == HotelKitModule.EntranceAngled))
                {
                    Assert.Greater(night.Select(n => Mathf.FloorToInt(n.y)).Distinct().Count(), 2,
                        label + " windows, entrance lights and light pools carry their own night kinds");
                }
            }
        }

        [Test]
        public void FbxAndBlend_AreStoredInLfs()
        {
            var attributes = File.ReadAllText(Path.Combine(ProjectPaths.Repository, ".gitattributes"));
            StringAssert.Contains("*.fbx   filter=lfs", attributes);
            StringAssert.Contains("*.blend filter=lfs", attributes);
            Assert.IsTrue(File.Exists(Path.Combine(ProjectPaths.Repository, "art", "blender", "buildings", "hotels", "hotels.blend")));
        }
    }
}
