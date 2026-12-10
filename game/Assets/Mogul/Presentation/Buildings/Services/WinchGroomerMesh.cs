using System.Collections.Generic;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// The winch groomer model (service-vehicle-models "Winch groomer model"): the piste groomer's mesh with a winch on
    /// its rear deck, built in code: a cable drum across the deck and a boom arm reaching up behind the cab. The added
    /// parts take their palette colour (UV) from the groomer's darkest-looking first vertex, so the shared palette
    /// material still applies; size limits stay those of the piste groomer.
    /// </summary>
    public static class WinchGroomerMesh
    {
        /// <summary>Drum segments at the detailed and the simplified level.</summary>
        public const int DetailedSegments = 14;
        public const int SimplifiedSegments = 6;

        /// <summary>The piste groomer mesh plus the winch; the groomer faces +Z, so the rear deck is at its lowest Z.</summary>
        public static Mesh Build(Mesh groomer, bool detailed)
        {
            var vertices = new List<Vector3>(groomer.vertices);
            var normals = new List<Vector3>(groomer.normals);
            var uvs = new List<Vector2>(groomer.uv);
            var triangles = new List<int>(groomer.triangles);
            var uv = uvs.Count > 0 ? uvs[0] : Vector2.zero;
            while (normals.Count < vertices.Count)
            {
                normals.Add(Vector3.up);
            }

            while (uvs.Count < vertices.Count)
            {
                uvs.Add(uv);
            }

            var b = groomer.bounds;
            var deckY = b.min.y + b.size.y * 0.45f;
            var rearZ = b.min.z + b.size.z * 0.12f;
            var drumRadius = Mathf.Min(0.45f, b.size.y * 0.15f);
            var drumCentre = new Vector3(b.center.x, deckY + drumRadius, rearZ + drumRadius);
            AddCylinderX(vertices, normals, uvs, triangles, uv, drumCentre, drumRadius, b.size.x * 0.32f, detailed ? DetailedSegments : SimplifiedSegments);

            // The boom: a post on the drum's frame, then an arm leaning back and up above the cab's height.
            var postTop = new Vector3(b.center.x, b.max.y + 0.6f, rearZ - 0.2f);
            AddBeam(vertices, normals, uvs, triangles, uv, drumCentre, postTop, 0.22f);
            if (detailed)
            {
                AddBeam(vertices, normals, uvs, triangles, uv, postTop, postTop + new Vector3(0f, -0.5f, -0.9f), 0.16f);
            }

            var mesh = new Mesh { name = groomer.name.Replace("PisteGroomer", "WinchGroomer") };
            mesh.indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>The triangles the winch adds at a level.</summary>
        public static int AddedTriangles(bool detailed) =>
            CylinderTriangles(detailed ? DetailedSegments : SimplifiedSegments) + 12 * (detailed ? 2 : 1);

        private static int CylinderTriangles(int segments) => segments * 4;

        private static void AddCylinderX(List<Vector3> v, List<Vector3> n, List<Vector2> u, List<int> t, Vector2 uv, Vector3 centre, float radius,
            float halfWidth, int segments)
        {
            var left = new Vector3(-halfWidth, 0f, 0f);
            var right = new Vector3(halfWidth, 0f, 0f);
            var start = v.Count;
            for (var i = 0; i < segments; i++)
            {
                var a = 2f * Mathf.PI * i / segments;
                var dir = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a));
                v.Add(centre + left + dir * radius);
                n.Add(dir);
                v.Add(centre + right + dir * radius);
                n.Add(dir);
                u.Add(uv);
                u.Add(uv);
            }

            for (var i = 0; i < segments; i++)
            {
                var j = (i + 1) % segments;
                int l0 = start + i * 2, r0 = l0 + 1, l1 = start + j * 2, r1 = l1 + 1;
                t.AddRange(new[] { l0, l1, r0, r0, l1, r1 });
            }

            // Flat caps (fans), sharing the rim's positions.
            foreach (var side in new[] { left, right })
            {
                var c = v.Count;
                v.Add(centre + side);
                n.Add(side.normalized);
                u.Add(uv);
                for (var i = 0; i < segments; i++)
                {
                    var a = 2f * Mathf.PI * i / segments;
                    v.Add(centre + side + new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a)) * radius);
                    n.Add(side.normalized);
                    u.Add(uv);
                }

                for (var i = 0; i < segments; i++)
                {
                    var j = (i + 1) % segments;
                    if (side.x < 0f)
                    {
                        t.AddRange(new[] { c, c + 1 + j, c + 1 + i });
                    }
                    else
                    {
                        t.AddRange(new[] { c, c + 1 + i, c + 1 + j });
                    }
                }
            }
        }

        /// <summary>A square beam of side <paramref name="size"/> from <paramref name="a"/> to <paramref name="b"/> (12 triangles).</summary>
        private static void AddBeam(List<Vector3> v, List<Vector3> n, List<Vector2> u, List<int> t, Vector2 uv, Vector3 a, Vector3 b, float size)
        {
            var axis = (b - a).normalized;
            var side = Vector3.Cross(axis, Vector3.right).normalized * (size * 0.5f);
            if (side.sqrMagnitude < 1e-6f)
            {
                side = Vector3.forward * (size * 0.5f);
            }

            var up = Vector3.Cross(axis, side).normalized * (size * 0.5f);
            var corners = new[] { side + up, -side + up, -side - up, side - up };
            for (var f = 0; f < 4; f++)
            {
                var c0 = corners[f];
                var c1 = corners[(f + 1) % 4];
                var normal = (c0 + c1).normalized;
                var s = v.Count;
                v.Add(a + c0);
                v.Add(a + c1);
                v.Add(b + c1);
                v.Add(b + c0);
                for (var k = 0; k < 4; k++)
                {
                    n.Add(normal);
                    u.Add(uv);
                }

                t.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
            }

            foreach (var (end, sign) in new[] { (a, -1f), (b, 1f) })
            {
                var s = v.Count;
                for (var k = 0; k < 4; k++)
                {
                    v.Add(end + corners[k]);
                    n.Add(axis * sign);
                    u.Add(uv);
                }

                if (sign > 0f)
                {
                    t.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
                }
                else
                {
                    t.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
                }
            }
        }
    }
}
