using System.Collections;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Milestones;
using Mogul.Simulation.Slopes;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// A short game on each catalogue map (game-play-map-selection 6.1, standing in for the manual play-through): start on
    /// the map from the New game screen, check that the systems read that map's profile (weather heights for the weather
    /// pill's Valley and Top, the summit band, the chairlift milestone), build a tow lift and a slope beside it (piste colour
    /// from steepness alone), save, go to the main menu and Continue onto the same map with the same lift and slope.
    /// </summary>
    public sealed class MapPlayThroughTests : SaveFixture
    {
        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        [UnityTest]
        public IEnumerator AShortGame_ReadsTheMapsProfile_AndSavesAndContinuesOnIt(
            [Values("base", "low-range", "glacier-range")] string mapId)
        {
            Boot(catalog: new FileSaveCatalog());
            yield return LoadMainMenu();
            ClickNewGame(mapId: mapId);
            yield return WaitForGameScene();

            var entry = Loader.Catalogue.Find(mapId);
            var profile = entry.Profile;
            Assert.AreEqual(mapId, Loader.MapId);
            Assert.IsTrue(Game.Profile.SameAs(profile), $"the session plays on {mapId}'s profile");

            // The weather pill's Valley and Top read the session's weather heights.
            Assert.AreEqual(profile.WeatherVillage, Game.WeatherHeights.Village, 0.01f, "Valley");
            Assert.AreEqual(profile.WeatherTop, Game.WeatherHeights.Top, 0.01f, "Top");

            // Summit lifts and the chairlift milestone follow the map.
            Assert.IsTrue(SummitStations.IsSummitAltitude(profile.SummitBand, Game.Profile));
            Assert.IsFalse(SummitStations.IsSummitAltitude(profile.SummitBand - 1f, Game.Profile));
            var chairlift = Game.Milestones.Definition(MilestoneCatalogue.Chairlift2200Id);
            Assert.AreEqual((long)System.Math.Round(System.Math.Min(profile.ValleyFloor + MilestoneCatalogue.ChairliftRise, profile.SummitBand)), chairlift.Target,
                "the chairlift milestone asks for 1,000 m above this map's valley, at most its summit band");
            Assert.Less(chairlift.Target, (long)profile.Summit, "and it can be reached");

            // Build a tow lift and a slope beside it.
            Game.Ledger.Set(500_000_000);
            Assert.GreaterOrEqual(BuildTowLifts(6), 1, "tow lifts on " + mapId); // several, so one has room for a slope beside it
            var slope = BuildSlopeBesideALift();
            Assert.IsNotNull(slope, "a slope beside it on " + mapId);
            Assert.AreEqual(SlopeProfile.Classify(slope.Profile.Steepest.SteepnessDegrees), slope.SteepnessColour, "the piste colour comes from steepness");
            var lifts = Game.Lifts.Count;
            var slopes = Game.SlopeNetwork.Slopes.Count;
            var slug = Game.Resort.Slug;
            yield return SaveAndWait();

            // Main menu, then Continue: the same map, lift and slope.
            yield return ClickMainMenu();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null, "the main menu", 1200);
            yield return null;
            Click(Q("continue"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene, "the Game scene", 1200);
            yield return WaitForGameScene();

            Assert.AreEqual(mapId, Loader.MapId, "Continue loads " + mapId);
            Assert.IsTrue(Game.Profile.SameAs(profile));
            Assert.AreEqual(slug, Game.Resort.Slug);
            Assert.AreEqual(lifts, Game.Lifts.Count, "the lift");
            Assert.AreEqual(slopes, Game.SlopeNetwork.Slopes.Count, "the slope");
        }
    }
}
