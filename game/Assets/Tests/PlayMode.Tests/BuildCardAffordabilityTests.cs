using System.Collections;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Session;
using Mogul.Tools.Buildings;
using Mogul.Tools.Lifts;
using Mogul.Tools.Services;
using Mogul.UI.Build;
using Mogul.UI.Build.Services;
using Mogul.UI.Build.TowLift;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// Affordability while a build picker is open (game-ui-build-cards task 4.4; build-cards "Money comes in while
    /// open"): each picker follows the ledger's balance while shown and lets go of it when it closes.
    /// </summary>
    public sealed class BuildCardAffordabilityTests : MogulUiFixture
    {
        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        private static GameSession Session => SimulationRunner.Current.Session;

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded
                                       && Hud != null && Hud.BuildMenu != null && SimulationRunner.Current != null, "Game scene with the HUD");
            yield return null;
            yield return null;
        }

        private static IEnumerator Open(BuildCategory category)
        {
            var menu = Hud.BuildMenu;
            if (!menu.IsOpen)
            {
                Click(menu.BuildButton);
            }

            yield return null;
            Click(menu.TileOf(category));
            yield return null;
        }

        private static void AssertAffordable(BuildCard card, bool affordable, string message)
        {
            Assert.AreEqual(affordable, card.IsAffordable, message);
            Assert.AreEqual(!affordable, card.PriceLabel.ClassListContains("build-card__price--invalid"), message + " (colour)");
            Assert.AreEqual(affordable ? DisplayStyle.None : DisplayStyle.Flex, card.PriceCaption.resolvedStyle.display, message + " (caption)");
            Assert.AreEqual(BuildCard.NotEnoughMoneyText, card.PriceCaption.text);
        }

        [UnityTest]
        public IEnumerator ServicesPicker_EarningMoneyWhileOpen_RemovesNotEnoughMoney()
        {
            yield return NewGame();
            Session.Ledger.Set(100_000);
            yield return Open(BuildCategory.Services);
            var tool = Object.FindAnyObjectByType<ServiceBuildTool>();
            Assert.IsNotNull(tool.Picker, "the Services picker is open");
            var rental = tool.Picker.BuildCardOf(RetailIssueText.KeyOf(System.Linq.Enumerable.First(RetailCatalogue.All, d => d.Id == RetailCatalogue.SkiRentalId)));
            Assert.IsNotNull(rental);
            yield return null;
            AssertAffordable(rental, false, "Tl 100,000 does not pay for the ski rental");

            Session.Ledger.Receive(500_000, Mogul.Simulation.Economy.Finance.FinanceCategory.OtherIncome);
            yield return null;
            AssertAffordable(rental, true, "money came in while the picker was open");

            Session.Ledger.Set(-1);
            yield return null;
            AssertAffordable(rental, false, "a negative balance pays for nothing");

            Click(tool.Picker.CancelButton);
            yield return null;
            Assert.IsNull(tool.Picker);
            Session.Ledger.Set(10_000_000); // the closed picker no longer listens; nothing throws
            yield return null;
            Assert.IsFalse(rental.IsAffordable, "a closed picker's card is no longer refreshed");
        }

        [UnityTest]
        public IEnumerator LiftPicker_CableCarFollowsTheBalance()
        {
            yield return NewGame();
            Session.DebugInvent(CableCarCatalogue.ResearchId); // a locked card shows Not available instead of its price
            Session.Ledger.Set(100_000);
            yield return Open(BuildCategory.Lifts);
            var tool = Object.FindAnyObjectByType<TowLiftBuildTool>();
            var cableCar = tool.Picker.BuildCardOf(TowLiftTypePicker.KeyOf(CableCarCatalogue.CableCar150));
            Assert.IsNotNull(cableCar);
            yield return null;
            AssertAffordable(cableCar, false, "Tl 100,000 does not pay for the Cable car 150 (build-cards \"Too expensive\")");

            Session.Ledger.Set(cableCar.Data.Price.Value.Taler);
            yield return null;
            AssertAffordable(cableCar, true, "exactly the price pays for it");
            Click(tool.Picker.CancelButton);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AccommodationPicker_FollowsTheBalance()
        {
            yield return NewGame();
            Session.Ledger.Set(0);
            yield return Open(BuildCategory.Accommodation);
            var tool = Object.FindAnyObjectByType<ApartmentBuildTool>();
            var card = tool.Picker.BuildCards[0];
            yield return null;
            AssertAffordable(card, false, "no money");
            Session.Ledger.Receive(card.Data.Price.Value.Taler, Mogul.Simulation.Economy.Finance.FinanceCategory.OtherIncome);
            yield return null;
            AssertAffordable(card, true, "money came in");
            Click(tool.Picker.CancelButton);
            yield return null;
        }
    }
}
