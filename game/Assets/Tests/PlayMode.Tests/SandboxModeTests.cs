using System.Collections;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Setup;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// A Sandbox game started from the New game screen (game-play-new-game-setup section 5; spec sandbox-mode): the money
    /// pill reads "Unlimited" while prices still show.
    /// </summary>
    public sealed class SandboxModeTests : HudFixture
    {
        private static Mogul.Simulation.Session.GameSession Session => Mogul.Presentation.Session.SimulationRunner.Current.Session;

        /// <summary>New game ▸ Sandbox ▸ Next ▸ Start, on the base map with the suggested name.</summary>
        private IEnumerator NewSandboxGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            Menu.NewGame.SelectMode(GameMode.Sandbox);
            Menu.NewGame.Next();
            Menu.NewGame.StartGame();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene
                                       && Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true }
                                       && Hud != null && GameUi.Game != null, "Game scene with a session");
            yield return Frames(2);
        }

        [UnityTest]
        public IEnumerator Hud_TheMoneyPillReadsUnlimited_AndPricesStillShow()
        {
            yield return NewSandboxGame();
            Assert.IsTrue(Session.IsSandbox);
            Assert.AreSame(DifficultyValues.Normal, Session.Difficulty, "Sandbox plays at Normal");
            yield return WaitFor(() => Hud.Money.Value.Text == Mogul.UI.Hud.MoneyPillController.UnlimitedText, "the pill reads Unlimited");
            Assert.IsFalse(Hud.Money.ShowsWarning);

            var card = new Mogul.Simulation.Economy.BuildCardPrices(Session.Prices).Lift(Mogul.Simulation.Lifts.Tow.TowLiftCatalogue.TBarId, 400f);
            Assert.Greater(card.Taler, 0, "a T-bar still has its price");
        }

        [UnityTest]
        public IEnumerator WholeMapOpen_AndTheResearchAndLandPanelsSaySo()
        {
            yield return NewSandboxGame();
            var area = Session.PlayArea;
            Assert.IsNotNull(area);
            Assert.AreEqual(area.Definition.Areas.Count, area.Revealed.Count, "no area of the map is locked or fogged");
            Assert.IsTrue(Session.IsLiftUnlocked(Mogul.Simulation.Lifts.CableCar.CableCarCatalogue.CableCar80Id), "the Cable car can be built");

            GameUi.Research.Open();
            yield return Frames(2);
            Assert.AreEqual(Mogul.UI.Hud.ResearchPanel.SandboxText, GameUi.Research.Hint.text);
            Assert.IsTrue(GameUi.Research.HintShown);
            GameUi.Research.Close();

            GameUi.Expansion.Open();
            yield return Frames(2);
            Assert.AreEqual(Mogul.UI.Hud.ExpansionPanel.SandboxText, GameUi.Expansion.AllOpenLabel.text);
            GameUi.Expansion.Close();

            // sandbox-mode "No debt in Sandbox": the Bank panel says loans are not needed.
            GameUi.Bank.Open();
            yield return Frames(2);
            Assert.AreEqual(Mogul.UI.Hud.BankPanel.SandboxTitle, GameUi.Bank.StatusTitle.text);
            Assert.AreEqual(Mogul.Simulation.Economy.Banking.Bank.SandboxReason, GameUi.Bank.StatusDetail.text);
        }
    }
}
