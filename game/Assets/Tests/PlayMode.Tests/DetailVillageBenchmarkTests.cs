#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Mogul.Presentation.Detail;
using Mogul.Presentation.Lighting;
using Mogul.Simulation.Lighting;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The cost of the detail material (game-art-detail-foundation 5.2, design D8 and Risks): a village of 200
    /// DetailSample huts (accommodation, lodging family) on Mogul/PaletteDetail, the same village with the normal map
    /// off (the Low switch) and the same model with its materials swapped to Mogul/Palette and BuildingRoof_Moderate,
    /// each at noon and 20:30. The detail village draws no more draw calls and set-pass calls than the palette one,
    /// and stays inside the 4 ms buildings budget on Medium. The variants run interleaved over two rounds and the best
    /// round counts. Reports go to Builds/TestResults/detail-sample-compare.txt and
    /// detail-sample{,-low,-palette}-village.txt (last round). Slow; needs a graphics device.
    /// </summary>
    [Category("Slow")]
    public sealed class DetailVillageBenchmarkTests
    {
        public const string PaletteMaterialPath = "Assets/Mogul/Content/Materials/MogulPalette.mat";
        public const string PaletteRoofMaterialPath = "Assets/Mogul/Content/Materials/BuildingRoof_Moderate.mat";

        /// <summary>The frame budget of the buildings on Medium (docs/look-and-feel.md §5), in ms.</summary>
        public const double BuildingsBudgetMs = 4.0;

        private ModelVillageBenchmark _bench;

        [TearDown]
        public void TearDown()
        {
            _bench?.Dispose();
            _bench = null;
            DetailQuality.Apply();
        }

        private static double Seconds(int year, int month, int day, int hour, int minute) => NightLightPresenterTests.At(year, month, day, hour, minute);

        private static GameObject PaletteVersion(GameObject detailSample)
        {
            var palette = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);
            var roof = AssetDatabase.LoadAssetAtPath<Material>(PaletteRoofMaterialPath);
            Assert.IsNotNull(palette, PaletteMaterialPath);
            Assert.IsNotNull(roof, PaletteRoofMaterialPath);
            foreach (var r in detailSample.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials = r.sharedMaterials
                    .Select(m => m == null ? null : m.shader.name == "Mogul/SnowLitDetail" ? roof : m.shader.name == "Mogul/PaletteDetail" ? palette : m)
                    .ToArray();
            }

            return detailSample;
        }

        private static readonly (string Name, bool Palette, bool Low, string Title)[] Variants =
        {
            ("detail-sample-palette", true, false, "DetailSample on Mogul/Palette; UV1 is Detail metres, not a seed: glazing glow differs, the cost does not"),
            ("detail-sample", false, false, "DetailSample on Mogul/PaletteDetail"),
            ("detail-sample-low", false, true, "DetailSample on Mogul/PaletteDetail, normal map off (_MOGUL_DETAIL_LOW)"),
        };

        public const string NoonLabel = "12-00";
        public const string NightLabel = "2026-11-01-20-30";

        /// <summary>Rounds over all variants, interleaved; per variant and time the round with the lowest GPU-synced time counts.</summary>
        public const int Rounds = 2;

        public static string ComparePath => Path.Combine(ModelVillageBenchmark.RepositoryRoot, "Builds", "TestResults", "detail-sample-compare.txt");

        private IEnumerator Run(string name, bool palette, bool low, string title)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(DetailSamplePlayTests.ModelPath);
            Assert.IsNotNull(asset, DetailSamplePlayTests.ModelPath);
            Shader.SetKeyword(GlobalKeyword.Create(DetailQuality.LowKeyword), low);
            _bench = new ModelVillageBenchmark(name);
            var spawn = ModelVillageBenchmark.PrefabVillage(asset, NightLightClass.Accommodation, NightLightRenderers.LodgingFamily);
            _bench.Setup((i, at) => palette ? PaletteVersion(spawn(i, at)) : spawn(i, at));
            yield return _bench.Measure(NoonLabel, Seconds(2026, 12, 21, 12, 0));
            yield return _bench.Measure(NightLabel, Seconds(2026, 11, 1, 20, 30));
            _bench.WriteReport($"{title} (game-art-detail-foundation 5.2)");
        }

        [UnityTest]
        public IEnumerator DetailVillage_NoMoreDrawsThanPalette_InsideBudget()
        {
            ModelVillageBenchmark.RequireGraphics();

            // GPU-synced times on a laptop GPU swing with clocks and other load: interleave the variants and keep the best.
            var best = new Dictionary<(string, string), ModelVillageBenchmark.Sample>();
            for (var round = 0; round < Rounds; round++)
            {
                foreach (var (name, palette, low, title) in Variants)
                {
                    yield return Run(name, palette, low, title);
                    foreach (var s in _bench.Samples)
                    {
                        if (!best.TryGetValue((name, s.Label), out var b) || s.GpuMs < b.GpuMs)
                        {
                            best[(name, s.Label)] = s;
                        }
                    }

                    _bench.Dispose();
                    _bench = null;
                }
            }

            var text = new StringBuilder();
            text.AppendLine($"DetailSample village, Mogul/PaletteDetail against Mogul/Palette (game-art-detail-foundation 5.2), best of {Rounds} rounds");
            text.AppendLine($"200 copies, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}, {SystemInfo.graphicsDeviceType}, {SystemInfo.graphicsDeviceName}");
            text.AppendLine("variant\t" + ModelVillageBenchmark.Header);
            foreach (var ((name, _), s) in best.OrderBy(p => p.Key.Item1).ThenBy(p => p.Key.Item2))
            {
                text.AppendLine($"{name}\t{s.Row}");
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ComparePath));
            File.WriteAllText(ComparePath, text.ToString());
            Debug.Log($"[Village] detail-sample compare\n{text}");

            foreach (var label in new[] { NoonLabel, NightLabel })
            {
                var detail = best[("detail-sample", label)];
                var plain = best[("detail-sample-palette", label)];
                Assert.That(detail.DrawCalls, Is.LessThanOrEqualTo(plain.DrawCalls), $"{label}: no more draw calls than Mogul/Palette");
                Assert.That(detail.SetPass, Is.LessThanOrEqualTo(plain.SetPass), $"{label}: no more set-pass calls than Mogul/Palette");
                Assert.That(detail.GpuMs, Is.LessThan(BuildingsBudgetMs), $"{label}: frame of 200 detail huts inside the buildings budget");
            }
        }
    }
}
#endif
