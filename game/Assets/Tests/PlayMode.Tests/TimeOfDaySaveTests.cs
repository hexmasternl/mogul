using System;
using System.Collections;
using Mogul.Presentation.Lighting;
using Mogul.Presentation.Session;
using Mogul.Simulation.Resort;
using Mogul.Simulation.Time;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// Saving at a set time and continuing resumes the time pill and the lighting at that moment
    /// (game-hud-time-of-day task 5.2, game-clock spec "Continue where left off").
    /// </summary>
    public sealed class TimeOfDaySaveTests : SaveFixture
    {
        private static readonly DateTime Saved = new DateTime(2026, 12, 9, 14, 37, 0);

        [UnityTest]
        public IEnumerator SaveAt9December1437_AndContinue_ResumesThePillAndTheLight()
        {
            Boot(catalog: new FileSaveCatalog());
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitForGameScene();
            Assert.AreEqual(ResortRenameResult.Renamed, Game.Rename("Alpenrose", Array.Empty<string>()));
            yield return WaitForSaves();

            SimulationRunner.Current.GameSpeed = 0f;
            Game.Calendar.Set((long)(Saved - GameClockSettings.Epoch).TotalSeconds);
            yield return SaveAndWait();
            var savedSeconds = Game.Calendar.GameSeconds;

            Click(GameUi.MainMenuButton);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null,
                "the main menu", 1200);
            yield return null;
            Click(Q("continue"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene, "the Game scene", 1200);
            yield return WaitForGameScene();
            SimulationRunner.Current.GameSpeed = 0f;
            yield return new WaitForSecondsRealtime(0.3f);

            Assert.That(Game.Calendar.GameSeconds, Is.InRange(savedSeconds, savedSeconds + 120), "the clock resumes at the saved moment");
            StringAssert.StartsWith("Wed 9 Dec · 14:3", GameUi.Hud.TimePill.Q<Label>("time-text").text);

            var presenter = Object.FindAnyObjectByType<DaylightPresenter>();
            Assert.IsNotNull(presenter, "the Game scene has the daylight presenter");
            Assert.That(presenter.GameSeconds, Is.InRange((double)savedSeconds, savedSeconds + 120.0), "the light shows the saved moment");
            Assert.Greater(presenter.Sun.intensity, 0f, "afternoon sun on 9 December");
        }
    }
}
