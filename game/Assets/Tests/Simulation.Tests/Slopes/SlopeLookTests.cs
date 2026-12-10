using System.Linq;
using Mogul.Presentation.Slopes;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Tests.Slopes
{
    /// <summary>The built slope's snow material (game-play-slope-snow-markers task 1.1).</summary>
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
            Assert.AreEqual(0.5f, material.GetFloat("_Smoothness"), 1e-4f, "the terrain's smoothness");
            Assert.AreEqual(-1, material.FindPass("ShadowCaster"), "slopes receive shadows but cast none");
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
