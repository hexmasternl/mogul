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
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// Renders a built apartment's model and impostor with and without night lights and counts warm light
    /// (game-play-building-night-lights tasks 4.1 and 5.2: Village from afar at night / at noon, Lit window at night,
    /// Hotel windows at noon). Needs a graphics device: inconclusive under -nographics.
    /// </summary>
    public sealed class NightLightRenderTests
    {
        private GameObject _building;
        private GameObject _camera;
        private GameObject _light;
        private AmbientMode _mode;
        private Color _ambient;

        [SetUp]
        public void SetUp()
        {
            _mode = RenderSettings.ambientMode;
            _ambient = RenderSettings.ambientLight;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_building);
            Object.Destroy(_camera);
            Object.Destroy(_light);
            RenderSettings.ambientMode = _mode;
            RenderSettings.ambientLight = _ambient;
            NightLightGlobals.Clear();
        }

        private static void RequireGraphics()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Inconclusive("No graphics device (-nographics): nothing is rendered.");
            }
        }

        private ApartmentView Spawn()
        {
            var set = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(ApartmentPresenterTests.PrefabSetPath);
            var view = Object.Instantiate(set.Get("apartment.large.regular"));
            _building = view.gameObject;
            view.SetSnowLevelOverride(BuildingSnowLevel.None);
            if (view.TryGetComponent<LODGroup>(out var group))
            {
                group.enabled = false;
            }

            _light = new GameObject("Night sun");
            var light = _light.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.05f;
            light.transform.rotation = Quaternion.Euler(30f, 200f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.06f, 0.07f, 0.1f);
            NightLightGlobals.PushTuning(NightLightTuning.Default, NightLightSettings.Gold, NightLightSettings.DefaultIntensity,
                NightLightSettings.DefaultIntensity);
            return view;
        }

        /// <summary>Shows only the impostor, or only LOD0 of the model.</summary>
        private static void Show(ApartmentView view, bool impostor)
        {
            foreach (var r in view.GetComponentsInChildren<Renderer>(true))
            {
                var isImpostor = view.Impostor != null && r.gameObject == view.Impostor.gameObject;
                r.enabled = impostor ? isImpostor : !isImpostor && !r.name.EndsWith("_LOD1");
            }
        }

        /// <summary>Sum of warm light (red above blue) over the front view.</summary>
        private float Warmth(ApartmentView view) => Warmth(view.Impostor.GetComponent<Renderer>().bounds);

        private float Warmth(Bounds bounds)
        {
            if (_camera == null)
            {
                _camera = new GameObject("Night camera");
                var cam = _camera.AddComponent<Camera>();
                cam.orthographic = true;
                cam.enabled = false;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
            }

            var camera = _camera.GetComponent<Camera>();
            camera.transform.SetPositionAndRotation(bounds.center + Vector3.forward * 60f, Quaternion.LookRotation(Vector3.back));
            camera.orthographicSize = bounds.extents.y * 1.1f;
            var rt = RenderTexture.GetTemporary(256, 256, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = rt;
            camera.Render();
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var read = new Texture2D(256, 256, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
            RenderTexture.active = previous;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            var warmth = read.GetPixels32().Sum(c => Mathf.Max(0, c.r - c.b) / 255f);
            Object.Destroy(read);
            return warmth;
        }

        private static void At(float sunElevation, float hoursSinceNoon) =>
            Shader.SetGlobalVector(NightLightGlobals.Sun, NightLightGlobals.SunVector(sunElevation, hoursSinceNoon));

        private static uint Lit => NightLightRenderers.ValueOf(NightLightClass.Accommodation, NightLightRenderers.ApartmentFamily, 7);

        [UnityTest]
        public IEnumerator Impostor_GlowsAtNight_NotAtNoon_NotForClassNone()
        {
            RequireGraphics();
            var view = Spawn();
            yield return null;
            Show(view, impostor: true);

            view.SetNightLights(Lit);
            At(-10f, 8.5f);
            var night = Warmth(view);
            At(40f, 0f);
            var noon = Warmth(view);
            view.SetNightLights(0u);
            At(-10f, 8.5f);
            var none = Warmth(view);
            Debug.Log($"[NightLights] impostor warmth: night {night:0.0}, noon {noon:0.0}, class None at night {none:0.0}");
            Assert.That(night, Is.GreaterThan(noon * 1.15f + 20f), "Village from afar at night: the impostor glows warm");
            Assert.That(Mathf.Abs(noon - none), Is.LessThan(1f), "Village from afar at noon: no glow");
        }

        [UnityTest]
        public IEnumerator Model_LitWindowsAtNight_GlassLookAtNoon()
        {
            RequireGraphics();
            var view = Spawn();
            yield return null;
            Show(view, impostor: false);

            view.SetNightLights(Lit);
            At(-10f, 8.5f);
            var night = Warmth(view);
            At(40f, 0f);
            var noon = Warmth(view);
            view.SetNightLights(0u);
            At(-10f, 8.5f);
            var none = Warmth(view);
            Debug.Log($"[NightLights] model warmth (same dim light): lit night {night:0.0}, noon rule {noon:0.0}, class None {none:0.0}");
            Assert.That(night, Is.GreaterThan(none * 1.5f + 50f), "Lit window at night: warm glow against the dim facade");
            Assert.That(Mathf.Abs(noon - none), Is.LessThan(1f), "Hotel windows at noon: glazing keeps the glass look");
        }

        /// <summary>A hotel as the build tool and galleries make it (Configure only): every renderer at class None.</summary>
        private Presentation.Buildings.Hotels.HotelView HotelPreview()
        {
            Spawn(); // lighting and tuning; the apartment is not needed
            _building.SetActive(false);
            var go = new GameObject("Hotel preview");
            Object.Destroy(_building);
            _building = go;
            var view = go.AddComponent<Presentation.Buildings.Hotels.HotelView>();
            var design = Simulation.Accommodation.Hotels.HotelCatalogue.Get(Simulation.Accommodation.Hotels.HotelSize.Small,
                Simulation.Accommodation.Hotels.HotelVariant.Regular);
            view.Configure(HotelViewTests.Kit(), new Simulation.Accommodation.Hotels.HotelLayout(design,
                Simulation.Accommodation.Hotels.HotelShape.Straight, 1, 1));
            if (go.TryGetComponent<LODGroup>(out var group))
            {
                group.ForceLOD(0);
            }

            return view;
        }

        private static Bounds BoundsOf(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            var b = renderers[0].bounds;
            foreach (var r in renderers)
            {
                b.Encapsulate(r.bounds);
            }

            return b;
        }

        [Test]
        public void PlacingAHotelAtNight_PreviewHasNoLightClass()
        {
            var view = HotelPreview();
            Assert.That(view.NightLights, Is.EqualTo(0u));
            Assert.That(view.GetComponentsInChildren<MeshRenderer>(true).All(r => r.GetShaderUserValue() == 0u), "the preview is class None");
            var value = NightLightRenderers.ValueOf(NightLightClass.Accommodation, NightLightRenderers.HotelFamily, 3);
            view.SetNightLights(value);
            view.SetLayout(view.Layout); // a rebuild keeps the value
            Assert.That(view.GetComponentsInChildren<MeshRenderer>(true).All(r => r.GetShaderUserValue() == value), "once built, every module renderer");
        }

        [UnityTest]
        public IEnumerator PlacingAHotelAtNight_PreviewDark_BuiltHotelLightsUp()
        {
            RequireGraphics();
            var view = HotelPreview();
            yield return null;
            At(-10f, 8f); // 20:00 after dark
            var bounds = BoundsOf(view.gameObject);
            var preview = Warmth(bounds);
            view.SetNightLights(NightLightRenderers.ValueOf(NightLightClass.Accommodation, NightLightRenderers.HotelFamily, 3));
            var built = Warmth(bounds);
            Debug.Log($"[NightLights] hotel warmth at 20:00: preview {preview:0.0}, built {built:0.0}");
            Assert.That(built, Is.GreaterThan(preview * 1.2f + 20f), "once confirmed, the built hotel lights up");
        }
    }
}
#endif
