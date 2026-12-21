using System;
using System.Collections.Generic;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Slopes
{
    /// <summary>
    /// Ground-draped meshes for slopes (game-play-slope-creator design §7): strips along a centre line, rings and
    /// discs. Every vertex sits on the height field plus a small raise, so the shapes follow the ground.
    /// </summary>
    public static class SlopeMeshes
    {
        public static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>A world point on the ground at a map point, raised by <paramref name="raise"/> metres.</summary>
        public static Vector3 OnGround(HeightField field, MapProfile mapProfile, float2 p, float raise, Func<float2, float> altitude = null) =>
            new Vector3(p.x, mapProfile.ToWorldY(altitude != null ? altitude(p) : field.AltitudeAt(p.x, p.y)) + raise, p.y);

        /// <summary>
        /// The ground's normal at a map point (game-play-slope-snow-markers design §2): central differences over one
        /// height-field cell, as the terrain's own normals, so a slope's snow shading and light match the ground beside it.
        /// </summary>
        public static Vector3 GroundNormal(HeightField field, float2 p, Func<float2, float> altitude = null)
        {
            var h = field.Spacing;
            float At(float x, float z) => altitude != null ? altitude(new float2(x, z)) : field.AltitudeAt(x, z);
            var dx = (At(p.x + h, p.y) - At(p.x - h, p.y)) / (2f * h);
            var dz = (At(p.x, p.y + h) - At(p.x, p.y - h)) / (2f * h);
            return new Vector3(-dx, 1f, -dz).normalized;
        }

        /// <summary>
        /// A ribbon along <paramref name="points"/> from index <paramref name="from"/> to <paramref name="to"/>, between
        /// <paramref name="left"/> and <paramref name="right"/> metres from the line (positive: to the right looking along it).
        /// </summary>
        public static void Ribbon(Mesh mesh, IReadOnlyList<float2> points, int from, int to, float left, float right, HeightField field, MapProfile mapProfile, float raise,
            Func<float2, float> altitude = null)
        {
            mesh.Clear();
            from = math.max(0, from);
            to = math.min(points.Count - 1, to);
            var n = to - from + 1;
            if (n < 2 || field == null)
            {
                return;
            }

            var vertices = new Vector3[n * 2];
            var indices = new int[(n - 1) * 6];
            var uvs = new Vector2[n * 2]; // u across (0 left, 1 right), v along in metres: slope surface looks (corduroy, moguls)
            var normals = new Vector3[n * 2];
            var along = 0f;
            for (var i = 0; i < n; i++)
            {
                var k = from + i;
                var ahead = points[math.min(k + 1, points.Count - 1)] - points[math.max(k - 1, 0)];
                var dir = math.normalizesafe(ahead, new float2(0f, 1f));
                var rightDir = new float2(dir.y, -dir.x);
                vertices[i * 2] = OnGround(field, mapProfile, points[k] + rightDir * left, raise, altitude);
                vertices[i * 2 + 1] = OnGround(field, mapProfile, points[k] + rightDir * right, raise, altitude);
                normals[i * 2] = GroundNormal(field, points[k] + rightDir * left, altitude);
                normals[i * 2 + 1] = GroundNormal(field, points[k] + rightDir * right, altitude);
                along += i > 0 ? math.distance(points[k - 1], points[k]) : 0f;
                uvs[i * 2] = new Vector2(0f, along);
                uvs[i * 2 + 1] = new Vector2(1f, along);
            }

            for (var i = 0; i < n - 1; i++)
            {
                var a = i * 2;
                var t = i * 6;
                indices[t] = a;
                indices[t + 1] = a + 2;
                indices[t + 2] = a + 1;
                indices[t + 3] = a + 1;
                indices[t + 4] = a + 2;
                indices[t + 5] = a + 3;
            }

            mesh.indexFormat = vertices.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = DoubleSided(indices);
            mesh.normals = normals;
            mesh.RecalculateBounds();
        }

        /// <summary>A flat ring on the ground around <paramref name="centre"/>.</summary>
        public static void Ring(Mesh mesh, float2 centre, float radius, float thickness, HeightField field, MapProfile mapProfile, float raise, int segments = 64)
        {
            mesh.Clear();
            if (field == null)
            {
                return;
            }

            var vertices = new Vector3[(segments + 1) * 2];
            var indices = new int[segments * 6];
            for (var i = 0; i <= segments; i++)
            {
                var a = i / (float)segments * math.PI * 2f;
                var d = new float2(math.cos(a), math.sin(a));
                vertices[i * 2] = OnGround(field, mapProfile, centre + d * (radius - thickness * 0.5f), raise);
                vertices[i * 2 + 1] = OnGround(field, mapProfile, centre + d * (radius + thickness * 0.5f), raise);
            }

            for (var i = 0; i < segments; i++)
            {
                var b = i * 2;
                var t = i * 6;
                indices[t] = b;
                indices[t + 1] = b + 1;
                indices[t + 2] = b + 2;
                indices[t + 3] = b + 2;
                indices[t + 4] = b + 1;
                indices[t + 5] = b + 3;
            }

            mesh.vertices = vertices;
            mesh.triangles = DoubleSided(indices);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        /// <summary>A flat disc on the ground.</summary>
        public static void Disc(Mesh mesh, float2 centre, float radius, HeightField field, MapProfile mapProfile, float raise, int segments = 32)
        {
            mesh.Clear();
            if (field == null)
            {
                return;
            }

            var vertices = new Vector3[segments + 1];
            var indices = new int[segments * 3];
            vertices[0] = OnGround(field, mapProfile, centre, raise);
            for (var i = 0; i < segments; i++)
            {
                var a = i / (float)segments * math.PI * 2f;
                vertices[i + 1] = OnGround(field, mapProfile, centre + new float2(math.cos(a), math.sin(a)) * radius, raise);
                indices[i * 3] = 0;
                indices[i * 3 + 1] = 1 + (i + 1) % segments;
                indices[i * 3 + 2] = 1 + i;
            }

            mesh.vertices = vertices;
            mesh.triangles = DoubleSided(indices);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        /// <summary>
        /// A disc that follows the ground (game-play-piste-lift-connections design §5): rings about
        /// <paramref name="ringStep"/> metres apart, each draped on the terrain, so a 160 m zone does not cut into a
        /// hillside the way a flat fan would.
        /// </summary>
        public static void GroundDisc(Mesh mesh, float2 centre, float radius, HeightField field, MapProfile mapProfile, float raise, float ringStep = 4f, int segments = 48)
        {
            mesh.Clear();
            if (field == null || radius <= 0f)
            {
                return;
            }

            var rings = math.max(1, (int)math.ceil(radius / ringStep));
            var vertices = new Vector3[1 + rings * segments];
            var indices = new List<int>(segments * 3 + (rings - 1) * segments * 6);
            var normals = new Vector3[vertices.Length];
            vertices[0] = OnGround(field, mapProfile, centre, raise);
            normals[0] = GroundNormal(field, centre);
            for (var r = 0; r < rings; r++)
            {
                var ringRadius = radius * (r + 1) / rings;
                for (var i = 0; i < segments; i++)
                {
                    var a = i / (float)segments * math.PI * 2f;
                    var p = centre + new float2(math.cos(a), math.sin(a)) * ringRadius;
                    vertices[1 + r * segments + i] = OnGround(field, mapProfile, p, raise);
                    normals[1 + r * segments + i] = GroundNormal(field, p);
                }
            }

            for (var i = 0; i < segments; i++)
            {
                indices.Add(0);
                indices.Add(1 + (i + 1) % segments);
                indices.Add(1 + i);
            }

            for (var r = 1; r < rings; r++)
            {
                var inner = 1 + (r - 1) * segments;
                var outer = 1 + r * segments;
                for (var i = 0; i < segments; i++)
                {
                    var j = (i + 1) % segments;
                    indices.Add(inner + i);
                    indices.Add(inner + j);
                    indices.Add(outer + i);
                    indices.Add(inner + j);
                    indices.Add(outer + j);
                    indices.Add(outer + i);
                }
            }

            mesh.indexFormat = vertices.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = vertices;
            mesh.triangles = DoubleSided(indices.ToArray());
            mesh.normals = normals;
            mesh.RecalculateBounds();
        }

        /// <summary>A child object drawing a dynamic mesh in <paramref name="material"/> tinted <paramref name="colour"/>.</summary>
        public static MeshFilter Part(Transform parent, string name, Material material, Color colour, int sortingOrder = 0)
        {
            var filter = Part(parent, name, material, sortingOrder);
            SetColour(filter.GetComponent<MeshRenderer>(), colour);
            return filter;
        }

        /// <summary>A child object drawing a dynamic mesh in <paramref name="material"/> as it is (no colour block).</summary>
        public static MeshFilter Part(Transform parent, string name, Material material, int sortingOrder)
        {
            var go = new GameObject(name);
            go.layer = 2; // Ignore Raycast: previews never block camera rays
            go.transform.SetParent(parent, false);
            var filter = go.AddComponent<MeshFilter>();
            var mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            filter.sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingOrder = sortingOrder;
            return filter;
        }

        public static void SetColour(Renderer renderer, Color colour)
        {
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, colour);
            renderer.SetPropertyBlock(block);
        }

        /// <summary>Every 2nd metre or so of a 1 m centre line, keeping both ends (fewer vertices for long slopes).</summary>
        public static float2[] Thin(IReadOnlyList<float2> points, int every)
        {
            var list = new List<float2>();
            for (var i = 0; i < points.Count; i += math.max(1, every))
            {
                list.Add(points[i]);
            }

            if (list.Count == 0 || !list[list.Count - 1].Equals(points[points.Count - 1]))
            {
                list.Add(points[points.Count - 1]);
            }

            return list.ToArray();
        }

        public static void DestroyMesh(MeshFilter filter)
        {
            if (filter != null && filter.sharedMesh != null)
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(filter.sharedMesh);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(filter.sharedMesh);
                }
            }
        }

        /// <summary>Adds the reversed triangles so a shape shows from below too (steep ground, low camera).</summary>
        private static int[] DoubleSided(int[] indices)
        {
            var both = new int[indices.Length * 2];
            Array.Copy(indices, both, indices.Length);
            for (var i = 0; i < indices.Length; i += 3)
            {
                both[indices.Length + i] = indices[i];
                both[indices.Length + i + 1] = indices[i + 2];
                both[indices.Length + i + 2] = indices[i + 1];
            }

            return both;
        }
    }
}
