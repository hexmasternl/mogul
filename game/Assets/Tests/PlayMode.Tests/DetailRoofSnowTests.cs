#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The detail roof variant (game-art-detail-foundation 3.3, spec: Moderate snow on a shingle roof): a slate
    /// `shingle` roof on BuildingRoofDetail_Moderate is covered by the shared snow coverage; on the Light level the
    /// bare patches are exactly the snow-free roof and show the shingles. Needs a graphics device.
    /// </summary>
    public sealed class DetailRoofSnowTests
    {
        private const string Folder = "Assets/Mogul/Content/Materials/";

        /// <summary>The palette's "slate" swatch (index 10).</summary>
        private static readonly Vector2 SlateSwatch = new Vector2(2.5f / 8f, 1.5f / 8f);

        private DetailTestScene _scene;

        [TearDown]
        public void TearDown()
        {
            _scene?.Dispose();
            _scene = null;
        }

        private static Material Roof(string level)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}BuildingRoofDetail_{level}.mat");
            Assert.IsNotNull(material, level);
            return material;
        }

        [UnityTest]
        public IEnumerator ModerateSnow_CoversAShingleRoof_BarePatchesShowTheShingles()
        {
            DetailTestScene.RequireGraphics();
            _scene = new DetailTestScene(sunPitch: 45f, sunYaw: 20f);
            var pitch = 25f * Mathf.Deg2Rad;
            var normal = new Vector3(0f, Mathf.Cos(pitch), -Mathf.Sin(pitch));
            var go = _scene.Spawn(DetailTestScene.Quad(normal, Vector3.up, 4f, 4f, kind: 5, swatch: SlateSwatch, cells: 8),
                Roof("None"), new Vector3(10f, 40f, 0f));
            var renderer = go.GetComponent<Renderer>();
            var bounds = renderer.bounds;
            yield return null;

            Color32[] RenderWith(string level)
            {
                renderer.sharedMaterial = Roof(level);
                return _scene.Render(bounds, -normal, 128, 0.45f);
            }

            var none = DetailTestScene.Luma(RenderWith("None"));
            var light = DetailTestScene.Luma(RenderWith("Light"));
            var moderate = DetailTestScene.Luma(RenderWith("Moderate"));

            var noneMean = none.Average();
            var noneStd = Std(none);
            var moderateMean = moderate.Average();
            var covered = moderate.Count(v => v > noneMean + 60f) / (float)moderate.Length;
            var bare = Enumerable.Range(0, light.Length).Where(i => Mathf.Abs(light[i] - none[i]) < 3f).ToList();
            var bareShare = bare.Count / (float)light.Length;
            var bareStd = Std(bare.Select(i => none[i]).ToList());
            Debug.Log($"[Detail] shingle roof: None mean {noneMean:0.0} std {noneStd:0.00}; Moderate mean {moderateMean:0.0}, " +
                      $"covered {covered:P0}; Light bare {bareShare:P0} with std {bareStd:0.00}");

            Assert.That(noneStd, Is.GreaterThan(3f), "the bare roof shows the shingle pattern");
            Assert.That(covered, Is.GreaterThan(0.95f), "Moderate snow covers the roof");
            Assert.That(bareShare, Is.InRange(0.15f, 0.9f), "Light snow leaves bare patches");
            Assert.That(bareStd, Is.GreaterThan(3f), "the bare patches show the shingles");
        }

        private static float Std(IReadOnlyCollection<float> values)
        {
            var mean = values.Average();
            return Mathf.Sqrt(values.Sum(v => (v - mean) * (v - mean)) / values.Count);
        }
    }
}
#endif
