using Mogul.Simulation.Accommodation.Apartments;
using UnityEngine;

namespace Mogul.Presentation.Buildings
{
    /// <summary>
    /// The poles under an apartment (design §3): one shared 0.25 m square timber post, 1 m tall with its pivot at
    /// the top and scaled in Y to each pole's length, and one shared 0.5 m concrete footing collar at the ground.
    /// Both meshes are coloured through the palette atlas, so every pole shares the palette material.
    /// </summary>
    public static class ApartmentPoles
    {
        public const float PostWidth = 0.25f;
        public const float FootingWidth = 0.5f;
        public const float FootingBelow = 0.3f;
        public const float FootingAbove = 0.2f;

        // Palette cells (art/blender/mogul_blender.py): timber-dark = 9, stone = 19; 8 × 8 swatches.
        private static readonly Vector2 TimberDarkUv = Cell(9);
        private static readonly Vector2 StoneUv = Cell(19);

        private static Mesh _post;
        private static Mesh _footing;

        public static Mesh PostMesh => _post != null ? _post : _post = Box("ApartmentPolePost",
            new Vector3(-PostWidth / 2, -1f, -PostWidth / 2), new Vector3(PostWidth / 2, 0f, PostWidth / 2), TimberDarkUv);

        public static Mesh FootingMesh => _footing != null ? _footing : _footing = Box("ApartmentPoleFooting",
            new Vector3(-FootingWidth / 2, -FootingBelow, -FootingWidth / 2),
            new Vector3(FootingWidth / 2, FootingAbove, FootingWidth / 2), StoneUv);

        /// <summary>
        /// Replaces the children of <paramref name="root"/> with one pole per visible <see cref="PoleSpec"/>, in the
        /// apartment's local frame (pivot at the footprint centre and floor). Returns the number of poles built.
        /// </summary>
        public static int Build(Transform root, PoleSpec[] poles, Material material)
        {
            for (var i = root.childCount - 1; i >= 0; i--)
            {
                var child = root.GetChild(i).gameObject;
                if (Application.isPlaying)
                {
                    child.SetActive(false);
                    Object.Destroy(child);
                }
                else
                {
                    Object.DestroyImmediate(child);
                }
            }

            var built = 0;
            for (var i = 0; i < poles.Length; i++)
            {
                var spec = poles[i];
                if (spec.Hidden)
                {
                    continue;
                }

                var pole = new GameObject($"Pole {i}");
                pole.transform.SetParent(root, false);
                pole.transform.localPosition = new Vector3(spec.LocalPosition.x, 0f, spec.LocalPosition.y);

                var post = Part(pole.transform, "Post", PostMesh, material);
                post.localScale = new Vector3(1f, spec.Length, 1f);

                var footing = Part(pole.transform, "Footing", FootingMesh, material);
                footing.localPosition = new Vector3(0f, -(spec.Length - ApartmentPlacement.PoleEmbedM), 0f);
                built++;
            }

            return built;
        }

        private static Transform Part(Transform parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return go.transform;
        }

        private static Vector2 Cell(int index) => new Vector2((index % 8 + 0.5f) / 8f, (index / 8 + 0.5f) / 8f);

        private static Mesh Box(string name, Vector3 lo, Vector3 hi, Vector2 uv)
        {
            var corners = new[]
            {
                new Vector3(lo.x, lo.y, lo.z), new Vector3(hi.x, lo.y, lo.z), new Vector3(hi.x, lo.y, hi.z), new Vector3(lo.x, lo.y, hi.z),
                new Vector3(lo.x, hi.y, lo.z), new Vector3(hi.x, hi.y, lo.z), new Vector3(hi.x, hi.y, hi.z), new Vector3(lo.x, hi.y, hi.z),
            };
            // Four sides and the top; the bottom is never seen. Flat-shaded: 4 vertices per face.
            int[][] faces =
            {
                new[] { 0, 4, 5, 1 }, new[] { 1, 5, 6, 2 }, new[] { 2, 6, 7, 3 }, new[] { 3, 7, 4, 0 }, new[] { 4, 7, 6, 5 },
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
                    uvs[f * 4 + k] = uv;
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
