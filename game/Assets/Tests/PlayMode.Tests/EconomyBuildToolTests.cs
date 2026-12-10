using System.Collections;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Tools.Lifts;
using Mogul.UI.Build;
using Mogul.UI.Game;
using Mogul.UI.Hud;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// Prices in the tow lift tool and the money pill in the Game scene (build-costs, running-costs; game-play-economy
    /// tasks 4.5 and 5.2).
    /// </summary>
    public sealed class EconomyBuildToolTests : MogulUiFixture
    {
        /// <summary>A valid 420 m T-bar line through forest on the base map (see TowLiftTreeClearingTests).</summary>
        private static readonly float2 ForestBase = new float2(300f, 300f);
        private static readonly float2 ForestTop = new float2(300f, 720f);

        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        private static TowLiftBuildTool Tool => Object.FindAnyObjectByType<TowLiftBuildTool>();

        private static GameSession Session => SimulationRunner.Current.Session;

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded
                                       && Hud != null && Hud.BuildMenu != null && SimulationRunner.Current != null, "Game scene with the HUD");
            yield return null;
            yield return null; // first layout pass
            Session.InPlayArea = _ => true; // the forest base at (300, 300) lies outside the starting play area
        }

        private static IEnumerator StartTBarAtTheForestBase()
        {
            var menu = Hud.BuildMenu;
            Click(menu.BuildButton);
            yield return null;
            Click(menu.TileOf(BuildCategory.Lifts));
            yield return null;
            Click(Tool.Picker.CardOf(TowLiftCatalogue.TBar));
            yield return null;
            Tool.PlaceBase(ForestBase);
            Assert.IsTrue(Tool.StepBar.IsValid, Tool.StepBar.Reason);
            Assert.AreEqual(string.Empty, Tool.StepBar.PriceText, "no price before the line exists");
            Tool.Confirm();
            Tool.PlaceTop(ForestTop, force: true);
            Assert.IsTrue(Tool.Plan.IsValid, string.Join(", ", Tool.Plan.Issues));
            yield return null;
        }

        [UnityTest]
        public IEnumerator StepBarPrice_FollowsTheTopStation()
        {
            yield return NewGame();
            yield return StartTBarAtTheForestBase();
            var first = Tool.Quote;
            Assert.IsNotNull(first);
            StringAssert.StartsWith("Price: " + HudFormat.Taler(first.TotalTaler), Tool.StepBar.PriceText);
            StringAssert.Contains("stations", Tool.StepBar.PriceText);
            StringAssert.Contains("line", Tool.StepBar.PriceText);
            StringAssert.Contains("clearing", Tool.StepBar.PriceText);

            Tool.PlaceTop(ForestTop + new float2(0f, 40f), force: true); // further up the hill
            Assert.IsTrue(Tool.Plan.IsValid, string.Join(", ", Tool.Plan.Issues));
            Assert.Greater(Tool.Quote.TotalTaler, first.TotalTaler, "a longer line costs more");
            StringAssert.StartsWith("Price: " + HudFormat.Taler(Tool.Quote.TotalTaler), Tool.StepBar.PriceText);
            Assert.AreEqual(Session.QuoteTowLine(Tool.Plan), Tool.Quote);
        }

        [UnityTest]
        public IEnumerator StepBar_ShowsARoundTotal_AndPartsThatAddUp()
        {
            // build-costs "Round total and parts", price-rounding "Parts add up" (game-economy-balance-parameters 4.4).
            yield return NewGame();
            yield return StartTBarAtTheForestBase();
            var quote = Tool.Quote;
            Assert.IsNotNull(quote);
            var rounding = Session.Prices.Rounding;
            Assert.AreEqual(rounding.Round(quote.RawTotalTaler), quote.TotalTaler, "the total is rounded once");
            long sum = 0;
            foreach (var part in quote.Parts)
            {
                sum += part.Taler;
                Assert.AreEqual(0, part.Taler % rounding.StepFor(quote.RawTotalTaler), part.Kind.ToString());
                StringAssert.Contains(part.IsIncluded ? BuildStepBar.Included : HudFormat.Taler(part.Taler), Tool.StepBar.PriceText);
            }

            Assert.AreEqual(quote.TotalTaler, sum, "the shown parts add up to the total");
            StringAssert.StartsWith("Price: " + HudFormat.Taler(quote.TotalTaler), Tool.StepBar.PriceText);
        }

        [Test]
        public void SmallClearingOnALargeLift_ShowsAsIncluded()
        {
            // price-rounding "Small clearing on a large lift": the design's example T-bar prices.
            var shipped = Mogul.Simulation.Economy.DefaultPrices.List;
            var lifts = new System.Collections.Generic.Dictionary<string, Mogul.Simulation.Economy.LiftPrice>
            {
                [TowLiftCatalogue.TBarId] = new Mogul.Simulation.Economy.LiftPrice(100_000, 250, 40),
            };
            var list = new Mogul.Simulation.Economy.PriceList(lifts, new System.Collections.Generic.Dictionary<string, Mogul.Simulation.Economy.BuildingPrice>(),
                150, shipped.PerRockTaler, shipped.PerCubicMetreTaler, shipped.PerSquareMetreTaler, shipped.PerSlopeMetreTaler, shipped.Rounding);
            var quote = new Mogul.Simulation.Economy.CostCalculator(list).QuoteLine(TowLiftCatalogue.TBarId, 655f, 3);
            Assert.AreEqual("Price: " + HudFormat.Taler(364_000) + " (stations " + HudFormat.Taler(200_000) + ", line " + HudFormat.Taler(164_000)
                            + ", clearing 3 trees included)", BuildStepBar.PriceLine(quote));
        }

        [UnityTest]
        public IEnumerator TooLittleMoney_DisablesConfirm_WithTheReason()
        {
            yield return NewGame();
            Session.BalanceTaler = 200_000;
            yield return StartTBarAtTheForestBase();
            Assert.IsFalse(Tool.StepBar.IsValid);
            Assert.IsFalse(Tool.StepBar.ConfirmButton.enabledSelf, "Confirm is disabled");
            Assert.AreEqual(BuildStepBar.InvalidIcon, Tool.StepBar.Icon, "the warning icon");
            Assert.AreEqual("Not enough money: " + HudFormat.Taler(Tool.Quote.TotalTaler) + " needed.", Tool.StepBar.Reason);
            StringAssert.StartsWith("Price: ", Tool.StepBar.PriceText, "the price is still shown");

            Click(Tool.StepBar.ConfirmButton, touch: true);
            Tool.Confirm();
            Assert.IsEmpty(Session.Lifts.TowLifts, "nothing is built");
            Assert.AreEqual(200_000, Session.BalanceTaler);

            Tool.CancelAction(); // back to step 1
            Tool.CancelAction(); // end the tool
            Assert.AreEqual(200_000, Session.BalanceTaler, "cancel is free");
        }

        [UnityTest]
        public IEnumerator Confirm_TakesTheShownPrice_AndTheMoneyPillFollowsWithoutAFlash()
        {
            yield return NewGame();
            yield return WaitFor(() => Hud.Hud.Money.HasValue, "the money pill shows the balance", 3000);
            Assert.AreEqual(Session.BalanceTaler, Hud.Hud.Money.Balance, "the pill shows the session's balance");
            var flashes = Hud.Hud.Money.Flashes;

            yield return StartTBarAtTheForestBase();
            var price = Tool.Quote.TotalTaler;
            var before = Session.BalanceTaler;
            Click(Tool.StepBar.ConfirmButton, touch: true);
            Assert.AreEqual(1, Session.Lifts.TowLifts.Count, "the lift is built");
            Assert.AreEqual(before - price, Session.BalanceTaler, "the balance drops by exactly the shown price");
            yield return WaitFor(() => Hud.Hud.Money.Balance == Session.BalanceTaler, "the pill shows the new balance", 3000);
            Assert.AreEqual(HudFormat.Taler(Session.BalanceTaler), Hud.Hud.Money.Value.Text);

            // An hourly booking: run the simulation through the rest of the game hour.
            var booked = false;
            Session.RunningCosts.Booked += _ => booked = true;
            var guard = 0;
            while (!booked && guard++ < 3_000) // 1.5 game seconds a step at 15×: 75 game minutes
            {
                Session.Step();
            }

            Assert.IsTrue(booked, "an hour was booked");
            Assert.Less(Session.BalanceTaler, before - price);
            yield return WaitFor(() => Hud.Hud.Money.Balance == Session.BalanceTaler, "the pill shows the booking", 3000);
            Assert.AreEqual(flashes, Hud.Hud.Money.Flashes, "a decrease does not flash");
            Assert.IsFalse(Hud.Hud.Money.IsFlashing);
        }
    }
}
