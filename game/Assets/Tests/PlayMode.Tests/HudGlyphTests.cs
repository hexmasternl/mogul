using System.Collections;
using System.IO;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The HUD's figures draw with real glyphs in Barlow (game-player-hud task 1.3): U+2212 and the degree sign are
    /// in the bundled fonts, so HudFormat keeps the real minus. Also writes Logs/hud-glyphs.png to look at.
    /// </summary>
    public sealed class HudGlyphTests : MogulUiFixture
    {
        private static readonly string[] Samples =
        {
            HudFormat.Temperature(-4f), HudFormat.Taler(-3_200), HudFormat.SnowDepth(114f),
            HudFormat.DateTime(System.DayOfWeek.Wednesday, 30, 9, 23, 59),
        };

        [UnityTest]
        public IEnumerator FiguresUseRealGlyphs_InEveryBarlowWeightTheHudUses()
        {
            Boot();
            yield return LoadMainMenu();
            var texture = UseScreenSize(960, 540);

            var host = new VisualElement { name = "glyph-samples" };
            host.style.position = Position.Absolute;
            host.style.left = 0;
            host.style.top = 0;
            host.style.right = 0;
            host.style.bottom = 0;
            host.AddToClassList("screen");
            host.style.paddingLeft = 40;
            host.style.paddingTop = 40;
            foreach (var style in new[] { "figure", "label", "caption", "body" })
            {
                foreach (var text in Samples)
                {
                    var label = new Label(text);
                    label.AddToClassList(style);
                    host.Add(label);
                }
            }

            Menu.Root.Add(host);
            yield return Frames(3);

            foreach (var label in host.Query<Label>().ToList())
            {
                var font = label.resolvedStyle.unityFontDefinition.fontAsset;
                Assert.IsNotNull(font, label.text);
                StringAssert.StartsWith("Barlow", font.name);
                Assert.IsTrue(font.HasCharacters(label.text, out uint[] missing, false, true),
                    $"{font.name} lacks {string.Join(", ", missing ?? new uint[0])} in '{label.text}'");
                Assert.Greater(label.layout.width, 0f, label.text);
            }

            // A picture for a person to check (no tofu boxes).
            yield return null; // WaitForEndOfFrame does not run in batch mode; the panel has rendered by the next frame
            var previous = RenderTexture.active;
            RenderTexture.active = texture;
            var image = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            image.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "hud-glyphs.png"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, image.EncodeToPNG());
            Object.Destroy(image);
            host.RemoveFromHierarchy();
        }
    }
}
