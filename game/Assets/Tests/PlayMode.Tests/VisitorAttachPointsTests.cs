using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Visitors;
using Mogul.Simulation.Visitors.Appearance;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// <see cref="VisitorAttachPoints"/> and turn blending (assets-visitor-characters task 5.3). Riders are CPU-skinned
    /// with <see cref="VisitorBones.ReadSkinMatrices"/> (the shader's reference, VisitorShaderTests) at LOD0 with their
    /// gear, placed in the lift part's space exactly as the shader would, and checked for intersecting triangles
    /// against the lift mesh (LOD0) and their neighbours at sampled frames, like the Blender fit (visitors_fit.txt).
    /// </summary>
    public sealed class VisitorAttachPointsTests
    {
        private const string Folder = "Assets/Mogul/Content/Models/Characters/Visitors/";
        private const string QuadChairPath = "Assets/Mogul/Content/Models/Lifts/Chair/ChairLift_Quad_Chair_BarDown.fbx";
        private const string TBarPath = "Assets/Mogul/Content/Models/Lifts/Tow/TowLift_TBar_CarrierRidden.fbx";
        private static readonly int[] Frames = { 0, 15, 30, 45 };

        /// <summary>
        /// Known contact (visitors_fit.txt): the boarder's front thigh grazes the end of the T-bar's seat pad, which the
        /// ride pose holds between the legs. With the game-art-detail-visitors figures (baggy trousers 2.8 cm looser)
        /// the riding point moved from 0.62 to 0.675 m off the stem: 0-31 intersecting triangle pairs with the LOD0
        /// carrier at height scales 0.94-1.06 (Blender fit at 0.97: 0). Accepted up to this many; moving the boarder
        /// further off the stem would lose the bar between the legs.
        /// </summary>
        private const int TBarBoarderContactTolerance = 40;

        private static VisitorCharacterSet Set => AssetDatabase.LoadAssetAtPath<VisitorCharacterSet>(Folder + "VisitorCharacterSet.asset");

        [TestCase(0.94f, 1.06f)]
        [TestCase(1.06f, 0.94f)]
        public void QuadChairRiders_DoNotOverlapTheChairOrEachOther(float evenScale, float oddScale)
        {
            var chair = LiftMesh(QuadChairPath);
            var ids = new[] { "visitor.female.ski.01", "visitor.male.snowboard.02", "visitor.female.snowboard.03", "visitor.male.ski.06" };
            var report = new List<string>();
            var failed = false;
            foreach (var frame in Frames)
            {
                var riders = new Tris[ids.Length];
                for (var p = 0; p < ids.Length; p++)
                {
                    var scale = p % 2 == 0 ? evenScale : oddScale;
                    var sport = ids[p].Contains(".snowboard.") ? VisitorSport.Snowboard : VisitorSport.Ski;
                    riders[p] = Rider(ids[p], "Ride_Chair", frame, VisitorAttachPoints.Chair(4, p), VisitorAttachPoints.ChairRideScale(sport, scale));
                }

                for (var p = 0; p < ids.Length; p++)
                {
                    var where = new List<Vector3>();
                    var hitChair = Intersections(riders[p], chair, where);
                    var hitNext = p + 1 < ids.Length ? Intersections(riders[p], riders[p + 1], where) : 0;
                    report.Add($"frame {frame} place {p} {ids[p]}: chair {hitChair}, next {hitNext}{Where(where)}");
                    failed |= hitChair > 0 || hitNext > 0;
                }
            }

            TestContext.Out.WriteLine(string.Join("\n", report));
            Assert.IsFalse(failed, "riders overlap the chair or each other:\n" + string.Join("\n", report));
        }

        [TestCase(0.94f, 1.06f)]
        [TestCase(1.06f, 0.94f)]
        public void TBarRiders_DoNotOverlapTheBarOrEachOther(float skierScale, float boarderScale)
        {
            var bar = LiftMesh(TBarPath);
            var report = new List<string>();
            var failed = false;
            foreach (var frame in Frames)
            {
                var skier = Rider("visitor.male.ski.04", "Ride_TBar", frame, VisitorAttachPoints.TBar(VisitorSport.Ski, false, skierScale), skierScale);
                var boarder = Rider("visitor.female.snowboard.01", "Ride_TBar", frame, VisitorAttachPoints.TBar(VisitorSport.Snowboard, true, boarderScale), boarderScale);
                var w1 = new List<Vector3>();
                var w2 = new List<Vector3>();
                var w3 = new List<Vector3>();
                var skierBar = Intersections(skier, bar, w1);
                var boarderBar = Intersections(boarder, bar, w2);
                var between = Intersections(skier, boarder, w3);
                report.Add($"frame {frame}: skier-bar {skierBar}{Where(w1)}; boarder-bar {boarderBar}{Where(w2)}; skier-boarder {between}{Where(w3)}");
                failed |= skierBar > 0 || boarderBar > TBarBoarderContactTolerance || between > 0;
            }

            TestContext.Out.WriteLine(string.Join("\n", report));
            Assert.IsFalse(failed, "riders overlap the carrier (beyond the known boarder thigh contact) or each other:\n" + string.Join("\n", report));
        }

        private static string Where(List<Vector3> points)
            => points.Count == 0 ? string.Empty : " at " + string.Join(" ", points.Select(p => $"({p.x:F2},{p.y:F2},{p.z:F2})").Distinct().Take(8));

        [Test]
        public void TBarPlaces_PutTheRidingPointOnTheBar()
        {
            foreach (var sport in new[] { VisitorSport.Ski, VisitorSport.Snowboard })
            {
                foreach (var right in new[] { false, true })
                {
                    const float scale = 1.06f;
                    var a = VisitorAttachPoints.TBar(sport, right, scale);
                    var point = sport == VisitorSport.Ski ? VisitorAttachPoints.TBarPointSki : VisitorAttachPoints.TBarPointBoard;
                    var onBar = VisitorAttachPoints.CharacterToPart(a, scale).MultiplyPoint3x4(point);
                    Assert.Less(Vector3.Distance(onBar, new Vector3(0f, -VisitorAttachPoints.TBarBarBelowOrigin, 0f)), 1e-4f, $"{sport} right {right}");
                    Assert.AreEqual(right, a.Mirror);
                    Assert.AreEqual(right, a.Position.x > 0f, $"{sport} right {right}: side of the stem");
                }
            }
        }

        [Test]
        public void TurnHalfRight_IsBetweenStraightAndFullRight()
        {
            var set = Set;
            var bones = set.Bones;
            var character = set.IndexOf("visitor.male.ski.04");
            var sex = set.Characters[character].Sex;
            var straight = bones.IndexOf("Run_Straight_Ski", sex);
            var right = bones.IndexOf("Run_Right_Ski", sex);
            var left = bones.IndexOf("Run_Left_Ski", sex);

            var camera = new GameObject("Visitor turn camera").AddComponent<Camera>();
            camera.enabled = false;
            var renderer = new VisitorRenderer(
                set,
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Mogul/Content/Materials/Visitor.mat"),
                AssetDatabase.LoadAssetAtPath<ComputeShader>("Assets/Mogul/Presentation/Shaders/VisitorCull.compute"));
            try
            {
                var source = new Source();
                renderer.Source = source;
                source.Items = new[]
                {
                    new VisitorRenderInstance { Id = 1, Position = Vector3.forward * 3f, HeightScale = 1f, Character = character, Clip = straight, Turn = 0.5f },
                    new VisitorRenderInstance { Id = 2, Position = Vector3.forward * 3f, HeightScale = 1f, Character = character, Clip = straight, Turn = -1f },
                    new VisitorRenderInstance { Id = 3, Position = Vector3.forward * 3f, HeightScale = 1f, Character = character, Clip = straight, Turn = 0f },
                };
                renderer.Draw(camera, 1f);

                var half = renderer.InstanceAt(0);
                Assert.AreEqual((uint)straight, half.ClipA, "turn 0.5 blends from the straight run");
                Assert.AreEqual((uint)right, half.ClipB, "turn 0.5 blends towards the right run");
                Assert.AreEqual(0.5f, half.Blend, 1e-5f);
                Assert.AreEqual((uint)left, renderer.InstanceAt(1).ClipB, "turn −1 is the full left run");
                Assert.AreEqual(1f, renderer.InstanceAt(1).Blend, 1e-5f);
                Assert.AreEqual((uint)straight, renderer.InstanceAt(2).ClipB, "no turn: straight");
                Assert.AreEqual(1f, renderer.InstanceAt(2).Blend, 1e-5f);

                // The blended pose, as the shader blends it, lies between the two clips.
                const int frame = 20;
                var mesh = set.Characters[character].Lods[0];
                var s = Skin(bones, mesh, bones.Clips[straight].StartRow + frame, bones.Clips[straight].StartRow + frame, 0f);
                var r = Skin(bones, mesh, bones.Clips[right].StartRow + frame, bones.Clips[right].StartRow + frame, 0f);
                var b = Skin(bones, mesh, bones.Clips[straight].StartRow + frame, bones.Clips[right].StartRow + frame, 0.5f);
                double toStraight = 0, toRight = 0, apart = 0;
                for (var i = 0; i < s.Length; i++)
                {
                    toStraight += Vector3.Distance(b[i], s[i]);
                    toRight += Vector3.Distance(b[i], r[i]);
                    apart += Vector3.Distance(s[i], r[i]);
                }

                Assert.Greater(apart / s.Length, 0.02, "the right run differs from the straight run");
                Assert.That(toStraight / apart, Is.InRange(0.3, 0.7), "half-way from straight");
                Assert.That(toRight / apart, Is.InRange(0.3, 0.7), "half-way from full right");
                Assert.Less((toStraight + toRight) / apart, 1.15, "between the two, not off to the side");
            }
            finally
            {
                renderer.Dispose();
                Object.DestroyImmediate(camera.gameObject);
            }
        }

        private sealed class Source : IVisitorRenderSource
        {
            public VisitorRenderInstance[] Items = Array.Empty<VisitorRenderInstance>();

            public int Count => Items.Length;

            public ReadOnlySpan<VisitorRenderInstance> Instances => Items;
        }

        /// <summary>Triangles in one space, with per-triangle bounds for the broad phase.</summary>
        private sealed class Tris
        {
            public readonly List<Vector3> A = new();
            public readonly List<Vector3> B = new();
            public readonly List<Vector3> C = new();
            public readonly List<Bounds> Box = new();
            public Bounds All;

            public void Add(Vector3[] v, int[] t)
            {
                for (var i = 0; i < t.Length; i += 3)
                {
                    var b = new Bounds(v[t[i]], Vector3.zero);
                    b.Encapsulate(v[t[i + 1]]);
                    b.Encapsulate(v[t[i + 2]]);
                    A.Add(v[t[i]]);
                    B.Add(v[t[i + 1]]);
                    C.Add(v[t[i + 2]]);
                    if (Box.Count == 0)
                    {
                        All = b;
                    }
                    else
                    {
                        All.Encapsulate(b);
                    }

                    Box.Add(b);
                }
            }
        }

        private static Tris LiftMesh(string path)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var filter = root.GetComponentsInChildren<MeshFilter>().First(f => f.sharedMesh.name.EndsWith("LOD0", StringComparison.Ordinal));
            var toRoot = root.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            var mesh = filter.sharedMesh;
            var tris = new Tris();
            tris.Add(mesh.vertices.Select(v => toRoot.MultiplyPoint3x4(v)).ToArray(), mesh.triangles);
            return tris;
        }

        /// <summary>Character LOD0 plus the clip's gear, skinned at <paramref name="frame"/> and placed by the attachment.</summary>
        private static Tris Rider(string id, string clip, int frame, VisitorAttachment attachment, float scale)
        {
            var set = Set;
            var bones = set.Bones;
            var character = set.Characters[set.IndexOf(id)];
            var clipName = clip + (character.Sport == VisitorSport.Snowboard ? "_Board" : "_Ski");
            var c = bones.Clips[bones.IndexOf(clipName, character.Sex)];
            var row = c.StartRow + frame % c.FrameCount;
            var toPart = VisitorAttachPoints.CharacterToPart(attachment, scale);
            var tris = new Tris();
            var meshes = new List<Mesh> { character.Lods[0] };
            meshes.AddRange(c.Gear.Select(g => set.Gear[set.GearIndexOf(g)].Lods[0]));
            foreach (var mesh in meshes)
            {
                var skinned = Skin(bones, mesh, row, row, 0f);
                tris.Add(skinned.Select(p => toPart.MultiplyPoint3x4(p)).ToArray(), mesh.triangles);
            }

            return tris;
        }

        /// <summary>CPU skinning with all weights, blending two rows per bone as the shader does (nlerp, lerp).</summary>
        private static Vector3[] Skin(VisitorBones bones, Mesh mesh, int rowA, int rowB, float blend)
        {
            var a = new Matrix4x4[bones.BoneCount];
            var m = new Matrix4x4[bones.BoneCount];
            bones.ReadSkinMatrices(rowB, m);
            if (blend > 0f && rowA != rowB)
            {
                bones.ReadSkinMatrices(rowA, a);
                for (var i = 0; i < m.Length; i++)
                {
                    var qa = a[i].rotation;
                    var qb = m[i].rotation;
                    if (Quaternion.Dot(qa, qb) < 0f)
                    {
                        qa = new Quaternion(-qa.x, -qa.y, -qa.z, -qa.w);
                    }

                    var q = new Quaternion(
                        Mathf.Lerp(qa.x, qb.x, blend), Mathf.Lerp(qa.y, qb.y, blend), Mathf.Lerp(qa.z, qb.z, blend), Mathf.Lerp(qa.w, qb.w, blend));
                    q.Normalize();
                    var t = Vector3.Lerp(a[i].GetColumn(3), m[i].GetColumn(3), blend);
                    var s = Mathf.Lerp(a[i].lossyScale.x, m[i].lossyScale.x, blend);
                    m[i] = Matrix4x4.TRS(t, q, Vector3.one * s);
                }
            }

            var vertices = mesh.vertices;
            var perVertex = mesh.GetBonesPerVertex();
            var weights = mesh.GetAllBoneWeights();
            var result = new Vector3[vertices.Length];
            var start = 0;
            for (var v = 0; v < vertices.Length; v++)
            {
                var p = Vector3.zero;
                for (var k = 0; k < perVertex[v]; k++)
                {
                    var w = weights[start + k];
                    p += w.weight * m[w.boneIndex].MultiplyPoint3x4(vertices[v]);
                }

                start += perVertex[v];
                result[v] = p;
            }

            return result;
        }

        /// <summary>Intersecting triangle pairs between two sets (edge–triangle tests both ways).</summary>
        private static int Intersections(Tris x, Tris y) => Intersections(x, y, null);

        private static int Intersections(Tris x, Tris y, List<Vector3> where)
        {
            if (!x.All.Intersects(y.All))
            {
                return 0;
            }

            var count = 0;
            for (var i = 0; i < x.Box.Count; i++)
            {
                if (!x.Box[i].Intersects(y.All))
                {
                    continue;
                }

                for (var j = 0; j < y.Box.Count; j++)
                {
                    if (x.Box[i].Intersects(y.Box[j]) && TrianglesIntersect(x.A[i], x.B[i], x.C[i], y.A[j], y.B[j], y.C[j]))
                    {
                        count++;
                        where?.Add((x.A[i] + x.B[i] + x.C[i]) / 3f);
                    }
                }
            }

            return count;
        }

        private static bool TrianglesIntersect(Vector3 a0, Vector3 a1, Vector3 a2, Vector3 b0, Vector3 b1, Vector3 b2)
            => Segment(a0, a1, b0, b1, b2) || Segment(a1, a2, b0, b1, b2) || Segment(a2, a0, b0, b1, b2)
            || Segment(b0, b1, a0, a1, a2) || Segment(b1, b2, a0, a1, a2) || Segment(b2, b0, a0, a1, a2);

        /// <summary>Möller–Trumbore segment test against a triangle.</summary>
        private static bool Segment(Vector3 p, Vector3 q, Vector3 v0, Vector3 v1, Vector3 v2)
        {
            var dir = q - p;
            var e1 = v1 - v0;
            var e2 = v2 - v0;
            var h = Vector3.Cross(dir, e2);
            var det = Vector3.Dot(e1, h);
            if (Mathf.Abs(det) < 1e-9f)
            {
                return false;
            }

            var inv = 1f / det;
            var s = p - v0;
            var u = inv * Vector3.Dot(s, h);
            if (u < 0f || u > 1f)
            {
                return false;
            }

            var qv = Vector3.Cross(s, e1);
            var v = inv * Vector3.Dot(dir, qv);
            if (v < 0f || u + v > 1f)
            {
                return false;
            }

            var t = inv * Vector3.Dot(e2, qv);
            return t >= 0f && t <= 1f;
        }
    }
}
