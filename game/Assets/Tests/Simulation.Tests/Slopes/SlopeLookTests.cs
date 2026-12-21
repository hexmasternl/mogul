using System.Linq;
using Mogul.Presentation.Slopes;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Tests.Slopes
{
    /// <summary>The built slope's snow material and ground normals (game-play-slope-snow-markers tasks 1.1–1.2).</summary>
    public sealed class SlopeLookTests
    {
        [Test]
        public void SlopeSnowMaterial_IsOpaqueSnowWithoutAFixedColour()
        {
            var material = SlopeNetworkView.LoadSlopeSnow();
            Assert.IsNotNull(material, "MogulSlopeSnow is in Resources");
            Assert.AreEqual("Mogul/SlopeSnow", material.shader.name);
            Assert.AreEqual("Opaque", material.GetTag("RenderType", false));
            Assert.IsFalse(material.HasProperty("_BaseColor"), "no fixed colour: the snow colour comes from the snow tokens");
            Assert.IsFalse(material.HasProperty("_EmissionColor"), "nothing is self-lit");
            Assert.IsTrue(material.HasProperty("_BaseMap"), "the groomer-visuals surface look still multiplies the snow");
            Assert.Greater(material.renderQueue, (int)RenderQueue.AlphaTest, "drawn after the alpha-tested terrain");
            Assert.AreEqual(0.35f, material.GetFloat("_Smoothness"), 1e-4f, "the snow terrain layer's smoothness");
            Assert.AreEqual(-1, material.FindPass("ShadowCaster"), "slopes receive shadows but cast none");
        }

        /// <summary>A field of 64×64 samples 4 m apart with altitudes from <paramref name="altitude"/>(x, z) in metres.</summary>
        private static HeightField Field(System.Func<float, float, float> altitude)
        {
            const int size = 64;
            const float spacing = 4f;
            var heights = new float[size * size];
            for (var z = 0; z < size; z++)
            {
                for (var x = 0; x < size; x++)
                {
                    heights[z * size + x] = altitude(x * spacing, z * spacing);
                }
            }

            return new HeightField(size, size, spacing, heights);
        }

        private static float2[] Line(float2 from, float2 to, int samples)
        {
            var points = new float2[samples];
            for (var i = 0; i < samples; i++)
            {
                points[i] = math.lerp(from, to, i / (float)(samples - 1));
            }

            return points;
        }

        // --- 1.2 ---------------------------------------------------------------------------------------------------

        [Test]
        public void StripNormals_AreTheGroundNormals_OnUnevenGround()
        {
            var field = Field((x, z) => 1500f + 8f * math.sin(x * 0.05f) + 0.3f * z + 5f * math.cos(z * 0.07f));
            var mesh = new Mesh();
            SlopeMeshes.Ribbon(mesh, Line(new float2(40f, 40f), new float2(200f, 210f), 60), 0, 59, -15f, 15f, field, Mogul.Simulation.Terrain.MapProfile.Base, SlopeNetworkView.Raise);
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            Assert.AreEqual(vertices.Length, normals.Length);
            for (var i = 0; i < vertices.Length; i++)
            {
                var expected = SlopeMeshes.GroundNormal(field, new float2(vertices[i].x, vertices[i].z));
                Assert.That(Vector3.Angle(expected, normals[i]), Is.LessThan(0.01f), $"vertex {i}");
            }

            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void StripAndZoneNormals_MatchA38DegreeFace()
        {
            var rise = math.tan(math.radians(38f));
            var field = Field((x, z) => 1500f + rise * z); // rises to the north: a south face at 38°
            var expected = new Vector3(0f, 1f, -rise).normalized;

            var strip = new Mesh();
            SlopeMeshes.Ribbon(strip, Line(new float2(60f, 60f), new float2(60f, 190f), 40), 0, 39, -12f, 12f, field, Mogul.Simulation.Terrain.MapProfile.Base, SlopeNetworkView.Raise);
            foreach (var n in strip.normals)
            {
                Assert.That(Vector3.Angle(expected, n), Is.LessThan(0.05f), "the strip's normal is the 38° face's normal");
                Assert.That(n.y, Is.EqualTo(math.cos(math.radians(38f))).Within(1e-3f));
            }

            var disc = new Mesh();
            SlopeMeshes.GroundDisc(disc, new float2(128f, 128f), 30f, field, Mogul.Simulation.Terrain.MapProfile.Base, SlopeNetworkView.Raise);
            foreach (var n in disc.normals)
            {
                Assert.That(Vector3.Angle(expected, n), Is.LessThan(0.05f), "the zone's normal is the 38° face's normal");
            }

            Object.DestroyImmediate(strip);
            Object.DestroyImmediate(disc);
        }

        [Test]
        public void SlopeSnowShader_CompilesWithoutErrors()
        {
            var material = SlopeNetworkView.LoadSlopeSnow();
            Assert.IsFalse(ShaderUtil.ShaderHasError(material.shader), "the shader imports");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("no graphics device (-nographics): passes cannot be compiled here");
            }

            for (var pass = 0; pass < material.passCount; pass++)
            {
                ShaderUtil.CompilePass(material, pass, true);
            }

            var errors = ShaderUtil.GetShaderMessages(material.shader).Where(m => m.severity == ShaderCompilerMessageSeverity.Error).Select(m => m.message).ToArray();
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }
    }
}
