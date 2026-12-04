using System.Collections.Generic;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Buildings.FoodAndDrink
{
    /// <summary>
    /// The support poles and cross braces under mountain venues (assets-restaurants-and-bars design §3), drawn with
    /// <see cref="Graphics.RenderMeshInstanced"/> from one shared post mesh and one shared brace mesh, both on the palette
    /// atlas: every venue's poles in one call per 1,023 instances, the braces likewise. A post is a 0.3 m square timber
    /// of unit length with its pivot at the top, scaled in Y from the floor down to the pole's embedded foot; a brace is
    /// a 0.12 m timber of unit length along +Z, scaled in Z, two crossing diagonals per braced pair. Venues drawn at
    /// their impostor level leave their poles out (design §5).
    /// </summary>
    public static class VenuePoles
    {
        public const float PostWidth = 0.3f;
        public const float BraceWidth = 0.12f;
        /// <summary>The cross brace runs from this far below the floor ...</summary>
        public const float BraceTopBelowFloorM = 0.6f;
        /// <summary>... down to this far above the higher of the two feet's ground.</summary>
        public const float BraceBottomAboveGroundM = 0.4f;
        public const int MaxPerCall = 1023;

        // Palette cells (art/blender/mogul_blender.py): timber-dark = 9; 8 × 8 swatches.
        private static readonly Vector2 TimberDarkUv = new Vector2((9 % 8 + 0.5f) / 8f, (9 / 8 + 0.5f) / 8f);

        private static readonly List<VenueView> Views = new List<VenueView>();
        private static readonly List<Matrix4x4> PoleBuffer = new List<Matrix4x4>();
        private static readonly List<Matrix4x4> BraceBuffer = new List<Matrix4x4>();
        private static Matrix4x4[] _chunk = new Matrix4x4[MaxPerCall];
        private static Mesh _post;
        private static Mesh _brace;
        private static int _drawnFrame = -1;

        public static Mesh PostMesh => _post != null ? _post : _post = Box("VenuePolePost",
            new Vector3(-PostWidth / 2, -1f, -PostWidth / 2), new Vector3(PostWidth / 2, 0f, PostWidth / 2));

        public static Mesh BraceMesh => _brace != null ? _brace : _brace = Box("VenuePoleBrace",
            new Vector3(-BraceWidth / 2, -BraceWidth / 2, 0f), new Vector3(BraceWidth / 2, BraceWidth / 2, 1f));

        /// <summary>RenderMeshInstanced calls made by the last <see cref="Draw"/>.</summary>
        public static int LastDrawCalls { get; private set; }

        public static int LastPoleInstances { get; private set; }

        public static int LastBraceInstances { get; private set; }

        /// <summary>Venues whose poles may be drawn (enabled views, previews included).</summary>
        public static IReadOnlyList<VenueView> Registered => Views;

        public static void Add(VenueView view)
        {
            if (!Views.Contains(view))
            {
                Views.Add(view);
            }
        }

        public static void Remove(VenueView view) => Views.Remove(view);

        /// <summary>Draws once per frame for every camera (called from each view's LateUpdate).</summary>
        public static void DrawFrame()
        {
            if (_drawnFrame == Time.frameCount)
            {
                return;
            }

            _drawnFrame = Time.frameCount;
            Draw(null, Camera.main);
        }

        /// <summary>
        /// Queues the instanced draws of every registered venue that shows its poles for <paramref name="lodCamera"/>,
        /// for <paramref name="camera"/> only, or for every camera when it is null (editor captures pass their camera
        /// before each <see cref="Camera.Render"/>).
        /// </summary>
        public static void Draw(Camera camera, Camera lodCamera)
        {
            LastDrawCalls = 0;
            LastPoleInstances = 0;
            LastBraceInstances = 0;
            PoleBuffer.Clear();
            BraceBuffer.Clear();
            Material material = null;
            var bounds = new Bounds();
            var any = false;
            foreach (var view in Views)
            {
                if (view == null || !view.ShowsPoles(lodCamera ?? camera))
                {
                    continue;
                }

                material ??= view.PoleMaterial;
                PoleBuffer.AddRange(view.PoleMatrices);
                BraceBuffer.AddRange(view.BraceMatrices);
                if (any)
                {
                    bounds.Encapsulate(view.PoleBounds);
                }
                else
                {
                    bounds = view.PoleBounds;
                    any = true;
                }
            }

            if (!any || material == null)
            {
                return;
            }

            var rp = new RenderParams(material)
            {
                worldBounds = bounds,
                shadowCastingMode = ShadowCastingMode.On,
                receiveShadows = true,
                camera = camera,
            };
            Submit(rp, PostMesh, PoleBuffer);
            Submit(rp, BraceMesh, BraceBuffer);
            LastPoleInstances = PoleBuffer.Count;
            LastBraceInstances = BraceBuffer.Count;
        }

        private static void Submit(in RenderParams rp, Mesh mesh, List<Matrix4x4> matrices)
        {
            for (var start = 0; start < matrices.Count; start += MaxPerCall)
            {
                var count = math.min(MaxPerCall, matrices.Count - start);
                matrices.CopyTo(start, _chunk, 0, count);
                Graphics.RenderMeshInstanced(rp, mesh, 0, _chunk, count);
                LastDrawCalls++;
            }
        }

        /// <summary>
        /// The world matrices of the visible poles and of the cross braces between each pole longer than
        /// <see cref="VenuePlacement.BraceAboveM"/> and its <see cref="VenuePole.BraceTo"/> neighbour.
        /// </summary>
        public static void Matrices(VenuePole[] poles, float yawDegrees, out Matrix4x4[] postMatrices,
            out Matrix4x4[] braceMatrices, out Bounds bounds)
        {
            var posts = new List<Matrix4x4>();
            var braces = new List<Matrix4x4>();
            bounds = new Bounds();
            var any = false;
            var rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            foreach (var p in poles)
            {
                if (p.Hidden)
                {
                    continue;
                }

                var top = new Vector3(p.Position.x, MapAltitude.ToWorldY(p.TopAltitude), p.Position.y);
                posts.Add(Matrix4x4.TRS(top, rotation, new Vector3(1f, p.Length, 1f)));
                var foot = new Vector3(top.x, MapAltitude.ToWorldY(p.FootAltitude), top.z);
                if (any)
                {
                    bounds.Encapsulate(top);
                    bounds.Encapsulate(foot);
                }
                else
                {
                    bounds = new Bounds(top, Vector3.zero);
                    bounds.Encapsulate(foot);
                    any = true;
                }
            }

            foreach (var a in poles)
            {
                if (a.BraceTo < 0 || a.BraceTo >= poles.Length || a.Hidden)
                {
                    continue;
                }

                var b = poles[a.BraceTo];
                var hi = a.TopAltitude - BraceTopBelowFloorM;
                var lo = math.max(a.GroundAltitude, b.GroundAltitude) + BraceBottomAboveGroundM;
                if (hi - lo < 1f)
                {
                    continue;
                }

                var aHi = new Vector3(a.Position.x, MapAltitude.ToWorldY(hi), a.Position.y);
                var aLo = new Vector3(a.Position.x, MapAltitude.ToWorldY(lo), a.Position.y);
                var bHi = new Vector3(b.Position.x, MapAltitude.ToWorldY(hi), b.Position.y);
                var bLo = new Vector3(b.Position.x, MapAltitude.ToWorldY(lo), b.Position.y);
                braces.Add(Brace(aHi, bLo));
                braces.Add(Brace(aLo, bHi));
            }

            bounds.Expand(1f);
            postMatrices = posts.ToArray();
            braceMatrices = braces.ToArray();
        }

        private static Matrix4x4 Brace(Vector3 from, Vector3 to)
        {
            var d = to - from;
            return Matrix4x4.TRS(from, Quaternion.LookRotation(d.normalized, Vector3.up), new Vector3(1f, 1f, d.magnitude));
        }

        private static Mesh Box(string name, Vector3 lo, Vector3 hi)
        {
            var corners = new[]
            {
                new Vector3(lo.x, lo.y, lo.z), new Vector3(hi.x, lo.y, lo.z), new Vector3(hi.x, lo.y, hi.z), new Vector3(lo.x, lo.y, hi.z),
                new Vector3(lo.x, hi.y, lo.z), new Vector3(hi.x, hi.y, lo.z), new Vector3(hi.x, hi.y, hi.z), new Vector3(lo.x, hi.y, hi.z),
            };
            // Six flat-shaded faces, 4 vertices each, wound outward.
            int[][] faces =
            {
                new[] { 0, 4, 5, 1 }, new[] { 1, 5, 6, 2 }, new[] { 2, 6, 7, 3 }, new[] { 3, 7, 4, 0 }, new[] { 4, 7, 6, 5 }, new[] { 0, 1, 2, 3 },
            };
            var vertices = new Vector3[faces.Length * 4];
            var normals = new Vector3[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[faces.Length * 6];
            for (var f = 0; f < faces.Length; f++)
            {
                var n = Vector3.Cross(corners[faces[f][1]] - corners[faces[f][0]], corners[faces[f][2]] - corners[faces[f][0]]).normalized;
                for (var k = 0; k < 4; k++)
                {
                    vertices[f * 4 + k] = corners[faces[f][k]];
                    normals[f * 4 + k] = n;
                    uvs[f * 4 + k] = TimberDarkUv;
                }

                triangles[f * 6 + 0] = f * 4;
                triangles[f * 6 + 1] = f * 4 + 1;
                triangles[f * 6 + 2] = f * 4 + 2;
                triangles[f * 6 + 3] = f * 4;
                triangles[f * 6 + 4] = f * 4 + 2;
                triangles[f * 6 + 5] = f * 4 + 3;
            }

            var mesh = new Mesh { name = name, vertices = vertices, normals = normals, uv = uvs, triangles = triangles };
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            return mesh;
        }
    }
}
