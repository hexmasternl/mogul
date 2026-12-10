using System.Text.RegularExpressions;
using Mogul.UI.Build;
using NUnit.Framework;

namespace Mogul.Tests.Hud
{
    /// <summary>The overlay's last line and "+N more" (game-ui-build-cards task 3.2, build-cards "Too many facts").</summary>
    public sealed class FactLineFitterTests
    {
        private static readonly string[] LuxuriousLarge = { "sauna", "extra bathroom", "breakfast", "whirlpool", "private indoor pool", "butler" };

        [Test]
        public void SixLuxuriousLargeServices_EndWithPlusNMore_NBeingTheOnesLeftOut()
        {
            var line = FactLineFitter.Fit(LuxuriousLarge, BuildCard.OverlayTextWidth, FactLineFitter.EstimateWidth);
            var match = Regex.Match(line, @"^(.*), \+(\d+) more$");
            Assert.IsTrue(match.Success, line);
            var shown = match.Groups[1].Value.Split(new[] { ", " }, System.StringSplitOptions.None).Length;
            Assert.AreEqual(LuxuriousLarge.Length - shown, int.Parse(match.Groups[2].Value), line);
            Assert.LessOrEqual(FactLineFitter.EstimateWidth(line), BuildCard.OverlayTextWidth);
            StringAssert.StartsWith("Sauna", line, "a sentence");
        }

        [Test]
        public void AListThatFits_HasNoSuffix()
        {
            Assert.AreEqual("Sauna, breakfast", FactLineFitter.Fit(new[] { "sauna", "breakfast" }, BuildCard.OverlayTextWidth, FactLineFitter.EstimateWidth));
        }

        [Test]
        public void NothingFits_IsOnlyTheCount()
        {
            Assert.AreEqual("+3 more", FactLineFitter.Fit(new[] { "a very long item", "b", "c" }, 60f, FactLineFitter.EstimateWidth));
        }

        [Test]
        public void ACardWithAListFact_ShowsTheFittedLine()
        {
            var card = new BuildCard(new BuildCardData("t-", "k", "Luxurious Large", null, BuildCardCategory.Accommodation,
                new[] { new BuildCardFact("services", LuxuriousLarge, "No extra services") }, null), null);
            StringAssert.EndsWith(" more", card.FactLabel("services").text);
            Assert.AreEqual("No extra services", new BuildCardFact("services", new string[0], "No extra services").Text);
        }
    }
}
