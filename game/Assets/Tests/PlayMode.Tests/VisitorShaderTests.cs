using System.Collections.Generic;
using Mogul.Presentation.Visitors;
using Mogul.Simulation.Visitors.Appearance;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Tests
{
    /// <summary>
    /// The <c>Mogul/Visitor</c> shader (assets-visitor-characters task 5.1).
    /// <para>Skinning: VisitorSkinCheck.compute runs the shader's own include (VisitorSkinning.hlsl) on the mesh's
    /// vertices and bone weights, and every vertex must land within 1 cm of the CPU decode of the bone texture
    /// (<see cref="VisitorBones.ReadSkinMatrices"/>, which VisitorBakeTests holds to the Blender pose). The render test
    /// then checks the real vertex path: the drawn silhouette spans the CPU-skinned height.</para>
    /// <para>Colours: one instance drawn albedo-only into a small render texture with an orthographic camera; its
    /// pixels are the swatches given for its regions.</para>
    /// </summary>
    public sealed class VisitorShaderTests
    {
        private const string Folder = "Assets/Mogul/Content/Models/Characters/Visitors/";
        private const string MaterialPath = "Assets/Mogul/Content/Materials/Visitor.mat";
        private const string CheckPath = "Assets/Tests/PlayMode.Tests/VisitorSkinCheck.compute";
        private const string PalettePath = "Assets/Mogul/Content/Textures/MogulPalette.png";
        private const int Layer = 30;

        private readonly List<Object> _objects = new();
        private readonly List<GraphicsBuffer> _buffers = new();

        private static VisitorCharacterSet Set => AssetDatabase.LoadAssetAtPath<VisitorCharacterSet>(Folder + "VisitorCharacterSet.asset");

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _objects)
            {
                if (o != null)
                {
                    Object.DestroyImmediate(o);
                }
            }

            foreach (var b in _buffers)
            {
                b.Dispose();
            }

            _objects.Clear();
            _buffers.Clear();
        }

        [TestCase(0, 0, "Run_Left_Ski", 17)]
        [TestCase(0, 1, "Ride_Chair_Ski", 5)]
        [TestCase(0, 2, "Walk_Carry_Ski", 9)]
        [TestCase(-1, 0, "Run_Right_Board", 33)]
        public void Skinning_MatchesTheCpuPose_WithinOneCentimetre(int characterFromEnd, int lod, string clipName, int frame)
        {
            var set = Set;
            var bones = set.Bones;
            var character = set.Characters[characterFromEnd < 0 ? set.Characters.Length + characterFromEnd : characterFromEnd];
            var mesh = character.Lods[lod];
            var clip = bones.IndexOf(clipName, character.Sex);
            Assert.GreaterOrEqual(clip, 0, clipName);
            var other = bones.IndexOf("Rest_Stand", character.Sex);
            var influences = VisitorShaderIds.InfluencesFor(mesh, lod);

            var instance = new VisitorGpuInstance
            {
                Position = new Vector3(3f, 1f, -2f), Yaw = 0.7f, Scale = 1.04f,
                ClipA = (uint)clip, TimeA = (frame + 0.5f) / VisitorBones.FramesPerSecond,
                ClipB = (uint)other, TimeB = 0.4f, Blend = 0f,
            };

            var vertices = mesh.vertices;
            var (indices, weights) = TopWeights(mesh, influences);
            var gpu = RunCheck(bones, instance, vertices, indices, weights, influences);
            var cpu = CpuSkin(bones, bones.Clips[clip].StartRow + frame, instance, vertices, indices, weights);

            var worst = 0f;
            for (var i = 0; i < vertices.Length; i++)
            {
                worst = Mathf.Max(worst, Vector3.Distance(gpu[i], cpu[i]));
            }

            Assert.Less(worst, 0.01f, $"{character.Id} LOD{lod} {clipName} frame {frame}: worst vertex {worst * 100f:0.00} cm");
        }

        [Test]
        public void Instance_IsDrawnInTheGivenSwatches_AtTheSkinnedHeight()
        {
            var set = Set;
            var bones = set.Bones;
            var character = set.Characters[0];
            var mesh = character.Lods[0];
            var clip = bones.IndexOf("Rest_Stand", character.Sex);
            var palette = ReadPalette();
            var swatches = DistinctSwatches(palette, 7);

            ulong packed = 0;
            for (var r = 0; r < 7; r++)
            {
                packed |= (ulong)swatches[r] << (r * 8);
            }

            var instance = new VisitorGpuInstance { Scale = 1f, ClipA = (uint)clip, ClipB = (uint)clip, Blend = 1f, TimeA = 0.01f, TimeB = 0.01f };
            instance.SetColours(packed);

            const int size = 256;
            const float half = 1.2f;
            var camera = Track(new GameObject("Visitor camera")).AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = half;
            camera.aspect = 1f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 20f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.magenta;
            camera.cullingMask = 1 << Layer;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 1f, 5f), Quaternion.LookRotation(Vector3.back));
            var rt = Track(new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB));
            camera.targetTexture = rt;

            var material = Track(new Material(AssetDatabase.LoadAssetAtPath<Material>(MaterialPath)));
            material.SetFloat(VisitorShaderIds.AlbedoOnly, 1f);
            var instances = Buffer(GraphicsBuffer.Target.Structured, 1, VisitorGpuInstance.Stride);
            instances.SetData(new[] { instance });
            var visible = Buffer(GraphicsBuffer.Target.Structured, 1, 4);
            visible.SetData(new uint[] { 0 });
            var clips = ClipBuffer(bones);
            var args = Buffer(GraphicsBuffer.Target.IndirectArguments, 1, GraphicsBuffer.IndirectDrawIndexedArgs.size);
            args.SetData(new[]
            {
                new GraphicsBuffer.IndirectDrawIndexedArgs
                {
                    indexCountPerInstance = mesh.GetIndexCount(0), startIndex = mesh.GetIndexStart(0),
                    baseVertexIndex = mesh.GetBaseVertex(0), instanceCount = 1,
                },
            });
            var block = new MaterialPropertyBlock();
            block.SetTexture(VisitorShaderIds.Bones, bones.Texture);
            block.SetBuffer(VisitorShaderIds.Clips, clips);
            block.SetBuffer(VisitorShaderIds.Instances, instances);
            block.SetBuffer(VisitorShaderIds.Visible, visible);
            block.SetInteger(VisitorShaderIds.ListOffset, 0);
            block.SetInteger(VisitorShaderIds.Influences, VisitorShaderIds.InfluencesFor(mesh, 0));
            var rp = new RenderParams(material)
            {
                camera = camera, layer = Layer, matProps = block,
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 10f),
                shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false,
            };
            Graphics.RenderMeshIndirect(rp, mesh, args);
            camera.Render();
            var pixels = Read(rt);
            camera.targetTexture = null;

            // Expected colours: the seven given swatches plus the fixed swatches of region-7 vertices.
            var expected = new List<Color32>();
            for (var r = 0; r < 7; r++)
            {
                expected.Add(Swatch(palette, swatches[r]));
            }

            foreach (var c in mesh.colors32)
            {
                if (c.r == 7)
                {
                    expected.Add(Swatch(palette, c.g));
                }
            }

            var counts = new int[7];
            int drawn = 0, matched = 0, top = -1, bottom = size;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var p = pixels[y * size + x];
                    if (Near(p, Color.magenta))
                    {
                        continue;
                    }

                    drawn++;
                    top = Mathf.Max(top, y);
                    bottom = Mathf.Min(bottom, y);
                    for (var e = 0; e < expected.Count; e++)
                    {
                        if (Near(p, expected[e]))
                        {
                            matched++;
                            if (e < 7)
                            {
                                counts[e]++;
                            }

                            break;
                        }
                    }
                }
            }

            Assert.Greater(drawn, 500, "the visitor is drawn");
            Assert.GreaterOrEqual(matched, drawn * 0.95f, $"{matched} of {drawn} pixels are a given swatch");
            foreach (var region in new[] { ColourRegion.Jacket, ColourRegion.Trousers, ColourRegion.Skin })
            {
                Assert.Greater(counts[(int)region], 20, $"{region} drawn in swatch {swatches[(int)region]}");
            }

            // The vertex path: the silhouette spans the CPU-skinned height.
            var vertices = mesh.vertices;
            var (indices, weights) = TopWeights(mesh, VisitorShaderIds.InfluencesFor(mesh, 0));
            var skinned = CpuSkin(bones, bones.Clips[clip].StartRow, instance, vertices, indices, weights);
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var v in skinned)
            {
                minY = Mathf.Min(minY, v.y);
                maxY = Mathf.Max(maxY, v.y);
            }

            var pixel = 2f * half / size;
            var expectedTop = (maxY - (1f - half)) / pixel;
            var expectedBottom = (minY - (1f - half)) / pixel;
            Assert.AreEqual(expectedTop, top, 3f, "top of the silhouette");
            Assert.AreEqual(expectedBottom, bottom, 3f, "bottom of the silhouette");
        }

        private Vector3[] RunCheck(VisitorBones bones, VisitorGpuInstance instance, Vector3[] vertices, Vector4[] indices, Vector4[] weights, int influences)
        {
            var shader = AssetDatabase.LoadAssetAtPath<ComputeShader>(CheckPath);
            Assert.IsNotNull(shader, CheckPath);
            var kernel = shader.FindKernel("Skin");
            var n = vertices.Length;
            var instances = Buffer(GraphicsBuffer.Target.Structured, 1, VisitorGpuInstance.Stride);
            instances.SetData(new[] { instance });
            var positions = Buffer(GraphicsBuffer.Target.Structured, n, 12);
            positions.SetData(vertices);
            var uintIndices = new uint[n * 4];
            for (var i = 0; i < n; i++)
            {
                for (var k = 0; k < 4; k++)
                {
                    uintIndices[i * 4 + k] = (uint)indices[i][k];
                }
            }

            var indexBuffer = Buffer(GraphicsBuffer.Target.Structured, n, 16);
            indexBuffer.SetData(uintIndices);
            var weightBuffer = Buffer(GraphicsBuffer.Target.Structured, n, 16);
            weightBuffer.SetData(weights);
            var output = Buffer(GraphicsBuffer.Target.Structured, n, 12);

            shader.SetTexture(kernel, VisitorShaderIds.Bones, bones.Texture);
            shader.SetBuffer(kernel, VisitorShaderIds.Clips, ClipBuffer(bones));
            shader.SetBuffer(kernel, VisitorShaderIds.Instances, instances);
            shader.SetBuffer(kernel, "_Positions", positions);
            shader.SetBuffer(kernel, "_Indices", indexBuffer);
            shader.SetBuffer(kernel, "_Weights", weightBuffer);
            shader.SetBuffer(kernel, "_Skinned", output);
            shader.SetInt("_Count", n);
            shader.SetInt(VisitorShaderIds.Influences, influences);
            shader.Dispatch(kernel, (n + 63) / 64, 1, 1);
            var result = new Vector3[n];
            output.GetData(result);
            return result;
        }

        /// <summary>The mesh's largest <paramref name="influences"/> weights per vertex, renormalised, as the shader uses them.</summary>
        private static (Vector4[] Indices, Vector4[] Weights) TopWeights(Mesh mesh, int influences)
        {
            var perVertex = mesh.GetBonesPerVertex();
            var all = mesh.GetAllBoneWeights();
            var indices = new Vector4[perVertex.Length];
            var weights = new Vector4[perVertex.Length];
            var start = 0;
            for (var v = 0; v < perVertex.Length; v++)
            {
                var count = perVertex[v];
                var used = Mathf.Min(count, influences);
                var total = 0f;
                for (var k = 0; k < used; k++)
                {
                    total += all[start + k].weight;
                }

                for (var k = 0; k < used; k++)
                {
                    indices[v][k] = all[start + k].boneIndex;
                    weights[v][k] = all[start + k].weight / total;
                }

                start += count;
            }

            return (indices, weights);
        }

        private static Vector3[] CpuSkin(VisitorBones bones, int row, VisitorGpuInstance instance, Vector3[] vertices, Vector4[] indices, Vector4[] weights)
        {
            var matrices = new Matrix4x4[bones.BoneCount];
            bones.ReadSkinMatrices(row, matrices);
            var toWorld = Matrix4x4.TRS(instance.Position, Quaternion.Euler(0f, instance.Yaw * Mathf.Rad2Deg, 0f), Vector3.one * instance.Scale);
            var result = new Vector3[vertices.Length];
            for (var i = 0; i < vertices.Length; i++)
            {
                var p = Vector3.zero;
                for (var k = 0; k < 4; k++)
                {
                    if (weights[i][k] > 0f)
                    {
                        p += weights[i][k] * matrices[(int)indices[i][k]].MultiplyPoint3x4(vertices[i]);
                    }
                }

                result[i] = toWorld.MultiplyPoint3x4(p);
            }

            return result;
        }

        private Color32[] ReadPalette()
        {
            var source = AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePath);
            var rt = Track(new RenderTexture(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB));
            Graphics.Blit(source, rt);
            return Read(rt);
        }

        private static Color32 Swatch(Color32[] palette, int index)
        {
            var size = (int)Mathf.Sqrt(palette.Length);
            var cell = size / 8;
            var x = (index % 8) * cell + cell / 2;
            var y = (index / 8) * cell + cell / 2;
            return palette[y * size + x];
        }

        private static int[] DistinctSwatches(Color32[] palette, int count)
        {
            var picked = new List<int>();
            for (var i = 0; i < 64 && picked.Count < count; i++)
            {
                var c = Swatch(palette, i);
                if (Near(c, Color.magenta))
                {
                    continue;
                }

                var distinct = true;
                foreach (var p in picked)
                {
                    distinct &= Distance(c, Swatch(palette, p)) > 40;
                }

                if (distinct)
                {
                    picked.Add(i);
                }
            }

            Assert.AreEqual(count, picked.Count, "enough distinct swatches");
            return picked.ToArray();
        }

        private Color32[] Read(RenderTexture rt)
        {
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = Track(new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false));
            texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            return texture.GetPixels32();
        }

        private static bool Near(Color32 a, Color32 b) => Distance(a, b) <= 6;

        private static int Distance(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);

        private GraphicsBuffer ClipBuffer(VisitorBones bones)
        {
            var table = VisitorShaderIds.ClipTable(bones);
            var buffer = Buffer(GraphicsBuffer.Target.Structured, table.Length / 2, 8);
            buffer.SetData(table);
            return buffer;
        }

        private GraphicsBuffer Buffer(GraphicsBuffer.Target target, int count, int stride)
        {
            var buffer = new GraphicsBuffer(target, count, stride);
            _buffers.Add(buffer);
            return buffer;
        }

        private T Track<T>(T o) where T : Object
        {
            _objects.Add(o);
            return o;
        }
    }
}
