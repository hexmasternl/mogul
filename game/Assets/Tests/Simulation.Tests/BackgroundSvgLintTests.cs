using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Mogul.Editor.Tokens;
using Mogul.UI.MainMenu;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests
{
    /// <summary>
    /// Spec main-menu-background, "Art follows the design system" and "Layered vector scene": the background SVGs
    /// use the shared artboard, a conservative element subset the importer handles, and token colours only.
    /// </summary>
    public sealed class BackgroundSvgLintTests
    {
        private const string ViewBox = "0 0 2560 1280";

        private static readonly HashSet<string> AllowedElements = new()
        {
            "svg", "g", "path", "rect", "circle", "ellipse", "polygon",
            "linearGradient", "radialGradient", "stop", "defs", "clipPath",
        };

        private static readonly string[] ColourAttributes = { "fill", "stroke", "stop-color", "color" };
        private static readonly Regex HexColour = new("#[0-9a-fA-F]{3,8}\\b");
        private static readonly Regex UrlReference = new(@"^url\(#[\w-]+\)$");

        private static string BackgroundFolder =>
            Path.Combine(ProjectPaths.MogulAssets, "Content", "UI", "MainMenu", "Background");

        /// <summary>Every Day and Night colour value in design-system/tokens.json, lower case.</summary>
        private static HashSet<string> TokenColours()
        {
            var colours = (JObject)JObject.Parse(File.ReadAllText(TokenStylesheetGenerator.TokensJsonPath))["color"];
            return new HashSet<string>(colours!.Properties()
                .SelectMany(p => new[] { (string)p.Value["day"], (string)p.Value["night"] })
                .Select(c => c.ToLowerInvariant()));
        }

        /// <summary>Problems with one SVG document; empty when it follows every rule.</summary>
        public static List<string> Check(string svgText, ISet<string> allowedColours)
        {
            var problems = new List<string>();
            XDocument doc;
            try
            {
                doc = XDocument.Parse(svgText);
            }
            catch (Exception e)
            {
                problems.Add("not valid XML: " + e.Message);
                return problems;
            }

            var root = doc.Root!;
            if (root.Name.LocalName != "svg")
            {
                problems.Add("root element is not <svg>");
            }

            if ((string)root.Attribute("viewBox") != ViewBox)
            {
                problems.Add($"viewBox is '{(string)root.Attribute("viewBox")}', expected '{ViewBox}'");
            }

            foreach (var element in doc.Descendants())
            {
                var name = element.Name.LocalName;
                if (!AllowedElements.Contains(name))
                {
                    problems.Add($"element <{name}> is not allowed");
                }

                if (element.Attribute("style") != null || element.Attribute("class") != null)
                {
                    problems.Add($"<{name}> uses CSS (style/class); use presentation attributes");
                }

                foreach (var attribute in ColourAttributes.Select(a => element.Attribute(a)).Where(a => a != null))
                {
                    var value = attribute!.Value.Trim();
                    if (value == "none" || UrlReference.IsMatch(value))
                    {
                        continue;
                    }

                    if (!HexColour.IsMatch(value) || HexColour.Match(value).Value != value)
                    {
                        problems.Add($"<{name} {attribute.Name}=\"{value}\"> is not a hex token colour");
                    }
                    else if (!allowedColours.Contains(value.ToLowerInvariant()))
                    {
                        problems.Add($"<{name} {attribute.Name}=\"{value}\"> is not a design-system token colour");
                    }
                }
            }

            // Hex colours anywhere else (e.g. inside other attributes) are just as much a literal.
            foreach (Match m in HexColour.Matches(svgText))
            {
                if (!allowedColours.Contains(m.Value.ToLowerInvariant()))
                {
                    problems.Add($"colour {m.Value} is not a design-system token colour");
                }
            }

            return problems.Distinct().ToList();
        }

        private static string[] LayerNames(string variant) =>
            Directory.GetFiles(Path.Combine(BackgroundFolder, variant), "*.svg")
                .Select(Path.GetFileNameWithoutExtension)
                .OrderBy(n => n, StringComparer.Ordinal)
                .ToArray();

        [Test]
        public void DayAndNightHaveTheSameLayersAsTheMotionTable()
        {
            var expected = ParallaxMotion.Layers.Select(l => l.Name).ToArray();
            Assert.GreaterOrEqual(expected.Length, 6);
            CollectionAssert.AreEqual(expected, LayerNames("Day"), "Day layers");
            CollectionAssert.AreEqual(expected, LayerNames("Night"), "Night layers");
        }

        [Test]
        public void EveryLayerFollowsTheSvgRules()
        {
            var colours = TokenColours();
            var files = Directory.GetFiles(BackgroundFolder, "*.svg", SearchOption.AllDirectories);
            Assert.IsNotEmpty(files);
            var failures = files
                .SelectMany(f => Check(File.ReadAllText(f), colours).Select(p => $"{Path.GetFileName(Path.GetDirectoryName(f))}/{Path.GetFileName(f)}: {p}"))
                .ToList();
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [Test]
        public void LintCatchesAFilter()
        {
            const string svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 2560 1280\">" +
                               "<defs><filter id=\"blur\"/></defs><rect width=\"10\" height=\"10\" fill=\"#ffffff\"/></svg>";
            Assert.That(Check(svg, TokenColours()), Has.Some.Contains("<filter>"));
        }

        [Test]
        public void LintCatchesANonTokenColour()
        {
            const string svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 2560 1280\">" +
                               "<rect width=\"10\" height=\"10\" fill=\"#123456\"/></svg>";
            Assert.That(Check(svg, TokenColours()), Has.Some.Contains("#123456"));
        }

        [Test]
        public void LintCatchesNamedColoursCssAndAWrongArtboard()
        {
            const string svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 100 100\">" +
                               "<rect width=\"10\" height=\"10\" fill=\"red\" style=\"opacity:.5\"/></svg>";
            var problems = Check(svg, TokenColours());
            Assert.That(problems, Has.Some.Contains("viewBox"));
            Assert.That(problems, Has.Some.Contains("red"));
            Assert.That(problems, Has.Some.Contains("CSS"));
        }
    }
}
