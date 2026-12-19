using System.Collections;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.UI.Game;
using Mogul.UI.Hud;
using Mogul.UI.Saving;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// game-resort-value task 7.1 as an automated scenario: a new game with a tow lift and an apartment, several
    /// nights through the Advance night command, save, Continue, and the panel again; once by mouse only and once by
    /// simulated touch only. Checks the value, reputation and trend against resort-value.md §4–§6.
    /// </summary>
    public sealed class ResortValueIntegrationTests : SaveFixture
    {
        private static ResortValuePanel Panel => GameUi.ResortValue;

        private static ResortValueService Value => Game.ResortValue;

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.3f); }

        private static IEnumerator OpenPanel(bool touch)
        {
            yield return TapTheResortPill(touch);
            yield return Settle();
            Click(GameUi.ResortMenu.EntryButton(ResortValuePanel.EntryId), touch);
            yield return Settle();
            Assert.IsTrue(Panel.IsOpen, "the Resort value panel opened");
        }

        private static bool BuildApartment()
        {
            var design = ApartmentCatalogue.Get(ApartmentSize.Medium, ApartmentVariant.Regular);
            for (var z = 300f; z < 3700f; z += 37f)
            {
                for (var x = 300f; x < 3700f; x += 37f)
                {
                    var p = new float2(x, z);
                    if (Game.CheckApartment(design, p, 0f).IsValid && new BuildApartmentCommand(design.Id, p, 0f).Execute(Game).Built)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        [UnityTest]
        public IEnumerator NewGame_LiftAndApartment_Nights_SaveLoad_AndThePanel([Values(false, true)] bool touch)
        {
            Boot(catalog: new FileSaveCatalog());
            yield return LoadMainMenu();
            Click(Q("new-game"), touch);
            yield return WaitForGameScene();

            Assert.AreEqual(20.0, Value.Reputation.Value, "a new game starts at 20");
            Assert.AreEqual("Unknown", Value.Reputation.Label);
            Game.InPlayArea = _ => true;
            Assert.AreEqual(2, BuildTowLifts(2));
            Assert.IsTrue(BuildApartment(), "an apartment on the base map");
            PlayOn(1.0);
            Assert.AreEqual(0f, Value.Result.Score(ResortFactor.Terrain), "no slopes yet: Terrain is available and scores 0");
            Assert.LessOrEqual(Value.Result.Value, 15f, "the Terrain essential caps a resort without slopes");
            Assert.IsNotNull(BuildSlopeBesideALift(), "a slope beside the lift");
            BuildSlopeBesideALift(); // a second slope where one fits: more terrain for every skill it suits
            Game.AddVenue("venue.restaurant.regular");
            Game.AddVenue("venue.restaurant.regular");
            Game.AddHotel("hotel.small.regular", 30);
            PlayOn(1.0);
            var result = Value.Result;
            Assert.Greater(result.Score(ResortFactor.LiftService), 0f, "the lift counts within a step");
            Assert.Greater(result.Score(ResortFactor.Accommodation), 0f, "and so do the beds");
            Assert.Greater(result.Score(ResortFactor.Terrain), 0f, "and the slope");
            Assert.Greater(result.Value, 20f, "a lift, a slope, beds and a restaurant are worth more than an unknown resort's reputation");

            yield return OpenPanel(touch);
            GameUi.HudDebug.IsOpen = true;
            yield return Frames(2);
            var advance = HudRoot().Q<Button>(HudDebugPanel.AdvanceNightName);
            for (var night = 1; night <= 7; night++)
            {
                var before = Value.Reputation.Value;
                Click(advance, touch);
                var v = Value.Result.Value; // the value this night was computed with (resort-value.md §6)
                var expected = before + 0.03 * (v - before);
                Assert.AreEqual(expected, Value.Reputation.Value, 1e-4, "night " + night + ": rep += 0.03 × (V − rep)");
                Assert.Greater(Value.Reputation.Value, before, "rises every night");
                Assert.Less(Value.Reputation.Value, v, "never overshoots");
            }

            yield return Frames(2);
            Assert.AreEqual(ReputationTrend.Rising, Value.Reputation.Trend, "more than 1 point above 7 nights ago (value " + Value.Result.Value + ")");
            Assert.AreEqual(7, Value.Reputation.Nights);
            StringAssert.Contains("rising", Panel.ReputationLabel.text, "the open panel follows the nights");
            var reputation = Value.Reputation.Value;
            var history = Value.Reputation.History();
            var label = Panel.ReputationLabel.text;
            var valueBefore = Value.Recompute().Value;

            yield return SaveAndWait();
            Panel.Close();
            GameUi.HudDebug.IsOpen = false;
            yield return Frames(2);
            var ui = GameUi;
            yield return ClickMainMenu(touch);
            for (var frame = 0; frame < 1200 && !(SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null); frame++)
            {
                yield return null;
            }

            Assert.AreEqual(SceneNavigator.MainMenuScene, SceneManager.GetActiveScene().name,
                "left for the main menu; message: " + (ui != null && ui.Message != null && ui.Message.IsOpen ? ui.Message.Title.text : "none")
                + ", saving: " + (Service != null && Service.IsSaving));
            yield return null;
            Click(Q("continue"), touch);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene, "the Game scene", 1200);
            yield return WaitForGameScene();

            Assert.AreEqual(reputation, Value.Reputation.Value, "the reputation is restored");
            CollectionAssert.AreEqual(history, Value.Reputation.History(), "and its 7-night ring");
            Assert.AreEqual(ReputationTrend.Rising, Value.Reputation.Trend);
            Assert.AreEqual(valueBefore, Value.Recompute().Value, 0.01f, "the value is recomputed from the same resort");
            yield return OpenPanel(touch);
            Assert.AreEqual(label, Panel.ReputationLabel.text);
            Assert.AreEqual(Mathf.RoundToInt(Value.Result.Value).ToString(), Panel.Score.text);
        }

        private static VisualElement HudRoot() => GameUi.Root;
    }
}
