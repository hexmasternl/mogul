using System.Collections.Generic;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Tow;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Lifts.Tow
{
    /// <summary>
    /// The cable as one closed ribbon mesh along <see cref="TowCablePath"/> (design §7), drawn with Mogul/Cable:
    /// two vertices per point on the centre line (TEXCOORD0.x = -1 / +1), the cable direction in NORMAL, widened
    /// towards the camera in the vertex shader. The 0.5 m path samples are thinned to the points needed to keep
    /// the line within <see cref="Tolerance"/> of the path, so straight runs cost a few quads per span while the
    /// pole kinks and the wheel arcs keep their shape.
    /// </summary>
    public static class TowCableMesh
    {
        /// <summary>Largest distance a path sample may be from the drawn line (m).</summary>
        public const float Tolerance = 0.03f;

        /// <summary>Longest stretch of samples one ribbon segment may cover (64 x 0.5 m = 32 m).</summary>
        public const int MaxRun = 64;

        /// <summary>How far the bounds reach past the centre line, for the on-screen minimum width far away (m).</summary>
        public const float BoundsMargin = 12f;

        /// <summary>The path sample indices the ribbon runs through, in loop order (the closing sample is dropped).</summary>
        public static int[] Simplify(TowCablePath path, float tolerance = Tolerance) => Simplify(path.Loop, tolerance);

        /// <summary>The same for any cable loop (shared with chairlifts, chair design §7).</summary>
        public static int[] Simplify(CableLoopPath path, float tolerance = Tolerance)
        {
            var n = path.SampleCount;
            if (n > 1 && math.distance(path.SampleAt(n - 1), path.SampleAt(0)) < 1e-3f)
            {
                n--; // the loop ends where it started
            }

            var kept = new List<int>(n / 4 + 8) { 0 };
            var a = 0;
            while (a < n - 1)
            {
                var b = a + 1;
                while (b + 1 < n && b + 1 - a <= MaxRun && Fits(path, a, b + 1, tolerance))
                {
                    b++;
                }

                kept.Add(b);
                a = b;
            }

            return kept.ToArray();
        }

        private static bool Fits(CableLoopPath path, int a, int c, float tolerance)
        {
            var p = path.SampleAt(a);
            var d = path.SampleAt(c) - p;
            var lengthSq = math.lengthsq(d);
            for (var i = a + 1; i < c; i++)
            {
                var q = path.SampleAt(i) - p;
                var t = lengthSq > 1e-8f ? math.saturate(math.dot(q, d) / lengthSq) : 0f;
                if (math.lengthsq(q - d * t) > tolerance * tolerance)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Builds the closed ribbon in the path's own coordinates (x, altitude, z).</summary>
        public static Mesh Build(TowCablePath path, float tolerance = Tolerance) => Build(path.Loop, tolerance);

        /// <summary>The ribbon of any cable loop (shared with chairlifts, chair design §7).</summary>
        public static Mesh Build(CableLoopPath path, float tolerance = Tolerance)
        {
            var kept = Simplify(path, tolerance);
            var m = kept.Length;
            var vertices = new Vector3[m * 2];
            var directions = new Vector3[m * 2];
            var uv = new Vector2[m * 2];
            var indices = new int[m * 6];
            for (var i = 0; i < m; i++)
            {
                var p = path.SampleAt(kept[i]);
                var previous = path.SampleAt(kept[(i + m - 1) % m]);
                var next = path.SampleAt(kept[(i + 1) % m]);
                var direction = math.normalizesafe(next - previous, new float3(0f, 0f, 1f));
                vertices[2 * i] = vertices[2 * i + 1] = p;
                directions[2 * i] = directions[2 * i + 1] = direction;
                uv[2 * i] = new Vector2(-1f, 0f);
                uv[2 * i + 1] = new Vector2(1f, 0f);

                var j = (i + 1) % m;
                var k = i * 6;
                indices[k] = 2 * i;
                indices[k + 1] = 2 * j;
                indices[k + 2] = 2 * i + 1;
                indices[k + 3] = 2 * i + 1;
                indices[k + 4] = 2 * j;
                indices[k + 5] = 2 * j + 1;
            }

            var mesh = new Mesh { name = "Cable", indexFormat = vertices.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = vertices;
            mesh.normals = directions;
            mesh.uv = uv;
            mesh.SetIndices(indices, MeshTopology.Triangles, 0, false);
            mesh.RecalculateBounds();
            var bounds = mesh.bounds;
            bounds.Expand(BoundsMargin * 2f);
            mesh.bounds = bounds;
            return mesh;
        }
    }
}
