using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The re-exported accommodation and food and drink models carry the night-light window seed in UV2 on their
    /// glazing and nowhere else (game-play-building-night-lights tasks 2.1/2.2).
    /// </summary>
    public sealed class NightLightGlazingImportTests
    {
        private const string Buildings = "Assets/Mogul/Content/Models/Buildings/";

        /// <summary>The palette cell of the "glass" swatch (index 20: column 4, row 2).</summary>
        private static readonly Vector2 Glass = new Vector2(4.5f / 8f, 2.5f / 8f);

        private static string[] Models(string folder, string prefix) =>
            AssetDatabase.FindAssets("t:Model", new[] { Buildings + folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => System.IO.Path.GetFileName(p).StartsWith(prefix))
                .ToArray();

        private static readonly string[] Glazed =
            Models("Apartments", "Apartment_")
                .Concat(Models("Hotels", "Hotel_"))
                .Concat(Models("Lodging", "Lodging_"))
                .Concat(Models("FoodAndDrink", "Venue_").Where(p => !p.Contains("Disco") && !p.Contains("Nightclub")
                    // no glass at all (game-play-food-drink-catalogue-expansion): nothing to tag
                    && !p.Contains("SchnappsHuette") && !p.Contains("IglooBar") && !p.Contains("KaraokeBar")))
                .ToArray();

        [Test]
        public void ThereAreModelsToCheck() => Assert.That(Glazed.Length, Is.GreaterThanOrEqualTo(8 + 10 + 9 + 9));

        [TestCaseSource(nameof(Glazed))]
        public void GlazingCarriesASeed_WallsDoNot(string path)
        {
            var meshes = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToArray();
            Assert.That(meshes, Is.Not.Empty);
            var tagged = 0;
            var untagged = 0;
            foreach (var mesh in meshes)
            {
                var uv = new System.Collections.Generic.List<Vector2>();
                var uv2 = new System.Collections.Generic.List<Vector2>();
                mesh.GetUVs(0, uv);
                // Converted models (game-art-detail-foundation D1) carry the AO colour and the Detail UV in set 1:
                // their seed moves to set 2.
                mesh.GetUVs(mesh.colors.Length > 0 ? 2 : 1, uv2);
                if (uv2.Count == 0)
                {
                    continue;
                }

                for (var i = 0; i < uv.Count; i++)
                {
                    var glass = (uv[i] - Glass).sqrMagnitude < 1e-5f;
                    if (glass)
                    {
                        Assert.That(uv2[i].x, Is.GreaterThan(0f).And.LessThanOrEqualTo(1f), $"{mesh.name} glazing vertex {i}");
                        tagged++;
                    }
                    else
                    {
                        // Off the glazing only lit kit parts (lantern glass, light pools: game-art-detail-night-look) carry
                        // a seed, never as a window.
                        var kind = Mogul.Simulation.Lighting.NightLightRules.Decode(uv2[i].x, uv2[i].y, out _);
                        Assert.That(kind == Mogul.Simulation.Lighting.NightPartKind.None || kind == Mogul.Simulation.Lighting.NightPartKind.Entrance
                            || kind == Mogul.Simulation.Lighting.NightPartKind.Pool, $"{mesh.name} non-glazing vertex {i}: {kind}");
                        untagged++;
                    }
                }
            }

            Assert.That(tagged, Is.GreaterThan(0), "tagged glazing");
            Assert.That(untagged, Is.GreaterThan(0), "untagged walls");
        }
    }
}
