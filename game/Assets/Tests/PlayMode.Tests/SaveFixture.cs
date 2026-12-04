using System.Collections;
using System.IO;
using Mogul.Presentation.Saving;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Saving;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>Shared steps for the save and continue play-mode tests (game-save-game).</summary>
    public abstract class SaveFixture : MogulUiFixture
    {
        protected static SaveService Service => SaveService.Current;

        protected static Mogul.Simulation.Session.GameSession Game => SimulationRunner.Current.Session;

        protected IEnumerator NewGame(bool hasSave = false)
        {
            Boot(hasSave: hasSave);
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitForGameScene();
        }

        protected static IEnumerator WaitForGameScene()
        {
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene
                                       && Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true }
                                       && GameUi != null && GameUi.Hud != null
                                       && SimulationRunner.Current != null && SimulationRunner.Current.Session != null
                                       && Service != null, "Game scene with the save service", 600);
            yield return null;
            yield return null;
        }

        protected static IEnumerator SaveAndWait(SaveReason reason = SaveReason.Manual)
        {
            Service.Save(reason);
            yield return WaitForSaves();
            yield return null;
        }

        /// <summary>Waits up to 20 s of real time: the first save also warms up the encoder.</summary>
        protected static IEnumerator WaitForSaves()
        {
            var until = Time.realtimeSinceStartup + 20f;
            while (Service != null && Service.IsSaving && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }

            Assert.IsFalse(Service != null && Service.IsSaving, "the save finished within 20 s");
        }

        /// <summary>Waits until <paramref name="condition"/> holds, up to <paramref name="seconds"/> of real time.</summary>
        protected static IEnumerator WaitSeconds(System.Func<bool> condition, string what, float seconds = 20f)
        {
            var until = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > until)
                {
                    Assert.Fail("Timed out waiting for " + what);
                }

                yield return null;
            }
        }

        /// <summary>Moves the game on by whole steps (frames in batch mode are too short to make a step).</summary>
        protected static void PlayOn(double gameSeconds = 5.0) => Game.Advance(gameSeconds);

        protected string MainFile => SavePaths.FileFor(SavesDirectory, Game.Resort.Slug);

        protected string BackupFile => SavePaths.BackupFor(SavesDirectory, Game.Resort.Slug);

        protected string TempFile => SavePaths.TempFor(SavesDirectory, Game.Resort.Slug);

        /// <summary>A spot where a flatten of <paramref name="side"/> m is allowed (searched from the map's middle outwards).</summary>
        protected static Unity.Mathematics.float2 FindFlattenSpot(float side)
        {
            var field = Game.Field;
            var centre = new Unity.Mathematics.float2(field.WidthMetres, field.DepthMetres) * 0.5f;
            for (var ring = 0; ring < 40; ring++)
            {
                for (var k = 0; k < 12; k++)
                {
                    var angle = k * Unity.Mathematics.math.PI / 6f;
                    var spot = centre + new Unity.Mathematics.float2(Unity.Mathematics.math.cos(angle), Unity.Mathematics.math.sin(angle)) * (60f * ring);
                    if (Game.CheckFlatten(Game.PlanFlatten(spot, side)).Count == 0)
                    {
                        return spot;
                    }
                }
            }

            Assert.Fail("no spot on the base map takes a flatten");
            return default;
        }

        /// <summary>A file standing where the save folder should be, so every save fails.</summary>
        protected string UnwritableFolder()
        {
            var blocker = Path.Combine(SettingsDirectory, "not-a-folder");
            File.WriteAllText(blocker, "a file where the save folder should be");
            return blocker;
        }
    }
}
