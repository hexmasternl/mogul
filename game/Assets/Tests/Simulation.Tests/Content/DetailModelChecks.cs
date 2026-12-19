using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// Shared checks of a detailed building model that never lights (game-art-detail-amenities-services 6.1): both UV
    /// sets and the AO colour, no night tag, a prop swatch on LOD0 only, icicles and banks only in the Heavy cap.
    /// Swatch indices follow mogul_blender.SWATCHES, kind codes mogul_blender.KIND_NAMES (in the AO colour's green).
    /// </summary>
    internal static class DetailModelChecks
    {
        public const int SnowShade = 1, Glass = 20, MotorGreen = 25, Turquoise = 50;

        private const int Snow = 9;

        /// <summary>The palette cell of a swatch index.</summary>
        public static Vector2 Swatch(int index) => new Vector2((index % 8 + 0.5f) / 8f, (index / 8 + 0.5f) / 8f);

        private static bool IsKind(float g, int kind) => Mathf.Abs(g * 255f - kind) < 0.5f;

        private static bool Near(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 1e-5f;

        public static Mesh MeshOf(Transform root, string child, string suffix) =>
            root.Find(child).GetComponentsInChildren<MeshFilter>(true).First(f => f.name.EndsWith(suffix)).sharedMesh;

        private static bool HasKind(Mesh mesh, int kind) => mesh.colors.Any(c => IsKind(c.g, kind));

        /// <summary>Icicles: the Blender-only `ice` kind reaches the game as `plain` on the snow-shade swatch.</summary>
        private static bool HasIce(Mesh mesh)
        {
            var colours = mesh.colors;
            var uv = mesh.uv;
            var shade = Swatch(SnowShade);
            return Enumerable.Range(0, colours.Length).Any(i => IsKind(colours[i].g, 0) && Near(uv[i], shade));
        }

        public static void AssertUvSetsAndAo(string modelPath)
        {
            var meshes = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Mesh>().ToArray();
            Assert.AreEqual(4, meshes.Length, "LOD0, LOD1 and their Heavy caps");
            foreach (var mesh in meshes)
            {
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0), $"{mesh.name}: palette UV");
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1), $"{mesh.name}: Detail UV");
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), $"{mesh.name}: AO colour");
                Assert.IsTrue(mesh.colors32.Any(c => c.r < 250), $"{mesh.name}: the AO is baked (not all white)");
            }
        }

        /// <summary>No face carries a night kind or a window seed (NightLight UV2 all zero); the glass
        /// is there, just never lit.</summary>
        public static void AssertNoNightTag(string modelPath, Transform root)
        {
            foreach (var mesh in AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Mesh>())
            {
                var night = new List<Vector2>();
                mesh.GetUVs(2, night);
                Assert.That(night.All(n => n == Vector2.zero), $"{mesh.name}: no night kind or seed in NightLight (UV2)");
            }

            var glass = Swatch(Glass);
            Assert.IsTrue(MeshOf(root, "Body", "_LOD0").uv.Any(u => Near(u, glass)), "the glass is there, just never lit");
        }

        public static void AssertSwatchOnLod0Only(Transform root, int swatch)
        {
            var s = Swatch(swatch);
            Assert.IsTrue(MeshOf(root, "Body", "_LOD0").uv.Any(u => Near(u, s)), "the props on LOD0");
            Assert.IsFalse(MeshOf(root, "Body", "_LOD1").uv.Any(u => Near(u, s)), "no props on LOD1");
        }

        public static void AssertIciclesAndBanksOnlyAtHeavy(Transform root)
        {
            foreach (var body in root.Find("Body").GetComponentsInChildren<MeshFilter>(true))
            {
                Assert.IsFalse(HasKind(body.sharedMesh, Snow) || HasIce(body.sharedMesh), $"{body.name}: no snow or ice in the body");
            }

            var cap0 = MeshOf(root, "SnowCap_Heavy", "_SnowCap_LOD0");
            var cap1 = MeshOf(root, "SnowCap_Heavy", "_SnowCap_LOD1");
            Assert.IsTrue(HasIce(cap0), "icicles in the Heavy cap");
            Assert.IsTrue(cap0.vertices.Any(v => v.y < 0.2f && v.y > -0.1f), "banks on the ground in the Heavy cap");
            Assert.IsFalse(HasIce(cap1), "no icicles on LOD1");
            Assert.IsFalse(cap1.vertices.Any(v => v.y < 0.2f), "no banks on LOD1");
        }
    }
}
