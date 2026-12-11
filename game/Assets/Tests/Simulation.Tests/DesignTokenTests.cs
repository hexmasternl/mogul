using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Mogul.Editor.Tokens;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests
{
    /// <summary>
    /// Keeps design-system/tokens.json, mogul-design.md and the generated mogul-tokens.uss in step.
    /// </summary>
    public sealed class DesignTokenTests
    {
        // ``| `token` | value | value | ...`` — the only row shape read from the design document.
        private static readonly Regex TokenRow = new(@"^\|\s*`(?<token>[a-z0-9-]+)`\s*\|(?<cells>.*)\|\s*$");
        private static readonly Regex Code = new(@"`(?<value>[^`]*)`");

        private static string Markdown => File.ReadAllText(TokenStylesheetGenerator.DesignDocumentPath);
        private static JObject Tokens => JObject.Parse(File.ReadAllText(TokenStylesheetGenerator.TokensJsonPath));

        /// <summary>Token rows of the table that follows <paramref name="heading"/>, as token → backticked cells.</summary>
        private static Dictionary<string, string[]> ReadTable(string heading)
        {
            var rows = new Dictionary<string, string[]>();
            var lines = Markdown.Replace("\r", string.Empty).Split('\n');
            var start = System.Array.FindIndex(lines, l => l.Trim() == heading);
            Assert.GreaterOrEqual(start, 0, $"Heading '{heading}' not found in mogul-design.md");

            var inTable = false;
            for (var i = start + 1; i < lines.Length && !lines[i].StartsWith("## "); i++)
            {
                var match = TokenRow.Match(lines[i]);
                if (match.Success)
                {
                    inTable = true;
                    var cells = match.Groups["cells"].Value.Split('|')
                        .Select(c => Code.Match(c))
                        .Where(m => m.Success)
                        .Select(m => m.Groups["value"].Value)
                        .ToArray();
                    rows[match.Groups["token"].Value] = cells;
                }
                else if (inTable && !lines[i].StartsWith("|"))
                {
                    break; // first table after the heading ends
                }
            }

            return rows;
        }

        private static void AssertThemed(string heading, string group)
        {
            var doc = ReadTable(heading);
            var json = (JObject)Tokens[group];
            CollectionAssert.AreEquivalent(doc.Keys, json!.Properties().Select(p => p.Name), $"{group} token names");
            foreach (var (token, cells) in doc)
            {
                Assert.AreEqual(cells[0], (string)json[token]!["day"], $"{group}.{token} Day");
                Assert.AreEqual(cells[1], (string)json[token]!["night"], $"{group}.{token} Night");
            }
        }

        private static void AssertPlain(string heading, string group)
        {
            var doc = ReadTable(heading);
            var json = (JObject)Tokens[group];
            CollectionAssert.AreEquivalent(doc.Keys, json!.Properties().Select(p => p.Name), $"{group} token names");
            foreach (var token in doc.Keys)
            {
                // Plain values are not backticked in the doc; read the raw value column.
                Assert.AreEqual(RawValue(heading, token), (string)json[token], $"{group}.{token}");
            }
        }

        private static string RawValue(string heading, string token)
        {
            var lines = Markdown.Replace("\r", string.Empty).Split('\n');
            var start = System.Array.FindIndex(lines, l => l.Trim() == heading);
            var row = lines.Skip(start).First(l => l.StartsWith($"| `{token}` |"));
            return row.Split('|')[2].Trim();
        }

        [Test] public void ColoursMatchDesignDocument() => AssertThemed("## Colour tokens", "color");
        [Test] public void ShadowsMatchDesignDocument() => AssertThemed("## Shadow", "shadow");
        [Test] public void SpacingMatchesDesignDocument() => AssertPlain("## Spacing", "space");
        [Test] public void RadiiMatchDesignDocument() => AssertPlain("## Radius", "radius");
        [Test] public void SizesMatchDesignDocument() => AssertPlain("## Sizes (touch)", "size");
        [Test] public void CarPaletteMatchesDesignDocument() => AssertThemed("## Car palette", "car");
        [Test] public void SceneColoursMatchDesignDocument() => AssertThemed("## Scene colours", "scene");

        [Test]
        public void ThePresentationsSceneColours_AreTheTokensDayValues()
        {
            var scene = (JObject)Tokens["scene"];
            Assert.AreEqual((string)scene["road-surface"]["day"], Mogul.Presentation.Infrastructure.SceneColours.RoadSurfaceHex);
            Assert.AreEqual((string)scene["road-bank"]["day"], Mogul.Presentation.Infrastructure.SceneColours.RoadBankHex);
            Assert.AreEqual((string)scene["road-post"]["day"], Mogul.Presentation.Infrastructure.SceneColours.RoadPostHex);
            var cars = ((JObject)Tokens["car"]).Properties().Select(p => (string)p.Value["day"]).ToArray();
            CollectionAssert.AreEqual(cars, Mogul.Presentation.Infrastructure.SceneColours.CarHex, "the car palette, in token order");
        }

        [Test]
        public void TheCarPalette_HasTheTuningsColourCount()
        {
            Assert.AreEqual(Mogul.Simulation.Infrastructure.InfrastructureTuning.CarPaletteSize, ((JObject)Tokens["car"]).Count, "game-play-main-road-cars D5");
            Assert.GreaterOrEqual(Mogul.Simulation.Infrastructure.InfrastructureTuning.CarPaletteSize, 6);
        }

        [Test]
        public void FontFamiliesMatchDesignDocument()
        {
            var doc = ReadTable("## Typography");
            var json = (JObject)Tokens["font"];
            foreach (var family in new[] { "display", "body" })
            {
                Assert.AreEqual(doc[family][0], (string)json![family], $"font.{family}");
            }
        }

        [Test]
        public void TheRoadsOverlayTokens_AreThemed_AndRoadStandsOutAgainstSnow()
        {
            var colours = (JObject)Tokens["color"];
            foreach (var token in new[] { "road", "service-road", "overlay-dim" })
            {
                foreach (var theme in new[] { "day", "night" })
                {
                    Assert.IsNotNull(colours[token]?[theme], $"{token} {theme} (game-ui-roads-overlay 1.1)");
                }
            }

            foreach (var theme in new[] { "day", "night" })
            {
                var contrast = Contrast((string)colours["road"]![theme], (string)colours["snow"]![theme]);
                Assert.GreaterOrEqual(contrast, 3.0, $"road against snow ({theme}): {contrast:0.00}:1");
            }
        }

        /// <summary>WCAG contrast ratio of two <c>#rrggbb</c> colours.</summary>
        private static double Contrast(string a, string b)
        {
            var la = Luminance(a);
            var lb = Luminance(b);
            return (System.Math.Max(la, lb) + 0.05) / (System.Math.Min(la, lb) + 0.05);
        }

        private static double Luminance(string hex)
        {
            var rgb = System.Convert.ToUInt32(hex.TrimStart('#'), 16);
            double Channel(int shift)
            {
                var c = ((rgb >> shift) & 0xff) / 255.0;
                return c <= 0.03928 ? c / 12.92 : System.Math.Pow((c + 0.055) / 1.055, 2.4);
            }

            return 0.2126 * Channel(16) + 0.7152 * Channel(8) + 0.0722 * Channel(0);
        }

        [Test]
        public void ParserReadsTheColourTable()
        {
            // Guards against the parser silently matching nothing after a layout change in the doc.
            var colours = ReadTable("## Colour tokens");
            Assert.AreEqual(25, colours.Count); // 20 base colours, the two build card overlays and the three roads overlay colours
            CollectionAssert.AreEqual(new[] { "#1f5fa8", "#5aa2e6" }, colours["brand"].Take(2));
        }

        [Test]
        public void CommittedStylesheetMatchesGeneratorOutput()
        {
            var expected = TokenStylesheetGenerator.Generate(File.ReadAllText(TokenStylesheetGenerator.TokensJsonPath));
            var actual = File.ReadAllText(TokenStylesheetGenerator.StylesheetFullPath);
            Assert.AreEqual(expected, actual,
                "mogul-tokens.uss is out of date: run Mogul > Generate UI tokens and commit the result");
        }

        [Test]
        public void GeneratorIsStable()
        {
            var json = File.ReadAllText(TokenStylesheetGenerator.TokensJsonPath);
            Assert.AreEqual(TokenStylesheetGenerator.Generate(json), TokenStylesheetGenerator.Generate(json));
        }

        [Test]
        public void StylesheetDefinesEveryTokenForBothThemes()
        {
            var uss = TokenStylesheetGenerator.Generate(File.ReadAllText(TokenStylesheetGenerator.TokensJsonPath));
            var parts = uss.Split(new[] { ".theme-night" }, System.StringSplitOptions.None);
            Assert.AreEqual(2, parts.Length);
            var tokens = Tokens;

            foreach (var colour in ((JObject)tokens["color"])!.Properties())
            {
                StringAssert.Contains($"--color-{colour.Name}: {colour.Value["day"]};", parts[0]);
                StringAssert.Contains($"--color-{colour.Name}: {colour.Value["night"]};", parts[1]);
            }

            foreach (var group in new[] { "space", "radius" })
            {
                foreach (var token in ((JObject)tokens[group])!.Properties())
                {
                    StringAssert.Contains($"--{token.Name}: {token.Value};", parts[0]);
                }
            }

            foreach (var size in ((JObject)tokens["size"])!.Properties())
            {
                StringAssert.Contains($"--size-{size.Name}: {size.Value};", parts[0]);
            }

            StringAssert.Contains("--shadow-panel:", parts[0]);
            StringAssert.Contains("--shadow-panel:", parts[1]);
        }
    }
}
