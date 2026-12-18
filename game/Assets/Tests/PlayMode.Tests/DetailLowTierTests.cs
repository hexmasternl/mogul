#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Mogul.Presentation.Detail;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The Low-tier fallback (game-art-detail-foundation 3.2, spec: Low tier): switching the quality level to Low turns
    /// the global _MOGUL_DETAIL_LOW keyword on, the detail material drops the normal map's relief but keeps the board
    /// pattern, and the material asset is not touched. Needs a graphics device: inconclusive under -nographics.
    /// </summary>
    public sealed class DetailLowTierTests
    {
        private DetailTestScene _scene;
        private int _level;

        [SetUp]
        public void SetUp() => _level = QualitySettings.GetQualityLevel();

        [TearDown]
        public void TearDown()
        {
            _scene?.Dispose();
            _scene = null;
            QualitySettings.SetQualityLevel(_level, false);
            DetailQuality.Apply();
        }

        private static int Level(string name) => QualitySettings.names.ToList().IndexOf(name);

        [UnityTest]
        public IEnumerator LowTier_DropsTheNormalRelief_KeepsTheBoards_LeavesTheMaterial()
        {
            DetailTestScene.RequireGraphics();
            Assert.That(Level("Low"), Is.GreaterThanOrEqualTo(0), "a Low quality level");
            Assert.That(Level("Medium"), Is.GreaterThanOrEqualTo(0), "a Medium quality level");

            // A grazing sun from above shows the board grooves' relief on a planks_h wall.
            _scene = new DetailTestScene(sunPitch: 78f, sunYaw: 0f, sunIntensity: 2f);
            var material = DetailTestScene.DetailMaterial;
            Assert.IsNotNull(material, DetailTestScene.DetailMaterialPath);
            var crc = material.ComputeCRC();
            var quad = _scene.Spawn(DetailTestScene.Quad(Vector3.back, Vector3.up, 3f, 3f, kind: 1, swatch: DetailTestScene.WhiteSwatch),
                material, new Vector3(0f, 50f, 0f));
            var bounds = quad.GetComponent<Renderer>().bounds;
            yield return null;

            QualitySettings.SetQualityLevel(Level("Medium"), false);
            yield return null;
            Assert.IsFalse(DetailQuality.IsLowActive, "Medium keeps the detail normal map");
            var medium = _scene.Render(bounds, Vector3.forward, 128, 0.5f);

            QualitySettings.SetQualityLevel(Level("Low"), false);
            yield return null;
            Assert.IsTrue(DetailQuality.IsLowActive, "Low switches the global keyword on");
            var low = _scene.Render(bounds, Vector3.forward, 128, 0.5f);

            var m = DetailTestScene.Stats(medium, 0.9f);
            var l = DetailTestScene.Stats(low, 0.9f);
            var difference = DetailTestScene.Difference(medium, low);
            Debug.Log($"[Detail] planks_h wall: Medium mean {m.Mean:0.0} std {m.Std:0.00}, Low mean {l.Mean:0.0} std {l.Std:0.00}, difference {difference:0.00}");
            Assert.That(difference, Is.GreaterThan(0.5f), "Low renders differently: no normal map");
            Assert.That(l.Std, Is.LessThan(m.Std), "Low: less relief than Medium");
            Assert.That(l.Std, Is.GreaterThan(2f), "Low still shows the board pattern (tint)");
            Assert.AreEqual(crc, material.ComputeCRC(), "the material asset is unchanged");
            Assert.IsEmpty(material.shaderKeywords, "the switch is global, not on the material");
        }
    }
}
#endif
