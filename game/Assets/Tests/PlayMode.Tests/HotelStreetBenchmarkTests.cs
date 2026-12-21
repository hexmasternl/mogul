#if UNITY_EDITOR
using System.Collections;
using Mogul.Presentation.Buildings.Hotels;
using Mogul.Presentation.Lighting;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Lighting;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The frame-cost check of game-art-detail-hotels 3.4 on the shared <see cref="ModelVillageBenchmark"/>: a hotel
    /// street of 10 widest Medium and 2 widest Large hotels (both variants, both shapes, Heavy snow, each with its own
    /// night seed) on the Medium quality tier at 12:00 and 21:00 on 21 December. Both frames stay within the 4 ms
    /// buildings budget (look-and-feel §5) and the lit frame adds no draw calls. Writes
    /// Builds/TestResults/hotel-street-village.txt. Needs a graphics device.
    /// </summary>
    [Category("Slow")]
    public sealed class HotelStreetBenchmarkTests
    {
        public const double BuildingsBudgetMs = 4.0;

        private ModelVillageBenchmark _bench;
        private int _quality;

        [TearDown]
        public void TearDown()
        {
            _bench?.Dispose();
            _bench = null;
            QualitySettings.SetQualityLevel(_quality, true);
        }

        private static double Seconds(int hour) => NightLightPresenterTests.At(2026, 12, 21, hour, 0);

        private static HotelLayout Widest(HotelSize size, int i)
        {
            var design = HotelCatalogue.Get(size, i % 2 == 0 ? HotelVariant.Regular : HotelVariant.Luxurious);
            var shape = (i / 2) % 2 == 0 ? HotelShape.Straight : HotelShape.Angled;
            return new HotelLayout(design, shape, design.MaxSectionsPerWing, design.MaxSectionsPerWing);
        }

        [UnityTest]
        public IEnumerator HotelStreet_StaysWithinTheBuildingsBudget_AtNoonAndAt2100()
        {
            ModelVillageBenchmark.RequireGraphics();
            _quality = QualitySettings.GetQualityLevel();
            var medium = System.Array.IndexOf(QualitySettings.names, "Medium");
            if (medium >= 0)
            {
                QualitySettings.SetQualityLevel(medium, true);
            }

            var kit = HotelViewTests.Kit();
            var triangles = 0;
            var built = System.Diagnostics.Stopwatch.StartNew();
            _bench = new ModelVillageBenchmark("hotel-street") { Count = 12, PerRow = 4, Spacing = new Vector2(180f, 70f) };
            _bench.Setup((i, at) =>
            {
                var go = new GameObject($"Hotel {i}");
                go.transform.position = at;
                var view = go.AddComponent<HotelView>();
                view.Configure(kit, Widest(i < 10 ? HotelSize.Medium : HotelSize.Large, i));
                view.SetSnowLevelOverride(BuildingSnowLevel.Heavy);
                view.SetNightLights(NightLightRenderers.ValueOf(NightLightClass.Accommodation, NightLightRenderers.HotelFamily, i));
                triangles += view.Meshes.Triangles(view.Meshes.Body[0]) + view.Meshes.Triangles(view.Meshes.Cap[0]);
                return go;
            });
            built.Stop();

            yield return _bench.Measure("12-00", Seconds(12));
            yield return _bench.Measure("21-00", Seconds(21));
            _bench.Nights.Override = NightLightOverride.Off;
            yield return _bench.Measure("21-00-lights-off", Seconds(21), savePicture: false);
            _bench.Nights.Override = NightLightOverride.Auto;

            var noon = _bench["12-00"];
            var night = _bench["21-00"];
            var off = _bench["21-00-lights-off"];
            var summary = $"gpu-synced ms: 12:00 {noon.GpuMs:0.00}, 21:00 {night.GpuMs:0.00} (lights off {off.GpuMs:0.00}); " +
                          $"draw calls 12:00 {noon.DrawCalls}, 21:00 {night.DrawCalls}, 21:00 off {off.DrawCalls}; " +
                          $"LOD0 triangles incl. Heavy snow {triangles:N0}; assembly of 12 hotels {built.ElapsedMilliseconds} ms";
            Debug.Log($"[HotelStreet] {summary}");
            _bench.WriteReport("Hotels: 10 widest Medium + 2 widest Large, both variants and shapes, Heavy snow, Medium tier (game-art-detail-hotels 3.4)", new[] { summary });

            Assert.That(noon.GpuMs, Is.LessThanOrEqualTo(BuildingsBudgetMs), "12:00 within the buildings budget");
            Assert.That(night.GpuMs, Is.LessThanOrEqualTo(BuildingsBudgetMs), "21:00 within the buildings budget");
            Assert.That(night.DrawCalls, Is.EqualTo(off.DrawCalls), "the night look adds no draw calls");
            Assert.That(night.Lights, Is.EqualTo(noon.Lights), "no real-time lights added");
        }
    }
}
#endif
