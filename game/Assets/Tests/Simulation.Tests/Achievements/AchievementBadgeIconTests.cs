using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Mogul.Simulation.Achievements;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace Mogul.Tests.Achievements
{
    /// <summary>
    /// The badge art of the launch set (game-play-achievements task 4.4): the shared frame, one line icon per achievement
    /// and the "?" of a hidden one, each imported as a vector image and wired in the panel's style sheet.
    /// </summary>
    public sealed class AchievementBadgeIconTests
    {
        private const string Folder = "Assets/Mogul/Content/UI/Icons/Achievements";
        private const string StyleSheet = "Assets/Mogul/UI/MainMenu/AchievementsPanel.uss";

        private static string[] IconIds() =>
            AchievementCatalogue.All.Select(a => a.IconId).Append(AchievementCatalogue.HiddenIconId).Distinct().ToArray();

        [Test]
        public void EveryAchievement_AndTheHiddenBadge_HasAVectorIcon()
        {
            foreach (var id in IconIds())
            {
                var path = $"{Folder}/{id}.svg";
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<VectorImage>(path), $"{path} imports as a UI Toolkit vector image");
            }

            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<VectorImage>($"{Folder}/badge-frame.svg"), "the shared frame");
        }

        [Test]
        public void EveryIcon_IsAWhiteTwoPixelLineIconOnThe24Grid()
        {
            foreach (var id in IconIds())
            {
                var svg = File.ReadAllText($"{Folder}/{id}.svg");
                StringAssert.Contains("viewBox=\"0 0 24 24\"", svg, id);
                StringAssert.Contains("stroke-width=\"2\"", svg, id);
                StringAssert.Contains("stroke-linecap=\"round\"", svg, id);
                foreach (Match colour in Regex.Matches(svg, "(?:fill|stroke)=\"([^\"]+)\""))
                {
                    var value = colour.Groups[1].Value;
                    Assert.IsTrue(value == "#ffffff" || value == "none", $"{id}: {colour.Value} (white only, tinted from tokens)");
                }
            }
        }

        [Test]
        public void TheStyleSheet_UsesTheFrame_AndHasARulePerIcon()
        {
            var uss = File.ReadAllText(StyleSheet);
            StringAssert.Contains("Icons/Achievements/badge-frame.svg", uss);
            foreach (var id in IconIds())
            {
                StringAssert.Contains($".achievement-badge__icon--{id} {{ background-image: url(\"../../Content/UI/Icons/Achievements/{id}.svg\"); }}", uss, id);
            }
        }

        [Test]
        public void TheIconFolder_HoldsNoStrayIcons()
        {
            var expected = IconIds().Select(id => id + ".svg").Append("badge-frame.svg").OrderBy(n => n).ToArray();
            var actual = Directory.GetFiles(Folder, "*.svg").Select(Path.GetFileName).OrderBy(n => n).ToArray();
            CollectionAssert.AreEqual(expected, actual);
        }
    }
}
