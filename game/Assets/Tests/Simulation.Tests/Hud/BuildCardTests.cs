using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Mogul.Simulation.Economy;
using Mogul.UI.Build;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Mogul.Tests.Hud
{
    /// <summary>The build card component (game-ui-build-cards tasks 3.1–3.3, spec build-cards).</summary>
    public sealed class BuildCardTests
    {
        private const string UssPath = "Assets/Mogul/UI/Build/Build.uss";

        internal static BuildCard Card(string name, CardPrice? price = null, int chosen = 0) =>
            new BuildCard(new BuildCardData("test-card-", "key", name, "no.such.id", BuildCardCategory.Lift, new[]
            {
                new BuildCardFact("riders", "2 riders per carrier"),
                new BuildCardFact("capacity", "1,080 skiers per hour"),
                new BuildCardFact("length", "300–1,500 m long"),
            }, price ?? new CardPrice(85_000, true)), null);

        private static string Rule(string selector) =>
            Regex.Match(File.ReadAllText(UssPath), @"(^|\n)" + Regex.Escape(selector) + @"\s*\{([^}]*)\}").Groups[2].Value;

        [Test]
        public void Parts_AreHeaderPictureAndPrice_InThatOrder()
        {
            // build-cards "Card parts".
            var card = Card("T-bar");
            var children = card.Root.Children().ToList();
            Assert.AreEqual(3, children.Count);
            Assert.AreSame(card.Header, children[0]);
            Assert.AreSame(card.Picture, children[1]);
            Assert.IsTrue(children[2].Contains(card.PriceLabel));
            Assert.AreEqual("T-bar", card.Header.text);
            Assert.AreEqual("test-card-name", card.Header.name);
            Assert.AreEqual("test-card-key", card.Root.name);
            Assert.AreEqual("from Tl 85,000", card.PriceLabel.text);
            Assert.IsTrue(card.Picture.Contains(card.Overlay), "the facts lie over the picture");
            CollectionAssert.AreEqual(new[] { "2 riders per carrier", "1,080 skiers per hour", "300–1,500 m long" },
                card.Overlay.Query<Label>(className: "build-card__fact").ToList().Select(l => l.text));
            Assert.IsNotNull(card.FactLabel("capacity"));
            Assert.AreEqual("test-card-capacity", card.FactLabel("capacity").name);
        }

        [Test]
        public void ShortAndLongNames_GiveTheSameCard_TheLongOneEndsInAnEllipsis()
        {
            // build-cards "Short and long names", "Name too long": the size is fixed in USS, never by the texts.
            var shortCard = Card("Button lift");
            var longCard = Card("Luxurious Large apartment with a very long name indeed");
            foreach (var card in new[] { shortCard, longCard })
            {
                Assert.IsTrue(card.Root.ClassListContains("build-card"));
                Assert.AreEqual(StyleKeyword.Null, card.Root.style.width.keyword, "no inline size");
                Assert.AreEqual(StyleKeyword.Null, card.Root.style.height.keyword, "no inline size");
            }

            var rule = Rule(".build-card");
            foreach (var p in new[] { "width: 200px", "min-width: 200px", "max-width: 200px", "height: 280px", "min-height: 280px", "max-height: 280px", "overflow: hidden" })
            {
                StringAssert.Contains(p, rule, p);
            }

            var header = Rule(".build-card__name");
            StringAssert.Contains("white-space: nowrap", header);
            StringAssert.Contains("text-overflow: ellipsis", header);
            StringAssert.Contains("overflow: hidden", header);
            var picture = Rule(".build-card__picture");
            StringAssert.Contains("width: 200px", picture);
            StringAssert.Contains("height: 200px", picture);
            Assert.AreEqual(BuildCard.Width, 200f);
            Assert.AreEqual(BuildCard.Height, 280f);
        }

        [Test]
        public void Overlay_IsDuskAt85Percent_WithSnowText()
        {
            StringAssert.Contains("background-color: var(--color-card-overlay)", Rule(".build-card__overlay"));
            StringAssert.Contains("color: var(--color-snow)", Rule(".build-card__fact"));
        }

        [Test]
        public void MissingPicture_ShowsThePlaceholderWithTheCategoryIcon()
        {
            // build-thumbnails "Missing picture".
            var card = Card("T-bar");
            Assert.IsTrue(card.HasPlaceholder);
            Assert.IsNotNull(card.Picture.Q("test-card-placeholder-icon"));
            Assert.IsTrue(card.Picture.Q("test-card-placeholder-icon").ClassListContains("build-card__placeholder-icon--lift"));
            StringAssert.Contains("lifts.svg", Rule(".build-card__placeholder-icon--lift"));
        }

        [Test]
        public void MoreThanThreeFacts_AreRefused()
        {
            var facts = Enumerable.Range(0, 4).Select(i => new BuildCardFact("f" + i, "x")).ToArray();
            Assert.Throws<System.ArgumentException>(() => new BuildCardData("p-", "k", "n", null, BuildCardCategory.Service, facts, null));
        }
    }
}
