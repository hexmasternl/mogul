using System.Collections;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>The flatten mask outline draped on the ground (game-play-terrain-editor task 3.1).</summary>
    public sealed class FlattenMaskViewTests : MogulUiFixture
    {
        private FlattenMaskView _mask;
        private Material _material;

        [UnityTearDown]
        public IEnumerator LeaveTheGame()
        {
            if (_mask != null)
            {
                Object.Destroy(_mask.gameObject);
            }

            if (_material != null)
            {
                Object.Destroy(_material);
            }

            yield return LeaveToEmptyScene();
        }

        private static float GroundY(BaseMapLoader loader, Vector3 p)
        {
            var tile = loader.Terrains.First(t => p.x >= t.transform.position.x && p.z >= t.transform.position.z
                                                  && p.x <= t.transform.position.x + t.terrainData.size.x
                                                  && p.z <= t.transform.position.z + t.terrainData.size.z);
            return tile.SampleHeight(p) + tile.transform.position.y;
        }

        [UnityTest]
        public IEnumerator TheOutlinesLieOnTheGround_AndTheInvalidStyleIsDashedAndHatched()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => CoverRemovalTests.Loader is { IsLoaded: true } && SimulationRunner.Current?.Session != null, "Game scene");
            yield return null;
            var loader = CoverRemovalTests.Loader;
            var field = SimulationRunner.Current.Session.Field;
            _material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            _mask = FlattenMaskView.Create(null, _material);
            Assert.IsFalse(_mask.IsShowing, "a new mask is hidden");

            // A sloping spot on the mountain.
            var centre = new float2(1500f, 1500f);
            _mask.Show(centre, 24f, 6f, true, field, Mogul.Simulation.Terrain.MapProfile.Base);
            Assert.IsTrue(_mask.IsShowing);
            Assert.IsTrue(_mask.IsValidStyle);
            Assert.IsFalse(_mask.Dashed);
            Assert.IsFalse(_mask.Hatched);
            Assert.Greater(_mask.SquarePoints.Count, 4 * 24 / 2, "the square is sampled along its edges");
            Assert.Greater(_mask.BandPoints.Count, _mask.SquarePoints.Count);

            var spread = _mask.SquarePoints.Max(p => p.y) - _mask.SquarePoints.Min(p => p.y);
            Assert.Greater(spread, 1f, "the test spot slopes, so draping matters");
            foreach (var p in _mask.SquarePoints.Concat(_mask.BandPoints))
            {
                Assert.AreEqual(GroundY(loader, p), p.y - FlattenMaskView.Lift, 0.2f, $"outline point {p} is on the ground");
            }

            var corners = new[] { new float2(-12f, -12f), new float2(12f, -12f), new float2(12f, 12f), new float2(-12f, 12f) };
            foreach (var corner in corners)
            {
                var c = centre + corner;
                Assert.IsTrue(_mask.SquarePoints.Any(p => math.distance(new float2(p.x, p.z), c) < 0.01f), $"corner {c} is on the outline");
            }

            Assert.IsTrue(_mask.BandPoints.All(p => math.abs(math.max(math.abs(p.x - centre.x), math.abs(p.z - centre.y)) - 18f) < 0.01f),
                "the band outline is 6 m out from the square");
            var validVertices = _mask.VertexCount;

            _mask.Show(centre, 24f, 6f, false, field, Mogul.Simulation.Terrain.MapProfile.Base);
            Assert.IsFalse(_mask.IsValidStyle);
            Assert.IsTrue(_mask.Dashed, "the invalid outline is dashed");
            Assert.IsTrue(_mask.Hatched, "the invalid square is hatched");
            Assert.AreNotEqual(FlattenMaskView.ValidColour, _mask.Colour);
            Assert.AreNotEqual(validVertices, _mask.VertexCount, "the invalid style draws different geometry, not only a colour");
            foreach (var p in _mask.SquarePoints)
            {
                Assert.AreEqual(GroundY(loader, p), p.y - FlattenMaskView.Lift, 0.2f);
            }

            _mask.Hide();
            Assert.IsFalse(_mask.IsShowing);
        }
    }
}
