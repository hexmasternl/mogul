#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Presentation.Slopes;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// The marker poles stay current with the slopes in the Game scene (game-play-slope-snow-markers task 3.3): they
    /// follow a ground change that makes a blue slope red, come back after save and load, and go with the slope.
    /// </summary>
    public sealed class SlopeMarkerNetworkTests : SaveFixture
    {
        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static SlopeNetworkView View => Object.FindAnyObjectByType<SlopeNetworkView>();

        private IEnumerator StartGame(bool fileSaves = false)
        {
            if (fileSaves)
            {
                Boot(catalog: new FileSaveCatalog());
            }
            else
            {
                Boot();
            }

            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitForGameScene();
            yield return WaitFor(() => View != null, "the slope view");
            SimulationRunner.Current.GameSpeed = 0f;
            Game.InPlayArea = _ => true;
            Game.BalanceTaler = 5_000_000;
        }

        private static void AssertMarkersMatch(Slope slope)
        {
            Assert.IsTrue(View.Markers.Sets.TryGetValue(slope.Id, out var set), $"slope {slope.Id} has markers");
            Assert.AreEqual(slope.Id, set.Number, "the number is the slope's");
            Assert.AreEqual(slope.Colour, set.PisteColour, "the marker colour is the slope's difficulty");
            Assert.AreEqual(SlopePreviewView.PisteTint(slope.Colour), set.Colour);
            Assert.GreaterOrEqual(set.Poles.Count, 2, "at least one pair");
            var field = Game.Field;
            foreach (var pole in set.Poles)
            {
                var foot = pole.GetColumn(3) + (Vector4)(Vector3.up * SlopeMarkerView.Sink);
                var ground = Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(field.AltitudeAt(foot.x, foot.z));
                Assert.AreEqual(ground, foot.y, 0.05f, "the pole stands on the ground");
            }
        }

        /// <summary>Sets the ground around a slope to a plane falling <paramref name="degrees"/> along the slope.</summary>
        private static SampleRect Tilt(Slope slope, float degrees)
        {
            var field = Game.Field;
            var points = slope.Profile.Points;
            var start = points[0];
            var dir = math.normalize(points[points.Length - 1] - start);
            var top = field.AltitudeAt(start.x, start.y);
            var rise = math.tan(math.radians(degrees));
            var o = slope.Outline;
            var margin = 200f;
            var x0 = math.max(0, (int)((o.Min.x - margin) / field.Spacing));
            var z0 = math.max(0, (int)((o.Min.y - margin) / field.Spacing));
            var x1 = math.min(field.SizeX - 1, (int)((o.Max.x + margin) / field.Spacing) + 1);
            var z1 = math.min(field.SizeZ - 1, (int)((o.Max.y + margin) / field.Spacing) + 1);
            for (var z = z0; z <= z1; z++)
            {
                for (var x = x0; x <= x1; x++)
                {
                    var p = new float2(x, z) * field.Spacing;
                    field.Heights[z * field.SizeX + x] = top - rise * math.dot(p - start, dir);
                }
            }

            return new SampleRect(x0, z0, x1 - x0 + 1, z1 - z0 + 1);
        }

        [UnityTest]
        public IEnumerator ReshapingGround_TurnsABlueSlopeRed_AndItsMarkersFollow()
        {
            yield return StartGame();
            var slope = SlopeSnowLookTests.BuildALongSlope();
            yield return null;

            View.Redraw(Tilt(slope, 16f));
            Assert.AreEqual(PisteColour.Blue, slope.Colour, "a 16° run is blue");
            AssertMarkersMatch(slope);

            View.Redraw(Tilt(slope, 24f));
            Assert.AreEqual(PisteColour.Red, slope.Colour, "the reshaped run is red");
            AssertMarkersMatch(slope);
            Assert.AreEqual(SlopePreviewView.PisteTint(PisteColour.Red), View.Markers.Sets[slope.Id].Colour, "the markers turned red");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SaveAndLoad_BringsBackTwoSlopesMarkers()
        {
            yield return StartGame(fileSaves: true);
            var first = SlopeSnowLookTests.BuildALongSlope();
            var second = SlopeSnowLookTests.BuildALongSlope();
            Assert.AreNotEqual(first.Id, second.Id);
            yield return null;
            AssertMarkersMatch(first);
            AssertMarkersMatch(second);
            var poles = View.Markers.Sets.ToDictionary(p => p.Key, p => p.Value.Poles.Count);

            // Main menu (saves first), then Continue.
            yield return ClickMainMenu();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene, "the main menu", 1200);
            yield return null;
            Click(Q("continue"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene, "the Game scene", 1200);
            yield return WaitForGameScene();
            yield return WaitFor(() => View != null && View.Markers.Sets.Count == 2, "the loaded slopes' markers");

            Assert.AreEqual(2, Game.SlopeNetwork.Slopes.Count, "both slopes are saved");
            foreach (var slope in Game.SlopeNetwork.Slopes)
            {
                AssertMarkersMatch(slope);
                Assert.AreEqual(poles[slope.Id], View.Markers.Sets[slope.Id].Poles.Count, "the same poles");
            }
        }

        [UnityTest]
        public IEnumerator Remove_LeavesNoPolesAndNoStrip()
        {
            yield return StartGame();
            var slope = SlopeSnowLookTests.BuildALongSlope();
            yield return null;
            Assert.Greater(View.Markers.PoleCount, 0);
            Assert.IsTrue(View.Strips.ContainsKey(slope.Id));

            View.Remove(slope.Id);
            yield return null;
            Assert.AreEqual(0, View.Markers.PoleCount, "no poles remain");
            Assert.IsFalse(View.Markers.Sets.ContainsKey(slope.Id));
            Assert.IsFalse(View.Strips.ContainsKey(slope.Id), "the strip is gone");
            View.Markers.Draw();
            Assert.AreEqual(0, View.Markers.LastDrawCalls, "nothing is drawn");
        }
    }
}
#endif
