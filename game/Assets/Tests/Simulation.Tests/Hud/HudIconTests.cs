using System.IO;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The HUD's placeholder icons (game-player-hud design §8, task 2.3): 24 px grid, 2 px strokes, white so USS tints
    /// them with a token, imported as UI Toolkit vector images, and every one used by HudIcons.uss.
    /// </summary>
    public sealed class HudIconTests
    {
        public static readonly string[] Names =
        {
            "temperature", "top", "valley", "visitors", "skier", "warning", "info", "urgent", "dismiss",
            "slopes", "lifts", "accommodation", "services", "build", "resort", "chevron", "settings", "save", "flatten", "sun", "moon", "ticket", "resort-value", "speed-pause", "speed-play", "speed-fast", "speed-faster", "speed-fastest", "research", "lock", "sky-partly", "sky-cloudy", "sky-fog", "sky-snow", "sky-rain", "wind", "finances", "reviews", "statistics", "road", "service-road", "home", "food-drink",
            "check", "cross",
        };

        private static string Folder => Path.Combine(ProjectPaths.MogulAssets, "Content", "UI", "Icons");

        private const string AssetFolder = "Assets/Mogul/Content/UI/Icons/";

        [Test]
        public void EveryIconExists_AndNoOthers()
        {
            var files = Directory.GetFiles(Folder, "*.svg").Select(Path.GetFileNameWithoutExtension).ToArray();
            CollectionAssert.AreEquivalent(Names, files);
        }

        [TestCaseSource(nameof(Names))]
        public void IconFollowsTheDrawingRule(string name)
        {
            var doc = XDocument.Load(Path.Combine(Folder, name + ".svg"));
            var root = doc.Root!;
            Assert.AreEqual("0 0 24 24", (string)root.Attribute("viewBox"), "24 px grid");
            Assert.AreEqual("24", (string)root.Attribute("width"));
            Assert.AreEqual("24", (string)root.Attribute("height"));

            var group = root.Elements().Single();
            Assert.AreEqual("g", group.Name.LocalName);
            Assert.AreEqual("2", (string)group.Attribute("stroke-width"), "2 px stroke");
            Assert.AreEqual("round", (string)group.Attribute("stroke-linecap"));

            foreach (var element in root.DescendantsAndSelf())
            {
                foreach (var colour in new[] { "fill", "stroke" }.Select(a => (string)element.Attribute(a)).Where(v => v != null))
                {
                    Assert.That(colour == "none" || colour == "#ffffff", $"{name}: {element.Name.LocalName} uses {colour}; draw white and tint from USS");
                }
            }
        }

        [TestCaseSource(nameof(Names))]
        public void IconImportsAsAVectorImage(string name)
        {
            var image = AssetDatabase.LoadAssetAtPath<VectorImage>(AssetFolder + name + ".svg");
            Assert.IsNotNull(image, $"{name}.svg is not imported as a UI Toolkit vector image");
            Assert.AreEqual(24f, image.width, 0.01f);
            Assert.AreEqual(24f, image.height, 0.01f);
        }

        [Test]
        public void HudIconsStylesheetUsesEveryIcon()
        {
            var uss = File.ReadAllText(Path.Combine(ProjectPaths.MogulAssets, "UI", "Hud", "HudIcons.uss"));
            foreach (var name in Names)
            {
                StringAssert.Contains($".hud-icon--{name} {{", uss);
                StringAssert.Contains($"Icons/{name}.svg", uss);
            }
        }
    }
}
