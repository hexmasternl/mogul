using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>Renders each base text style and checks it resolves to the bundled Barlow fonts.</summary>
    public sealed class TextStyleTests : MogulUiFixture
    {
        [UnityTest]
        public IEnumerator EachStyleUsesItsBundledFontAndSize()
        {
            Boot();
            yield return LoadMainMenu();

            var cases = new (string Style, string Font, float Size)[]
            {
                ("title", "BarlowCondensed-ExtraBold", 64),
                ("h1", "BarlowCondensed-Bold", 36),
                ("h2", "BarlowCondensed-SemiBold", 26),
                ("h3", "BarlowCondensed-SemiBold", 20),
                ("body", "Barlow-Regular", 16),
                ("label", "Barlow-Medium", 14),
                ("caption", "Barlow-Regular", 13),
            };

            var host = new VisualElement();
            Menu.Root.Q("content").Add(host);
            foreach (var (style, _, _) in cases)
            {
                var label = new Label(style) { name = "sample-" + style };
                label.AddToClassList(style);
                host.Add(label);
            }

            yield return Frames(2);

            foreach (var (style, font, size) in cases)
            {
                var label = host.Q<Label>("sample-" + style);
                var definition = label.resolvedStyle.unityFontDefinition;
                Assert.IsNotNull(definition.fontAsset, $"{style}: no font asset");
                Assert.AreEqual(font, definition.fontAsset.name, $"{style} font");
                Assert.AreEqual(size, label.resolvedStyle.fontSize, 0.01f, $"{style} size");
                Assert.Greater(label.layout.height, 0, $"{style} renders");
            }
        }
    }
}
