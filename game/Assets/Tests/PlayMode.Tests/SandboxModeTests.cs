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
    }
}
