#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using Mogul.Presentation.Lifts.CableCar;
using Mogul.Presentation.Lighting;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lighting;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// Night render of the detailed cable car (game-art-detail-cable-cars 5.4; spec cable-car-models): at 21:00 the base
    /// and top station, a tower and both cabins (closed and open doors) render the same warmth whatever night-light
    /// value they are given as with none (the placement-preview state, class None) and as without the night presenter
    /// (the build thumbnail state): no cable car mesh carries a window seed, so nothing lights up. Needs a graphics
    /// device.
    /// </summary>
    public sealed class CableCarNightLookTests
    {
        private DetailTestScene _scene;

        [TearDown]
        public void TearDown()
        {
            _scene?.Dispose();
            _scene = null;
            NightLightGlobals.Clear();
        }

        private static CableCarModelInfo Info => AssetDatabase.LoadAssetAtPath<CableCarModelInfo>(CableCarViewTests.InfoPath);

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

        [UnityTest]
        public IEnumerator CableCar_StationsTowerAndCabins_StayDarkAt2100_AsInThePreviewAndThumbnail()
        {
            DetailTestScene.RequireGraphics();
            _scene = new DetailTestScene(sunPitch: 30f, sunYaw: 200f, sunIntensity: 0.05f);
            RenderSettings.ambientLight = new Color(0.06f, 0.07f, 0.1f);
            var info = Info;
            Assert.IsNotNull(info);
            var origin = new float2(1000f, 200f);
            var length = 2400f;
            Func<float, float, float> ground = (x, z) => 1500f + math.max(0f, z - origin.y) * 0.5f;
            var line = new CableCarLine(CableCarCatalogue.CableCar150Id, origin, origin + new float2(0f, length),
                new[] { new CableCarTower(1200f, 40) });
            var view = CableCarView.CreatePreview(Mogul.Simulation.Terrain.MapProfile.Base, null, info, CableCarPath.Build(line, ground), ground);
            view.enabled = false;
            view.SetTowerLod(0);
            _scene.Own(view.gameObject);
            foreach (var r in view.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            Assert.IsEmpty(view.GetComponentsInChildren<Light>(true), "no lamp light on a cable car");
            var kit = info.Get(CableCarCatalogue.CableCar150Id);
            var at = view.BaseStation.transform.position + new Vector3(0f, 0f, -400f);
            var closed = _scene.Own(Object.Instantiate(kit.CabinDoorsClosed, at, Quaternion.identity));
            var open = _scene.Own(Object.Instantiate(kit.CabinDoorsOpen, at + new Vector3(30f, 0f, 0f), Quaternion.identity));
            // The top of the tower: the merged tower mesh's highest vertex over the tower's map position.
            var foot = view.TowerGround(0);
            var top = view.TowerMeshes[0].vertices.Where(v => new Vector2(v.x - foot.x, v.z - foot.z).sqrMagnitude < 25f).Max(v => v.y);
            var towers = view.GetComponentsInChildren<MeshRenderer>(true).First(r => r.name == "Towers_LOD0").transform;
            var head = towers.TransformPoint(new Vector3(foot.x, top, foot.z));
            var parts = new (string Name, GameObject Root, Bounds Bounds)[]
            {
                ("base station", view.BaseStation, BoundsOf(view.BaseStation)),
                ("top station", view.TopStation, BoundsOf(view.TopStation)),
                ("tower", view.gameObject, new Bounds(head + Vector3.down * 5f, new Vector3(18f, 18f, 18f))),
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

                Debug.Log($"[CableCarNight] {name} at 21:00: warmth with any light value up to {lit:0.0}, preview (class None) {preview:0.0}, " +
                          $"thumbnail {thumbnail:0.0}, luma {luma:0}");
                Assert.That(luma, Is.GreaterThan(0f), $"{name}: in the frame (moonlight and ambient)");
                Assert.That(lit - preview, Is.LessThan(1f), $"{name}: dark at 21:00, nothing lights up");
                Assert.That(Mathf.Abs(thumbnail - preview), Is.LessThan(1f), $"{name}: preview and thumbnail show nothing lit");
            }
        }
    }
}
#endif
