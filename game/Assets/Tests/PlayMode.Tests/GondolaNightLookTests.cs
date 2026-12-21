#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Mogul.Presentation.Lifts.Gondola;
using Mogul.Presentation.Lighting;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lighting;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// Night render of the detailed gondola (game-art-detail-gondolas 4.1, design D8; spec gondola-models "Dark at
    /// night"): at 21:00 the base, top and mid-station, a tower and both cabins (closed and open doors) render the same
    /// warmth whatever night-light value they are given as with none (the placement-preview state, class None) and as
    /// without the night presenter (the build thumbnail state): no gondola mesh carries a window seed, so nothing lights
    /// up. The gondola build tool's preview draws only the station levellings on the ground (GondolaLevellingPreview), no
    /// model. Needs a graphics device.
    /// </summary>
    public sealed class GondolaNightLookTests
    {
        private DetailTestScene _scene;

        [TearDown]
        public void TearDown()
        {
            _scene?.Dispose();
            _scene = null;
            NightLightGlobals.Clear();
        }

        private static GondolaLiftModelInfo Info => AssetDatabase.LoadAssetAtPath<GondolaLiftModelInfo>("Assets/Mogul/Content/Prefabs/Lifts/Gondola/GondolaLiftModelInfo.asset");

        private static void NineInTheEvening() =>
            Shader.SetGlobalVector(NightLightGlobals.Sun, NightLightGlobals.SunVector(-12f, 9f)); // 21:00, after dark

        private static void PushNight() =>
            NightLightGlobals.PushTuning(NightLightTuning.Default, NightLightSettings.Gold, NightLightSettings.DefaultIntensity,
                NightLightSettings.DefaultIntensity);

        private float Warmth(Bounds bounds, out float luma)
        {
            var pixels = _scene.Render(bounds, new Vector3(0.3f, -0.35f, 1f), 192, 0.8f);
            luma = DetailTestScene.Luma(pixels).Sum();
            return pixels.Sum(c => Mathf.Max(0, c.r - c.b) / 255f);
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

        /// <summary>A cabin LOD0 drawn like the cabin drawer: palette, roof, glass and body (palette detail) submeshes.</summary>
        private GameObject SpawnCabin(GondolaLiftModelInfo info, GondolaLiftModelInfo.Kit kit, GondolaDoorPose doors, Vector3 at)
        {
            var go = _scene.Own(new GameObject($"Cabin {kit.TypeId} {doors}"));
            go.transform.position = at;
            var mesh = kit.Cabin(doors, 0);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var materials = new Material[mesh.subMeshCount];
            for (var s = 0; s < materials.Length; s++)
            {
                materials[s] = s == kit.RoofSubmesh ? info.Roof : s == kit.WindowSubmesh ? info.Glass : info.Palette;
            }

            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        [UnityTest]
        public IEnumerator Gondola_StationsTowersAndCabins_StayDarkAt2100_AsInThePreviewAndThumbnail()
        {
            DetailTestScene.RequireGraphics();
            _scene = new DetailTestScene(sunPitch: 30f, sunYaw: 200f, sunIntensity: 0.05f);
            RenderSettings.ambientLight = new Color(0.06f, 0.07f, 0.1f);
            var info = Info;
            Assert.IsNotNull(info);
            var lift = GondolaSandboxReview.Longest();
            var view = GondolaLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, info, lift);
            view.enabled = false;
            view.SetTowerLod(0);
            _scene.Own(view.gameObject);
            foreach (var r in view.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            Assert.IsEmpty(view.GetComponentsInChildren<Light>(true), "no lamp light on a gondola");

            var kit = info.Get(lift.Type.Id);
            var origin = view.BaseStation.transform.position + new Vector3(0f, 0f, -400f);
            var closed = SpawnCabin(info, kit, GondolaDoorPose.Closed, origin);
            var open = SpawnCabin(info, kit, GondolaDoorPose.Open, origin + new Vector3(30f, 0f, 0f));
            // The top of one tower: the merged tower mesh's highest vertex over the tower's map position (the mesh is in
            // the view's map space, the view root carries the world offset).
            var ground = view.TowerGround(lift.Line.Towers.Count / 2);
            var top = view.TowerMeshes[0].vertices.Where(v => new Vector2(v.x - ground.x, v.z - ground.z).sqrMagnitude < 9f).Max(v => v.y);
            var towers = view.GetComponentsInChildren<MeshRenderer>(true).First(r => r.name == "Towers_LOD0").transform;
            var head = towers.TransformPoint(new Vector3(ground.x, top, ground.z));
            var parts = new (string Name, GameObject Root, Bounds Bounds)[]
            {
                ("base station", view.BaseStation, BoundsOf(view.BaseStation)),
                ("top station", view.TopStation, BoundsOf(view.TopStation)),
                ("mid-station", view.MidStation, BoundsOf(view.MidStation)),
                ("tower", view.gameObject, new Bounds(head + Vector3.down * 4f, new Vector3(14f, 14f, 14f))),
                ("closed cabin", closed, BoundsOf(closed)),
                ("open cabin", open, BoundsOf(open)),
            };
            yield return null;

            NineInTheEvening();
            PushNight();
            foreach (var (name, root, bounds) in parts)
            {
                NightLightRenderers.Apply(root, 0u);
                var preview = Warmth(bounds, out var luma);
                var lit = 0f;
                foreach (var lightClass in new[] { NightLightClass.Accommodation, NightLightClass.ValleyVenue, NightLightClass.ValleyDancing, NightLightClass.MountainVenue })
                {
                    for (var id = 1; id <= 12; id++)
                    {
                        NightLightRenderers.Apply(root, NightLightRenderers.ValueOf(lightClass, NightLightRenderers.LodgingFamily, id));
                        lit = Mathf.Max(lit, Warmth(bounds, out _));
                    }
                }

                NightLightGlobals.Clear(); // build thumbnails render without the night presenter
                var thumbnail = Warmth(bounds, out _);
                NineInTheEvening();
                PushNight();
                NightLightRenderers.Apply(root, 0u);

                Debug.Log($"[GondolaNight] {name} at 21:00: warmth with any light value up to {lit:0.0}, preview (class None) {preview:0.0}, " +
                          $"thumbnail {thumbnail:0.0}, luma {luma:0}");
                Assert.That(luma, Is.GreaterThan(0f), $"{name}: in the frame (moonlight and ambient)");
                Assert.That(lit - preview, Is.LessThan(1f), $"{name}: dark at 21:00, nothing lights up");
                Assert.That(Mathf.Abs(thumbnail - preview), Is.LessThan(1f), $"{name}: preview and thumbnail show nothing lit");
            }
        }
    }
}
#endif
