using System.Collections;
using System.Linq;
using Mogul.UI.Settings;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The HUD icons render as vector images and take their tint from the theme (game-player-hud 2.3).</summary>
    public sealed class HudIconRenderTests : HudFixture
    {
        private static readonly string[] Names =
        {
            "temperature", "top", "valley", "visitors", "skier", "warning", "info", "urgent", "dismiss",
            "slopes", "lifts", "accommodation", "services", "build",
        };

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        [UnityTest]
        public IEnumerator Icons_RenderAsVectors_AndRetintWithTheTheme()
        {
            yield return NewGame();
            var texture = UseClearedScreenSize(1280, 720);

            // A row of every icon at the top centre, on a pill, for the pictures.
            var row = new VisualElement { name = "icon-showcase" };
            row.AddToClassList("hud-pill__body");
            foreach (var name in Names)
            {
                var icon = new VisualElement { name = "showcase-" + name };
                icon.AddToClassList("hud-icon");
                icon.AddToClassList("hud-icon--" + name);
                row.Add(icon);
            }

            Hud.TopCentre.Add(row);
            yield return Frames(3);

            // Every icon that names a glyph (hud-icon--{name}); the notification line's icon slot has none while the
            // queue is empty, and gets its severity's class when a notification shows.
            var icons = HudRoot.Query(className: "hud-icon").Where(i => i.GetClasses().Any(c => c.StartsWith("hud-icon--"))).ToList();
            Assert.GreaterOrEqual(icons.Count, Names.Length + 6);
            foreach (var icon in icons)
            {
                var image = icon.resolvedStyle.backgroundImage;
                Assert.IsNotNull(image.vectorImage, $"{icon.name} {string.Join(" ", icon.GetClasses())} has no vector image");
            }

            var plain = row.Q("showcase-temperature");
            var warning = row.Q("showcase-warning");
            Assert.AreEqual(Hex("#3d5a7a"), plain.resolvedStyle.unityBackgroundImageTintColor, "Day ink-muted");
            Assert.AreEqual(Hex("#c42b1c"), Hud.Money.Warning.resolvedStyle.unityBackgroundImageTintColor, "Day invalid");
            Assert.Greater(plain.layout.width, 0f);
            Capture(texture, "hud-icons-day");

            App.Settings.Set(App.Settings.Current.WithTheme(Theme.Night));
            yield return Frames(2);
            Assert.AreEqual(Hex("#a9c0da"), plain.resolvedStyle.unityBackgroundImageTintColor, "Night ink-muted");
            Assert.AreEqual(Hex("#ff6b5b"), Hud.Money.Warning.resolvedStyle.unityBackgroundImageTintColor, "Night invalid");
            Capture(texture, "hud-icons-night");
            Assert.IsNotNull(warning.resolvedStyle.backgroundImage.vectorImage);
        }
    }
}
