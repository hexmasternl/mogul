#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings.FoodAndDrink;
using Mogul.Presentation.Lighting;
using Mogul.Simulation.Lighting;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The night look of the converted venues (game-art-detail-food-and-drink 5.2): name boards, menu stands, string
    /// lights, heaters, lanterns and windows switch with the venue's light class and closing time — the Village Pub
    /// is lit at 21:00 and dark at 23:30 (valley close 23:00), the Alpine hut is dark at 19:30 (mountain close 19:00);
    /// a preview (class None) and a build card (no night presenter) stay dark at 21:00. Same orthographic set-up as
    /// <see cref="ApartmentNightLookTests"/>. Needs a graphics device.
    /// </summary>
    public sealed class VenueNightLookTests
    {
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

        private static uint Lit(string designId, long id) =>
            NightLightRenderers.ValueOf(NightLightRules.ClassOf(VenueCatalogue.Get(designId)), NightLightRenderers.VenueFamily, id);

        private static void At(float sunElevation, float hoursSinceNoon) =>
            Shader.SetGlobalVector(NightLightGlobals.Sun, NightLightGlobals.SunVector(sunElevation, hoursSinceNoon));

        private IEnumerator Spawn(string designId)
        {
            DetailTestScene.RequireGraphics();
            _scene = new DetailTestScene(sunPitch: 30f, sunYaw: 200f, sunIntensity: 0.05f);
            RenderSettings.ambientLight = new Color(0.06f, 0.07f, 0.1f);
            NightLightGlobals.PushTuning(NightLightTuning.Default, NightLightSettings.Gold, NightLightSettings.DefaultIntensity,
                NightLightSettings.DefaultIntensity);
            NightLightGlobals.PushLook(AssetDatabase.LoadAssetAtPath<NightLightSettings>(NightLightSettings.AssetPath));
            Shader.SetGlobalVector(NightLightGlobals.Parts, FarFade);
            var set = AssetDatabase.LoadAssetAtPath<VenuePrefabSet>("Assets/Mogul/Content/Prefabs/Buildings/FoodAndDrink/VenuePrefabSet.asset");
            Assert.IsNotNull(set);
            var view = Object.Instantiate(set.Get(designId), new Vector3(0f, 30f, 0f), Quaternion.identity);
            _building = _scene.Own(view.gameObject);
            view.SetSnowLevelOverride(BuildingSnowLevel.Moderate);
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

        private static float Warmth(Color32[] pixels) => pixels.Sum(c => Mathf.Max(0, c.r - c.b) / 255f);

        private float Facade()
        {
            var renderers = _building.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.name.Contains("_LOD0")).ToArray();
            var b = renderers[0].bounds;
            foreach (var r in renderers)
            {
                b.Encapsulate(r.bounds);
            }

            b.Expand(new Vector3(4f, 0f, 4f));
            return Mathf.Max(Warmth(_scene.Render(b, Vector3.forward, 192, 0.8f)), Warmth(_scene.Render(b, Vector3.back, 192, 0.8f)));
        }

        /// <summary>The warmest facade over 24 building ids (each id gives other window seeds and switch times).</summary>
        private (long Id, float Facade) Warmest(string designId)
        {
            var best = (Id: 0L, Facade: -1f);
            for (var id = 1; id <= 24; id++)
            {
                NightLightRenderers.Apply(_building, Lit(designId, id));
                var f = Facade();
                if (f > best.Facade)
                {
                    best = (id, f);
                }
            }

            return best;
        }

        [UnityTest]
        public IEnumerator VillagePub_LitAt2100_DarkAt2330_AndAsPreviewOrBuildCard()
        {
            const string pub = "venue.bar.village-pub";
            yield return Spawn(pub);
            At(-14f, 9f); // 21:00
            NightLightRenderers.Apply(_building, 0u);
            var preview = Facade();
            var (id, lit) = Warmest(pub);
            At(-28f, 11.5f); // 23:30, after the valley closing time
            NightLightRenderers.Apply(_building, Lit(pub, id));
            var closed = Facade();
            At(-14f, 9f);
            NightLightGlobals.Clear(); // a build card or the gallery: no night presenter
            NightLightRenderers.Apply(_building, Lit(pub, id));
            var card = Facade();
            Debug.Log($"[VenueNight] Village Pub id {id}: 21:00 {lit:0.0}, preview {preview:0.0}, 23:30 {closed:0.0}, build card {card:0.0}");
            Assert.That(lit, Is.GreaterThan(preview + 5f), "windows, name board, lantern and string lights glow at 21:00");
            Assert.That(closed, Is.LessThan(preview + 1f), "dark at 23:30, after closing");
            Assert.That(card, Is.LessThan(preview + 1f), "build cards stay dark at 21:00");
        }

        [UnityTest]
        public IEnumerator AlpineHut_DarkAt1930()
        {
            const string hut = "venue.restaurant.alpine-hut";
            yield return Spawn(hut);
            At(-8f, 7.5f); // 19:30, after the mountain closing time
            NightLightRenderers.Apply(_building, 0u);
            var preview = Facade();
            var (id, warmest) = Warmest(hut);
            At(-14f, 6.5f); // 18:30, still open
            var open = Warmest(hut);
            Debug.Log($"[VenueNight] Alpine hut: 19:30 warmest {warmest:0.0} (id {id}), preview {preview:0.0}, 18:30 {open.Facade:0.0}");
            Assert.That(warmest, Is.LessThan(preview + 1f), "dark at 19:30 for every building id");
            Assert.That(open.Facade, Is.GreaterThan(preview + 5f), "the hut does light up before closing");
        }
    }
}
#endif
