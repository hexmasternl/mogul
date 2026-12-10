using System.IO;
using System.Text.RegularExpressions;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.UI.Build;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Mogul.Tests.Hud
{
    /// <summary>Affordability, disabled and locked build cards (game-ui-build-cards task 3.3, spec build-cards).</summary>
    public sealed class BuildCardStateTests
    {
        private static BuildCard Card(CardPrice price, System.Action chosen) =>
            new BuildCard(new BuildCardData("t-", "k", "Card", null, BuildCardCategory.Lift, null, price), chosen);

        [Test]
        public void TooExpensive_ShowsInvalidAndNotEnoughMoney_AndStaysChoosable()
        {
            // build-cards "Too expensive": the Cable car 150 card at a balance of Tl 100,000.
            var price = new BuildCardPrices(DefaultPrices.List).Lift(CableCarCatalogue.CableCar150Id, CableCarCatalogue.MinLength);
            var chosen = 0;
            var card = Card(price, () => chosen++);
            card.ApplyBalance(100_000);
            Assert.IsFalse(card.IsAffordable);
            Assert.IsTrue(card.PriceLabel.ClassListContains("build-card__price--invalid"), "the invalid colour");
            Assert.AreEqual(DisplayStyle.Flex, card.PriceCaption.style.display.value, "and a text cue");
            Assert.AreEqual("Not enough money", card.PriceCaption.text);
            card.Choose();
            Assert.AreEqual(1, chosen, "still choosable");
            StringAssert.Contains("color: var(--color-invalid)", Regex.Match(File.ReadAllText("Assets/Mogul/UI/Build/Build.uss"),
                @"\.build-card__price--invalid\s*\{([^}]*)\}").Groups[1].Value);
        }

        [Test]
        public void MoneyComesInWhileOpen_ClearsTheCue()
        {
            var card = Card(new CardPrice(250_000, false), null);
            card.ApplyBalance(10_000);
            Assert.IsFalse(card.IsAffordable);
            card.ApplyBalance(250_000);
            Assert.IsTrue(card.IsAffordable);
            Assert.IsFalse(card.PriceLabel.ClassListContains("build-card__price--invalid"));
            Assert.AreEqual(DisplayStyle.None, card.PriceCaption.style.display.value);
            card.ApplyBalance(-5);
            Assert.IsFalse(card.IsAffordable, "a negative balance pays for nothing");
        }

        [Test]
        public void DisabledSkiSchool_IsDimmed_ShowsWhy_AndChoosingDoesNothing()
        {
            // build-cards "Disabled ski school".
            var chosen = 0;
            var card = Card(new CardPrice(1, false), () => chosen++);
            card.SetDisabled("Place a ski garden first");
            Assert.IsTrue(card.Root.ClassListContains("build-card--disabled"));
            Assert.AreEqual("Place a ski garden first", card.Root.Q<Label>("t-locked").text);
            Assert.AreEqual("Tl 1", card.PriceLabel.text, "keeps its price");
            card.Choose();
            Assert.AreEqual(0, chosen);
            card.SetDisabled(null);
            Assert.IsNull(card.Root.Q<Label>("t-locked"));
            card.Choose();
            Assert.AreEqual(1, chosen);
        }

        [Test]
        public void LockedCableCar_ShowsLockCaptionAndOpenResearch_AndUnlocksInPlace()
        {
            // build-cards "Locked cable car".
            var chosen = 0;
            var card = Card(new CardPrice(1, true), () => chosen++);
            card.SetLocked("Requires research: Cable car", () => { });
            Assert.IsTrue(card.IsLocked);
            Assert.IsNotNull(card.Root.Q("t-lock"), "a lock icon");
            Assert.AreEqual("Requires research: Cable car", card.Root.Q<Label>("t-requires").text);
            Assert.AreSame(card.OpenResearchButton, card.Root.Q<Button>("t-open-research"));
            Assert.AreEqual("Open Research", card.OpenResearchButton.text);
            card.Choose();
            Assert.AreEqual(0, chosen, "the body starts nothing");
            var rule = Regex.Match(File.ReadAllText("Assets/Mogul/UI/Build/Build.uss"), @"\.build-card__open-research\s*\{([^}]*)\}").Groups[1].Value;
            Assert.GreaterOrEqual(int.Parse(Regex.Match(rule, @"min-width:\s*(\d+)px").Groups[1].Value), 44);
            Assert.GreaterOrEqual(int.Parse(Regex.Match(rule, @"min-height:\s*(\d+)px").Groups[1].Value), 44);

            card.SetUnlocked();
            Assert.IsFalse(card.IsLocked);
            Assert.IsNull(card.Root.Q("t-open-research"));
            card.Choose();
            Assert.AreEqual(1, chosen);
        }

        [Test]
        public void LockedCard_ShowsNotAvailable_InsteadOfItsPrice()
        {
            // build-cards "Disabled and locked cards": no price, no "Not enough money".
            var card = Card(new CardPrice(250_000, true), null);
            card.ApplyBalance(10_000);
            card.SetLocked("Requires research: Triple chairlift", () => { });
            Assert.AreEqual("Not available", card.PriceLabel.text);
            Assert.IsTrue(card.PriceLabel.ClassListContains("build-card__price--invalid"));
            Assert.AreEqual(DisplayStyle.None, card.PriceCaption.style.display.value, "no Not enough money");
        }

        [Test]
        public void BalanceChangesWhileLocked_KeepNotAvailable_AndUnlockReappliesTheLastBalance()
        {
            var card = Card(new CardPrice(250_000, false), null);
            card.SetLocked("Requires research: Triple chairlift", () => { });
            card.ApplyBalance(10_000);
            Assert.AreEqual("Not available", card.PriceLabel.text);
            Assert.AreEqual(DisplayStyle.None, card.PriceCaption.style.display.value);
            card.ApplyBalance(1_000_000);
            card.ApplyBalance(10_000);
            Assert.AreEqual("Not available", card.PriceLabel.text);

            card.SetUnlocked();
            Assert.AreEqual("Tl 250,000", card.PriceLabel.text, "the price comes back");
            Assert.IsFalse(card.IsAffordable, "the last balance doesn't pay for it");
            Assert.IsTrue(card.PriceLabel.ClassListContains("build-card__price--invalid"));
            Assert.AreEqual(DisplayStyle.Flex, card.PriceCaption.style.display.value);

            card.SetLocked("Requires research: Triple chairlift", () => { });
            card.ApplyBalance(300_000);
            card.SetUnlocked();
            Assert.IsTrue(card.IsAffordable);
            Assert.IsFalse(card.PriceLabel.ClassListContains("build-card__price--invalid"));
            Assert.AreEqual(DisplayStyle.None, card.PriceCaption.style.display.value);
        }

        [Test]
        public void UnlockWithoutABalance_RestoresThePlainPrice()
        {
            var card = Card(new CardPrice(1, false), null);
            card.SetLocked("Requires research: X", () => { });
            card.SetUnlocked();
            Assert.AreEqual("Tl 1", card.PriceLabel.text);
            Assert.IsFalse(card.PriceLabel.ClassListContains("build-card__price--invalid"));
        }
    }
}
