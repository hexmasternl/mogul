#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Lighting;
using Mogul.Simulation.Lighting;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// Night glazing and dark previews on a converted model, and the mixed village (game-art-detail-foundation 4.4;
    /// spec: lit window on a converted model, thumbnail stays dark, detail never read as a window seed, mixed
    /// village): DetailSample with an accommodation light class glows `gold` at 20:30 and keeps the glass look at
    /// noon, a face without a window seed never glows, previews (class None) and thumbnails (no night presenter)
    /// stay dark, and an unconverted apartment next to it renders the same pixels as alone. Needs a graphics device.
    /// </summary>
    public sealed class DetailNightLightTests
    {
        private DetailTestScene _scene;

        [TearDown]
        public void TearDown()
        {
            _scene?.Dispose();
            _scene = null;
            NightLightGlobals.Clear();
        }

        private static void At(float sunElevation, float hoursSinceNoon) =>
            Shader.SetGlobalVector(NightLightGlobals.Sun, NightLightGlobals.SunVector(sunElevation, hoursSinceNoon));

        private static void PushNight() =>
            NightLightGlobals.PushTuning(NightLightTuning.Default, NightLightSettings.Gold, NightLightSettings.DefaultIntensity,
                NightLightSettings.DefaultIntensity);

        private static uint Lit(long id) => NightLightRenderers.ValueOf(NightLightClass.Accommodation, NightLightRenderers.LodgingFamily, id);

        /// <summary>A dim night scene: weak moonlight and a dark ambient, like NightLightRenderTests.</summary>
        private void NightScene()
        {
            _scene = new DetailTestScene(sunPitch: 30f, sunYaw: 200f, sunIntensity: 0.05f);
            RenderSettings.ambientLight = new Color(0.06f, 0.07f, 0.1f);
            PushNight();
        }

        private GameObject SpawnSample(Vector3 at)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(DetailSamplePlayTests.ModelPath);
            Assert.IsNotNull(asset, DetailSamplePlayTests.ModelPath);
            var go = _scene.Own(Object.Instantiate(asset, at, Quaternion.identity));
            if (go.TryGetComponent<LODGroup>(out var group))
            {
                group.enabled = false;
            }

            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = !r.name.EndsWith("_LOD1") && !r.name.Contains("_SnowCap_");
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            return go;
        }

        private static Bounds BoundsOf(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
            var b = renderers[0].bounds;
            foreach (var r in renderers)
            {
                b.Encapsulate(r.bounds);
            }

            return b;
        }

        /// <summary>Warm light over a view of the front (-Z side; the model's front is Blender -Y): sum of red above blue.</summary>
        private float Warmth(Bounds bounds, out Color32[] pixels)
        {
            pixels = _scene.Render(bounds, Vector3.forward, 256, 0.8f);
            return pixels.Sum(c => Mathf.Max(0, c.r - c.b) / 255f);
        }

        private float Warmth(Bounds bounds) => Warmth(bounds, out _);

        [UnityTest]
        public IEnumerator DetailSample_GlowsGoldAtNight_GlassAtNoon_DarkAsPreviewAndThumbnail()
        {
            DetailTestScene.RequireGraphics();
            NightScene();
            var sample = SpawnSample(new Vector3(0f, 20f, 0f));
            yield return null;
            var bounds = BoundsOf(sample);

            At(-10f, 8.5f); // 20:30, after dark
            NightLightRenderers.Apply(sample, 0u);
            var preview = Warmth(bounds);
            float lit = 0f;
            Color32[] litPixels = null;
            long litId = 0;
            for (var id = 1; id <= 24 && lit < preview + 30f; id++) // a building whose windows are on at 20:30
            {
                NightLightRenderers.Apply(sample, Lit(id));
                var w = Warmth(bounds, out var px);
                if (w > lit)
                {
                    (lit, litPixels, litId) = (w, px, id);
                }
            }

            NightLightRenderers.Apply(sample, Lit(litId));
            At(40f, 0f); // noon
            var noonLit = Warmth(bounds);
            NightLightRenderers.Apply(sample, 0u);
            var noonNone = Warmth(bounds);

            // Thumbnails render without the night presenter: _MogulNightSun.z is 0, nothing lights up.
            NightLightGlobals.Clear();
            NightLightRenderers.Apply(sample, Lit(litId));
            var thumbnail = Warmth(bounds);

            var gold = litPixels.Where(c => c.r - c.b > 60 && c.r >= c.g && c.g > c.b).ToArray();
            var warmest = litPixels.OrderByDescending(c => c.r - c.b).First();
            Debug.Log($"[Detail] DetailSample warmth: lit at 20:30 {lit:0.0} (building {litId}, {gold.Length} gold pixels, warmest {warmest}), preview {preview:0.0}, " +
                      $"noon lit {noonLit:0.0} / none {noonNone:0.0}, thumbnail {thumbnail:0.0}");
            Assert.That(lit, Is.GreaterThan(preview * 1.2f + 20f), "Lit window on a converted model: glazing glows at 20:30");
            Assert.That(gold.Length, Is.GreaterThan(20), "the glow is warm gold (r > g > b)");
            Assert.That(Mathf.Abs(noonLit - noonNone), Is.LessThan(1f), "at noon the glazing keeps the glass look");
            Assert.That(Mathf.Abs(thumbnail - preview), Is.LessThan(1f), "Thumbnail stays dark: no night presenter, no glow");
        }

        [UnityTest]
        public IEnumerator FaceWithoutWindowSeed_NeverGlows()
        {
            DetailTestScene.RequireGraphics();
            NightScene();
            At(-10f, 8.5f);
            var material = DetailTestScene.DetailMaterial;
            // A planks_h wall whose Detail UV is large (UV1 is metres, never a seed) and a glass pane with a seed.
            var wall = _scene.Spawn(DetailTestScene.Quad(Vector3.back, Vector3.up, 3f, 3f, kind: 1, swatch: DetailTestScene.TimberSwatch),
                material, new Vector3(40f, 20f, 0f));
            var glass = _scene.Spawn(DetailTestScene.Quad(Vector3.back, Vector3.up, 3f, 3f, kind: 8, seed: 0.25f, swatch: DetailTestScene.WhiteSwatch),
                material, new Vector3(60f, 20f, 0f));
            yield return null;
            var wallBounds = wall.GetComponent<Renderer>().bounds;
            var glassBounds = glass.GetComponent<Renderer>().bounds;

            float WallWarmth() => _scene.Render(wallBounds, Vector3.forward, 64, 0.6f).Sum(c => Mathf.Max(0, c.r - c.b) / 255f);
            float GlassWarmth() => _scene.Render(glassBounds, Vector3.forward, 64, 0.6f).Sum(c => Mathf.Max(0, c.r - c.b) / 255f);

            NightLightRenderers.Apply(wall, 0u);
            NightLightRenderers.Apply(glass, 0u);
            var wallNone = WallWarmth();
            var glassNone = GlassWarmth();
            var wallLit = 0f;
            var glassLit = 0f;
            for (var id = 1; id <= 24; id++)
            {
                NightLightRenderers.Apply(wall, Lit(id));
                NightLightRenderers.Apply(glass, Lit(id));
                wallLit = Mathf.Max(wallLit, WallWarmth());
                glassLit = Mathf.Max(glassLit, GlassWarmth());
            }

            Debug.Log($"[Detail] seedless wall warmth: class None {wallNone:0.0}, lit classes up to {wallLit:0.0}; glass pane: {glassNone:0.0} -> {glassLit:0.0}");
            Assert.That(Mathf.Abs(wallLit - wallNone), Is.LessThan(0.5f), "Detail never read as a window seed: the wall never glows");
            Assert.That(glassLit, Is.GreaterThan(glassNone + 50f), "the seeded pane does glow (the test can see a glow)");
        }

        [UnityTest]
        public IEnumerator MixedVillage_UnconvertedBuildingLooksAsBefore()
        {
            DetailTestScene.RequireGraphics();
            _scene = new DetailTestScene(sunPitch: 50f, sunYaw: 200f);
            // All the game's buildings are converted now (game-art-detail-*, the service buildings last); the mountain
            // hut decor model is not yet.
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Mogul/Content/Prefabs/Buildings/MountainHut.prefab");
            var building = Object.Instantiate(prefab, new Vector3(-200f, 0f, 0f), Quaternion.identity);
            _scene.Own(building);
            if (building.TryGetComponent<IBuildingSnowView>(out var snowView))
            {
                snowView.SetSnowLevelOverride(BuildingSnowLevel.Moderate);
            }

            if (building.TryGetComponent<LODGroup>(out var group))
            {
                group.ForceLOD(0);
            }

            foreach (var r in building.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                foreach (var m in r.sharedMaterials.Where(m => m != null))
                {
                    Assert.That(m.shader.name, Is.Not.EqualTo("Mogul/PaletteDetail").And.Not.EqualTo("Mogul/SnowLitDetail"),
                        $"{r.name}: the unconverted building keeps its materials");
                }
            }

            yield return null;
            var bounds = BoundsOf(building);
            var alone = _scene.Render(bounds, Vector3.forward, 160, 0.8f);

            var sample = SpawnSample(new Vector3(-200f + bounds.extents.magnitude + 12f, 0f, 0f)); // beside it, out of its frame
            NightLightRenderers.Apply(sample, Lit(3));
            yield return null;
            var together = _scene.Render(bounds, Vector3.forward, 160, 0.8f);
            var difference = DetailTestScene.Difference(alone, together);
            Debug.Log($"[Detail] unconverted building alone vs next to DetailSample: mean difference {difference:0.000}");
            Assert.That(difference, Is.LessThan(0.6f), "Mixed village: the unconverted building renders as before");
        }
    }
}
#endif
