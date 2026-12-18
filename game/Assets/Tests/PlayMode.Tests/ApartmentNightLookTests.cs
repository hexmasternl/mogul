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
    /// The night look on a converted apartment (game-art-detail-night-look 4.2, 5.1, 5.2): the entrance lantern and
    /// its light pool light at night and stay dark by day, as a preview (class None) and as a thumbnail (no presenter);
    /// the pool fades out with distance; the modelled snow gets no night colour; the debug override On / Off covers
    /// lanterns and pools. The orthographic test camera stands 100 m away, so the pool fade band is pushed out to see
    /// the pool. Needs a graphics device.
    /// </summary>
    public sealed class ApartmentNightLookTests
    {
        private const string SetPath = "Assets/Mogul/Content/Prefabs/Buildings/Apartments/ApartmentPrefabSet.asset";
        private const string DesignId = "apartment.small.regular";
        private static readonly Vector4 FarFade = new Vector4(NightLightSettings.DefaultEntranceIntensity, NightLightSettings.DefaultPoolStrength, 400f, 500f);

        private DetailTestScene _scene;
        private GameObject _building;

        [TearDown]
        public void TearDown()
        {
            _scene?.Dispose();
            _scene = null;
            NightLightGlobals.Clear();
        }

        private static uint Lit(long id) => NightLightRenderers.ValueOf(NightLightClass.Accommodation, NightLightRenderers.ApartmentFamily, id);

        private static void At(float sunElevation, float hoursSinceNoon) =>
            Shader.SetGlobalVector(NightLightGlobals.Sun, NightLightGlobals.SunVector(sunElevation, hoursSinceNoon));

        private static NightLightSettings Settings => AssetDatabase.LoadAssetAtPath<NightLightSettings>(NightLightSettings.AssetPath);

        private IEnumerator Spawn(BuildingSnowLevel level = BuildingSnowLevel.Moderate)
        {
            DetailTestScene.RequireGraphics();
            _scene = new DetailTestScene(sunPitch: 30f, sunYaw: 200f, sunIntensity: 0.05f);
            RenderSettings.ambientLight = new Color(0.06f, 0.07f, 0.1f);
            NightLightGlobals.PushTuning(NightLightTuning.Default, NightLightSettings.Gold, NightLightSettings.DefaultIntensity,
                NightLightSettings.DefaultIntensity);
            NightLightGlobals.PushLook(Settings);
            Shader.SetGlobalVector(NightLightGlobals.Parts, FarFade);
            var set = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(SetPath);
            Assert.IsNotNull(set, SetPath);
            var view = Object.Instantiate(set.Get(DesignId), new Vector3(0f, 30f, 0f), Quaternion.identity);
            _building = _scene.Own(view.gameObject);
            view.SetSnowLevelOverride(level);
            if (_building.TryGetComponent<LODGroup>(out var group))
            {
                group.ForceLOD(0);
            }

            foreach (var r in _building.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            yield return null;
        }

        private Bounds BoundsOf(System.Func<Renderer, bool> which)
        {
            var renderers = _building.GetComponentsInChildren<Renderer>().Where(r => r.enabled).Where(which).ToArray();
            var b = renderers[0].bounds;
            foreach (var r in renderers)
            {
                b.Encapsulate(r.bounds);
            }

            return b;
        }

        private static float Warmth(Color32[] pixels) => pixels.Sum(c => Mathf.Max(0, c.r - c.b) / 255f);

        /// <summary>Warm light seen from the front and the back (whichever way the model faces) and from above.</summary>
        private (float Facade, float Top) Look()
        {
            var b = BoundsOf(r => r.name.Contains("_LOD0"));
            b.Expand(new Vector3(4f, 0f, 4f));
            var facade = Mathf.Max(Warmth(_scene.Render(b, Vector3.forward, 192, 0.8f)), Warmth(_scene.Render(b, Vector3.back, 192, 0.8f)));
            var top = Warmth(_scene.Render(b, Vector3.down, 192, 0.8f));
            return (facade, top);
        }

        private (long Id, float Facade, float Top) FirstLitBuilding()
        {
            for (var id = 1; id <= 24; id++)
            {
                NightLightRenderers.Apply(_building, Lit(id));
                var look = Look();
                if (look.Facade > 0f)
                {
                    return (id, look.Facade, look.Top);
                }
            }

            Assert.Fail("no apartment lit at night");
            return default;
        }

        [UnityTest]
        public IEnumerator LanternAndPool_LitAtNight_DarkByDayAsPreviewAndAsThumbnail()
        {
            yield return Spawn();
            At(-30f, 13f); // 01:00, deep night
            NightLightRenderers.Apply(_building, 0u);
            var preview = Look();
            var (id, facade, top) = FirstLitBuilding();

            Shader.SetGlobalVector(NightLightGlobals.Parts, new Vector4(FarFade.x, FarFade.y, NightLightSettings.DefaultPoolFadeStart, NightLightSettings.DefaultPoolFadeEnd)); // the game's band, camera 100 m away
            var far = Look();
            Shader.SetGlobalVector(NightLightGlobals.Parts, FarFade);

            At(40f, 0f); // noon
            var noon = Look();
            At(-12f, 8f); // 20:00 as a placement or relocation preview (class None)
            NightLightRenderers.Apply(_building, 0u);
            var placing = Look();
            NightLightGlobals.Clear(); // a thumbnail or the gallery: no night presenter
            NightLightRenderers.Apply(_building, Lit(id));
            var thumbnail = Look();

            Debug.Log($"[NightLook] apartment {DesignId} building {id}: 01:00 facade {facade:0.0} top {top:0.0}; pool faded at 100 m top {far.Top:0.0}; " +
                      $"noon {noon.Facade:0.0}/{noon.Top:0.0}; preview at 20:00 {placing.Facade:0.0}/{placing.Top:0.0}; thumbnail {thumbnail.Facade:0.0}/{thumbnail.Top:0.0}");
            Assert.That(facade, Is.GreaterThan(preview.Facade + 5f), "windows and the entrance lantern glow at 01:00");
            Assert.That(top, Is.GreaterThan(far.Top + 2f), "the light pool lies on the snow under the lantern");
            Assert.That(far.Top, Is.LessThan(preview.Top + 1f), "the pool is gone beyond its fade band, before the LOD1 switch");
            Assert.That(noon.Facade, Is.LessThan(preview.Facade + 1f), "nothing lit at noon");
            Assert.That(Mathf.Abs(placing.Facade - preview.Facade) + Mathf.Abs(placing.Top - preview.Top), Is.LessThan(1f), "previews stay dark at 20:00");
            Assert.That(Mathf.Abs(thumbnail.Facade - preview.Facade) + Mathf.Abs(thumbnail.Top - preview.Top), Is.LessThan(1f), "thumbnails stay dark");
        }

        [UnityTest]
        public IEnumerator ModelledSnow_GetsNoNightColour()
        {
            yield return Spawn(BuildingSnowLevel.Heavy); // caps, rolls, banks and icicles all shown
            At(-12f, 8.5f); // 20:30
            var snow = _building.GetComponentsInChildren<Renderer>().Where(r => r.name.Contains("_SnowCap")).ToArray();
            Assert.That(snow, Is.Not.Empty);
            foreach (var r in _building.GetComponentsInChildren<Renderer>().Except(snow))
            {
                r.enabled = false;
            }

            var b = BoundsOf(r => true);
            NightLightRenderers.Apply(_building, 0u);
            var none = _scene.Render(b, Vector3.down, 128, 0.8f);
            var worst = 0f;
            for (var id = 1; id <= 8; id++)
            {
                NightLightRenderers.Apply(_building, Lit(id));
                worst = Mathf.Max(worst, DetailTestScene.Difference(none, _scene.Render(b, Vector3.down, 128, 0.8f)));
            }

            Debug.Log($"[NightLook] modelled snow lit vs unlit: worst mean difference {worst:0.000}");
            Assert.That(worst, Is.LessThan(0.01f), "caps, rolls, banks and icicles keep the terrain snow shading at night");
        }

        [UnityTest]
        public IEnumerator DebugOverride_OnLightsLanternsAndPools_OffDarkensThem()
        {
            yield return Spawn();
            NightLightRenderers.Apply(_building, 0u);
            At(-30f, 13f);
            var unlit = Look();
            var (id, _, _) = FirstLitBuilding();

            var go = _scene.Own(new GameObject("Night light presenter"));
            var presenter = go.AddComponent<NightLightPresenter>();
            presenter.Settings = Settings;
            presenter.Override = NightLightOverride.On;
            presenter.Apply(40f, 0f); // noon
            Shader.SetGlobalVector(NightLightGlobals.Parts, FarFade);
            var on = Look();
            presenter.Override = NightLightOverride.Off;
            presenter.Apply(-30f, 13f); // 01:00
            Shader.SetGlobalVector(NightLightGlobals.Parts, FarFade);
            var off = Look();
            presenter.Override = NightLightOverride.Auto;
            presenter.Apply(40f, 0f);
            var auto = Look();

            Debug.Log($"[NightLook] override On at noon {on.Facade:0.0}/{on.Top:0.0}, Off at 01:00 {off.Facade:0.0}/{off.Top:0.0}, Auto at noon {auto.Facade:0.0}/{auto.Top:0.0}, unlit {unlit.Facade:0.0}/{unlit.Top:0.0}");
            Assert.That(on.Facade, Is.GreaterThan(unlit.Facade + 5f), "On: windows and lantern lit at noon");
            Assert.That(on.Top, Is.GreaterThan(unlit.Top + 2f), "On: the light pool too");
            Assert.That(Mathf.Abs(off.Facade - unlit.Facade) + Mathf.Abs(off.Top - unlit.Top), Is.LessThan(1f), "Off: lanterns and pools dark at night");
            Assert.That(Mathf.Abs(auto.Facade - unlit.Facade), Is.LessThan(1f), "Auto follows the sun");
        }

        [UnityTest]
        public IEnumerator PrefabInstances_AsPreviewThumbnailOrGallery_HaveClassNone()
        {
            // Placement and relocation previews, build-card thumbnails and the model gallery instantiate the prefabs
            // as they are; only a built building's view sets a light class. Class None lights no part (spec: Previews
            // stay dark; NightLightRulesTests.ClassNone_LightsNoPartAtAnyTime covers the rule).
            var set = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(SetPath);
            foreach (var entry in set.Entries)
            {
                var view = Object.Instantiate(set.Get(entry.DesignId));
                try
                {
                    foreach (var r in view.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        Assert.That(r.GetShaderUserValue(), Is.EqualTo(0u), $"{entry.DesignId} {r.name}");
                    }
                }
                finally
                {
                    Object.Destroy(view.gameObject);
                }
            }

            yield return null;
        }
    }
}
#endif
